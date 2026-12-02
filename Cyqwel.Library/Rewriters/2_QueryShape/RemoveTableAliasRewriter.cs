using Cyqwel.Ast;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Removes table aliases and replaces T1.name with concert.name. 
    /// If the same table appears multiple times (self-join), its aliases are retained.
    /// When a <see cref="SchemaResolver"/> is provided, the replaced qualifier uses the canonical spelling of the table name.
    /// </summary>
    public sealed class RemoveTableAliasRewriter : SqlRewriter
    {
        private readonly SchemaResolver? _resolver;

        public RemoveTableAliasRewriter(SchemaResolver? resolver = null)
        {
            _resolver = resolver;
        }

        private readonly Dictionary<string, SqlIdentifier> _aliases = new(StringComparer.OrdinalIgnoreCase);

        protected override SqlNode VisitSelect(SelectStatement node)
        {
            // Collect all table aliases in the current SELECT scope
            var collector = new AliasCollector();
            node.Accept(collector);

            _aliases.Clear();
            foreach (var table in collector.Tables)
            {
                if (table.Alias == null || table.Name.Parts.Count == 0)
                {
                    continue;
                }

                // A table used several times (self join) needs its aliases.
                int count = collector.Tables.Count(t => TableKey(t).Equals(TableKey(table), StringComparison.OrdinalIgnoreCase));
                if (count == 1)
                {
                    var name = table.Name.Parts[^1];
                    var catalogTable = _resolver?.FindTable(name.Value);
                    if (catalogTable is not null && string.Equals(catalogTable.Name, name.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        name = name with { Value = catalogTable.Name };
                    }

                    _aliases[table.Alias.Value] = name;
                }
            }

            return base.VisitSelect(node);
        }

        protected override SqlNode VisitNamedTable(NamedTable node)
        {
            var visited = (NamedTable)base.VisitNamedTable(node);

            if (visited.Alias != null && _aliases.ContainsKey(visited.Alias.Value))
            {
                // Remove the table alias if it was collected earlier
                return visited with { Alias = null };
            }

            return visited;
        }

        protected override SqlNode VisitColumn(ColumnExpression node)
        {
            // If the column has a qualifier that matches a collected alias, replace it with the corresponding table name
            if (node.Parts.Count >= 2 && _aliases.TryGetValue(node.Parts[^2].Value, out var table))
            {
                // Replace the alias with the actual table name
                var parts = node.Parts.ToList();
                parts[^2] = table;
                return node with { Parts = parts };
            }

            return base.VisitColumn(node);
        }

        /// <summary>
        /// Builds a dot-delimited key from the parts of a table name.
        /// </summary>
        /// <param name="table">The table whose name parts are combined.</param>
        /// <returns>A dot-delimited key composed of the table name part values.</returns>
        private static string TableKey(NamedTable table) =>
            string.Join(".", table.Name.Parts.Select(p => p.Value));


        /// <summary>
        /// Collects <see cref="NamedTable"/> nodes encountered while traversing a SQL tree.
        /// </summary>
        /// <remarks>Stores each visited table in traversal order in the <c>Tables</c>
        /// collection.</remarks>
        private sealed class AliasCollector : SqlRewriter
        {
            public List<NamedTable> Tables { get; } = new();

            protected override SqlNode VisitNamedTable(NamedTable node)
            {
                // Store the visited table in the collection for later analysis
                Tables.Add(node);

                return base.VisitNamedTable(node);
            }
        }
    }
}
