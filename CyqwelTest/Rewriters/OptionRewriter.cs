using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace CyqwelTest.Rewriters
{
    public sealed class OptionRewriter : SqlRewriter
    {
        public int Visits { get; private set; }

        protected override SqlNode VisitTSqlQueryOption(TSqlQueryOption node)
        {
            Visits++;
            return node with { Value = node.Value + 1 };
        }
    }
}
