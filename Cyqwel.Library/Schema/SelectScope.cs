using Cyqwel.Ast;
using Cyqwel.Validation;

namespace Cyqwel.Library.Schema
{
    /// <summary>
    /// Describes the tables read by a SELECT (FROM and JOIN) and resolves column references against the catalog.
    /// </summary>
    internal sealed class SelectScope
    {
        /// <summary>
        /// A table read by the SELECT. <see cref="Qualifier"/> is the alias when present, otherwise the table name.
        /// <see cref="Table"/> is null when the table is not in the catalog.
        /// </summary>
        internal sealed record Source(SqlIdentifier Qualifier, SqlTableSchema? Table);

        /// <summary>
        /// A column reference resolved to its source, table and catalog column definition.
        /// </summary>
        internal sealed record ResolvedColumn(Source Source, SqlTableSchema Table, SqlColumnSchema Column);

        private readonly SchemaResolver _resolver;
        private readonly List<Source> _sources = [];
        private bool _hasDerivedSource;

        private SelectScope(SchemaResolver resolver) => _resolver = resolver;

        /// <summary>
        /// The named tables found in the FROM clause and its joins, in order of appearance.
        /// </summary>
        public IReadOnlyList<Source> Sources => _sources;

        /// <summary>
        /// True when a source is not a catalog table (derived table, CTE, unknown table...).
        /// An unqualified column could then belong to that source, so it cannot be resolved safely.
        /// </summary>
        public bool HasUnresolvedSource => _hasDerivedSource || _sources.Any(s => s.Table is null);

        /// <summary>
        /// Builds the scope of a SELECT from its FROM clause (a single table, or a tree of joins).
        /// </summary>
        public static SelectScope From(TableSource? from, SchemaResolver resolver)
        {
            var scope = new SelectScope(resolver);
            scope.Collect(from);
            return scope;
        }

        /// <summary>
        /// Resolves a column to its source table. Returns null when not found, ambiguous or not resolvable.
        /// </summary>
        public ResolvedColumn? Resolve(ColumnExpression column)
        {
            var parts = column.Parts;
            if (parts.Count == 0 || parts.Count > 2)
            {
                return null;
            }

            var name = parts[^1].Value;
            if (parts.Count == 1)
            {
                // Unqualified column: it must belong to exactly one source, and every source must be known,
                // otherwise an unknown source (derived table, CTE...) could own the column.
                if (HasUnresolvedSource)
                {
                    return null;
                }

                ResolvedColumn? found = null;
                foreach (var source in _sources)
                {
                    var schemaColumn = _resolver.FindColumn(source.Table!, name);
                    if (schemaColumn is null)
                    {
                        continue;
                    }

                    if (found is not null)
                    {
                        return null;
                    }

                    found = new ResolvedColumn(source, source.Table!, schemaColumn);
                }

                return found;
            }

            // Qualified column (table.column or alias.column): match the qualifier against the sources.
            var qualifier = parts[0].Value;
            var match = _sources.FirstOrDefault(s =>
                string.Equals(s.Qualifier.Value, qualifier, StringComparison.OrdinalIgnoreCase));
            if (match?.Table is null)
            {
                return null;
            }

            var qualifiedColumn = _resolver.FindColumn(match.Table, name);
            return qualifiedColumn is null ? null : new ResolvedColumn(match, match.Table, qualifiedColumn);
        }

        /// <summary>
        /// Walks the FROM clause recursively and registers each named table.
        /// Any other source (derived table, function...) is flagged as unresolved.
        /// </summary>
        private void Collect(TableSource? source)
        {
            switch (source)
            {
                case null:
                    break;
                case NamedTable table:
                    var parts = table.Name.Parts;
                    var last = parts[^1];
                    var schema = parts.Count > 1 ? parts[^2].Value : null;
                    _sources.Add(new Source(table.Alias ?? last, _resolver.FindTable(last.Value, schema)));
                    break;
                case JoinTable join:
                    Collect(join.Left);
                    Collect(join.Right);
                    break;
                default:
                    _hasDerivedSource = true;
                    break;
            }
        }
    }
}
