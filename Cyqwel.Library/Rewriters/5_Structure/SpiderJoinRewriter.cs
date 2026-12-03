using Cyqwel.Ast;
using Cyqwel.Visitors;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Rewriters
{
    public sealed class SpiderJoinRewriter : SqlRewriter
    {
        protected override SqlNode VisitJoin(JoinTable node)
        {
            var visited = (JoinTable)base.VisitJoin(node);

            // Normalize join syntax to explicit and join kind to simple for Spider SQL parser compatibility
            var mod = visited with { Syntax = JoinSyntax.Explicit, Kind = JoinKind.Simple };
            
            return mod;
        }
    }
}
