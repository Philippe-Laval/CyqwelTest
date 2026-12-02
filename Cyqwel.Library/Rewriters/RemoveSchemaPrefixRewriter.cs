using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes the schema / database prefix of tables ("dbo.users" becomes "users") and of column
    /// qualifiers ("dbo.users.id" becomes "users.id").
    /// When a <see cref="SchemaResolver"/> is provided, a prefix is removed only when it is the own schema of the
    /// catalog table and no other schema contains a table with the same name.
    /// </summary>
    public sealed class RemoveSchemaPrefixRewriter : SqlRewriter
    {
        private readonly SchemaResolver? _resolver;

        public RemoveSchemaPrefixRewriter(SchemaResolver? resolver = null)
        {
            _resolver = resolver;
        }

        protected override SqlNode VisitTableName(TableName node)
        {
            var visited = (TableName)base.VisitTableName(node);
            var parts = visited.Parts;

            if (visited.IsVariable || parts.Count < 2 || !CanStrip(parts, parts.Count - 1))
            {
                return visited;
            }

            return visited with { Parts = new List<SqlIdentifier> { parts[^1] } };
        }

        protected override SqlNode VisitColumn(ColumnExpression node)
        {
            var visited = (ColumnExpression)base.VisitColumn(node);
            var parts = visited.Parts;

            if (parts.Count < 3 || !CanStrip(parts, parts.Count - 2))
            {
                return visited;
            }

            return visited with { Parts = new List<SqlIdentifier> { parts[^2], parts[^1] } };
        }

        private bool CanStrip(IReadOnlyList<SqlIdentifier> parts, int tableIndex)
        {
            if (_resolver is null)
            {
                return true;
            }

            var table = parts[tableIndex].Value;
            var prefix = parts[tableIndex - 1].Value;

            var candidates = _resolver.Catalog.Tables
                .Where(t => string.Equals(t.Name, table, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return candidates.Count == 1 && string.Equals(candidates[0].Schema, prefix, StringComparison.OrdinalIgnoreCase);
        }
    }
}
