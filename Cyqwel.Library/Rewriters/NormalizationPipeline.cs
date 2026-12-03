using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// Applies a sequence of rewriters to normalize a query so that two queries can be compared more easily.
    /// </summary>
    public sealed class NormalizationPipeline
    {
        private readonly IReadOnlyList<SqlRewriter> _rewriters;

        public NormalizationPipeline(params SqlRewriter[] rewriters)
        {
            _rewriters = rewriters;
        }

        /// <summary>
        /// Creates a normalization pipeline with the default SQL rewrite sequence.
        /// </summary>
        /// <remarks>Rewriters are applied in the provided order.</remarks>
        /// <remarks>Rewriters that change the meaning of the comparison: 
        /// NormalizeStringQuotesRewriter (lowercase literals) and SortProjectionsRewriter (sorting SELECT columns) 
        /// are included because the document lists them. Remove them if string case or column order matters to you.</remarks>
        /// <param name="qualifyColumns">When <see langword="true"/> (default), columns are qualified with their table names using <see cref="QualifyColumnsRewriter"/>.</param>
        /// <param name="normalizeStringQuotes">When <see langword="true"/> (default), string literals are lowercased with <see cref="NormalizeStringQuotesRewriter"/>.</param>
        /// <param name="sortProjections">When <see langword="true"/> (default), the SELECT columns are sorted with <see cref="SortProjectionsRewriter"/>.</param>
        /// <param name="dialect">Dialect used by the rewriters that generate SQL sort keys (SQLite when null).</param>
        /// <param name="schema">Optional schema resolver. When provided, the schema-aware rewriters use it (see SchemaUsage.md).</param>
        /// <returns>A <see cref="NormalizationPipeline"/> configured to lowercase identifiers, remove table and select-item
        /// aliases, remove default order directions, normalize comparison direction, and sort commutative operands.</returns>
        public static NormalizationPipeline Default(bool qualifyColumns = true,
            bool normalizeStringQuotes = false,
            bool sortProjections = false,
            SqlDialect? dialect = null,
            SchemaResolver? schema = null)
        {
            return new([
            // 1. Case and aliases
            new RemoveSchemaPrefixRewriter(schema),
            new LowercaseIdentifiersRewriter(schema),
            new RemoveTableAliasRewriter(schema),
            // I chose QualifyColumnsRewriter over UnqualifyColumnsRewriter,
            // since the document asks to select only one of them.
            // If you'd rather remove the table prefixes, just swap the two
            .. (qualifyColumns ? new SqlRewriter[] { new QualifyColumnsRewriter(schema) } : new SqlRewriter[] { new UnqualifyColumnsRewriter() }),
            new RemoveAliasInSelectItemRewriter(),
            // 2. Literals and functions
            new NormalizeLiteralTypesRewriter(schema),
            new NormalizeNumericLiteralRewriter(),
            new NormalizeDateLiteralRewriter(schema),
            // Lowercasing string literals is optional, disable it if string case matters to you
            .. (normalizeStringQuotes ? new SqlRewriter[] { new NormalizeStringQuotesRewriter() } : []),
            new NormalizeFunctionsRewriter(),
            new ConstantFoldingRewriter(schema),
            new NormalizeBooleanLiteralsRewriter(schema),
            // 3. Expressions
            new NormalizeNotRewriter(),
            new NormalizeIsNullRewriter(schema),
            new BetweenToRangeRewriter(),
            new NormalizeComparisonDirectionRewriter(dialect),
            // 4. Flattening
            new FlattenAndOrRewriter(),
            new OrToInRewriter(dialect),
            new NormalizeInListRewriter(dialect),
            // 5. Operand sorting
            new SortCommutativeOperandsRewriter(dialect),
            // 6. Structure
            new NormalizeOrderByRewriter(),
            new NormalizeTopLimitRewriter(),
            new OuterJoinNormalizationRewriter(schema),
            // Sorting the SELECT columns is optional, disable it if column order matters to you
            .. (sortProjections ? new SqlRewriter[] { new SortProjectionsRewriter(dialect, schema) } : []),
            new SortGroupByRewriter(dialect),
            new RemoveDefaultOrderDirectionRewriter(),
            new RemoveRedundantDistinctRewriter(dialect, schema),
            new NormalizeJoinRewriter(schema),
            new RemoveLimitOffsetZeroRewriter()
            ]);
        }

        /// <summary>
        /// The spider parser consider only "as" keyword in from part : select * from customer as T1" 
        /// We have to remove the "as" keyword in the select part : "select name as n from customer"
        /// </summary>
        /// <returns></returns>
        public static NormalizationPipeline ForSpiderParser()
        {
            // Configure the pipeline specifically for the Spider parser
            return new([
            new RemoveAliasInSelectItemRewriter(),
            new RemoveInExpressionRewriter(),
            new SpiderJoinRewriter()
            ]);
        }

        /// <summary>
        /// Applies the configured SQL node rewriters in order to the specified node.
        /// </summary>
        /// <remarks>Each rewriter is applied to the result of the previous one.</remarks>
        /// <typeparam name="T">The concrete <see cref="SqlNode"/> type to normalize.</typeparam>
        /// <param name="node">The SQL node to normalize.</param>
        /// <returns>The normalized node after all rewriters have been applied.</returns>
        public T Normalize<T>(T node) where T : SqlNode
        {
            SqlNode current = node;
            foreach (var rewriter in _rewriters)
            {
                current = current.Accept(rewriter);
            }

            return (T)current;
        }
    }
}
