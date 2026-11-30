using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    public sealed class RemoveAliasInSelectItemRewriter : SqlRewriter
    {
        protected override SqlNode VisitSelectItem(SelectItem node)
        {
            SelectItem baseNode = (SelectItem)base.VisitSelectItem(node);
            SelectItem newNode = baseNode with { Alias = null };

            return newNode;
        }

        //private T? VisitOptional<T>(T? node) where T : SqlNode
        //{
        //    if (node != null)
        //    {
        //        return Visit(node);
        //    }
        //
        //    return null;
        //}
    }
}
