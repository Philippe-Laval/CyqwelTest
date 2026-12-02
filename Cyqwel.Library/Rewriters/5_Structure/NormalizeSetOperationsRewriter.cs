using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Sorts the branches of UNION / INTERSECT (commutative operators). Chains of the same operator are flattened
    /// then rebuilt as a left-deep tree whose branches are sorted by their SQL text.
    /// UNION without ALL is already the distinct form, so there is no separate "UNION DISTINCT" form to produce.
    /// Note: the column names of a set operation come from its first branch, so sorting can change them.
    /// </summary>
    public sealed class NormalizeSetOperationsRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        public NormalizeSetOperationsRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitSetOperation(SetOperationStatement node)
        {
            var visited = (SetOperationStatement)base.VisitSetOperation(node);

            if (visited.Operator is not (SetOperator.Union or SetOperator.Intersect))
            {
                return visited;
            }

            var operands = new List<SqlQuery>();
            Collect(visited.Left, visited, operands);
            Collect(visited.Right, visited, operands);

            var sorted = operands.OrderBy(_key.Of, StringComparer.Ordinal).ToList();

            var accumulated = sorted[0];
            for (int i = 1; i < sorted.Count - 1; i++)
            {
                accumulated = new SetOperationStatement(accumulated, visited.Operator, sorted[i], visited.IsAll);
            }

            return visited with { Left = accumulated, Right = sorted[^1] };
        }

        private static void Collect(SqlQuery query, SetOperationStatement root, List<SqlQuery> operands)
        {
            if (query is SetOperationStatement nested
                && nested.Operator == root.Operator
                && nested.IsAll == root.IsAll
                && nested.OrderBy is not { Count: > 0 }
                && nested.Limit is null
                && nested.Offset is null
                && nested.CommonTableExpressions is null)
            {
                Collect(nested.Left, root, operands);
                Collect(nested.Right, root, operands);
            }
            else
            {
                operands.Add(query);
            }
        }
    }
}
