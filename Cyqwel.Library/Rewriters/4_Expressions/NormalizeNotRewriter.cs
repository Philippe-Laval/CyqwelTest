using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Pushes NOT into its operand: NOT (a = b) becomes a &lt;&gt; b, NOT IN / NOT BETWEEN / IS NOT NULL are flipped,
    /// double negations are removed and De Morgan's laws are applied to AND / OR.
    /// </summary>
    public sealed class NormalizeNotRewriter : SqlRewriter
    {
        protected override SqlNode VisitUnary(UnaryExpression node)
        {
            var visited = (UnaryExpression)base.VisitUnary(node);

            if (visited.Operator != UnaryOperator.Not)
            {
                return visited;
            }

            return Negate(visited.Operand) ?? visited;
        }

        private static SqlExpression? Negate(SqlExpression operand)
        {
            switch (operand)
            {
                case ParenthesizedExpression p:
                    return Negate(p.Expression);

                case UnaryExpression { Operator: UnaryOperator.Not } inner:
                    return inner.Operand;

                case InExpression i:
                    return i with { IsNegated = !i.IsNegated };

                case BetweenExpression b:
                    return b with { IsNegated = !b.IsNegated };

                case IsNullExpression n:
                    return n with { IsNegated = !n.IsNegated };

                case ExistsExpression e:
                    return e with { IsNegated = !e.IsNegated };

                case BinaryExpression bin:
                    BinaryOperator? opposite = bin.Operator switch
                    {
                        BinaryOperator.Equal => BinaryOperator.NotEqual,
                        BinaryOperator.NotEqual => BinaryOperator.Equal,
                        BinaryOperator.GreaterThan => BinaryOperator.LessThanOrEqual,
                        BinaryOperator.GreaterThanOrEqual => BinaryOperator.LessThan,
                        BinaryOperator.LessThan => BinaryOperator.GreaterThanOrEqual,
                        BinaryOperator.LessThanOrEqual => BinaryOperator.GreaterThan,
                        BinaryOperator.Like => BinaryOperator.NotLike,
                        BinaryOperator.NotLike => BinaryOperator.Like,
                        BinaryOperator.ILike => BinaryOperator.NotILike,
                        BinaryOperator.NotILike => BinaryOperator.ILike,
                        _ => null
                    };

                    if (opposite != null)
                    {
                        return new BinaryExpression(bin.Left, opposite.Value, bin.Right);
                    }

                    if (bin.Operator is BinaryOperator.And or BinaryOperator.Or)
                    {
                        // De Morgan's laws describe how a negation distributes over AND / OR:
                        //   NOT (a AND b)  is equivalent to  (NOT a) OR  (NOT b)
                        //   NOT (a OR b)   is equivalent to  (NOT a) AND (NOT b)
                        // In words: negating a conjunction gives the disjunction of the negations,
                        // and negating a disjunction gives the conjunction of the negations.
                        // So the operator is swapped (AND <-> OR) and NOT is applied to each operand,
                        // which is then simplified recursively (e.g. NOT (x = 1) becomes x <> 1).
                        var dual = bin.Operator == BinaryOperator.And ? BinaryOperator.Or : BinaryOperator.And;
                        return new BinaryExpression(
                            Negate(bin.Left) ?? new UnaryExpression(UnaryOperator.Not, bin.Left),
                            dual,
                            Negate(bin.Right) ?? new UnaryExpression(UnaryOperator.Not, bin.Right));
                    }

                    return null;

                default:
                    return null;
            }
        }
    }
}
