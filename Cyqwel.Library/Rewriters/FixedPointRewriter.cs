using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Applies a sequence of rewriters again and again until the generated SQL does not change anymore
    /// (or until the maximum number of iterations is reached). 
    /// Useful when a rewriter makes another one applicable.
    /// </summary>
    public sealed class FixedPointRewriter : SqlRewriter
    {
        private readonly IReadOnlyList<SqlRewriter> _rewriters;
        private readonly SqlKey _key;
        private readonly int _maxIterations;

        public FixedPointRewriter(IEnumerable<SqlRewriter> rewriters, SqlDialect? dialect = null, int maxIterations = 10)
        {
            ArgumentNullException.ThrowIfNull(rewriters);
            _rewriters = rewriters.ToList();
            _key = new SqlKey(dialect);
            _maxIterations = maxIterations;
        }

        public override SqlNode Visit(SqlNode node)
        {
            ArgumentNullException.ThrowIfNull(node);

            var current = node;
            var currentKey = _key.Of(current);
            for (int i = 0; i < _maxIterations; i++)
            {
                var next = current;
                foreach (var rewriter in _rewriters)
                {
                    next = next.Accept(rewriter);
                }

                var nextKey = _key.Of(next);
                current = next;
                if (nextKey == currentKey)
                {
                    break;
                }

                currentKey = nextKey;
            }

            return current;
        }
    }
}
