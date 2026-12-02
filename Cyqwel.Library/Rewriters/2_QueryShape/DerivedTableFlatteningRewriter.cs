using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Flattens SELECT * FROM (SELECT ... FROM t) x into SELECT ... FROM t. Only applied when the outer select is
    /// a bare "SELECT *" over the derived table (no WHERE, GROUP BY, ORDER BY, LIMIT, etc.), so that column names
    /// and semantics are preserved.
    /// </summary>
    public sealed class DerivedTableFlatteningRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited is { From: DerivedTable { Query: SelectStatement inner } derived, Projections: [{ Expression: StarExpression star, Alias: null }] }
                && IsBare(visited)
                && IsQualifierOf(star, derived)
                && inner.CommonTableExpressions is null)
            {
                return inner;
            }

            return visited;
        }

        private static bool IsQualifierOf(StarExpression star, DerivedTable derived) =>
            star.Qualifier is null
            || (star.Qualifier.Count == 1 && star.Qualifier[0].Value.Equals(derived.Alias.Value, StringComparison.OrdinalIgnoreCase));

        private static bool IsBare(SelectStatement select) =>
            select.Where is null
            && select.GroupBy is null
            && select.Having is null
            && select.OrderBy is null
            && select.Limit is null
            && select.Offset is null
            && !select.IsDistinct
            && select.CommonTableExpressions is null
            && select.Top is null
            && select.Windows is null
            && select.Qualify is null
            && select.ConnectBy is null
            && select.Into is null;
    }
}
