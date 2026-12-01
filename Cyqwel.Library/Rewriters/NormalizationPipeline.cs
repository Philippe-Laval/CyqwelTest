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

        /// <summary>
        /// Creates a normalization pipeline with the default SQL rewrite sequence.
        /// </summary>
        /// <remarks>Rewriters are applied in the provided order.</remarks>
        /// <returns>A <see cref="NormalizationPipeline"/> configured to lowercase identifiers, remove table and select-item
        /// aliases, remove default order directions, normalize comparison direction, and sort commutative operands.</returns>
        public static NormalizationPipeline Default() => new(
            new LowercaseIdentifiersRewriter(),
            new RemoveTableAliasRewriter(),
            new RemoveAliasInSelectItemRewriter(),
            new RemoveDefaultOrderDirectionRewriter(),
            new NormalizeComparisonDirectionRewriter(),
            new SortCommutativeOperandsRewriter());

        /// <summary>
        /// Applies the configured SQL node rewriters in order to the specified node.
        /// </summary>
        /// <remarks>Each rewriter is applied to the result of the previous one.</remarks>
        /// <typeparam name="T">The concrete <see cref="SqlNode"/> type to normalize.</typeparam>
        /// <param name="node">The SQL node to normalize.</param>
        /// <returns>The normalized node after all rewriters have been applied.</returns>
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
