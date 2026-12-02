using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Transforms LIKE 'abc' (no wildcard, no escape) into = 'abc', and NOT LIKE into &lt;&gt;.
    /// </summary>
    public sealed class NormalizeLikeRewriter : SqlRewriter
    {
        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = base.VisitBinary(node);

            if (visited is BinaryExpression { Operator: BinaryOperator.Like or BinaryOperator.NotLike, Right: LiteralExpression { Value: string pattern } } like
                && pattern.IndexOfAny(['%', '_', '\\']) < 0)
            {
                return like with { Operator = like.Operator == BinaryOperator.Like ? BinaryOperator.Equal : BinaryOperator.NotEqual };
            }

            return visited;
        }
    }
}
