using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace CyqwelTest.Rewriters
{
    public sealed class SamplingRewriter : SqlRewriter
    {
        protected override SqlNode VisitLiteral(LiteralExpression node) =>
            node.Value is long value && value == 10 ? node with { Value = 20L } : node;
    }
}
