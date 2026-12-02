using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Qualifies unqualified columns with the table name when the query reads from a single named table.
    /// When a <see cref="SchemaResolver"/> is provided, columns are also qualified in queries with several
    /// tables (joins), as long as the catalog identifies a single table owning the column.
    /// </summary>
    public sealed class QualifyColumnsRewriter : SqlRewriter
    {
        private readonly SchemaResolver? _resolver;

        public QualifyColumnsRewriter(SchemaResolver? resolver = null)
        {
            _resolver = resolver;
        }

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            // If the FROM clause is a single named table without an alias, we can qualify unqualified columns with the table name.
            if (node.From is NamedTable table && table.Alias == null && table.Name.Parts.Count > 0)
            {
                var qualified = (SelectStatement)base.VisitSelect(node);

                // Use the last part of the table name as the qualifier for unqualified columns
                var qualifier = table.Name.Parts[^1];
                return new Qualifier(_ => qualifier).Visit(qualified);
            }

            // With the catalog, the owner of each column can be found even with several tables.
            if (_resolver is not null && node.From is not null)
            {
                var scope = SelectScope.From(node.From, _resolver);
                var qualified = (SelectStatement)base.VisitSelect(node);
                return new Qualifier(column => scope.Resolve(column)?.Source.Qualifier).Visit(qualified);
            }

            return base.VisitSelect(node);
        }

        /// <summary>
        /// Rewrites a SELECT scope by qualifying unqualified column references with a table identifier.
        /// </summary>
        /// <remarks>Applies qualification only within the first visited SELECT scope and skips nested
        /// SELECT statements to preserve their independent scope.</remarks>
        private sealed class Qualifier : SqlRewriter
        {
            private readonly Func<ColumnExpression, SqlIdentifier?> _qualifierFor;
            private bool _entered;

            public Qualifier(Func<ColumnExpression, SqlIdentifier?> qualifierFor) => _qualifierFor = qualifierFor;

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
                if (node.Parts.Count == 1 && _qualifierFor(node) is { } qualifier)
                {
                    // Qualify the column with the table name
                    return node with { Parts = new List<SqlIdentifier> { qualifier, node.Parts[0] } };
                }

                return node;
            }
        }
    }
}
