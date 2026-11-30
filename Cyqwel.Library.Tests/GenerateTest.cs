using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests
{
    [TestClass]
    public sealed class GenerateTest
    {
        private readonly SqlGenerationOptions _options;

        public GenerateTest()
        {
            _options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true,
                FunctionNameCase = FunctionNameCase.Upper
            };
        }

        // Look at Sql.cs 
        [TestMethod]
        public void Test1()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT count(*) FROM concert WHERE YEAR  =  2014 OR YEAR  =  2015");
            SqlStatement? goldQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(goldQuery);

            var goldSql = goldQuery.ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(
                "SELECT COUNT(*) FROM concert WHERE YEAR = 2014 OR YEAR = 2015",
                goldSql);

            var query = Sql.Select(Sql.CountStar())
           .From("concert")
           .Where(Sql.Col("YEAR").EqualTo(Sql.Lit(2014))
                    .Or(
                  Sql.Col("YEAR").EqualTo(Sql.Lit(2015))
                  ))
           .Build();

            var sql = query.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual(
               "SELECT COUNT(*) FROM concert WHERE YEAR = 2014 OR YEAR = 2015",
               sql);


            //IReadOnlyList<SqlExpression> args = new List<SqlExpression> { new StarExpression([new SqlIdentifier("*")]) };
            IReadOnlyList<SqlExpression> args = new List<SqlExpression> { new StarExpression() };
            var s0 = new FunctionCallExpression(new SqlIdentifier("COUNT"), args);
            var s1 = new ColumnExpression("YEAR").EqualTo(new LiteralExpression(2014));
            var s2 = new ColumnExpression("YEAR").EqualTo(new LiteralExpression(2015));
            var binaryExpression = new BinaryExpression(s1, BinaryOperator.Or, s2);

            query = Sql.Select(s0)
          .From("concert")
          .Where(binaryExpression)
          .Build();

            sql = query.ToSql(SqlDialects.Sqlite, _options);
        }

    }
}
