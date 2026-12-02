using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Moves the HAVING conditions that do not use any aggregate into WHERE. Only applied on selects with a
    /// GROUP BY, and never to a condition referencing a projection alias.
    /// </summary>
    public sealed class HavingToWhereRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.Having is null || visited.GroupBy is not { Count: > 0 })
            {
                return visited;
            }

            var aliases = visited.Projections
                .Where(p => p.Alias is not null)
                .Select(p => p.Alias!.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var moved = new List<SqlExpression>();
            var kept = new List<SqlExpression>();
            foreach (var term in SqlAnalysis.Conjuncts(visited.Having))
            {
                if (SqlAnalysis.ContainsAggregate(term) || SqlAnalysis.ReferencesAny(term, aliases))
                {
                    kept.Add(term);
                }
                else
                {
                    moved.Add(term);
                }
            }

            if (moved.Count == 0)
            {
                return visited;
            }

            var where = visited.Where is null
                ? SqlAnalysis.And(moved)
                : SqlAnalysis.And(SqlAnalysis.Conjuncts(visited.Where).Concat(moved));

            return visited with { Where = where, Having = SqlAnalysis.And(kept) };
        }
    }
}
