using System.Globalization;
using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces string literals that contain a number ('2014') by the numeric literal (2014).
    /// </summary>
    public sealed class NormalizeLiteralTypesRewriter : SqlRewriter
    {
        protected override SqlNode VisitLiteral(LiteralExpression node)
        {
            if (node.Value is string text && !node.IsNational)
            {
                if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
                {
                    return new LiteralExpression(integer);
                }

                if (decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
                {
                    return new LiteralExpression(number);
                }
            }

            return base.VisitLiteral(node);
        }
    }
}
