using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces TRUE / FALSE and 'true' / 'false' by 1 / 0.
    /// </summary>
    public sealed class NormalizeBooleanLiteralsRewriter : SqlRewriter
    {
        protected override SqlNode VisitLiteral(LiteralExpression node)
        {
            switch (node.Value)
            {
                case bool b:
                    return new LiteralExpression(b ? 1L : 0L);

                case string s when s.Equals("true", StringComparison.OrdinalIgnoreCase):
                    return new LiteralExpression(1L);

                case string s when s.Equals("false", StringComparison.OrdinalIgnoreCase):
                    return new LiteralExpression(0L);

                default:
                    // If the literal is not a boolean or a string representing a boolean, we leave it unchanged.
                    return base.VisitLiteral(node);
            }
        }
    }
}
