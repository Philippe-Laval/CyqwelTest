using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Flattens AND / OR chains and sorts their operands so that "a AND b" and "b AND a" become identical.
    /// </summary>
    public sealed class SortCommutativeOperandsRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL sort keys (SQLite when null).</param>
        public SortCommutativeOperandsRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = (BinaryExpression)base.VisitBinary(node);

            // Only sort commutative operators
            if (visited.Operator is not (BinaryOperator.And or BinaryOperator.Or))
            {
                return visited;
            }

            var operands = new List<SqlExpression>();
            Flatten(visited, visited.Operator, operands);

            // Sort operands by their SQL representation
            var sorted = operands
                .OrderBy(o => _key.Of(o), StringComparer.Ordinal)
                .ToList();

            // Rebuild the binary expression tree from the sorted operands
            SqlExpression result = sorted[0];
            for (int i = 1; i < sorted.Count; i++)
            {
                result = new BinaryExpression(result, visited.Operator, sorted[i]);
            }

            return result;
        }

        /// <summary>
        /// Flattens a binary SQL expression tree by collecting operands joined by the specified operator into a single
        /// list.
        /// </summary>
        /// <remarks>Recursively traverses nested binary nodes that use the same operator and appends
        /// other expressions as leaf operands.</remarks>
        /// <param name="expression">The SQL expression to inspect.</param>
        /// <param name="op">The binary operator used to determine whether nested expressions should be expanded.</param>
        /// <param name="operands">The list that receives the collected operands in left-to-right order.</param>
        private static void Flatten(SqlExpression expression, BinaryOperator op, List<SqlExpression> operands)
        {
            if (expression is BinaryExpression binary && binary.Operator == op)
            {
                Flatten(binary.Left, op, operands);
                Flatten(binary.Right, op, operands);
            }
            else
            {
                operands.Add(expression);
            }
        }
    }
}
