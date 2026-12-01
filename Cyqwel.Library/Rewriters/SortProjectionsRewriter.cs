using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Sorts the projections of a SELECT. 
    /// NB : Only use it when the column order is not relevant.
    /// </summary>
    public sealed class SortProjectionsRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);
            
            // Sort the projections in a consistent order
            var sorted = visited.Projections
                .OrderBy(p => SqlKey.Of(p.Expression) + " " + p.Alias?.Value, StringComparer.Ordinal)
                .ToList();

            // Return a new SelectStatement with the sorted projections
            return visited with { Projections = sorted };
        }
    }
}
