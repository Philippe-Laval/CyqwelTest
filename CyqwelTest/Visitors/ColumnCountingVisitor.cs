using Cyqwel.Ast;
using Cyqwel.Visitors;
using System;
using System.Collections.Generic;
using System.Text;

namespace CyqwelTest.Visitors
{
    public sealed class ColumnCountingVisitor : SqlVisitor
    {
        public int Count { get; private set; }

        protected override void VisitColumn(ColumnExpression node)
        {
            Console.WriteLine($"Found :");

            IReadOnlyList<SqlIdentifier> parts = node.Parts;
            foreach(var part in parts)
            {
                Console.WriteLine($"{part.Value} {part.IsQuoted}");
            }


            Count++;
            base.VisitColumn(node);
        }

        protected override void VisitSelect(SelectStatement node)
        {
            IReadOnlyList<SelectItem> projections = node.Projections;

            foreach (var projection in projections)
            {
                SqlExpression expression = projection.Expression;
                SqlIdentifier? alias = projection.Alias;

                if (alias is not null) Console.WriteLine($"Projection : {alias}");
            }

            base.VisitSelect(node);
        }

    }
}
