using Cyqwel.Ast;
using Cyqwel.Visitors;
using System;
using System.Collections.Generic;
using System.Text;

namespace CyqwelTest.Rewriters
{
    public sealed class RenameTableFunctionRewriter : SqlRewriter
    {
        protected override SqlNode VisitFunctionCall(FunctionCallExpression node)
        {
            var rewritten = (FunctionCallExpression)base.VisitFunctionCall(node);
            return rewritten.Name.Value == "tvfTest"
                ? rewritten with { Name = rewritten.Name with { Value = "tvfRenamed" } }
                : rewritten;
        }
    }
}
