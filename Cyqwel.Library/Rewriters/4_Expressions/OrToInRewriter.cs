using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Turns "x = 1 OR x = 2" into "x IN (1, 2)". Only equalities between the same column and non-NULL literals
    /// are grouped; the other terms of the OR chain are kept in place.
    /// </summary>
    public sealed class OrToInRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        /// <param name="dialect">Dialect used to generate the SQL keys (SQLite when null).</param>
        public OrToInRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        private sealed class Slot(SqlExpression term, ColumnExpression? column)
        {
            public SqlExpression Term { get; } = term;
            public ColumnExpression? Column { get; } = column;
            public List<SqlExpression> Literals { get; } = [];
        }

        protected override SqlNode VisitBinary(BinaryExpression node)
        {
            if (node.Operator != BinaryOperator.Or)
            {
                return base.VisitBinary(node);
            }

            var terms = new List<SqlExpression>();
            Flatten(node, terms);

            var slots = new List<Slot>();
            var byColumn = new Dictionary<string, Slot>(StringComparer.OrdinalIgnoreCase);
            foreach (var term in terms)
            {
                if (TryMatchEquality(term, out var column, out var literal))
                {
                    var key = _key.Of(column);
                    if (!byColumn.TryGetValue(key, out var slot))
                    {
                        slot = new Slot(term, column);
                        byColumn[key] = slot;
                        slots.Add(slot);
                    }

                    slot.Literals.Add(literal);
                }
                else
                {
                    slots.Add(new Slot(term, null));
                }
            }

            if (!slots.Any(s => s.Literals.Count >= 2))
            {
                return base.VisitBinary(node);
            }

            SqlExpression? result = null;
            foreach (var slot in slots)
            {
                SqlExpression part = slot.Literals.Count >= 2
                    ? new InExpression(slot.Column!, slot.Literals)
                    : Visit(slot.Term);

                result = result is null ? part : new BinaryExpression(result, BinaryOperator.Or, part);
            }

            return result!;
        }

        private static void Flatten(SqlExpression expression, List<SqlExpression> terms)
        {
            if (expression is BinaryExpression { Operator: BinaryOperator.Or } or)
            {
                Flatten(or.Left, terms);
                Flatten(or.Right, terms);
            }
            else
            {
                terms.Add(expression);
            }
        }

        private static bool TryMatchEquality(SqlExpression term, out ColumnExpression column, out SqlExpression literal)
        {
            column = null!;
            literal = null!;

            if (term is not BinaryExpression { Operator: BinaryOperator.Equal } equality)
            {
                return false;
            }

            if (equality is { Left: ColumnExpression leftColumn, Right: LiteralExpression { Value: not null } rightLiteral })
            {
                (column, literal) = (leftColumn, rightLiteral);
                return true;
            }

            if (equality is { Left: LiteralExpression { Value: not null } leftLiteral, Right: ColumnExpression rightColumn })
            {
                (column, literal) = (rightColumn, leftLiteral);
                return true;
            }

            return false;
        }
    }
}
