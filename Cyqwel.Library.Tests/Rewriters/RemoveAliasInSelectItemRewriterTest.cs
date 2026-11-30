using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Microsoft.Extensions.Options;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class RemoveAliasInSelectItemRewriterTest
    {
        private readonly SqlGenerationOptions _options;

        public RemoveAliasInSelectItemRewriterTest()
        {
            _options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true,
                FunctionNameCase = FunctionNameCase.Upper
            };
        }


        [TestMethod]
        public void TestAccept()
        {
            // SELECT u.id AS u_id, u.name AS u_name FROM users AS u WHERE u.active = 1
            var s1 = new SelectItem(Sql.Col("u.id"), new SqlIdentifier("u_id"));
            var s2 = new SelectItem(Sql.Col("u.name"), new SqlIdentifier("u_name"));
            SelectItem[] selectItems = new SelectItem[] { s1, s2 };

            var query = Sql.SelectItems(selectItems)
            .From("users", "u")
            .Where(Sql.Col("u.active").EqualTo(Sql.Lit(true)))
            .Build();

            Assert.AreEqual(
                "SELECT u.id AS u_id, u.name AS u_name FROM users AS u WHERE u.active = 1",
                query.ToSql(SqlDialects.Sqlite, _options));

            var rewriter = new RemoveAliasInSelectItemRewriter();
            var query2 = query.Accept(rewriter);

            Assert.AreEqual(
                "SELECT u.id, u.name FROM users AS u WHERE u.active = 1",
                query2.ToSql(SqlDialects.Sqlite, _options));
        }

        // DbId: concert_singer
        // Question Id: 10
        // Gold Sql: SELECT country ,  count(*) FROM singer GROUP BY country
        // Predicted Sql: SELECT Country, COUNT(*) AS singer_count FROM singer GROUP BY Country;
        [TestMethod]
        public void Test_concert_singer_q10()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT country ,  count(*) FROM singer GROUP BY country");
            SqlStatement? goldQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(goldQuery);

            var goldSql = goldQuery.ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(
                "SELECT country, COUNT(*) FROM singer GROUP BY country",
                goldSql);

            document = SqlDialects.Sqlite.Parse("SELECT Country, COUNT(*) AS singer_count FROM singer GROUP BY Country");
            SqlStatement? predictedQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(predictedQuery);

            var rewriter = new RemoveAliasInSelectItemRewriter();
            var query2 = predictedQuery.Accept(rewriter);

            var predictedSql = query2.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual(
                "SELECT country, COUNT(*) FROM singer GROUP BY country",
                predictedSql);
        }

        [TestMethod]
        public void Test_concert_singer_q20()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT count(*) FROM concert WHERE YEAR  =  2014 OR YEAR  =  2015");
            SqlStatement? goldQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(goldQuery);

            var goldSql = goldQuery.ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual(
                "SELECT COUNT(*) FROM concert WHERE YEAR = 2014 OR YEAR = 2015",
                goldSql);

            document = SqlDialects.Sqlite.Parse("SELECT COUNT(*) FROM concert WHERE Year IN ('2014', '2015');");
            SqlStatement? predictedQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(predictedQuery);

            /*
              Predicted SQL: SelectStatement { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, 
            QueryOptions = , ResultFormat = , Projections = Cyqwel.Ast.SelectItem[],
            From = NamedTable { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, 
            Name = TableName { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, 
            Parts = Cyqwel.Ast.SqlIdentifier[], IsVariable = False }, Alias = , Hints = , Sample =  }, 
            Where = InExpression { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, 
            Expression = ColumnExpression { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, 
            Parts = Cyqwel.Ast.SqlIdentifier[] }, Values = Cyqwel.Ast.SqlExpression[], Query = , IsNegated = False }, 
            GroupBy = , Having = , OrderBy = , Limit = , Offset = , IsDistinct = False, 
            CommonTableExpressions = , Top = , IsTopPercent = False, WithTies = False, 
            IsRecursive = False, Windows = , Qualify = , ConnectBy = , OrderSiblings = False, Into =  }
             */
            Console.WriteLine("Predicted SQL: " + predictedQuery);

            var predictedSql = predictedQuery.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual(
                "SELECT COUNT(*) FROM concert WHERE Year IN ('2014', '2015')",
                predictedSql);

        }

    }
}
