using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    public sealed class LowercaseIdentifiersRewriter : SqlRewriter
    {
        protected override SqlNode VisitIdentifier(SqlIdentifier node)
        {
            return node with { Value = node.Value.ToLowerInvariant() };
        }
    }
}
