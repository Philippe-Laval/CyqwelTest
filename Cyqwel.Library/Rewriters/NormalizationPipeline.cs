using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Applies a sequence of rewriters to normalize a query so that two queries can be compared more easily.
    /// </summary>
    public sealed class NormalizationPipeline
    {
        private readonly IReadOnlyList<SqlRewriter> _rewriters;

        public NormalizationPipeline(params SqlRewriter[] rewriters)
        {
            _rewriters = rewriters;
        }

        public static NormalizationPipeline Default() => new(
            new LowercaseIdentifiersRewriter(),
            new RemoveTableAliasRewriter(),
            new RemoveAliasInSelectItemRewriter(),
            new RemoveDefaultOrderDirectionRewriter(),
            new NormalizeComparisonDirectionRewriter(),
            new SortCommutativeOperandsRewriter());

        public T Normalize<T>(T node) where T : SqlNode
        {
            SqlNode current = node;
            foreach (var rewriter in _rewriters)
            {
                current = current.Accept(rewriter);
            }

            return (T)current;
        }
    }
}
