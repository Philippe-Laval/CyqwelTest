using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace CyqwelTest.Rewriters
{
    public sealed class RenameRewriter : SqlRewriter
    {
        protected override SqlNode VisitIdentifier(SqlIdentifier node) =>
            node.Value == "old" ? node with { Value = "new" } : node;

        protected override SqlNode VisitLiteral(LiteralExpression node) =>
            node.Value is string value && value.Contains("old", StringComparison.Ordinal)
                ? node with { Value = value.Replace("old", "new", StringComparison.Ordinal) } : node;
    }
}
