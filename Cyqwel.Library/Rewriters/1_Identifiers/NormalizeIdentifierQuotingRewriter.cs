using System.Text.RegularExpressions;
using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes the quotes of identifiers that do not need them ("name", [name], `name` become name).
    /// Identifiers with special characters or reserved words stay quoted.
    /// </summary>
    public sealed partial class NormalizeIdentifierQuotingRewriter : SqlRewriter
    {
        private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
        {
            "select", "from", "where", "group", "order", "by", "table", "user", "key", "index", "primary", "join",
            "on", "and", "or", "not", "null", "as", "case", "when", "then", "else", "end", "limit", "offset", "union",
            "all", "distinct", "having", "in", "is", "like", "between", "exists", "insert", "update", "delete",
            "create", "drop", "alter", "values", "set", "into", "default", "check", "references", "foreign",
            "unique", "column", "constraint", "left", "right", "inner", "outer", "full", "cross", "natural", "using"
        };

        [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
        private static partial Regex SimpleIdentifier();

        protected override SqlNode VisitIdentifier(SqlIdentifier node)
        {
            if (node.IsQuoted && SimpleIdentifier().IsMatch(node.Value) && !Reserved.Contains(node.Value))
            {
                return node with { IsQuoted = false };
            }

            return node;
        }
    }
}
