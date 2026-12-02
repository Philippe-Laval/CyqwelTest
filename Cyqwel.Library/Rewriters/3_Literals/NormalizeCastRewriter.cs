using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Unifies CAST(x AS type) and CONVERT(type, x) (without style), and the aliases of type names
    /// (INTEGER, INT4 become INT, etc.).
    /// </summary>
    public sealed class NormalizeCastRewriter : SqlRewriter
    {
        private static readonly Dictionary<string, string> TypeAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["int"] = "INT",
            ["integer"] = "INT",
            ["int4"] = "INT",
            ["bigint"] = "BIGINT",
            ["int8"] = "BIGINT",
            ["smallint"] = "SMALLINT",
            ["int2"] = "SMALLINT",
            ["bool"] = "BOOLEAN",
            ["boolean"] = "BOOLEAN",
            ["float8"] = "DOUBLE",
            ["double"] = "DOUBLE",
            ["double precision"] = "DOUBLE",
            ["varchar"] = "VARCHAR",
            ["character varying"] = "VARCHAR",
            ["char"] = "CHAR",
            ["character"] = "CHAR",
            ["numeric"] = "NUMERIC",
            ["decimal"] = "NUMERIC",
        };

        protected override SqlNode VisitCast(CastExpression node)
        {
            var visited = (CastExpression)base.VisitCast(node);
            return visited with { DataType = Canonical(visited.DataType) };
        }

        protected override SqlNode VisitConvert(ConvertExpression node)
        {
            var visited = (ConvertExpression)base.VisitConvert(node);
            if (visited.Style is null && !visited.IsTry)
            {
                return new CastExpression(visited.Expression, Canonical(visited.DataType));
            }

            return visited;
        }

        private static SqlDataType Canonical(SqlDataType type)
        {
            return TypeAliases.TryGetValue(type.Name.Value, out var name)
                ? type with { Name = new SqlIdentifier(name) }
                : type;
        }
    }
}
