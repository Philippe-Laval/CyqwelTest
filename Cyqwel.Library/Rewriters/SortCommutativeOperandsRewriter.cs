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
        private static readonly SqlGenerationOptions Options = new() { PrettyPrint = false };

        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = (BinaryExpression)base.VisitBinary(node);
            if (visited.Operator is not (BinaryOperator.And or BinaryOperator.Or))
            {
                return visited;
            }

            var operands = new List<SqlExpression>();
            Flatten(visited, visited.Operator, operands);

            var sorted = operands
                .OrderBy(o => o.ToSql(SqlDialects.Sqlite, Options), StringComparer.Ordinal)
                .ToList();

            SqlExpression result = sorted[0];
            for (int i = 1; i < sorted.Count; i++)
            {
                result = new BinaryExpression(result, visited.Operator, sorted[i]);
            }

            return result;
        }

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
