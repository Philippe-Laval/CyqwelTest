using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes DISTINCT when it is useless: the select is a direct operand of a UNION (already distinct),
    /// or the select has a GROUP BY and all projections are grouped expressions.
    /// </summary>
    public sealed class RemoveRedundantDistinctRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL keys (SQLite when null).</param>
        public RemoveRedundantDistinctRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            // Remove DISTINCT if the select is a direct operand of a UNION (already distinct)
            if (!visited.IsDistinct || visited.GroupBy == null || visited.GroupBy.Count == 0)
            {
                return visited;
            }

            // Remove DISTINCT if all projections are grouped expressions
            var groups = visited.GroupBy.Select(_key.Of).ToHashSet(StringComparer.Ordinal);
            bool allGrouped = visited.Projections.All(p => groups.Contains(_key.Of(p.Expression)));

            // Return a new SelectStatement with DISTINCT removed if all projections are grouped expressions, otherwise return the visited node unchanged
            return allGrouped ?
                // Remove DISTINCT if all projections are grouped expressions
                visited with { IsDistinct = false } 
                :
                // Keep DISTINCT if not all projections are grouped expressions
                visited;
        }

        protected override SqlNode VisitSetOperation(SetOperationStatement node)
        {
            var visited = (SetOperationStatement)base.VisitSetOperation(node);

            if (visited.Operator != SetOperator.Union || visited.IsAll)
            {
                return visited;
            }

            return visited with { Left = Undistinct(visited.Left), Right = Undistinct(visited.Right) };
        }

        /// <summary>
        /// Removes the DISTINCT modifier from a SELECT statement when it is present.
        /// </summary>
        /// <param name="query">The query to process.</param>
        /// <returns>A query with DISTINCT disabled for distinct SELECT statements; otherwise, the original query.</returns>
        private static SqlQuery Undistinct(SqlQuery query) =>
            query is SelectStatement { IsDistinct: true } select ? select with { IsDistinct = false } : query;
    }
}
