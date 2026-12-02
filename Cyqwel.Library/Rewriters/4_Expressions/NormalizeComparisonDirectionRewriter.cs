using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Puts literals on the right side of comparisons (2014 = Year becomes Year = 2014, 5 &lt; x becomes x &gt; 5).
    /// Equality between two non literal operands is ordered alphabetically.
    /// </summary>
    public sealed class NormalizeComparisonDirectionRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL sort keys (SQLite when null).</param>
        public NormalizeComparisonDirectionRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = (BinaryExpression)base.VisitBinary(node);

            // Flip the operator if it's a comparison operator, otherwise return the visited node unchanged
            BinaryOperator? flipped = visited.Operator switch
            {
                BinaryOperator.Equal => BinaryOperator.Equal,
                BinaryOperator.NotEqual => BinaryOperator.NotEqual,
                BinaryOperator.GreaterThan => BinaryOperator.LessThan,
                BinaryOperator.GreaterThanOrEqual => BinaryOperator.LessThanOrEqual,
                BinaryOperator.LessThan => BinaryOperator.GreaterThan,
                BinaryOperator.LessThanOrEqual => BinaryOperator.GreaterThanOrEqual,
                _ => null
            };

            // If the operator is not a comparison operator, return the visited node unchanged
            if (flipped == null)
            {
                return visited;
            }

            // Determine if the operands need to be swapped
            bool leftIsLiteral = visited.Left is LiteralExpression;
            bool rightIsLiteral = visited.Right is LiteralExpression;

            bool swap = leftIsLiteral && !rightIsLiteral;
            if (!leftIsLiteral && !rightIsLiteral
                && visited.Operator is BinaryOperator.Equal or BinaryOperator.NotEqual)
            {
                swap = string.CompareOrdinal(
                    _key.Of(visited.Left),
                    _key.Of(visited.Right)) > 0;
            }
            
            // Swap the operands if needed
            return swap
                ? new BinaryExpression(visited.Right, flipped.Value, visited.Left)
                : visited;
        }
    }
}
