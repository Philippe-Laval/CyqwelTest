using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces ordinal positions ("ORDER BY 1") by the projected expression, and removes the ORDER BY of
    /// subqueries, CTEs and set operation branches when it has no effect (no LIMIT, TOP or OFFSET).
    /// Run it before any rewriter that reorders or rewrites the projections.
    /// </summary>
    public sealed class NormalizeOrderByRewriter : SqlRewriter
    {
        private int _depth;

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var source = ReplaceOrdinals(node);

            _depth++;
            try
            {
                var visited = (SelectStatement)base.VisitSelect(source);

                if (_depth > 1 && visited.OrderBy is { Count: > 0 } && !visited.OrderSiblings
                    && visited.Limit is null && visited.Top is null && visited.Offset is null)
                {
                    visited = visited with { OrderBy = null };
                }

                return visited;
            }
            finally
            {
                _depth--;
            }
        }

        protected override SqlNode VisitSetOperation(SetOperationStatement node)
        {
            _depth++;
            try
            {
                return base.VisitSetOperation(node);
            }
            finally
            {
                _depth--;
            }
        }

        private static SelectStatement ReplaceOrdinals(SelectStatement node)
        {
            if (node.OrderBy is not { Count: > 0 } || node.Projections.Any(p => p.Expression is StarExpression))
            {
                return node;
            }

            var items = new List<OrderByItem>(node.OrderBy.Count);
            bool changed = false;
            foreach (var item in node.OrderBy)
            {
                if (item.Expression is LiteralExpression { Value: long or int or short } literal
                    && Convert.ToInt64(literal.Value) is var position
                    && position >= 1 && position <= node.Projections.Count)
                {
                    items.Add(item with { Expression = node.Projections[(int)position - 1].Expression });
                    changed = true;
                }
                else
                {
                    items.Add(item);
                }
            }

            return changed ? node with { OrderBy = items } : node;
        }
    }
}
