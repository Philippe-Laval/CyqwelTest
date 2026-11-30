using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace CyqwelTest.Visitors
{
    public sealed class CompleteVisitor : SqlVisitor
    {
        public HashSet<Type> Visited { get; } = [];

        protected override void VisitDocument(SqlDocument node) { Mark(node); base.VisitDocument(node); }
        protected override void VisitSelect(SelectStatement node) { Mark(node); base.VisitSelect(node); }
        protected override void VisitSetOperation(SetOperationStatement node) { Mark(node); base.VisitSetOperation(node); }
        protected override void VisitExplain(ExplainStatement node) { Mark(node); base.VisitExplain(node); }
        protected override void VisitInsert(InsertStatement node) { Mark(node); base.VisitInsert(node); }
        protected override void VisitUpdate(UpdateStatement node) { Mark(node); base.VisitUpdate(node); }
        protected override void VisitDelete(DeleteStatement node) { Mark(node); base.VisitDelete(node); }
        protected override void VisitIdentifier(SqlIdentifier node) { Mark(node); base.VisitIdentifier(node); }
        protected override void VisitColumn(ColumnExpression node) { Mark(node); base.VisitColumn(node); }
        protected override void VisitStar(StarExpression node) { Mark(node); base.VisitStar(node); }
        protected override void VisitLiteral(LiteralExpression node) { Mark(node); base.VisitLiteral(node); }
        protected override void VisitParameter(ParameterExpression node) { Mark(node); base.VisitParameter(node); }
        protected override void VisitParenthesized(ParenthesizedExpression node) { Mark(node); base.VisitParenthesized(node); }
        protected override void VisitUnary(UnaryExpression node) { Mark(node); base.VisitUnary(node); }
        protected override void VisitBinary(BinaryExpression node) { Mark(node); base.VisitBinary(node); }
        protected override void VisitBetween(BetweenExpression node) { Mark(node); base.VisitBetween(node); }
        protected override void VisitIn(InExpression node) { Mark(node); base.VisitIn(node); }
        protected override void VisitIsNull(IsNullExpression node) { Mark(node); base.VisitIsNull(node); }
        protected override void VisitFunctionCall(FunctionCallExpression node) { Mark(node); base.VisitFunctionCall(node); }
        protected override void VisitWindow(WindowExpression node) { Mark(node); base.VisitWindow(node); }
        protected override void VisitExists(ExistsExpression node) { Mark(node); base.VisitExists(node); }
        protected override void VisitSubquery(SubqueryExpression node) { Mark(node); base.VisitSubquery(node); }
        protected override void VisitWhen(WhenClause node) { Mark(node); base.VisitWhen(node); }
        protected override void VisitCase(CaseExpression node) { Mark(node); base.VisitCase(node); }
        protected override void VisitCast(CastExpression node) { Mark(node); base.VisitCast(node); }
        protected override void VisitDataType(SqlDataType node) { Mark(node); base.VisitDataType(node); }
        protected override void VisitTableName(TableName node) { Mark(node); base.VisitTableName(node); }
        protected override void VisitNamedTable(NamedTable node) { Mark(node); base.VisitNamedTable(node); }
        protected override void VisitDerivedTable(DerivedTable node) { Mark(node); base.VisitDerivedTable(node); }
        protected override void VisitJoin(JoinTable node) { Mark(node); base.VisitJoin(node); }
        protected override void VisitSelectItem(SelectItem node) { Mark(node); base.VisitSelectItem(node); }
        protected override void VisitOrderByItem(OrderByItem node) { Mark(node); base.VisitOrderByItem(node); }
        protected override void VisitCommonTableExpression(CommonTableExpression node) { Mark(node); base.VisitCommonTableExpression(node); }
        protected override void VisitAssignment(Assignment node) { Mark(node); base.VisitAssignment(node); }

        private void Mark(SqlNode node) => Visited.Add(node.GetType());
    }
}
