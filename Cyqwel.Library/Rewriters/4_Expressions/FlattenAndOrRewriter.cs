using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Rebuilds nested AND / OR chains as a left-deep chain: a AND (b AND c) becomes (a AND b) AND c.
    /// </summary>
    public sealed class FlattenAndOrRewriter : SqlRewriter
    {
        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = (BinaryExpression)base.VisitBinary(node);
            if (visited.Operator is not (BinaryOperator.And or BinaryOperator.Or))
            {
                return visited;
            }

            var operands = new List<SqlExpression>();
            Collect(visited, visited.Operator, operands);

            SqlExpression result = operands[0];
            for (int i = 1; i < operands.Count; i++)
            {
                result = new BinaryExpression(result, visited.Operator, operands[i]);
            }

            return result;
        }

        private static void Collect(SqlExpression expression, BinaryOperator op, List<SqlExpression> operands)
        {
            if (expression is ParenthesizedExpression { Expression: BinaryExpression inner } && inner.Operator == op)
            {
                Collect(inner, op, operands);
            }
            else if (expression is BinaryExpression binary && binary.Operator == op)
            {
                Collect(binary.Left, op, operands);
                Collect(binary.Right, op, operands);
            }
            else
            {
                operands.Add(expression);
            }
        }
    }
}
