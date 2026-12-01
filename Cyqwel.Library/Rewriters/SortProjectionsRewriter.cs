using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Sorts the projections of a SELECT. 
    /// NB : Only use it when the column order is not relevant.
    /// </summary>
    public sealed class SortProjectionsRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL sort keys (SQLite when null).</param>
        public SortProjectionsRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);
            
            // Sort the projections in a consistent order
            var sorted = visited.Projections
                .OrderBy(p => _key.Of(p.Expression) + " " + p.Alias?.Value, StringComparer.Ordinal)
                .ToList();

            // Return a new SelectStatement with the sorted projections
            return visited with { Projections = sorted };
        }
    }
}
