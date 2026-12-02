using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Library.Schema;
using Cyqwel.Visitors;
using Parlot.Fluent;
using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Cyqwel.Library.Rewriters
{
    /// <summary>
    /// How strict the comparison of two queries is. Each level includes the previous one.
    /// </summary>
    public enum NormalizationLevel
    {
        /// <summary>Formatting only: identifier case/quoting, literal formats, hints, schema prefixes, TOP/LIMIT.</summary>
        Syntactic,

        /// <summary>Syntactic plus logically equivalent expressions (NOT, IN, OR, LIKE, CAST, constants, ...).</summary>
        Semantic,

        /// <summary>Semantic plus structural changes: aliases, join order, projections order, CTE/subquery inlining, literals replaced by parameters.</summary>
        Structural
    }

    /// <summary>
    /// Builds normalization pipelines for a <see cref="NormalizationLevel"/> and computes canonical hashes.
    /// </summary>
    public static class NormalizationLevels
    {
        /// <summary>Creates the pipeline of the specified level.</summary>
        public static NormalizationPipeline Create(NormalizationLevel level,
            bool qualifyColumns = true,
            bool normalizeStringQuotes = false,
            SqlDialect? dialect = null, 
            SchemaResolver? schema = null)
        {
            var list = new List<SqlRewriter>();
            bool semantic = level >= NormalizationLevel.Semantic;
            bool structural = level >= NormalizationLevel.Structural;

            // 1. Hints, prefixes, identifiers
            list.Add(new RemoveTrailingSemicolonAndCommentsRewriter());
            list.Add(new RemoveSchemaPrefixRewriter(schema));
            list.Add(new NormalizeIdentifierQuotingRewriter());
            list.Add(new LowercaseIdentifiersRewriter(schema));

            // 2. Query shape needed before aliases are removed
            if (structural)
            {
                list.Add(new CteInliningRewriter());
                list.Add(new DerivedTableFlatteningRewriter());
                list.Add(new NormalizeStarRewriter(schema));
                list.Add(new RemoveTableAliasRewriter(schema));
                if (qualifyColumns)
                {
                    list.Add(new QualifyColumnsRewriter(schema));
                }
                else
                {
                    list.Add(new UnqualifyColumnsRewriter());
                }
                list.Add(new RemoveAliasInSelectItemRewriter());
            }

            // 3. Literals and functions
            if (semantic)
            {
                list.Add(new NormalizeLiteralTypesRewriter(schema));
            }

            list.Add(new NormalizeNumericLiteralRewriter());
            list.Add(new NormalizeDateLiteralRewriter(schema));
            if (normalizeStringQuotes)
            {
                list.Add(new NormalizeStringQuotesRewriter());
            }   
            list.Add(new NormalizeFunctionsRewriter());

            if (semantic)
            {
                list.Add(new NormalizeCastRewriter());
                list.Add(new NormalizeCaseRewriter());
                list.Add(new NormalizeNegationRewriter());
                list.Add(new ConstantFoldingRewriter(schema));
            }

            list.Add(new NormalizeBooleanLiteralsRewriter(schema));

            // 4. Expressions
            if (semantic)
            {
                list.Add(new NormalizeNotRewriter());
                list.Add(new NormalizeIsNullRewriter(schema));
                list.Add(new NormalizeLikeRewriter());
                list.Add(new BetweenToRangeRewriter());
                list.Add(new NormalizeComparisonDirectionRewriter(dialect));
                list.Add(new FlattenAndOrRewriter());
                list.Add(new OrToInRewriter(dialect));
                list.Add(new NormalizeInListRewriter(dialect));
                list.Add(new NormalizeExistsRewriter());
                list.Add(new SortCommutativeOperandsRewriter(dialect));
            }

            // 5. Structure
            list.Add(new NormalizeTopLimitRewriter());

            if (semantic)
            {
                list.Add(new NormalizeGroupByOrdinalRewriter());
                list.Add(new NormalizeOrderByRewriter());
                list.Add(new HavingToWhereRewriter());
            }

            if (structural)
            {
                // Sorting the SELECT columns is optional, disable it if column order matters to you          
                list.Add(new SortProjectionsRewriter(dialect, schema));
            }

            if (semantic)
            {
                list.Add(new SortGroupByRewriter(dialect));
            }

            list.Add(new RemoveDefaultOrderDirectionRewriter());

            if (structural)
            {
                list.Add(new RemoveRedundantDistinctRewriter(dialect, schema));
                list.Add(new RemoveRedundantGroupByRewriter(dialect, schema));
                list.Add(new NormalizeJoinRewriter(schema));
                list.Add(new OuterJoinNormalizationRewriter(schema));
                list.Add(new SortJoinsRewriter(dialect));
                list.Add(new NormalizeSetOperationsRewriter(dialect));
            }

            list.Add(new RemoveLimitOffsetZeroRewriter());

            if (structural)
            {
                list.Add(new ParameterizeLiteralsRewriter());
            }

            return new NormalizationPipeline([.. list]);
        }

        /// <summary>
        /// Normalizes the node at the specified level, then returns the SHA-256 (hexadecimal) of the generated SQL.
        /// Two equivalent queries have the same hash.
        /// </summary>
        public static string CanonicalHash(SqlNode node, 
            NormalizationLevel level = NormalizationLevel.Structural,
            bool qualifyColumns = true,
            bool normalizeStringQuotes = false,
            SqlDialect? dialect = null, SchemaResolver? schema = null)
        {
            ArgumentNullException.ThrowIfNull(node);
            var normalized = Create(level, qualifyColumns, normalizeStringQuotes, dialect, schema).Normalize(node);
            var sql = new SqlKey(dialect).Of(normalized);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql)));
        }
    }
}
