using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Sorts the projections of a SELECT. 
    /// NB : Only use it when the column order is not relevant.
    /// When a <see cref="SchemaResolver"/> is provided, columns resolved in the catalog are sorted first by table
    /// and by their position in the table definition; other projections follow in alphabetical order.
    /// </summary>
    public sealed class SortProjectionsRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL sort keys (SQLite when null).</param>
        /// <param name="schema">Optional schema resolver used to sort by column position.</param>
        public SortProjectionsRewriter(SqlDialect? dialect = null, SchemaResolver? schema = null)
        {
            _key = new SqlKey(dialect);
            _resolver = schema;
        }

        private readonly SchemaResolver? _resolver;

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);
            
            // Sort the projections in a consistent order
            var scope = _resolver is not null && visited.From is not null ? SelectScope.From(visited.From, _resolver) : null;
            var sorted = visited.Projections
                .OrderBy(p => SortKey(p, scope), StringComparer.Ordinal)
                .ToList();

            // Return a new SelectStatement with the sorted projections
            return visited with { Projections = sorted };
        }

        private string SortKey(SelectItem projection, SelectScope? scope)
        {
            var alias = " " + projection.Alias?.Value;
            if (scope is not null && projection.Expression is ColumnExpression column
                && scope.Resolve(column) is { } resolved)
            {
                int ordinal = _resolver!.GetColumns(resolved.Table).ToList().IndexOf(resolved.Column);
                return "0 " + resolved.Table.Name.ToLowerInvariant() + " " + ordinal.ToString("D6") + alias;
            }

            return "1 " + _key.Of(projection.Expression) + alias;
        }
    }
}
