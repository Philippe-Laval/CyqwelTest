using Cyqwel.Ast;
using Cyqwel.Validation;

namespace Cyqwel.Library.Schema
{
    /// <summary>
    /// Tracks the SELECT scopes visited by a rewriter so that columns can be resolved with the catalog.
    /// Does nothing when no <see cref="SchemaResolver"/> is provided.
    /// </summary>
    /// <remarks>
    /// Usage in a rewriter: call <see cref="Enter"/> before visiting a SELECT and <see cref="Exit"/> afterwards
    /// (in a finally block), so that nested SELECTs get their own scope. Between the two calls,
    /// <see cref="GetTypeFamily"/> resolves columns against the innermost SELECT.
    /// </remarks>
    internal sealed class ScopeTracker(SchemaResolver? resolver)
    {
        // One scope per SELECT being visited; the top of the stack is the innermost SELECT.
        private readonly Stack<SelectScope> _scopes = new();

        // Parallel to _scopes: true when the FROM clause contains an outer join (columns may then be NULL even if declared NOT NULL).
        private readonly Stack<bool> _outerJoins = new();

        /// <summary>
        /// Pushes the scope of a SELECT (built from its FROM clause). Must be paired with <see cref="Exit"/>.
        /// </summary>
        public void Enter(SelectStatement select)
        {
            if (resolver is not null)
            {
                _scopes.Push(SelectScope.From(select.From, resolver));
                _outerJoins.Push(HasOuterJoin(select.From));
            }
        }

        /// <summary>
        /// Pops the scope pushed by the matching <see cref="Enter"/> call.
        /// </summary>
        public void Exit()
        {
            if (resolver is not null)
            {
                _scopes.Pop();
                _outerJoins.Pop();
            }
        }

        /// <summary>
        /// Returns the type family of the column, or <see cref="SqlTypeFamily.Unknown"/> when it cannot be resolved.
        /// </summary>
        public SqlTypeFamily GetTypeFamily(ColumnExpression column)
        {
            // No catalog or not inside a SELECT: nothing can be resolved.
            if (resolver is null || _scopes.Count == 0)
            {
                return SqlTypeFamily.Unknown;
            }

            // Only the innermost scope is used: outer columns of correlated subqueries are left unresolved on purpose.
            var resolved = _scopes.Peek().Resolve(column);
            return resolved is null ? SqlTypeFamily.Unknown : SqlTypeFamilies.Classify(resolved.Column.DataType);
        }

        /// <summary>
        /// True when the column is known to never be NULL in the innermost SELECT.
        /// Always false when the FROM clause contains an outer join, since the column may then be NULL-extended.
        /// </summary>
        public bool IsNonNullable(ColumnExpression column)
        {
            if (resolver is null || _scopes.Count == 0 || _outerJoins.Peek())
            {
                return false;
            }

            var resolved = _scopes.Peek().Resolve(column);
            return resolved is not null && resolver.IsNonNullable(resolved.Table, resolved.Column.Name);
        }

        private static bool HasOuterJoin(TableSource? source) => source is JoinTable join
            && (join.Kind is JoinKind.Left or JoinKind.Right or JoinKind.Full or JoinKind.OuterApply
                || HasOuterJoin(join.Left) || HasOuterJoin(join.Right));

        /// <summary>
        /// Matches a comparison (=, &lt;&gt;, &gt;, &gt;=, &lt;, &lt;=) between a column and a literal, in any order.
        /// </summary>
        /// <param name="node">The binary expression to inspect.</param>
        /// <param name="column">The column operand when matched.</param>
        /// <param name="literal">The literal operand when matched.</param>
        /// <param name="literalOnRight">True when the literal is the right operand, false when it is the left one.</param>
        /// <returns>True when the expression is a column/literal comparison.</returns>
        public static bool TryMatchComparison(
            BinaryExpression node,
            out ColumnExpression column,
            out LiteralExpression literal,
            out bool literalOnRight)
        {
            column = null!;
            literal = null!;
            literalOnRight = false;

            // Only comparison operators are relevant (LIKE, arithmetic, AND/OR... are ignored).
            if (node.Operator is not (BinaryOperator.Equal or BinaryOperator.NotEqual
                or BinaryOperator.GreaterThan or BinaryOperator.GreaterThanOrEqual
                or BinaryOperator.LessThan or BinaryOperator.LessThanOrEqual))
            {
                return false;
            }

            if (node.Left is ColumnExpression leftColumn && node.Right is LiteralExpression rightLiteral)
            {
                (column, literal, literalOnRight) = (leftColumn, rightLiteral, true);
                return true;
            }

            if (node.Left is LiteralExpression leftLiteral && node.Right is ColumnExpression rightColumn)
            {
                (column, literal) = (rightColumn, leftLiteral);
                return true;
            }

            return false;
        }
    }
}
