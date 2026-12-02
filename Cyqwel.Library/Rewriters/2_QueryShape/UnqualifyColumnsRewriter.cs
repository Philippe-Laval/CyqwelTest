using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes the qualifier of columns when the query reads from a single named table.
    /// </summary>
    public sealed class UnqualifyColumnsRewriter : SqlRewriter
    {
        private readonly Stack<bool> _singleTable = new();

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            _singleTable.Push(node.From is NamedTable);
            try
            {
                return base.VisitSelect(node);
            }
            finally
            {
                _singleTable.Pop();
            }
        }

        protected override SqlNode VisitColumn(ColumnExpression node)
        {
            // If the query reads from a single named table and the column has a qualifier, remove it
            if (_singleTable.Count > 0 && _singleTable.Peek() && node.Parts.Count >= 2)
            {
                // Remove the qualifier if the query reads from a single named table
                return node with { Parts = new List<SqlIdentifier> { node.Parts[^1] } };
            }

            return base.VisitColumn(node);
        }
    }
}
