using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Turns "a RIGHT JOIN b ON c" into "b LEFT JOIN a ON c" by swapping the two tables.
    /// Only joins between two plain table sources (no USING, NATURAL, hint or nested join) are rewritten.
    /// When a <see cref="SchemaResolver"/> is provided, "child LEFT JOIN parent ON child.fk = parent.pk" is turned
    /// into an INNER JOIN when the foreign key column is NOT NULL and the parent column is a unique key:
    /// each child row then matches exactly one parent row.
    /// </summary>
    public sealed class OuterJoinNormalizationRewriter : SqlRewriter
    {
        private readonly SchemaResolver? _resolver;

        public OuterJoinNormalizationRewriter(SchemaResolver? resolver = null)
        {
            _resolver = resolver;
        }

        protected override SqlNode VisitJoin(JoinTable node)
        {
            var visited = (JoinTable)base.VisitJoin(node);

            if (visited.Left is JoinTable || visited.Right is JoinTable
                || visited.Using is not null || visited.IsNatural || visited.Hint is not null
                || visited.Syntax != JoinSyntax.Explicit)
            {
                return visited;
            }

            if (visited.Kind == JoinKind.Right)
            {
                visited = visited with { Left = visited.Right, Right = visited.Left, Kind = JoinKind.Left };
            }

            if (visited.Kind == JoinKind.Left && _resolver is not null && IsLosslessLeftJoin(visited, _resolver))
            {
                return visited with { Kind = JoinKind.Inner };
            }

            return visited;
        }

        private static bool IsLosslessLeftJoin(JoinTable join, SchemaResolver resolver)
        {
            if (join.Left is not NamedTable left || join.Right is not NamedTable right
                || join.Condition is not BinaryExpression { Operator: BinaryOperator.Equal, Left: ColumnExpression a, Right: ColumnExpression b })
            {
                return false;
            }

            var leftQualifier = (left.Alias ?? left.Name.Parts[^1]).Value;
            var rightQualifier = (right.Alias ?? right.Name.Parts[^1]).Value;
            if (string.Equals(leftQualifier, rightQualifier, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var scope = SelectScope.From(join, resolver);
            var resolvedA = scope.Resolve(a);
            var resolvedB = scope.Resolve(b);
            if (resolvedA is null || resolvedB is null)
            {
                return false;
            }

            var (child, parent) = string.Equals(resolvedA.Source.Qualifier.Value, leftQualifier, StringComparison.OrdinalIgnoreCase)
                ? (resolvedA, resolvedB)
                : (resolvedB, resolvedA);

            return string.Equals(child.Source.Qualifier.Value, leftQualifier, StringComparison.OrdinalIgnoreCase)
                && string.Equals(parent.Source.Qualifier.Value, rightQualifier, StringComparison.OrdinalIgnoreCase)
                && ForeignKeyMatcher.IsChildToParent(resolver, child, parent)
                && resolver.IsNonNullable(child.Table, child.Column.Name)
                && resolver.IsUniqueKey(parent.Table, [parent.Column.Name]);
        }
    }
}
