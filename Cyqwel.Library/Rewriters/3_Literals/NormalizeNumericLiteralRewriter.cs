using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Gives equivalent numeric literals the same form: 1.0, 1.00 and 1e0 become 1, and 1.50 becomes 1.5.
    /// </summary>
    public sealed class NormalizeNumericLiteralRewriter : SqlRewriter
    {
        // Dividing by a decimal with the maximum scale removes the trailing zeros of the result.
        private const decimal TrimFactor = 1.0000000000000000000000000000m;

        protected override SqlNode VisitLiteral(LiteralExpression node)
        {
            switch (node.Value)
            {
                case decimal value:
                    var trimmed = value / TrimFactor;
                    if (trimmed == decimal.Truncate(trimmed) && trimmed >= long.MinValue && trimmed <= long.MaxValue)
                    {
                        return node with { Value = (long)trimmed };
                    }

                    return trimmed == value && GetScale(trimmed) == GetScale(value) ? node : node with { Value = trimmed };

                case double or float:
                    double number = Convert.ToDouble(node.Value);
                    if (double.IsFinite(number) && number == Math.Floor(number) && Math.Abs(number) < 1e15)
                    {
                        return node with { Value = (long)number };
                    }

                    return node;

                default:
                    return base.VisitLiteral(node);
            }
        }

        private static byte GetScale(decimal value) => (byte)((decimal.GetBits(value)[3] >> 16) & 0xFF);
    }
}
