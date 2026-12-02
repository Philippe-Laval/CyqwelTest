using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Puts EXISTS (SELECT ...) in a canonical form by replacing its projection by the literal 1.
    /// Selects projecting an aggregate are left unchanged, since they always return a row.
    /// </summary>
    public sealed class NormalizeExistsRewriter : SqlRewriter
    {
        protected override SqlNode VisitExists(ExistsExpression node)
        {
            var visited = base.VisitExists(node);

            if (visited is ExistsExpression { Query: SelectStatement select } exists
                && !select.Projections.Any(p => SqlAnalysis.ContainsAggregate(p.Expression)))
            {
                return exists with { Query = select with { Projections = [new SelectItem(new LiteralExpression(1L))] } };
            }

            return visited;
        }
    }
}
