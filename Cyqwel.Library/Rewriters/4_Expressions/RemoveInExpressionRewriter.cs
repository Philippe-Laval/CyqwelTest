using Cyqwel.Ast;
using Cyqwel.Visitors;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Rewriters
{
    public class RemoveInExpressionRewriter : SqlRewriter
    {
        protected override SqlNode VisitIn(InExpression node)
        {
            // Implementation to transform IN expressions to OR expressions
            
            if (node.Query != null)
            {
                // If it's a subquery, we won't transform it
                return base.VisitIn(node);
            }

            if (node.Values.Count == 0)
            {
                // If there are no values, we can't transform it
                return base.VisitIn(node);
            }

            SqlExpression? combinedExpression = null;

            if (node.IsNegated)
            {
                // Create a series of AND expressions from the IN values
                foreach (var value in node.Values)
                {
                    var equalityExpression = new BinaryExpression(node.Expression, BinaryOperator.NotEqual, value);
                    if (combinedExpression == null)
                    {
                        combinedExpression = equalityExpression;
                    }
                    else
                    {
                        combinedExpression = new BinaryExpression(combinedExpression, BinaryOperator.And, equalityExpression);
                    }
                }
            }
            else
            {
                // Create a series of OR expressions from the IN values
                foreach (var value in node.Values)
                {
                    var equalityExpression = new BinaryExpression(node.Expression, BinaryOperator.Equal, value);
                    if (combinedExpression == null)
                    {
                        combinedExpression = equalityExpression;
                    }
                    else
                    {
                        combinedExpression = new BinaryExpression(combinedExpression, BinaryOperator.Or, equalityExpression);
                    }
                }
            }

            if (combinedExpression != null)
            {
                return combinedExpression;
            }


            return base.VisitIn(node);
        }
    }
}
