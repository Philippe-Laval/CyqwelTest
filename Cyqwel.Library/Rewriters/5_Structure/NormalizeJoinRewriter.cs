using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Turns "FROM a, b WHERE a.x = b.x" into "FROM a JOIN b ON a.x = b.x". The equalities between a column of
    /// each side are moved from the WHERE clause to the ON condition.
    /// When a <see cref="SchemaResolver"/> is provided, each equality that matches a foreign key is ordered
    /// with the child column first and the parent (referenced) column second.
    /// </summary>
    public sealed class NormalizeJoinRewriter : SqlRewriter
    {
        private readonly SchemaResolver? _resolver;

        public NormalizeJoinRewriter(SchemaResolver? resolver = null)
        {
            _resolver = resolver;
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.From is not JoinTable { Syntax: JoinSyntax.Comma, Kind: JoinKind.Inner or JoinKind.Cross, Condition: null } join
                || join.Right is not NamedTable rightTable
                || visited.Where == null)
            {
                return visited;
            }

            var leftNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CollectNames(join.Left, leftNames);
            
            var rightNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CollectNames(rightTable, rightNames);

            var conjuncts = new List<SqlExpression>();
            Split(visited.Where, conjuncts);

            var onConditions = new List<SqlExpression>();
            var remaining = new List<SqlExpression>();
            foreach (var conjunct in conjuncts)
            {
                if (IsJoinCondition(conjunct, leftNames, rightNames))
                {
                    onConditions.Add(conjunct);
                }
                else
                {
                    remaining.Add(conjunct);
                }
            }

            if (onConditions.Count == 0)
            {
                return visited;
            }

            if (_resolver is not null)
            {
                var scope = SelectScope.From(visited.From, _resolver);
                for (int i = 0; i < onConditions.Count; i++)
                {
                    onConditions[i] = OrientByForeignKey(onConditions[i], scope);
                }
            }

            var newJoin = join with
            {
                Syntax = JoinSyntax.Explicit,
                Kind = JoinKind.Inner,
                Condition = And(onConditions)
            };

            return visited with { From = newJoin, Where = remaining.Count == 0 ? null : And(remaining) };
        }

        private BinaryExpression OrientByForeignKey(SqlExpression condition, SelectScope scope)
        {
            var equality = (BinaryExpression)condition;
            var a = (ColumnExpression)equality.Left;
            var b = (ColumnExpression)equality.Right;
            var resolvedA = scope.Resolve(a);
            var resolvedB = scope.Resolve(b);
            if (resolvedA is null || resolvedB is null)
            {
                return equality;
            }

            if (IsChildToParent(resolvedA, resolvedB))
            {
                return equality;
            }

            return IsChildToParent(resolvedB, resolvedA)
                ? new BinaryExpression(b, BinaryOperator.Equal, a)
                : equality;
        }

        private bool IsChildToParent(SelectScope.ResolvedColumn child, SelectScope.ResolvedColumn parent)
        {
            var foreignKey = _resolver!.FindForeignKey(child.Table, parent.Table);
            if (foreignKey is null)
            {
                return false;
            }

            for (int i = 0; i < foreignKey.Columns.Count && i < foreignKey.References.Columns.Count; i++)
            {
                if (string.Equals(foreignKey.Columns[i], child.Column.Name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(foreignKey.References.Columns[i], parent.Column.Name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsJoinCondition(SqlExpression expression, HashSet<string> left, HashSet<string> right)
        {
            if (expression is not BinaryExpression { Operator: BinaryOperator.Equal, Left: ColumnExpression a, Right: ColumnExpression b })
            {
                return false;
            }

            if (a.Parts.Count < 2 || b.Parts.Count < 2)
            {
                return false;
            }

            string qa = a.Parts[^2].Value;
            string qb = b.Parts[^2].Value;
            return (left.Contains(qa) && right.Contains(qb)) || (left.Contains(qb) && right.Contains(qa));
        }

        /// <summary>
        /// Collects table identifiers from a table source into the provided set.   
        /// </summary>
        /// <remarks>For named tables, adds the alias when present; otherwise adds the last part of the
        /// table name. For derived tables, adds the alias when present. For joins, traverses both sides
        /// recursively.</remarks>
        /// <param name="source">The table source to inspect.</param>
        /// <param name="names">The set that receives collected table names or aliases.</param>
        private static void CollectNames(TableSource source, HashSet<string> names)
        {
            switch (source)
            {
                case NamedTable table:
                    names.Add(table.Alias?.Value ?? table.Name.Parts[^1].Value);
                    break;
                case DerivedTable { Alias: not null } derived:
                    names.Add(derived.Alias.Value);
                    break;
                case JoinTable join:
                    CollectNames(join.Left, names);
                    CollectNames(join.Right, names);
                    break;
            }
        }

        /// <summary>
        /// Recursively flattens a SQL expression tree into individual conjunctive terms.
        /// </summary>
        /// <remarks>Traverses both branches when the expression is a logical AND; otherwise adds the
        /// expression as a single conjunct.</remarks>
        /// <param name="expression">Expression to decompose.</param>
        /// <param name="conjuncts">Collection that receives each extracted conjunct.</param>
        private static void Split(SqlExpression expression, List<SqlExpression> conjuncts)
        {
            if (expression is BinaryExpression { Operator: BinaryOperator.And } and)
            {
                Split(and.Left, conjuncts);
                Split(and.Right, conjuncts);
            }
            else
            {
                conjuncts.Add(expression);
            }
        }

        /// <summary>
        /// Combines a sequence of SQL expressions into a single expression using logical AND operations.
        /// </summary>
        /// <remarks>Requires at least one operand.</remarks>
        /// <param name="operands">The SQL expressions to combine.</param>
        /// <returns>A SQL expression representing the left-associative logical AND of all operands.</returns>
        private static SqlExpression And(List<SqlExpression> operands)
        {
            SqlExpression result = operands[0];
            for (int i = 1; i < operands.Count; i++)
            {
                result = new BinaryExpression(result, BinaryOperator.And, operands[i]);
            }

            return result;
        }
    }
}
