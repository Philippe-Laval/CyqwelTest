using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Transforms x BETWEEN a AND b into x &gt;= a AND x &lt;= b (and NOT BETWEEN into x &lt; a OR x &gt; b).
    /// </summary>
    public sealed class BetweenToRangeRewriter : SqlRewriter
    {
        protected override SqlNode VisitBetween(BetweenExpression node)
        {
            var visited = (BetweenExpression)base.VisitBetween(node);

            if (visited.IsNegated)
            {
                return new BinaryExpression(
                    new BinaryExpression(visited.Expression, BinaryOperator.LessThan, visited.Lower),
                    BinaryOperator.Or,
                    new BinaryExpression(visited.Expression, BinaryOperator.GreaterThan, visited.Upper));
            }

            return new BinaryExpression(
                new BinaryExpression(visited.Expression, BinaryOperator.GreaterThanOrEqual, visited.Lower),
                BinaryOperator.And,
                new BinaryExpression(visited.Expression, BinaryOperator.LessThanOrEqual, visited.Upper));
        }
    }
}
