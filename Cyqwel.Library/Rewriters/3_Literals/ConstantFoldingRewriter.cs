using System.Globalization;
using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Evaluates constant expressions: 1 + 1 becomes 2, 1 = 1 becomes TRUE, "x AND TRUE" becomes x,
    /// "x OR FALSE" becomes x, "x AND FALSE" becomes FALSE, and a trivial WHERE TRUE / HAVING TRUE is removed.
    /// When a <see cref="SchemaResolver"/> is provided, "col = col" is folded to TRUE (and "col &lt;&gt; col" to FALSE)
    /// for NOT NULL columns outside outer joins.
    /// Run it before <see cref="NormalizeBooleanLiteralsRewriter"/>, which turns boolean literals into 1 / 0.
    /// </summary>
    public sealed class ConstantFoldingRewriter : SqlRewriter
    {
        private readonly ScopeTracker _scopes;

        public ConstantFoldingRewriter(SchemaResolver? resolver = null)
        {
            _scopes = new ScopeTracker(resolver);
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            _scopes.Enter(node);
            try
            {
                var visited = (SelectStatement)base.VisitSelect(node);

                if (visited.Where is LiteralExpression { Value: true })
                {
                    visited = visited with { Where = null };
                }

                if (visited.Having is LiteralExpression { Value: true })
                {
                    visited = visited with { Having = null };
                }

                return visited;
            }
            finally
            {
                _scopes.Exit();
            }
        }

        protected override SqlNode VisitParenthesized(ParenthesizedExpression node)
        {
            var visited = base.VisitParenthesized(node);
            return visited is ParenthesizedExpression { Expression: LiteralExpression literal } ? literal : visited;
        }

        protected override SqlNode VisitUnary(UnaryExpression node)
        {
            var visited = base.VisitUnary(node);

            if (visited is UnaryExpression { Operand: LiteralExpression literal } unary)
            {
                switch (unary.Operator)
                {
                    case UnaryOperator.Not when literal.Value is bool flag:
                        return new LiteralExpression(!flag);

                    case UnaryOperator.Minus when TryGetNumber(literal.Value, out var number, out var integral):
                        return Number(-number, integral);

                    case UnaryOperator.Plus when TryGetNumber(literal.Value, out _, out _):
                        return literal;
                }
            }

            return visited;
        }

        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            var visited = base.VisitBinary(node);
            if (visited is not BinaryExpression binary)
            {
                return visited;
            }

            var left = binary.Left;
            var right = binary.Right;

            switch (binary.Operator)
            {
                case BinaryOperator.And:
                    if (IsBool(left, true)) return right;
                    if (IsBool(right, true)) return left;
                    if (IsBool(left, false) || IsBool(right, false)) return new LiteralExpression(false);
                    return binary;

                case BinaryOperator.Or:
                    if (IsBool(left, false)) return right;
                    if (IsBool(right, false)) return left;
                    if (IsBool(left, true) || IsBool(right, true)) return new LiteralExpression(true);
                    return binary;
            }

            if (left is ColumnExpression a && right is ColumnExpression b
                && binary.Operator is BinaryOperator.Equal or BinaryOperator.NotEqual
                && SameColumn(a, b) && _scopes.IsNonNullable(a))
            {
                return new LiteralExpression(binary.Operator == BinaryOperator.Equal);
            }

            if (left is LiteralExpression l && right is LiteralExpression r)
            {
                return Fold(binary, l, r) ?? binary;
            }

            return binary;
        }

        private static SqlExpression? Fold(BinaryExpression binary, LiteralExpression left, LiteralExpression right)
        {
            if (left.Value is null || right.Value is null)
            {
                return null;
            }

            if (TryGetNumber(left.Value, out var x, out var xIntegral) && TryGetNumber(right.Value, out var y, out var yIntegral))
            {
                bool integral = xIntegral && yIntegral;
                try
                {
                    switch (binary.Operator)
                    {
                        case BinaryOperator.Add: return Number(x + y, integral);
                        case BinaryOperator.Subtract: return Number(x - y, integral);
                        case BinaryOperator.Multiply: return Number(x * y, integral);
                        case BinaryOperator.Divide when y != 0m:
                            // Integer division differs between dialects: only fold exact results.
                            return integral && x % y != 0m ? null : Number(x / y, integral);
                        case BinaryOperator.Equal: return new LiteralExpression(x == y);
                        case BinaryOperator.NotEqual: return new LiteralExpression(x != y);
                        case BinaryOperator.GreaterThan: return new LiteralExpression(x > y);
                        case BinaryOperator.GreaterThanOrEqual: return new LiteralExpression(x >= y);
                        case BinaryOperator.LessThan: return new LiteralExpression(x < y);
                        case BinaryOperator.LessThanOrEqual: return new LiteralExpression(x <= y);
                    }
                }
                catch (OverflowException)
                {
                    return null;
                }

                return null;
            }

            // Strings and booleans: only equality is independent of the collation.
            if ((left.Value is string && right.Value is string) || (left.Value is bool && right.Value is bool))
            {
                bool equal = left.Value.Equals(right.Value);
                return binary.Operator switch
                {
                    BinaryOperator.Equal => new LiteralExpression(equal),
                    BinaryOperator.NotEqual => new LiteralExpression(!equal),
                    _ => null
                };
            }

            return null;
        }

        private static LiteralExpression Number(decimal value, bool integral)
        {
            if ((integral || value == decimal.Truncate(value)) && value >= long.MinValue && value <= long.MaxValue)
            {
                return new LiteralExpression((long)value);
            }

            return new LiteralExpression(value);
        }

        private static bool TryGetNumber(object? value, out decimal number, out bool integral)
        {
            switch (value)
            {
                case long or int or short:
                    number = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    integral = true;
                    return true;
                case decimal d:
                    number = d;
                    integral = false;
                    return true;
                default:
                    number = 0m;
                    integral = false;
                    return false;
            }
        }

        private static bool IsBool(SqlExpression expression, bool value) =>
            expression is LiteralExpression { Value: bool flag } && flag == value;

        private static bool SameColumn(ColumnExpression a, ColumnExpression b) =>
            a.Parts.Count == b.Parts.Count
            && a.Parts.Zip(b.Parts).All(p => string.Equals(p.First.Value, p.Second.Value, StringComparison.OrdinalIgnoreCase));
    }
}
