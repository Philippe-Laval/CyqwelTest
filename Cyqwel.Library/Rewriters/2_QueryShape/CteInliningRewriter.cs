using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Replaces a CTE referenced exactly once by a derived table (subquery). Recursive CTEs, CTEs with a column
    /// list and CTEs with an explicit materialization hint are left unchanged.
    /// </summary>
    public sealed class CteInliningRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.CommonTableExpressions is not { Count: > 0 } || visited.IsRecursive)
            {
                return visited;
            }

            var current = visited;
            foreach (var cte in visited.CommonTableExpressions)
            {
                if (cte.Columns is not null || cte.Materialization != CteMaterialization.Unspecified)
                {
                    continue;
                }

                var counter = new ReferenceCounter(cte.Name.Value);
                counter.Visit(current);
                if (counter.Count != 1)
                {
                    continue;
                }

                var remaining = current.CommonTableExpressions!.Where(c => !ReferenceEquals(c, cte)).ToList();
                var replaced = (SelectStatement)new Replacer(cte).Visit(current with { CommonTableExpressions = remaining.Count == 0 ? null : remaining });
                current = replaced;
            }

            return current;
        }

        private sealed class ReferenceCounter(string name) : SqlRewriter
        {
            public int Count { get; private set; }

            protected override SqlNode VisitNamedTable(NamedTable node)
            {
                if (Matches(node, name))
                {
                    Count++;
                }

                return base.VisitNamedTable(node);
            }
        }

        private sealed class Replacer(CommonTableExpression cte) : SqlRewriter
        {
            protected override SqlNode VisitNamedTable(NamedTable node)
            {
                return Matches(node, cte.Name.Value)
                    ? new DerivedTable(cte.Query, node.Alias ?? cte.Name)
                    : base.VisitNamedTable(node);
            }
        }

        private static bool Matches(NamedTable table, string name) =>
            table.Name.Parts.Count == 1 && table.Name.Parts[0].Value.Equals(name, StringComparison.OrdinalIgnoreCase);
    }
}
