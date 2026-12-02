using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces TRUE / FALSE and 'true' / 'false' by 1 / 0.
    /// When a <see cref="SchemaResolver"/> is provided, literals compared with a string column are left unchanged,
    /// since 'true' is then a real string value and not a boolean.
    /// </summary>
    public sealed class NormalizeBooleanLiteralsRewriter : SqlRewriter
    {
        private readonly ScopeTracker _scopes;

        public NormalizeBooleanLiteralsRewriter(SchemaResolver? resolver = null)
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
            if (ScopeTracker.TryMatchComparison(node, out var column, out _, out _)
                && _scopes.GetTypeFamily(column) == SqlTypeFamily.String)
            {
                return node;
            }

            return base.VisitBinary(node);
        }

        protected override SqlNode VisitLiteral(LiteralExpression node)
        {
            switch (node.Value)
            {
                case bool b:
                    return new LiteralExpression(b ? 1L : 0L);

                case string s when s.Equals("true", StringComparison.OrdinalIgnoreCase):
                    return new LiteralExpression(1L);

                case string s when s.Equals("false", StringComparison.OrdinalIgnoreCase):
                    return new LiteralExpression(0L);

                default:
                    // If the literal is not a boolean or a string representing a boolean, we leave it unchanged.
                    return base.VisitLiteral(node);
            }
        }
    }
}
