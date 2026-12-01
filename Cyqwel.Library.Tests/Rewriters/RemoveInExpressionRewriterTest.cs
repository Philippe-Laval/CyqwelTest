using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Parlot.Fluent;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class RemoveInExpressionRewriterTest
    {
        private readonly SqlGenerationOptions _options;

        public RemoveInExpressionRewriterTest()
        {
            _options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true,
                FunctionNameCase = FunctionNameCase.Upper
            };
        }

        // Sample ID: 21
        // DbId: concert_singer
        // Question Id: 20
        // Question: How many concerts are there in year 2014 or 2015?
        // Gold Sql: SELECT count(*) FROM concert WHERE YEAR  = 2014 OR YEAR = 2015
        // Predicted Sql: SELECT COUNT(*) FROM concert WHERE Year IN ('2014', '2015');
        [TestMethod]
        public void Test_concert_singer_q10()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015)");
            SqlStatement? predictedQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(predictedQuery);

            var predictedSql = predictedQuery.ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(
                "SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015)",
                predictedSql);

            var rewriter = new RemoveInExpressionRewriter();
            var query2 = predictedQuery.Accept(rewriter);

            var transformedSql = query2.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual(
                "SELECT COUNT(*) FROM concert WHERE Year = 2014 OR Year = 2015",
                transformedSql);
        }


    }
}
