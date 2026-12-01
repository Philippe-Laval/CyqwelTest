using Cyqwel.Ast;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    public sealed class RemoveTableAliasRewriter : SqlRewriter
    {
        private readonly Dictionary<string, SqlIdentifier> _aliases = new(StringComparer.OrdinalIgnoreCase);

        protected override SqlNode VisitSelect(SelectStatement node)
        {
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
                    _aliases[table.Alias.Value] = table.Name.Parts[^1];
                }
            }

            return base.VisitSelect(node);
        }

        protected override SqlNode VisitNamedTable(NamedTable node)
        {
            var visited = (NamedTable)base.VisitNamedTable(node);
            if (visited.Alias != null && _aliases.ContainsKey(visited.Alias.Value))
            {
                return visited with { Alias = null };
            }

            return visited;
        }

        protected override SqlNode VisitColumn(ColumnExpression node)
        {
            if (node.Parts.Count >= 2 && _aliases.TryGetValue(node.Parts[^2].Value, out var table))
            {
                var parts = node.Parts.ToList();
                parts[^2] = table;
                return node with { Parts = parts };
            }

            return base.VisitColumn(node);
        }

        private static string TableKey(NamedTable table) =>
            string.Join(".", table.Name.Parts.Select(p => p.Value));

        private sealed class AliasCollector : SqlRewriter
        {
            public List<NamedTable> Tables { get; } = new();

            protected override SqlNode VisitNamedTable(NamedTable node)
            {
                Tables.Add(node);
                return base.VisitNamedTable(node);
            }
        }
    }
}
