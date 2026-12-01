using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Sorts the expressions of a GROUP BY clause.
    /// </summary>
    public sealed class SortGroupByRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.GroupBy == null || visited.GroupBy.Count < 2)
            {
                return visited;
            }

            // Sort the GROUP BY expressions in a consistent order
            var sorted = visited.GroupBy
                .OrderBy(g => SqlKey.Of(g), StringComparer.Ordinal)
                .ToList();

            // Return a new SelectStatement with the sorted GROUP BY expressions
            return visited with { GroupBy = sorted };
        }
    }
}
