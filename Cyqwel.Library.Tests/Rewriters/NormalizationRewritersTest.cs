using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class NormalizationRewritersTest : BaseRewriterTest
    {      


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
