using Cyqwel.Validation;

namespace Cyqwel.Library.Schema
{
    /// <summary>
    /// Wraps a <see cref="SqlSchemaCatalog"/> and provides case-insensitive lookups
    /// (tables, columns, keys, foreign keys, types) for schema-aware rewriters.
    /// </summary>
    public sealed class SchemaResolver(SqlSchemaCatalog catalog)
    {
        private static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

        /// <summary>
        /// The wrapped schema catalog.
        /// </summary>
        public SqlSchemaCatalog Catalog { get; } = catalog ?? throw new ArgumentNullException(nameof(catalog));

        /// <summary>
        /// Finds a table by name or alias. When <paramref name="schema"/> is provided, the table schema must match.
        /// </summary>
        public SqlTableSchema? FindTable(string name, string? schema = null)
        {
            ArgumentNullException.ThrowIfNull(name);

            SqlTableSchema? aliasMatch = null;
            foreach (var table in Catalog.Tables)
            {
                if (schema is not null && !Comparer.Equals(table.Schema, schema))
                {
                    continue;
                }

                if (Comparer.Equals(table.Name, name))
                {
                    return table;
                }

                if (aliasMatch is null && table.Aliases is not null && table.Aliases.Contains(name, Comparer))
                {
                    aliasMatch = table;
                }
            }

            return aliasMatch;
        }

        /// <summary>
        /// Finds a column of a table by name (case-insensitive). Returns null when the column does not exist.
        /// </summary>
        public SqlColumnSchema? FindColumn(SqlTableSchema table, string name)
        {
            ArgumentNullException.ThrowIfNull(table);
            ArgumentNullException.ThrowIfNull(name);

            foreach (var column in table.Columns)
            {
                if (Comparer.Equals(column.Name, name))
                {
                    return column;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns the columns in their declaration order (useful to expand SELECT *).
        /// </summary>
        public IReadOnlyList<SqlColumnSchema> GetColumns(SqlTableSchema table)
        {
            ArgumentNullException.ThrowIfNull(table);
            return table.Columns;
        }

        /// <summary>
        /// True when the column is known to never be NULL (IsNullable == false or part of the primary key).
        /// An unknown nullability (null) is not considered non-nullable.
        /// </summary>
        public bool IsNonNullable(SqlTableSchema table, string column)
        {
            var schemaColumn = FindColumn(table, column);
            if (schemaColumn is null)
            {
                return false;
            }

            return schemaColumn.IsNullable == false
                || schemaColumn.IsPrimaryKey
                || (table.PrimaryKey is not null && table.PrimaryKey.Contains(column, Comparer));
        }

        /// <summary>
        /// True when the given column set contains a primary key or a unique key of the table,
        /// meaning it identifies at most one row.
        /// </summary>
        public bool IsUniqueKey(SqlTableSchema table, IEnumerable<string> columns)
        {
            ArgumentNullException.ThrowIfNull(table);
            ArgumentNullException.ThrowIfNull(columns);

            var set = new HashSet<string>(columns, Comparer);
            if (set.Count == 0)
            {
                return false;
            }

            if (table.PrimaryKey is { Count: > 0 } && set.IsSupersetOf(table.PrimaryKey))
            {
                return true;
            }

            if (table.UniqueKeys is not null)
            {
                foreach (var key in table.UniqueKeys)
                {
                    if (key.Count > 0 && set.IsSupersetOf(key))
                    {
                        return true;
                    }
                }
            }

            foreach (var column in table.Columns)
            {
                if ((column.IsPrimaryKey || column.IsUnique) && set.Contains(column.Name))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the type family (integer, string, date...) of a column,
        /// or <see cref="SqlTypeFamily.Unknown"/> when the column does not exist.
        /// </summary>
        public SqlTypeFamily GetTypeFamily(SqlTableSchema table, string column)
        {
            var schemaColumn = FindColumn(table, column);
            return schemaColumn is null
                ? SqlTypeFamily.Unknown
                : SqlTypeFamilies.Classify(schemaColumn.DataType);
        }

        /// <summary>
        /// Finds a foreign key going from <paramref name="from"/> to <paramref name="to"/>,
        /// declared either at table level or at column level.
        /// </summary>
        public SqlForeignKey? FindForeignKey(SqlTableSchema from, SqlTableSchema to)
        {
            ArgumentNullException.ThrowIfNull(from);
            ArgumentNullException.ThrowIfNull(to);

            if (from.ForeignKeys is not null)
            {
                foreach (var foreignKey in from.ForeignKeys)
                {
                    if (Targets(foreignKey.References.Table, foreignKey.References.Schema, to))
                    {
                        return foreignKey;
                    }
                }
            }

            foreach (var column in from.Columns)
            {
                var reference = column.References;
                if (reference is not null && Targets(reference.Table, reference.Schema, to))
                {
                    return new SqlForeignKey(
                        [column.Name],
                        new SqlTableReference(reference.Table, [reference.Column], reference.Schema));
                }
            }

            return null;
        }

        /// <summary>
        /// Resolves an unqualified column to the table owning it among the FROM tables.
        /// Returns null when the column is not found or is ambiguous.
        /// </summary>
        public SqlTableSchema? ResolveColumnOwner(string column, IEnumerable<SqlTableSchema> fromTables)
        {
            ArgumentNullException.ThrowIfNull(column);
            ArgumentNullException.ThrowIfNull(fromTables);

            SqlTableSchema? owner = null;
            foreach (var table in fromTables)
            {
                if (FindColumn(table, column) is null)
                {
                    continue;
                }

                if (owner is not null && !ReferenceEquals(owner, table))
                {
                    return null;
                }

                owner = table;
            }

            return owner;
        }

        /// <summary>
        /// True when a foreign key reference (table name and optional schema) designates the target table,
        /// by name or by alias.
        /// </summary>
        private static bool Targets(string tableName, string? schema, SqlTableSchema target)
        {
            if (schema is not null && !Comparer.Equals(target.Schema, schema))
            {
                return false;
            }

            return Comparer.Equals(target.Name, tableName)
                || (target.Aliases is not null && target.Aliases.Contains(tableName, Comparer));
        }
    }
}
