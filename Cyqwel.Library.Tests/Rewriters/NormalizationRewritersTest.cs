using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class NormalizationRewritersTest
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
        public void LowercaseIdentifiers()
        {
            Assert.AreEqual(
                "SELECT name FROM concert WHERE year = 2014",
                Rewrite("SELECT Name FROM Concert WHERE YEAR = 2014", new LowercaseIdentifiersRewriter()));
        }

        [TestMethod]
        public void RemoveTableAlias()
        {
            Assert.AreEqual(
                "SELECT concert.name FROM concert WHERE concert.year = 2014",
                Rewrite("SELECT T1.name FROM concert AS T1 WHERE T1.year = 2014", new RemoveTableAliasRewriter()));
        }

        [TestMethod]
        public void RemoveTableAlias_SelfJoin_KeepsAliases()
        {
            const string sql = "SELECT a.id FROM concert AS a JOIN concert AS b ON a.id = b.id";
            var expected = Rewrite(sql, new LowercaseIdentifiersRewriter());
            Assert.AreEqual(expected, Rewrite(sql, new RemoveTableAliasRewriter()));
        }

        [TestMethod]
        public void SortCommutativeOperands()
        {
            var a = Rewrite("SELECT * FROM t WHERE b = 2 AND a = 1 AND c = 3", new SortCommutativeOperandsRewriter());
            var b = Rewrite("SELECT * FROM t WHERE c = 3 AND b = 2 AND a = 1", new SortCommutativeOperandsRewriter());
            Assert.AreEqual(a, b);
        }

        [TestMethod]
        public void NormalizeComparisonDirection()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE year = 2014 AND x > 5",
                Rewrite("SELECT * FROM t WHERE 2014 = year AND 5 < x", new NormalizeComparisonDirectionRewriter()));
        }

        [TestMethod]
        public void RemoveDefaultOrderDirection()
        {
            var a = Rewrite("SELECT * FROM t ORDER BY id ASC", new RemoveDefaultOrderDirectionRewriter());
            var b = Rewrite("SELECT * FROM t ORDER BY id", new RemoveDefaultOrderDirectionRewriter());
            Assert.AreEqual(b, a);
            Assert.DoesNotContain("ASC", a);
        }

        [TestMethod]
        public void Pipeline_MakesEquivalentQueriesEqual()
        {
            var pipeline = NormalizationPipeline.Default();

            var gold = SqlDialects.Sqlite.Parse("SELECT count(*) FROM Concert AS T1 WHERE 2014 = T1.Year AND T1.Name = 'x' ORDER BY T1.Name ASC").Statements.First();
            var predicted = SqlDialects.Sqlite.Parse("SELECT COUNT(*) FROM concert WHERE concert.name = 'x' AND concert.year = 2014 ORDER BY concert.name").Statements.First();

            Assert.AreEqual(
                pipeline.Normalize(gold).ToSql(SqlDialects.Sqlite, _options),
                pipeline.Normalize(predicted).ToSql(SqlDialects.Sqlite, _options));
        }
    }
}
