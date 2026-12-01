using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Converts all identifiers (tables, columns, function names, aliases) to lowercase.
    /// </summary>
    public sealed class LowercaseIdentifiersRewriter : SqlRewriter
    {
        protected override SqlNode VisitIdentifier(SqlIdentifier node)
        {
            return node with { Value = node.Value.ToLowerInvariant() };
        }
    }
}
