using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes OFFSET 0, which has no effect.
    /// </summary>
    public sealed class RemoveLimitOffsetZeroRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            return IsZero(visited.Offset) ? visited with { Offset = null } : visited;
        }

        protected override SqlNode VisitSetOperation(SetOperationStatement node)
        {
            var visited = (SetOperationStatement)base.VisitSetOperation(node);

            return IsZero(visited.Offset) ? visited with { Offset = null } : visited;
        }

        /// <summary>
        /// Determines whether a SQL expression is a non-string literal 
        /// whose invariant-culture decimal value equals zero.
        /// </summary>
        /// <param name="expression">The SQL expression to evaluate.</param>
        /// <returns><see langword="true"/> when <paramref name="expression"/> is a non-null <c>LiteralExpression</c> with a
        /// non-string value equal to <c>0</c>; otherwise, <see langword="false"/>.</returns>
        private static bool IsZero(SqlExpression? expression) =>
            expression is LiteralExpression { Value: not null } literal
            && literal.Value is not string
            && Convert.ToDecimal(literal.Value, System.Globalization.CultureInfo.InvariantCulture) == 0m;
    }
}
