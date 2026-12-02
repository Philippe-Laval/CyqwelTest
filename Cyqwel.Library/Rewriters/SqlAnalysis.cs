using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Small read-only analysis helpers shared by the rewriters.
    /// </summary>
    internal static class SqlAnalysis
    {
        private static readonly HashSet<string> AggregateNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "count", "sum", "avg", "min", "max", "total", "group_concat", "string_agg", "array_agg",
            "stddev", "stddev_pop", "stddev_samp", "variance", "var_pop", "var_samp", "listagg"
        };

        public static bool ContainsAggregate(SqlNode node)
        {
            var detector = new AggregateDetector();
            detector.Visit(node);
            return detector.Found;
        }

        /// <summary>Returns true when the node references an unqualified column whose name is in <paramref name="names"/>.</summary>
        public static bool ReferencesAny(SqlNode node, ISet<string> names)
        {
            if (names.Count == 0)
            {
                return false;
            }

            var detector = new ColumnDetector(names);
            detector.Visit(node);
            return detector.Found;
        }

        /// <summary>Splits an expression on top-level AND operators.</summary>
        public static IReadOnlyList<SqlExpression> Conjuncts(SqlExpression expression)
        {
            var list = new List<SqlExpression>();
            Collect(expression, list);
            return list;
        }

        /// <summary>Combines the terms with AND (parenthesizing OR terms), or returns null when there is none.</summary>
        public static SqlExpression? And(IEnumerable<SqlExpression> terms)
        {
            SqlExpression? result = null;
            foreach (var term in terms)
            {
                var operand = term is BinaryExpression { Operator: BinaryOperator.Or } ? new ParenthesizedExpression(term) : term;
                result = result is null ? operand : new BinaryExpression(result, BinaryOperator.And, operand);
            }

            return result;
        }

        private static void Collect(SqlExpression expression, List<SqlExpression> list)
        {
            if (expression is BinaryExpression { Operator: BinaryOperator.And } binary)
            {
                Collect(binary.Left, list);
                Collect(binary.Right, list);
            }
            else if (expression is ParenthesizedExpression { Expression: BinaryExpression { Operator: BinaryOperator.And } } parenthesized)
            {
                Collect(parenthesized.Expression, list);
            }
            else
            {
                list.Add(expression);
            }
        }

        private sealed class AggregateDetector : SqlRewriter
        {
            public bool Found { get; private set; }

            protected override SqlNode VisitFunctionCall(FunctionCallExpression node)
            {
                if (AggregateNames.Contains(node.Name.Value))
                {
                    Found = true;
                }

                return base.VisitFunctionCall(node);
            }

            protected override SqlNode VisitWindow(WindowExpression node)
            {
                Found = true;
                return node;
            }
        }

        private sealed class ColumnDetector(ISet<string> names) : SqlRewriter
        {
            public bool Found { get; private set; }

            protected override SqlNode VisitColumn(ColumnExpression node)
            {
                if (node.Parts.Count == 1 && names.Contains(node.Parts[0].Value))
                {
                    Found = true;
                }

                return base.VisitColumn(node);
            }
        }
    }
}
