using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class Step2TodoRewritersTest : BaseRewriterTest
    {
        //private readonly SqlGenerationOptions _options = new()
        //{
        //    PrettyPrint = false,
        //    UppercaseKeywords = true,
        //    FunctionNameCase = FunctionNameCase.Upper
        //};

        //private static readonly SchemaResolver Resolver = new(new SqlSchemaCatalog(
        //    new SqlTableSchema(
        //        "users",
        //        [
        //            new("id", "integer", IsPrimaryKey: true),
        //            new("name", "varchar", IsNullable: true),
        //            new("age", "integer", IsNullable: false),
        //        ],
        //        PrimaryKey: ["id"])));

        //private string Rewrite(string sql, SqlRewriter rewriter, SqlDialect? dialect = null)
        //{
        //    dialect ??= SqlDialects.Sqlite;
        //    var statement = dialect.Parse(sql).Statements.First();
        //    return statement.Accept(rewriter).ToSql(dialect, _options);
        //}

        [TestMethod]
        public void Like_WithoutWildcard_BecomesEquality()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 'abc'",
                Rewrite("SELECT a FROM t WHERE a LIKE 'abc'", new NormalizeLikeRewriter()));
        }

        [TestMethod]
        public void Like_WithWildcard_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a LIKE 'ab%'",
                Rewrite("SELECT a FROM t WHERE a LIKE 'ab%'", new NormalizeLikeRewriter()));
        }

        [TestMethod]
        public void Like_NotLike_BecomesInequality()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a <> 'abc'",
                Rewrite("SELECT a FROM t WHERE a NOT LIKE 'abc'", new NormalizeLikeRewriter()));
        }

        [TestMethod]
        public void Cast_TypeAliasesAreUnified()
        {
            Assert.AreEqual(
                Rewrite("SELECT CAST(a AS INT) FROM t", new NormalizeCastRewriter()),
                Rewrite("SELECT CAST(a AS INTEGER) FROM t", new NormalizeCastRewriter()));
        }

        [TestMethod]
        public void Case_ElseNull_IsRemoved()
        {
            Assert.AreEqual("SELECT CASE WHEN a > 1 THEN 2 END FROM t",
                Rewrite("SELECT CASE WHEN a > 1 THEN 2 ELSE NULL END FROM t", new NormalizeCaseRewriter()));
        }

        [TestMethod]
        public void Case_Iif_BecomesCase()
        {
            Assert.AreEqual("SELECT CASE WHEN a > 1 THEN 2 ELSE 3 END FROM t",
                Rewrite("SELECT IIF(a > 1, 2, 3) FROM t", new NormalizeCaseRewriter()));
        }

        [TestMethod]
        public void Negation_DoubleMinus_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE b = a",
                Rewrite("SELECT a FROM t WHERE b = -(-a)", new NormalizeNegationRewriter()));
        }

        [TestMethod]
        public void Negation_NeutralOperations_AreRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE b = a",
                Rewrite("SELECT a FROM t WHERE b = a * 1 + 0", new NormalizeNegationRewriter()));
        }

        [TestMethod]
        public void ParameterizeLiterals_ReplacesValues()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = ? AND b = ?",
                Rewrite("SELECT a FROM t WHERE a = 1 AND b = 'x'", new ParameterizeLiteralsRewriter()));
        }

        [TestMethod]
        public void IdentifierQuoting_SimpleNamesAreUnquoted()
        {
            Assert.AreEqual("SELECT name FROM users",
                Rewrite("SELECT \"name\" FROM \"users\"", new NormalizeIdentifierQuotingRewriter()));
        }

        [TestMethod]
        public void IdentifierQuoting_SpecialNamesStayQuoted()
        {
            var result = Rewrite("SELECT \"my col\" FROM t", new NormalizeIdentifierQuotingRewriter());
            StringAssert.Contains(result, "my col");
            StringAssert.Contains(result, "\"");
        }

        [TestMethod]
        public void SetOperations_UnionBranchesAreSorted()
        {
            Assert.AreEqual(
                Rewrite("SELECT a FROM x UNION SELECT a FROM y", new NormalizeSetOperationsRewriter()),
                Rewrite("SELECT a FROM y UNION SELECT a FROM x", new NormalizeSetOperationsRewriter()));
        }

        [TestMethod]
        public void SetOperations_ExceptIsNotReordered()
        {
            Assert.AreEqual("SELECT a FROM y EXCEPT SELECT a FROM x",
                Rewrite("SELECT a FROM y EXCEPT SELECT a FROM x", new NormalizeSetOperationsRewriter()));
        }

        [TestMethod]
        public void SortJoins_InnerJoinTablesAreOrdered()
        {
            Assert.AreEqual(
                Rewrite("SELECT a.x FROM a JOIN b ON a.x = b.x", new SortJoinsRewriter()),
                Rewrite("SELECT a.x FROM b JOIN a ON a.x = b.x", new SortJoinsRewriter()));
        }

        [TestMethod]
        public void SortJoins_LeftJoinIsNotReordered()
        {
            Assert.AreEqual("SELECT b.x FROM b LEFT JOIN a ON a.x = b.x",
                Rewrite("SELECT b.x FROM b LEFT JOIN a ON a.x = b.x", new SortJoinsRewriter()));
        }

        [TestMethod]
        public void GroupByOrdinal_IsReplaced()
        {
            Assert.AreEqual("SELECT a, COUNT(*) FROM t GROUP BY a",
                Rewrite("SELECT a, COUNT(*) FROM t GROUP BY 1", new NormalizeGroupByOrdinalRewriter()));
        }

        [TestMethod]
        public void Having_NonAggregateCondition_MovesToWhere()
        {
            Assert.AreEqual("SELECT a, COUNT(*) FROM t WHERE a > 1 GROUP BY a HAVING COUNT(*) > 2",
                Rewrite("SELECT a, COUNT(*) FROM t GROUP BY a HAVING a > 1 AND COUNT(*) > 2", new HavingToWhereRewriter()));
        }

        [TestMethod]
        public void Having_AggregateCondition_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t GROUP BY a HAVING COUNT(*) > 2",
                Rewrite("SELECT a FROM t GROUP BY a HAVING COUNT(*) > 2", new HavingToWhereRewriter()));
        }

        [TestMethod]
        public void Exists_ProjectionBecomesOne()
        {
            Assert.AreEqual(
                Rewrite("SELECT a FROM t WHERE EXISTS (SELECT 1 FROM u WHERE u.x = t.a)", new NormalizeExistsRewriter()),
                Rewrite("SELECT a FROM t WHERE EXISTS (SELECT * FROM u WHERE u.x = t.a)", new NormalizeExistsRewriter()));
        }

        [TestMethod]
        public void Hints_AreRemoved()
        {
            Assert.AreEqual("SELECT a FROM t",
                Rewrite("SELECT a FROM t WITH (NOLOCK)", new RemoveTrailingSemicolonAndCommentsRewriter(), SqlDialects.TSql));
        }

        [TestMethod]
        public void Cte_UsedOnce_IsInlined()
        {
            Assert.AreEqual("SELECT x FROM (SELECT a AS x FROM t) AS c",
                Rewrite("WITH c AS (SELECT a AS x FROM t) SELECT x FROM c", new CteInliningRewriter()));
        }

        [TestMethod]
        public void Cte_UsedTwice_IsKept()
        {
            var sql = "WITH c AS (SELECT a AS x FROM t) SELECT c1.x FROM c AS c1 JOIN c AS c2 ON c1.x = c2.x";
            StringAssert.StartsWith(Rewrite(sql, new CteInliningRewriter()), "WITH");
        }

        [TestMethod]
        public void DerivedTable_BareStar_IsFlattened()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a > 1",
                Rewrite("SELECT * FROM (SELECT a FROM t WHERE a > 1) x", new DerivedTableFlatteningRewriter()));
        }

        [TestMethod]
        public void DerivedTable_OuterWhere_IsKept()
        {
            var sql = "SELECT * FROM (SELECT a FROM t) x WHERE a > 1";
            Assert.AreEqual(Rewrite(sql, new IdentityRewriterForTest()), Rewrite(sql, new DerivedTableFlatteningRewriter()));
        }

        [TestMethod]
        public void Star_WithSchema_IsExpanded()
        {
            Assert.AreEqual("SELECT id, name, age FROM users",
                Rewrite("SELECT * FROM users", new NormalizeStarRewriter(Resolver)));
        }

        [TestMethod]
        public void Star_WithoutSchema_IsKept()
        {
            Assert.AreEqual("SELECT * FROM users",
                Rewrite("SELECT * FROM users", new NormalizeStarRewriter()));
        }

        [TestMethod]
        public void Star_CountNonNullableColumn_BecomesCountStar()
        {
            Assert.AreEqual("SELECT COUNT(*) FROM users",
                Rewrite("SELECT COUNT(age) FROM users", new NormalizeStarRewriter(Resolver)));
        }

        [TestMethod]
        public void Star_CountNullableColumn_IsKept()
        {
            Assert.AreEqual("SELECT COUNT(name) FROM users",
                Rewrite("SELECT COUNT(name) FROM users", new NormalizeStarRewriter(Resolver)));
        }

        [TestMethod]
        public void GroupBy_ColumnEqualToLiteral_IsRemoved()
        {
            Assert.AreEqual("SELECT a, b FROM t WHERE a = 1 GROUP BY b",
                Rewrite("SELECT a, b FROM t WHERE a = 1 GROUP BY a, b", new RemoveRedundantGroupByRewriter()));
        }

        [TestMethod]
        public void GroupBy_WithPrimaryKey_RemovesOtherColumns()
        {
            Assert.AreEqual("SELECT id, name FROM users GROUP BY id",
                Rewrite("SELECT id, name FROM users GROUP BY id, name", new RemoveRedundantGroupByRewriter(null, Resolver)));
        }

        [TestMethod]
        public void GroupBy_WithoutSchema_IsKept()
        {
            Assert.AreEqual("SELECT id, name FROM users GROUP BY id, name",
                Rewrite("SELECT id, name FROM users GROUP BY id, name", new RemoveRedundantGroupByRewriter()));
        }

        [TestMethod]
        public void TopLimit_FetchFirst_IsParsedAsLimit()
        {
            Assert.AreEqual(
                Rewrite("SELECT a FROM t LIMIT 5", new NormalizeTopLimitRewriter()),
                Rewrite("SELECT a FROM t FETCH FIRST 5 ROWS ONLY", new NormalizeTopLimitRewriter(), SqlDialects.PostgreSql));
        }

        [TestMethod]
        public void OuterJoin_LeftOuterJoin_IsLeftJoin()
        {
            Assert.AreEqual(
                Rewrite("SELECT a.x FROM a LEFT JOIN b ON a.x = b.x", new OuterJoinNormalizationRewriter()),
                Rewrite("SELECT a.x FROM a LEFT OUTER JOIN b ON a.x = b.x", new OuterJoinNormalizationRewriter()));
        }

        [TestMethod]
        public void FixedPoint_StopsWhenStable()
        {
            var rewriter = new FixedPointRewriter([new NormalizeNegationRewriter(), new NormalizeInListRewriter()]);
            Assert.AreEqual("SELECT a FROM t WHERE a = 1",
                Rewrite("SELECT a FROM t WHERE a IN (1, 1) ", rewriter));
        }

        [TestMethod]
        public void Hash_EquivalentQueriesHaveSameHash()
        {
            string Hash(string sql, NormalizationLevel level) =>
                NormalizationLevels.CanonicalHash(SqlDialects.Sqlite.Parse(sql).Statements.First(), level);

            Assert.AreEqual(
                Hash("SELECT a FROM t WHERE a = 1 OR a = 2", NormalizationLevel.Semantic),
                Hash("SELECT a FROM t WHERE a IN (2, 1)", NormalizationLevel.Semantic));

            Assert.AreEqual(
                Hash("SELECT a FROM t WHERE x = 1", NormalizationLevel.Structural),
                Hash("SELECT a FROM t WHERE x = 99", NormalizationLevel.Structural));

            Assert.AreNotEqual(
                Hash("SELECT a FROM t WHERE x = 1", NormalizationLevel.Semantic),
                Hash("SELECT a FROM t WHERE x = 99", NormalizationLevel.Semantic));
        }

        [TestMethod]
        public void Levels_StructuralIgnoresProjectionOrder()
        {
            string Hash(string sql, NormalizationLevel level) =>
                NormalizationLevels.CanonicalHash(SqlDialects.Sqlite.Parse(sql).Statements.First(), level);

            Assert.AreEqual(
                Hash("SELECT a, b FROM t", NormalizationLevel.Structural),
                Hash("SELECT b, a FROM t", NormalizationLevel.Structural));
            Assert.AreNotEqual(
                Hash("SELECT a, b FROM t", NormalizationLevel.Syntactic),
                Hash("SELECT b, a FROM t", NormalizationLevel.Syntactic));
        }

        private sealed class IdentityRewriterForTest : SqlRewriter
        {
        }
    }
}
