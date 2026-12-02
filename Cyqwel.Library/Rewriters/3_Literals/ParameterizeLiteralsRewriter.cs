using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces all literals (except NULL) by the positional parameter "?". Useful to compare the structure
    /// of two queries regardless of their values.
    /// </summary>
    public sealed class ParameterizeLiteralsRewriter : SqlRewriter
    {
        protected override SqlNode VisitLiteral(LiteralExpression node)
        {
            return node.Value is null ? node : new ParameterExpression(string.Empty, '?');
        }
    }
}
