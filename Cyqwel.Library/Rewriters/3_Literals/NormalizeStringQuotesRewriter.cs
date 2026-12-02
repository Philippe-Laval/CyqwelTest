using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Lowercases string literals, for comparisons that are case insensitive.
    /// </summary>
    public sealed class NormalizeStringQuotesRewriter : SqlRewriter
    {
        protected override SqlNode VisitLiteral(LiteralExpression node)
        {
            if (node.Value is string text)
            {
                // Lowercase the string literal for case-insensitive comparisons
                return node with { Value = text.ToLowerInvariant() };
            }

            return base.VisitLiteral(node);
        }
    }
}
