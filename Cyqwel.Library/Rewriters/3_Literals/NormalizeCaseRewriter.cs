using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Puts CASE expressions in a canonical form: ELSE NULL is removed, and IIF(c, a, b) becomes
    /// CASE WHEN c THEN a ELSE b END.
    /// </summary>
    public sealed class NormalizeCaseRewriter : SqlRewriter
    {
        protected override SqlNode VisitFunctionCall(FunctionCallExpression node)
        {
            var visited = base.VisitFunctionCall(node);

            if (visited is FunctionCallExpression { Arguments.Count: 3 } call
                && call.Name.Value.Equals("iif", StringComparison.OrdinalIgnoreCase)
                && call.Qualifiers is null)
            {
                return Simplify(new CaseExpression(null, [new WhenClause(call.Arguments[0], call.Arguments[1])], call.Arguments[2]));
            }

            return visited;
        }

        protected override SqlNode VisitCase(CaseExpression node)
        {
            var visited = base.VisitCase(node);
            return visited is CaseExpression @case ? Simplify(@case) : visited;
        }

        private static CaseExpression Simplify(CaseExpression node)
        {
            return node.Else is LiteralExpression { Value: null } ? node with { Else = null } : node;
        }
    }
}
