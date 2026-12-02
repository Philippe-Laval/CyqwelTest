using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Converts all identifiers (tables, columns, function names, aliases) to lowercase.
    /// When a <see cref="SchemaResolver"/> is provided, identifiers matching a table or column of the catalog
    /// use the canonical spelling found in the catalog instead of being lowercased.
    /// </summary>
    public sealed class LowercaseIdentifiersRewriter : SqlRewriter
    {
        private readonly Dictionary<string, string>? _canonical;

        public LowercaseIdentifiersRewriter(SchemaResolver? resolver = null)
        {
            if (resolver is null)
            {
                return;
            }

            _canonical = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var table in resolver.Catalog.Tables)
            {
                _canonical.TryAdd(table.Name, table.Name);
                foreach (var column in table.Columns)
                {
                    _canonical.TryAdd(column.Name, column.Name);
                }
            }
        }

        protected override SqlNode VisitIdentifier(SqlIdentifier node)
        {
            if (_canonical is not null && _canonical.TryGetValue(node.Value, out var canonical))
            {
                return node with { Value = canonical };
            }

            return node with { Value = node.Value.ToLowerInvariant() };
        }
    }
}
