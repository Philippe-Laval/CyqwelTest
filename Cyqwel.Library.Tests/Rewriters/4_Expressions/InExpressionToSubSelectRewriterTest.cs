using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public class InExpressionToSubSelectRewriterTest
    {
        private readonly SqlGenerationOptions _options;

        public InExpressionToSubSelectRewriterTest()
        {
            _options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true,
                FunctionNameCase = FunctionNameCase.Upper
            };
        }

        [TestMethod]
        public void Test_concert_singer_q20_in_select()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015)");
            SqlStatement? predictedQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(predictedQuery);

            var rewriter = new InExpressionToSubSelectRewriter();
            var query2 = predictedQuery.Accept(rewriter);

            var transformedSql = query2.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual("SELECT COUNT(*) FROM concert WHERE Year IN (SELECT 2014 UNION SELECT 2015)", transformedSql);
        }
    }
}
