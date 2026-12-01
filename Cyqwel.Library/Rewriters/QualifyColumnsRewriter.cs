using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Qualifies unqualified columns with the table name when the query reads from a single named table.
    /// </summary>
    public sealed class QualifyColumnsRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelect(SelectStatement node)
        {
            // If the FROM clause is a single named table without an alias, we can qualify unqualified columns with the table name.
            if (node.From is NamedTable table && table.Alias == null && table.Name.Parts.Count > 0)
            {
                var qualified = (SelectStatement)base.VisitSelect(node);

                // Use the last part of the table name as the qualifier for unqualified columns
                return new Qualifier(table.Name.Parts[^1]).Visit(qualified);
            }

            return base.VisitSelect(node);
        }

        /// <summary>
        /// Rewrites a SELECT scope by qualifying unqualified column references with a specified table identifier.
        /// </summary>
        /// <remarks>Applies qualification only within the first visited SELECT scope and skips nested
        /// SELECT statements to preserve their independent scope.</remarks>
        private sealed class Qualifier : SqlRewriter
        {
            private readonly SqlIdentifier _table;
            private bool _entered;

            public Qualifier(SqlIdentifier table) => _table = table;

            protected override SqlNode VisitSelect(SelectStatement node)
            {
                // Do not descend into nested selects, they have their own scope.
                if (_entered)
                {
                    return node;
                }

                _entered = true;
                return base.VisitSelect(node);
            }

            protected override SqlNode VisitColumn(ColumnExpression node)
            {
                if (node.Parts.Count == 1)
                {
                    // Qualify the column with the table name
                    return node with { Parts = new List<SqlIdentifier> { _table, node.Parts[0] } };
                }

                return node;
            }
        }
    }
}
