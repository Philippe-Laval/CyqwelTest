using System.Globalization;
using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Sorts and de-duplicates the values of "x IN (3, 1, 2, 1)", and turns "x IN (a)" into "x = a"
    /// ("x NOT IN (a)" into "x &lt;&gt; a"). Only lists made of literals and columns are touched.
    /// </summary>
    public sealed class NormalizeInListRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL sort keys (SQLite when null).</param>
        public NormalizeInListRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitIn(InExpression node)
        {
            var visited = (InExpression)base.VisitIn(node);

            if (visited.Query is not null
                || visited.Values.Count == 0
                || visited.Values.Any(v => v is not (LiteralExpression or ColumnExpression)))
            {
                return visited;
            }

            var values = visited.Values
                .DistinctBy(_key.Of)
                .OrderBy(v => TryGetNumber(v, out _) ? 0 : 1)
                .ThenBy(v => TryGetNumber(v, out var number) ? number : 0m)
                .ThenBy(_key.Of, StringComparer.Ordinal)
                .ToList();

            if (values.Count == 1)
            {
                return new BinaryExpression(
                    visited.Expression,
                    visited.IsNegated ? BinaryOperator.NotEqual : BinaryOperator.Equal,
                    values[0]);
            }

            return visited with { Values = values };
        }

        private static bool TryGetNumber(SqlExpression expression, out decimal number)
        {
            number = 0m;
            if (expression is LiteralExpression { Value: not null and not string and not bool } literal)
            {
                try
                {
                    number = Convert.ToDecimal(literal.Value, CultureInfo.InvariantCulture);
                    return true;
                }
                catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
                {
                    return false;
                }
            }

            return false;
        }
    }
}
