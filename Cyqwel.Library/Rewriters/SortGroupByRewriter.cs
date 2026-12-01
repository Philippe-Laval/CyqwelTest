using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Sorts the expressions of a GROUP BY clause.
    /// </summary>
    public sealed class SortGroupByRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL sort keys (SQLite when null).</param>
        public SortGroupByRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.GroupBy == null || visited.GroupBy.Count < 2)
            {
                return visited;
            }

            // Sort the GROUP BY expressions in a consistent order
            var sorted = visited.GroupBy
                .OrderBy(g => _key.Of(g), StringComparer.Ordinal)
                .ToList();

            // Return a new SelectStatement with the sorted GROUP BY expressions
            return visited with { GroupBy = sorted };
        }
    }
}
