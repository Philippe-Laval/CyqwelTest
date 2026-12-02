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
    public sealed class NormalizationPipelineTest : BaseRewriterTest
    {
        [TestMethod]
        public void Pipeline_EquivalentQueriesWithNewRewriters_AreEqual()
        {
            var pipeline = NormalizationPipeline.Default();

            string Normalize(string sql) =>
                pipeline.Normalize(SqlDialects.Sqlite.Parse(sql).Statements.First()).ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(
                Normalize("SELECT a FROM t WHERE a = 1 OR a = 2 ORDER BY 1"),
                Normalize("SELECT a FROM t WHERE a IN (2, 1, 2) ORDER BY a"));
        }
    }
}
