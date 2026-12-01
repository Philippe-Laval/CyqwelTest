using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes the explicit ASC direction, which is the default.
    /// </summary>
    public sealed class RemoveDefaultOrderDirectionRewriter : SqlRewriter
    {
        protected override SqlNode VisitOrderByItem(OrderByItem node)
        {
            var visited = (OrderByItem)base.VisitOrderByItem(node);
            return visited.Direction == OrderDirection.Ascending
                ? visited with { Direction = OrderDirection.Unspecified }
                : visited;
        }
    }
}
