using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces GROUP BY positions (GROUP BY 1) by the corresponding projection expression.
    /// Positions pointing to an aggregate, and selects containing a star, are left unchanged.
    /// </summary>
    public sealed class NormalizeGroupByOrdinalRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.GroupBy is not { Count: > 0 } || visited.Projections.Any(p => p.Expression is StarExpression))
            {
                return visited;
            }

            var items = new List<SqlExpression>(visited.GroupBy.Count);
            bool changed = false;
            foreach (var item in visited.GroupBy)
            {
                if (item is LiteralExpression { Value: long or int or short } literal
                    && Convert.ToInt64(literal.Value) is var position
                    && position >= 1 && position <= visited.Projections.Count
                    && !SqlAnalysis.ContainsAggregate(visited.Projections[(int)position - 1].Expression))
                {
                    items.Add(visited.Projections[(int)position - 1].Expression);
                    changed = true;
                }
                else
                {
                    items.Add(item);
                }
            }

            return changed ? visited with { GroupBy = items } : visited;
        }
    }
}
