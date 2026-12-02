using System.Globalization;
using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces string literals that contain a number ('2014') by the numeric literal (2014).
    /// When a <see cref="SchemaResolver"/> is provided, the type of the compared column is used:
    /// numeric columns get numeric literals, string columns get string literals ('2014'),
    /// and literals compared with other known types (dates, booleans...) are left unchanged.
    /// </summary>
    public sealed class NormalizeLiteralTypesRewriter : SqlRewriter
    {
        private readonly ScopeTracker _scopes;

        public NormalizeLiteralTypesRewriter(SchemaResolver? resolver = null)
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
            if (ScopeTracker.TryMatchComparison(node, out var column, out var literal, out var literalOnRight))
            {
                var family = _scopes.GetTypeFamily(column);
                if (family != SqlTypeFamily.Unknown)
                {
                    var normalized = NormalizeFor(family, literal);
                    if (ReferenceEquals(normalized, literal))
                    {
                        return node;
                    }

                    return literalOnRight ? node with { Right = normalized } : node with { Left = normalized };
                }
            }

            return base.VisitBinary(node);
        }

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

        private LiteralExpression NormalizeFor(SqlTypeFamily family, LiteralExpression literal)
        {
            switch (family)
            {
                case SqlTypeFamily.Integer or SqlTypeFamily.Numeric:
                    return (LiteralExpression)VisitLiteral(literal);

                case SqlTypeFamily.String when literal.Value is long or int or decimal or double:
                    return new LiteralExpression(Convert.ToString(literal.Value, CultureInfo.InvariantCulture));

                default:
                    return literal;
            }
        }
    }
}
