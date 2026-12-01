using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;

namespace Cyqwel.Library.Rewriters
{
    internal static class SqlKey
    {
        private static readonly SqlGenerationOptions Options = new() { PrettyPrint = false };

        /// <summary>
        /// Converts a SQL node to its SQL text representation for the SQLite dialect using the configured options.
        /// </summary>
        /// <param name="node">The SQL node to convert.</param>
        /// <returns>The generated SQL text for the specified node in SQLite syntax.</returns>
        public static string Of(SqlNode node) => node.ToSql(SqlDialects.Sqlite, Options);
    }
}
