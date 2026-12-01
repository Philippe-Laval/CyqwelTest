using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Produces a SQL text used as a comparison / sort key by the rewriters.
    /// The dialect is injected; SQLite is used when none is provided.
    /// </summary>
    internal sealed class SqlKey
    {
        private static readonly SqlGenerationOptions Options = new() { PrettyPrint = false };

        private readonly SqlDialect _dialect;

        public SqlKey(SqlDialect? dialect = null)
        {
            _dialect = dialect ?? SqlDialects.Sqlite;
        }

        /// <summary>
        /// Converts a SQL node to its SQL text representation for the configured dialect.
        /// </summary>
        /// <param name="node">The SQL node to convert.</param>
        /// <returns>The generated SQL text for the specified node.</returns>
        public string Of(SqlNode node) => node.ToSql(_dialect, Options);
    }
}
