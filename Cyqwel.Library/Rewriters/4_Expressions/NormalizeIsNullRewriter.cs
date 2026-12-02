using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Puts NULL tests in the IS NULL form: "x = NULL" / "NULL = x" become "x IS NULL", "x &lt;&gt; NULL" becomes
    /// "x IS NOT NULL" and "NOT x IS NULL" becomes "x IS NOT NULL".
    /// Note that "x = NULL" is never true in standard SQL: this rewriter assumes the author meant IS NULL.
    /// When a <see cref="SchemaResolver"/> is provided, a test on a NOT NULL column (outside outer joins)
    /// is replaced by the constant FALSE (IS NULL) or TRUE (IS NOT NULL).
    /// </summary>
    public sealed class NormalizeIsNullRewriter : SqlRewriter
    {
        private readonly ScopeTracker _scopes;

        public NormalizeIsNullRewriter(SchemaResolver? resolver = null)
        {
            _scopes = new ScopeTracker(resolver);
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            _scopes.Enter(node);
            try
            {
                return base.VisitSelect(node);
            }
            finally
            {
                _scopes.Exit();
            }
        }

        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = base.VisitBinary(node);

            if (visited is BinaryExpression { Operator: BinaryOperator.Equal or BinaryOperator.NotEqual } comparison)
            {
                bool negated = comparison.Operator == BinaryOperator.NotEqual;
                if (comparison.Right is LiteralExpression { Value: null })
                {
                    return Simplify(new IsNullExpression(comparison.Left, negated));
                }

                if (comparison.Left is LiteralExpression { Value: null })
                {
                    return Simplify(new IsNullExpression(comparison.Right, negated));
                }
            }

            return visited;
        }

        protected override SqlNode VisitIsNull(IsNullExpression node)
        {
            var visited = base.VisitIsNull(node);
            return visited is IsNullExpression isNull ? Simplify(isNull) : visited;
        }

        protected override SqlNode VisitUnary(UnaryExpression node)
        {
            var visited = base.VisitUnary(node);

            if (visited is UnaryExpression { Operator: UnaryOperator.Not } not)
            {
                var operand = not.Operand;
                while (operand is ParenthesizedExpression parenthesized)
                {
                    operand = parenthesized.Expression;
                }

                if (operand is IsNullExpression isNull)
                {
                    return Simplify(isNull with { IsNegated = !isNull.IsNegated });
                }
            }

            return visited;
        }

        private SqlExpression Simplify(IsNullExpression node)
        {
            if (node.Expression is ColumnExpression column && _scopes.IsNonNullable(column))
            {
                return new LiteralExpression(node.IsNegated);
            }

            return node;
        }
    }
}
