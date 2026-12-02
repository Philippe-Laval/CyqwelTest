using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes DISTINCT when it is useless: the select is a direct operand of a UNION (already distinct),
    /// or the select has a GROUP BY and all projections are grouped expressions.
    /// When a <see cref="SchemaResolver"/> is provided, DISTINCT is also removed on a single table when the projected
    /// columns contain a primary key or a unique key (each row is already unique).
    /// </summary>
    public sealed class RemoveRedundantDistinctRewriter : SqlRewriter
    {
        private readonly SqlKey _key;
        private readonly SchemaResolver? _resolver;

        /// <param name="dialect">Dialect used to generate the SQL keys (SQLite when null).</param>
        /// <param name="resolver">Optional schema used to detect projections that contain a unique key.</param>
        public RemoveRedundantDistinctRewriter(SqlDialect? dialect = null, SchemaResolver? resolver = null)
        {
            _key = new SqlKey(dialect);
            _resolver = resolver;
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (!visited.IsDistinct)
            {
                return visited;
            }

            // Remove DISTINCT if the projected columns contain a primary key / unique key of the single table
            if (ProjectsUniqueKey(visited))
            {
                return visited with { IsDistinct = false };
            }

            if (visited.GroupBy == null || visited.GroupBy.Count == 0)
            {
                return visited;
            }

            // Remove DISTINCT if all projections are grouped expressions
            var groups = visited.GroupBy.Select(_key.Of).ToHashSet(StringComparer.Ordinal);
            bool allGrouped = visited.Projections.All(p => groups.Contains(_key.Of(p.Expression)));

            // Return a new SelectStatement with DISTINCT removed if all projections are grouped expressions, otherwise return the visited node unchanged
            return allGrouped ?
                // Remove DISTINCT if all projections are grouped expressions
                visited with { IsDistinct = false } 
                :
                // Keep DISTINCT if not all projections are grouped expressions
                visited;
        }

        /// <summary>
        /// True when the select reads a single catalog table and projects only columns that include a unique key.
        /// Joins are excluded because they can duplicate rows.
        /// </summary>
        private bool ProjectsUniqueKey(SelectStatement select)
        {
            if (_resolver is null || select.From is not NamedTable)
            {
                return false;
            }

            var scope = SelectScope.From(select.From, _resolver);
            SqlTableSchema? table = null;
            var columns = new List<string>();
            foreach (var projection in select.Projections)
            {
                if (projection.Expression is not ColumnExpression column || scope.Resolve(column) is not { } resolved)
                {
                    return false;
                }

                table = resolved.Table;
                columns.Add(resolved.Column.Name);
            }

            return table is not null && _resolver.IsUniqueKey(table, columns);
        }

        protected override SqlNode VisitSetOperation(SetOperationStatement node)
        {
            var visited = (SetOperationStatement)base.VisitSetOperation(node);

            if (visited.Operator != SetOperator.Union || visited.IsAll)
            {
                return visited;
            }

            return visited with { Left = Undistinct(visited.Left), Right = Undistinct(visited.Right) };
        }

        /// <summary>
        /// Removes the DISTINCT modifier from a SELECT statement when it is present.
        /// </summary>
        /// <param name="query">The query to process.</param>
        /// <returns>A query with DISTINCT disabled for distinct SELECT statements; otherwise, the original query.</returns>
        private static SqlQuery Undistinct(SqlQuery query) =>
            query is SelectStatement { IsDistinct: true } select ? select with { IsDistinct = false } : query;
    }
}
