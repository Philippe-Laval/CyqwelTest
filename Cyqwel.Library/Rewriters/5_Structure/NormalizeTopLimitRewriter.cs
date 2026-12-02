using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Uses a single form for row limiting: "TOP n" becomes "LIMIT n". PERCENT and WITH TIES variants,
    /// and statements already using LIMIT or OFFSET, are left unchanged. (FETCH FIRST n ROWS ONLY is
    /// already parsed as a limit.)
    /// </summary>
    public sealed class NormalizeTopLimitRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.Top is not null && !visited.IsTopPercent && !visited.WithTies
                && visited.Limit is null && visited.Offset is null)
            {
                return visited with { Limit = visited.Top, Top = null };
            }

            return visited;
        }
    }
}
