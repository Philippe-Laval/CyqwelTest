using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes the GROUP BY items that are already determined by the others:
    /// columns compared to a literal in the WHERE clause (a single group item is always kept), and, with a schema,
    /// the columns of a single table that are functionally determined by a primary/unique key present in the GROUP BY.
    /// Note: removing columns that are still projected requires a database accepting functional dependencies
    /// (PostgreSQL, MySQL, SQLite).
    /// </summary>
    public sealed class RemoveRedundantGroupByRewriter : SqlRewriter
    {
        private readonly SqlKey _key;
        private readonly SchemaResolver? _resolver;

        public RemoveRedundantGroupByRewriter(SqlDialect? dialect = null, SchemaResolver? resolver = null)
        {
            _key = new SqlKey(dialect);
            _resolver = resolver;
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.GroupBy is not { Count: > 1 } groupBy)
            {
                return visited;
            }

            var items = groupBy.ToList();

            if (visited.Where is not null)
            {
                var constants = SqlAnalysis.Conjuncts(visited.Where)
                    .Select(ConstantColumnKey)
                    .Where(k => k is not null)
                    .ToHashSet(StringComparer.Ordinal);

                var kept = items.Where(i => i is not ColumnExpression || !constants.Contains(_key.Of(i))).ToList();
                if (kept.Count > 0)
                {
                    items = kept;
                }
            }

            if (_resolver is not null && items.Count > 1)
            {
                items = RemoveDeterminedByKey(visited, items);
            }

            return items.Count == groupBy.Count ? visited : visited with { GroupBy = items };
        }

        private string? ConstantColumnKey(SqlExpression term)
        {
            return term switch
            {
                BinaryExpression { Operator: BinaryOperator.Equal, Left: ColumnExpression column, Right: LiteralExpression { Value: not null } } => _key.Of(column),
                BinaryExpression { Operator: BinaryOperator.Equal, Left: LiteralExpression { Value: not null }, Right: ColumnExpression column } => _key.Of(column),
                _ => null
            };
        }

        private List<SqlExpression> RemoveDeterminedByKey(SelectStatement select, List<SqlExpression> items)
        {
            var scope = SelectScope.From(select.From, _resolver!);
            if (scope.HasUnresolvedSource || scope.Sources.Count != 1 || scope.Sources[0].Table is null)
            {
                return items;
            }

            var table = scope.Sources[0].Table!;
            var resolved = new List<string>();
            foreach (var item in items)
            {
                if (item is not ColumnExpression column || scope.Resolve(column) is not { } resolvedColumn)
                {
                    return items;
                }

                resolved.Add(resolvedColumn.Column.Name);
            }

            if (!_resolver!.IsUniqueKey(table, resolved))
            {
                return items;
            }

            var result = items.ToList();
            var names = resolved.ToList();
            for (int i = result.Count - 1; i >= 0 && result.Count > 1; i--)
            {
                var candidate = names.Where((_, index) => index != i).ToList();
                if (_resolver.IsUniqueKey(table, candidate))
                {
                    result.RemoveAt(i);
                    names.RemoveAt(i);
                }
            }

            return result;
        }
    }
}
