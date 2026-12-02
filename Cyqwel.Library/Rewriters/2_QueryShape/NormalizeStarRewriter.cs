using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// With a schema: expands SELECT * (and t.*) into the list of columns, and turns COUNT(col) into COUNT(*) when
    /// the column is NOT NULL. Without a schema, or when a source cannot be resolved, nothing is changed.
    /// </summary>
    public sealed class NormalizeStarRewriter : SqlRewriter
    {
        private readonly SchemaResolver? _resolver;
        private readonly ScopeTracker _scopes;

        public NormalizeStarRewriter(SchemaResolver? resolver = null)
        {
            _resolver = resolver;
            _scopes = new ScopeTracker(resolver);
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            if (_resolver is null)
            {
                return base.VisitSelect(node);
            }

            _scopes.Enter(node);
            try
            {
                var visited = (SelectStatement)base.VisitSelect(node);
                return ExpandStars(visited);
            }
            finally
            {
                _scopes.Exit();
            }
        }

        protected override SqlNode VisitFunctionCall(FunctionCallExpression node)
        {
            var visited = base.VisitFunctionCall(node);

            if (_resolver is not null
                && visited is FunctionCallExpression { Arguments: [ColumnExpression column], IsDistinct: false, Filter: null, Qualifiers: null } call
                && call.Name.Value.Equals("count", StringComparison.OrdinalIgnoreCase)
                && _scopes.IsNonNullable(column))
            {
                return call with { Arguments = [new StarExpression()] };
            }

            return visited;
        }

        private SelectStatement ExpandStars(SelectStatement select)
        {
            if (!select.Projections.Any(p => p.Expression is StarExpression))
            {
                return select;
            }

            var scope = SelectScope.From(select.From, _resolver!);
            if (scope.HasUnresolvedSource || scope.Sources.Count == 0)
            {
                return select;
            }

            var projections = new List<SelectItem>();
            foreach (var item in select.Projections)
            {
                if (item.Expression is not StarExpression star)
                {
                    projections.Add(item);
                    continue;
                }

                var sources = star.Qualifier is null
                    ? scope.Sources.ToList()
                    : scope.Sources
                        .Where(s => star.Qualifier.Count == 1 && s.Qualifier.Value.Equals(star.Qualifier[0].Value, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                if (sources.Count == 0 || sources.Any(s => s.Table is null))
                {
                    return select;
                }

                foreach (var source in sources)
                {
                    foreach (var column in _resolver!.GetColumns(source.Table!))
                    {
                        var name = new SqlIdentifier(column.Name);
                        projections.Add(new SelectItem(scope.Sources.Count > 1
                            ? new ColumnExpression([source.Qualifier, name])
                            : new ColumnExpression([name])));
                    }
                }
            }

            return select with { Projections = projections };
        }
    }
}
