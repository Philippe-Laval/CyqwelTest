using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Uses one canonical form for equivalent functions: COUNT(1) becomes COUNT(*), IFNULL / ISNULL become COALESCE,
    /// and function names are lowercased.
    /// </summary>
    public sealed class NormalizeFunctionsRewriter : SqlRewriter
    {
        protected override SqlNode VisitFunctionCall(FunctionCallExpression node)
        {
            var visited = (FunctionCallExpression)base.VisitFunctionCall(node);

            // Lowercase the function name and normalize certain function names to a canonical form
            string name = visited.Name.Value.ToLowerInvariant();

            if (name is "ifnull" or "isnull" or "nvl")
            {
                name = "coalesce";
            }

            var result = visited with { Name = visited.Name with { Value = name } };

            // Special case: COUNT(1) is equivalent to COUNT(*), so we normalize it to COUNT(*)
            if (name == "count"
                && !visited.IsDistinct
                && visited.Arguments.Count == 1
                && visited.Arguments[0] is LiteralExpression { Value: not string })
            {
                // Replace COUNT(1) with COUNT(*)
                result = result with { Arguments = new List<SqlExpression> { new StarExpression() } };
            }

            return result;
        }
    }
}
