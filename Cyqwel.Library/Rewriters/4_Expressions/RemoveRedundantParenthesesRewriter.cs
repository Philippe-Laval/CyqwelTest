using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes parentheses around expressions that never need them (columns, literals, function calls,
    /// nested parentheses). Parentheses around operators are kept because they may carry precedence.
    /// </summary>
    public sealed class RemoveRedundantParenthesesRewriter : SqlRewriter
    {
        protected override SqlNode VisitParenthesized(ParenthesizedExpression node)
        {
            var visited = (ParenthesizedExpression)base.VisitParenthesized(node);

            return visited.Expression is ColumnExpression
                or LiteralExpression
                or FunctionCallExpression
                or ParenthesizedExpression
                or StarExpression
                ?
                // Remove parentheses around expressions that never need them
                visited.Expression
                // Keep parentheses around operators because they may carry precedence
                : visited;
        }
    }
}
