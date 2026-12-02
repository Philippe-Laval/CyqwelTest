using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Reorders INNER JOINs, which are commutative. The two innermost tables of a chain of explicit inner joins are
    /// put in the order of their SQL text. Queries containing a star projection are left unchanged, since swapping
    /// tables would change the order of the returned columns.
    /// </summary>
    public sealed class SortJoinsRewriter : SqlRewriter
    {
        private readonly SqlKey _key;

        public SortJoinsRewriter(SqlDialect? dialect = null)
        {
            _key = new SqlKey(dialect);
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            var visited = (SelectStatement)base.VisitSelect(node);

            if (visited.From is not JoinTable || visited.Projections.Any(p => p.Expression is StarExpression))
            {
                return visited;
            }

            return visited with { From = Reorder(visited.From) };
        }

        private TableSource Reorder(TableSource source)
        {
            if (source is not JoinTable join || !IsPlainInnerJoin(join))
            {
                return source;
            }

            if (join.Left is JoinTable)
            {
                return join with { Left = Reorder(join.Left) };
            }

            if (join.Right is not JoinTable && string.CompareOrdinal(_key.Of(join.Right), _key.Of(join.Left)) < 0)
            {
                return join with { Left = join.Right, Right = join.Left };
            }

            return join;
        }

        private static bool IsPlainInnerJoin(JoinTable join) =>
            join is { Kind: JoinKind.Inner, Syntax: JoinSyntax.Explicit, Using: null, IsNatural: false, Hint: null };
    }
}
