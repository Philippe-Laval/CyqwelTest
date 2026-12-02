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
