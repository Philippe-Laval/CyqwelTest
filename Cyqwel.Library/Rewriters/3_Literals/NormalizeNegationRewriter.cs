using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes neutral arithmetic: -(-x) becomes x, x * 1 and x / 1 become x, x + 0 and x - 0 become x.
    /// </summary>
    public sealed class NormalizeNegationRewriter : SqlRewriter
    {
        protected override SqlNode VisitUnary(UnaryExpression node)
        {
            var visited = base.VisitUnary(node);

            if (visited is UnaryExpression { Operator: UnaryOperator.Minus } outer)
            {
                var operand = outer.Operand;
                while (operand is ParenthesizedExpression parenthesized)
                {
                    operand = parenthesized.Expression;
                }

                if (operand is UnaryExpression { Operator: UnaryOperator.Minus } inner)
                {
                    return inner.Operand;
                }
            }

            return visited;
        }

        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = base.VisitBinary(node);

            if (visited is not BinaryExpression binary)
            {
                return visited;
            }

            return binary.Operator switch
            {
                BinaryOperator.Multiply when IsInteger(binary.Right, 1) => binary.Left,
                BinaryOperator.Multiply when IsInteger(binary.Left, 1) => binary.Right,
                BinaryOperator.Divide when IsInteger(binary.Right, 1) => binary.Left,
                BinaryOperator.Add when IsInteger(binary.Right, 0) => binary.Left,
                BinaryOperator.Add when IsInteger(binary.Left, 0) => binary.Right,
                BinaryOperator.Subtract when IsInteger(binary.Right, 0) => binary.Left,
                _ => visited
            };
        }

        private static bool IsInteger(SqlExpression expression, long value)
        {
            return expression is LiteralExpression { Value: long or int or short } literal
                && Convert.ToInt64(literal.Value) == value;
        }
    }
}
