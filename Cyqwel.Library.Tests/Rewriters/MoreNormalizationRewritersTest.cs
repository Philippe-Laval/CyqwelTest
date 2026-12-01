using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class MoreNormalizationRewritersTest
    {
        private readonly SqlGenerationOptions _options = new()
        {
            PrettyPrint = false,
            UppercaseKeywords = true,
            FunctionNameCase = FunctionNameCase.Upper
        };

        private string Rewrite(string sql, SqlRewriter rewriter)
        {
            var document = SqlDialects.Sqlite.Parse(sql);
            SqlStatement? statement = document.Statements.FirstOrDefault();
            Assert.IsNotNull(statement);
            return statement.Accept(rewriter).ToSql(SqlDialects.Sqlite, _options);
        }

        [TestMethod]
        public void QualifyColumns()
        {
            Assert.AreEqual(
                "SELECT concert.name FROM concert WHERE concert.year = 2014",
                Rewrite("SELECT name FROM concert WHERE year = 2014", new QualifyColumnsRewriter()));
        }

        [TestMethod]
        public void QualifyColumns_Join_Unchanged()
        {
            const string sql = "SELECT a.id FROM a JOIN b ON a.id = b.id";
            Assert.AreEqual(Rewrite(sql, new LowercaseIdentifiersRewriter()), Rewrite(sql, new QualifyColumnsRewriter()));
        }

        [TestMethod]
        public void UnqualifyColumns()
        {
            Assert.AreEqual(
                "SELECT name FROM concert WHERE year = 2014",
                Rewrite("SELECT concert.name FROM concert WHERE concert.year = 2014", new UnqualifyColumnsRewriter()));
        }

        [TestMethod]
        public void FlattenAndOr()
        {
            var nested = new FlattenAndOrRewriter();
            var a = Rewrite("SELECT * FROM t WHERE a = 1 AND (b = 2 AND c = 3)", nested);
            var b = Rewrite("SELECT * FROM t WHERE a = 1 AND b = 2 AND c = 3", nested);
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void NormalizeNot_Comparison()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE a <> 1",
                Rewrite("SELECT * FROM t WHERE NOT (a = 1)", new NormalizeNotRewriter()));
        }

        [TestMethod]
        public void NormalizeNot_In()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE a NOT IN (1, 2)",
                Rewrite("SELECT * FROM t WHERE NOT (a IN (1, 2))", new NormalizeNotRewriter()));
        }

        [TestMethod]
        public void NormalizeNot_DeMorgan()
        {
            var a = Rewrite("SELECT * FROM t WHERE NOT (a = 1 AND b = 2)", new NormalizeNotRewriter());
            var b = Rewrite("SELECT * FROM t WHERE a <> 1 OR b <> 2", new NormalizeNotRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void BetweenToRange()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE x >= 1 AND x <= 5",
                Rewrite("SELECT * FROM t WHERE x BETWEEN 1 AND 5", new BetweenToRangeRewriter()));
        }

        [TestMethod]
        public void NotBetweenToRange()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE x < 1 OR x > 5",
                Rewrite("SELECT * FROM t WHERE x NOT BETWEEN 1 AND 5", new BetweenToRangeRewriter()));
        }

        [TestMethod]
        public void RemoveRedundantParentheses()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE x = 1",
                Rewrite("SELECT * FROM t WHERE (x) = (1)", new RemoveRedundantParenthesesRewriter()));
        }

        [TestMethod]
        public void NormalizeLiteralTypes()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE year IN (2014, 2015) AND name = 'bob'",
                Rewrite("SELECT * FROM t WHERE year IN ('2014', '2015') AND name = 'bob'", new NormalizeLiteralTypesRewriter()));
        }

        [TestMethod]
        public void NormalizeStringQuotes()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE name = 'bob'",
                Rewrite("SELECT * FROM t WHERE name = 'BoB'", new NormalizeStringQuotesRewriter()));
        }

        [TestMethod]
        public void NormalizeFunctions_CountOne()
        {
            Assert.AreEqual(
                "SELECT COUNT(*) FROM t",
                Rewrite("SELECT count(1) FROM t", new NormalizeFunctionsRewriter()));
        }

        [TestMethod]
        public void NormalizeFunctions_IfNull()
        {
            Assert.AreEqual(
                "SELECT COALESCE(a, 0) FROM t",
                Rewrite("SELECT IFNULL(a, 0) FROM t", new NormalizeFunctionsRewriter()));
        }

        [TestMethod]
        public void NormalizeBooleanLiterals()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE a = 1 AND b = 1 AND c = 0",
                Rewrite("SELECT * FROM t WHERE a = TRUE AND b = 'true' AND c = 'False'", new NormalizeBooleanLiteralsRewriter()));
        }

        [TestMethod]
        public void SortProjections()
        {
            var a = Rewrite("SELECT b, a FROM t", new SortProjectionsRewriter());
            var b = Rewrite("SELECT a, b FROM t", new SortProjectionsRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void SortGroupBy()
        {
            var a = Rewrite("SELECT a, b, COUNT(*) FROM t GROUP BY b, a", new SortGroupByRewriter());
            var b = Rewrite("SELECT a, b, COUNT(*) FROM t GROUP BY a, b", new SortGroupByRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void RemoveRedundantDistinct_GroupBy()
        {
            Assert.AreEqual(
                "SELECT a FROM t GROUP BY a",
                Rewrite("SELECT DISTINCT a FROM t GROUP BY a", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void RemoveRedundantDistinct_Union()
        {
            Assert.AreEqual(
                "SELECT a FROM t UNION SELECT a FROM u",
                Rewrite("SELECT DISTINCT a FROM t UNION SELECT DISTINCT a FROM u", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void RemoveRedundantDistinct_KeepsNeededDistinct()
        {
            Assert.AreEqual(
                "SELECT DISTINCT a FROM t",
                Rewrite("SELECT DISTINCT a FROM t", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void NormalizeJoin_CommaToJoin()
        {
            var a = Rewrite("SELECT * FROM a, b WHERE a.x = b.x AND a.y = 1", new NormalizeJoinRewriter());
            var b = Rewrite("SELECT * FROM a JOIN b ON a.x = b.x WHERE a.y = 1", new NormalizeJoinRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void NormalizeJoin_InnerJoinEqualsJoin()
        {
            var a = Rewrite("SELECT * FROM a INNER JOIN b ON a.x = b.x", new NormalizeJoinRewriter());
            var b = Rewrite("SELECT * FROM a JOIN b ON a.x = b.x", new NormalizeJoinRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void RemoveLimitOffsetZero()
        {
            Assert.AreEqual(
                "SELECT * FROM t LIMIT 5",
                Rewrite("SELECT * FROM t LIMIT 5 OFFSET 0", new RemoveLimitOffsetZeroRewriter()));
        }
    }
}
