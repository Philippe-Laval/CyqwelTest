using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace CyqwelTest.Rewriters
{
    public sealed class CompleteRewriter : SqlRewriter
    {
        public HashSet<Type> Visited { get; } = [];

        protected override SqlNode VisitDocument(SqlDocument node) => Mark(node, base.VisitDocument(node));
        protected override SqlNode VisitSelect(SelectStatement node) => Mark(node, base.VisitSelect(node));
        protected override SqlNode VisitSetOperation(SetOperationStatement node) => Mark(node, base.VisitSetOperation(node));
        protected override SqlNode VisitExplain(ExplainStatement node) => Mark(node, base.VisitExplain(node));
        protected override SqlNode VisitInsert(InsertStatement node) => Mark(node, base.VisitInsert(node));
        protected override SqlNode VisitUpdate(UpdateStatement node) => Mark(node, base.VisitUpdate(node));
        protected override SqlNode VisitDelete(DeleteStatement node) => Mark(node, base.VisitDelete(node));
        protected override SqlNode VisitColumn(ColumnExpression node) => Mark(node, base.VisitColumn(node));
        protected override SqlNode VisitStar(StarExpression node) => Mark(node, base.VisitStar(node));
        protected override SqlNode VisitParenthesized(ParenthesizedExpression node) => Mark(node, base.VisitParenthesized(node));
        protected override SqlNode VisitUnary(UnaryExpression node) => Mark(node, base.VisitUnary(node));
        protected override SqlNode VisitBinary(BinaryExpression node) => Mark(node, base.VisitBinary(node));
        protected override SqlNode VisitBetween(BetweenExpression node) => Mark(node, base.VisitBetween(node));
        protected override SqlNode VisitIn(InExpression node) => Mark(node, base.VisitIn(node));
        protected override SqlNode VisitIsNull(IsNullExpression node) => Mark(node, base.VisitIsNull(node));
        protected override SqlNode VisitFunctionCall(FunctionCallExpression node) => Mark(node, base.VisitFunctionCall(node));
        protected override SqlNode VisitWindow(WindowExpression node) => Mark(node, base.VisitWindow(node));
        protected override SqlNode VisitExists(ExistsExpression node) => Mark(node, base.VisitExists(node));
        protected override SqlNode VisitSubquery(SubqueryExpression node) => Mark(node, base.VisitSubquery(node));
        protected override SqlNode VisitWhen(WhenClause node) => Mark(node, base.VisitWhen(node));
        protected override SqlNode VisitCase(CaseExpression node) => Mark(node, base.VisitCase(node));
        protected override SqlNode VisitCast(CastExpression node) => Mark(node, base.VisitCast(node));
        protected override SqlNode VisitDataType(SqlDataType node) => Mark(node, base.VisitDataType(node));
        protected override SqlNode VisitTableName(TableName node) => Mark(node, base.VisitTableName(node));
        protected override SqlNode VisitNamedTable(NamedTable node) => Mark(node, base.VisitNamedTable(node));
        protected override SqlNode VisitDerivedTable(DerivedTable node) => Mark(node, base.VisitDerivedTable(node));
        protected override SqlNode VisitJoin(JoinTable node) => Mark(node, base.VisitJoin(node));
        protected override SqlNode VisitSelectItem(SelectItem node) => Mark(node, base.VisitSelectItem(node));
        protected override SqlNode VisitOrderByItem(OrderByItem node) => Mark(node, base.VisitOrderByItem(node));
        protected override SqlNode VisitCommonTableExpression(CommonTableExpression node) => Mark(node, base.VisitCommonTableExpression(node));
        protected override SqlNode VisitAssignment(Assignment node) => Mark(node, base.VisitAssignment(node));

        protected override SqlNode VisitIdentifier(SqlIdentifier node) =>
            Mark(node, node with { Span = new SqlTextSpan(0, 0) });

        protected override SqlNode VisitLiteral(LiteralExpression node) =>
            Mark(node, node with { Span = new SqlTextSpan(0, 0) });

        protected override SqlNode VisitParameter(ParameterExpression node)
        {
            var rewritten = (ParameterExpression)base.VisitParameter(node);
            return Mark(node, rewritten with { Span = new SqlTextSpan(0, 0) });
        }

        private SqlNode Mark(SqlNode original, SqlNode rewritten)
        {
            Visited.Add(original.GetType());
            return rewritten;
        }
    }
}
