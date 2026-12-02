using System.Text.RegularExpressions;
using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Unifies date literals used in comparisons: '2014-1-5', '2014/01/05' and DATE '2014-01-05'
    /// all become the string literal '2014-01-05'.
    /// When a <see cref="SchemaResolver"/> is provided, only literals compared with a column of a known
    /// date or timestamp type are normalized.
    /// </summary>
    public sealed partial class NormalizeDateLiteralRewriter : SqlRewriter
    {
        private readonly ScopeTracker _scopes;
        private readonly bool _hasSchema;

        public NormalizeDateLiteralRewriter(SchemaResolver? resolver = null)
        {
            _scopes = new ScopeTracker(resolver);
            _hasSchema = resolver is not null;
        }

        [GeneratedRegex(@"^(\d{4})[-/](\d{1,2})[-/](\d{1,2})$")]
        private static partial Regex DatePattern();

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

            if (visited is not BinaryExpression { Operator: BinaryOperator.Equal or BinaryOperator.NotEqual
                or BinaryOperator.GreaterThan or BinaryOperator.GreaterThanOrEqual
                or BinaryOperator.LessThan or BinaryOperator.LessThanOrEqual } comparison)
            {
                return visited;
            }

            if (_hasSchema)
            {
                var column = comparison.Left as ColumnExpression ?? comparison.Right as ColumnExpression;
                if (column is null || _scopes.GetTypeFamily(column) is not (SqlTypeFamily.Date or SqlTypeFamily.Timestamp))
                {
                    return visited;
                }
            }

            return comparison with { Left = Normalize(comparison.Left), Right = Normalize(comparison.Right) };
        }

        private static SqlExpression Normalize(SqlExpression expression)
        {
            switch (expression)
            {
                case LiteralExpression { Value: string text } when TryFormat(text, out var formatted):
                    return new LiteralExpression(formatted);

                case TypedLiteralExpression { Value: LiteralExpression { Value: string typed } } literal
                    when literal.TypeName.Value.Equals("DATE", StringComparison.OrdinalIgnoreCase)
                        && TryFormat(typed, out var typedFormatted):
                    return new LiteralExpression(typedFormatted);

                default:
                    return expression;
            }
        }

        private static bool TryFormat(string text, out string formatted)
        {
            formatted = string.Empty;
            var match = DatePattern().Match(text);
            if (!match.Success)
            {
                return false;
            }

            int year = int.Parse(match.Groups[1].Value);
            int month = int.Parse(match.Groups[2].Value);
            int day = int.Parse(match.Groups[3].Value);
            if (year < 1 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
            {
                return false;
            }

            formatted = $"{year:D4}-{month:D2}-{day:D2}";
            return true;
        }
    }
}
