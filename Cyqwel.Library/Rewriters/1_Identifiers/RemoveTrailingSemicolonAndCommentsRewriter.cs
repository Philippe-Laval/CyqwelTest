using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes what is not part of the logical query: table hints (WITH (NOLOCK)) and join hints.
    /// The trailing semicolon and the comments are already dropped by the parser, so they never reach the AST.
    /// </summary>
    public sealed class RemoveTrailingSemicolonAndCommentsRewriter : SqlRewriter
    {
        protected override SqlNode VisitNamedTable(NamedTable node)
        {
            var visited = (NamedTable)base.VisitNamedTable(node);
            return visited.Hints is null ? visited : visited with { Hints = null };
        }

        protected override SqlNode VisitJoin(JoinTable node)
        {
            var visited = (JoinTable)base.VisitJoin(node);
            return visited.Hint is null ? visited : visited with { Hint = null };
        }
    }
}
