namespace Cyqwel.Library.Schema
{
    /// <summary>
    /// Checks whether a pair of resolved columns follows a declared foreign key.
    /// </summary>
    internal static class ForeignKeyMatcher
    {
        /// <summary>
        /// True when <paramref name="child"/> references <paramref name="parent"/> through a foreign key of the catalog.
        /// </summary>
        public static bool IsChildToParent(SchemaResolver resolver, SelectScope.ResolvedColumn child, SelectScope.ResolvedColumn parent)
        {
            var foreignKey = resolver.FindForeignKey(child.Table, parent.Table);
            if (foreignKey is null)
            {
                return false;
            }

            for (int i = 0; i < foreignKey.Columns.Count && i < foreignKey.References.Columns.Count; i++)
            {
                if (string.Equals(foreignKey.Columns[i], child.Column.Name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(foreignKey.References.Columns[i], parent.Column.Name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
