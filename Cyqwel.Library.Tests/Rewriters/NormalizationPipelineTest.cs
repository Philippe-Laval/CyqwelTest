using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;
using System.Security.Cryptography;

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

            var s1 = Normalize("SELECT a FROM t WHERE a = 1 OR a = 2 ORDER BY 1");
            var s2 = Normalize("SELECT a FROM t WHERE a IN (2, 1, 2) ORDER BY a");

            Assert.AreEqual(s1, s2);
        }

        [TestMethod]
        public void Pipeline_MakesEquivalentQueriesEqual()
        {
            var pipeline = NormalizationPipeline.Default();

            var gold = SqlDialects.Sqlite.Parse("SELECT count(*) FROM Concert AS T1 WHERE 2014 = T1.Year AND T1.Name = 'x' ORDER BY T1.Name ASC").Statements.First();
            var predicted = SqlDialects.Sqlite.Parse("SELECT COUNT(*) FROM concert WHERE concert.name = 'x' AND concert.year = 2014 ORDER BY concert.name").Statements.First();

            var s1 = pipeline.Normalize(gold).ToSql(SqlDialects.Sqlite, _options);
            var s2 = pipeline.Normalize(predicted).ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(s1, s2);
        }

        [TestMethod]
        public void Pipeline_WithSchema_QualifiesJoinColumns()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT name, total FROM users JOIN orders ON users.id = orders.user_id");
            var statement = document.Statements.First();
            var normalized = NormalizationPipeline.Default(schema: Resolver).Normalize(statement);

            var sql = normalized.ToSql(SqlDialects.Sqlite, _options);
            StringAssert.Contains(sql, "users.name");
            StringAssert.Contains(sql, "orders.total");
        }


        [TestMethod]
        public void Pipeline_ForSpiderParser_RemoveInExpression()
        {
            var pipeline = NormalizationPipeline.ForSpiderParser();

            var gold = SqlDialects.Sqlite.Parse("SELECT count(*) FROM concert WHERE Year  =  2014 OR Year  =  2015").Statements.First();
            var predicted = SqlDialects.Sqlite.Parse("SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015)").Statements.First();

            var s1 = pipeline.Normalize(gold).ToSql(SqlDialects.Sqlite, _options);
            var s2 = pipeline.Normalize(predicted).ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(s1, s2);
        }

        [TestMethod]
        public void Pipeline_ForSpiderParser_RemoveAliasInSelectItem()
        {
            var pipeline = NormalizationPipeline.ForSpiderParser();

            var gold = SqlDialects.Sqlite.Parse("SELECT Year FROM concert").Statements.First();
            var predicted = SqlDialects.Sqlite.Parse("SELECT Year as y FROM concert").Statements.First();

            var s1 = pipeline.Normalize(gold).ToSql(SqlDialects.Sqlite, _options);
            var s2 = pipeline.Normalize(predicted).ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(s1, s2);
        }

        [TestMethod]
        public void Pipeline_ForSpiderParser_RemoveJointVariant()
        {
            var pipeline = NormalizationPipeline.ForSpiderParser();

            // Spider parser uses only JOIN but not LEFT JOIN, so we need to normalize the predicted SQL to match the gold SQL
            var gold = SqlDialects.Sqlite.Parse("SELECT s.Name, count(c.concert_ID) FROM stadium AS s JOIN concert AS c ON c.Stadium_ID = s.Stadium_ID GROUP BY s.Stadium_ID").Statements.First();
            var predicted = SqlDialects.Sqlite.Parse("SELECT s.Name, count(c.concert_ID) FROM stadium AS s LEFT JOIN concert AS c ON c.Stadium_ID = s.Stadium_ID GROUP BY s.Stadium_ID").Statements.First();

            var s1 = pipeline.Normalize(gold).ToSql(SqlDialects.Sqlite, _options);
            var s2 = pipeline.Normalize(predicted).ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(s1, s2);
        }

    }
}
