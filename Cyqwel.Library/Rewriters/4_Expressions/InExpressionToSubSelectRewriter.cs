using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// SqlRewriter qui transforme Year IN (2014, 2015) en Year IN (SELECT 2014 UNION SELECT 2015).
    /// </summary>
    public class InExpressionToSubSelectRewriter : SqlRewriter
    {
        protected override SqlNode VisitIn(InExpression node)
        {
            // If the IN expression has a subquery or no values, we don't transform it
            if (node.Query != null || node.Values.Count == 0)
            {
                return base.VisitIn(node);
            }

            SqlQuery? subQuery = null;
            foreach (var value in node.Values)
            {
                var select = new SelectStatement([new SelectItem(value)], null, null);
                subQuery = subQuery == null
                    ? select
                    : new SetOperationStatement(subQuery, SetOperator.Union, select, false, null, null, null);
            }

            // Create a new InExpression with the original expression and the subquery
            // Keep the original negation state (NOT IN stays a NOT IN)
            return new InExpression(node.Expression, new List<SqlExpression>(), subQuery, node.IsNegated);
        }
    }
}
