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

        [TestMethod]
        public void Test1()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT count(*) FROM concert WHERE YEAR  =  2014 OR YEAR  =  2015");
            SqlStatement? goldQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(goldQuery);

            var goldSql = goldQuery.ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual("SELECT COUNT(*) FROM concert WHERE YEAR = 2014 OR YEAR = 2015", goldSql);

            // Build query using fluent buider (see Sql.cs)
            var query = Sql.Select(Sql.CountStar())
           .From("concert")
           .Where(Sql.Col("YEAR").EqualTo(Sql.Lit(2014))
                    .Or(
                  Sql.Col("YEAR").EqualTo(Sql.Lit(2015))
                  ))
           .Build();

            var sql = query.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual("SELECT COUNT(*) FROM concert WHERE YEAR = 2014 OR YEAR = 2015", sql);

            // Build query using AST directly

            //IReadOnlyList<SqlExpression> args = new List<SqlExpression> { new StarExpression([new SqlIdentifier("*")]) };
            IReadOnlyList<SqlExpression> args = new List<SqlExpression> { new StarExpression() };
            var s0 = new FunctionCallExpression(new SqlIdentifier("COUNT"), args);
            var s1 = new ColumnExpression("YEAR").EqualTo(new LiteralExpression(2014));
            var s2 = new ColumnExpression("YEAR").EqualTo(new LiteralExpression(2015));
            var whereExpression = new BinaryExpression(s1, BinaryOperator.Or, s2);

            var selectItem = new SelectItem(s0);
            var projections = new List<SelectItem> { selectItem };
            var from = new NamedTable("concert", null);

            SelectStatement selectStatement = new SelectStatement(
                projections,
                from,
                whereExpression
            );

            // Marche aussi
            //  query = Sql.Select(s0)
            //.From("concert")
            //.Where(whereExpression)
            //.Build();
            //
            // sql = query.ToSql(SqlDialects.Sqlite, _options);

            sql = selectStatement.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual("SELECT COUNT(*) FROM concert WHERE YEAR = 2014 OR YEAR = 2015", sql);
        }

        // 

        [TestMethod]
        public void Test2()
        {
            var document = SqlDialects.Sqlite.Parse("SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015);");
            SqlStatement? goldQuery = document.Statements.FirstOrDefault();
            Assert.IsNotNull(goldQuery);

            Console.WriteLine(goldQuery);

            // We can see the usage of a InExpression in the AST representation of the query.
            // The WHERE clause uses an IN operator to check if the Year column matches any of the specified values ('2014' or '2015').
            // This is represented in the AST as an InExpression node, which contains the column expression and a list of literal expressions for the values.

            // We can see the usage of a NamedTable

            /*
              SelectStatement { 
                Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, 
                QueryOptions = , ResultFormat = , 
                Projections = Cyqwel.Ast.SelectItem[], 
                From = NamedTable { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, Name = TableName { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, 
                Parts = Cyqwel.Ast.SqlIdentifier[], IsVariable = False }, 
                Alias = , 
                Hints = ,
                Sample =  },
                Where = InExpression { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, Expression = ColumnExpression { Span = SqlTextSpan { Start = -1, Length = 0, IsEmpty = True }, Parts = Cyqwel.Ast.SqlIdentifier[] }, Values = Cyqwel.Ast.SqlExpression[], Query = , IsNegated = False },
                GroupBy = ,
                Having = , 
                OrderBy = , 
                Limit = , 
                Offset = , 
                IsDistinct = False, 
                CommonTableExpressions = , Top = , IsTopPercent = False, WithTies = False, IsRecursive = False, Windows = , Qualify = , ConnectBy = , OrderSiblings = False, Into =  
                }
             */


            var goldSql = goldQuery.ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual("SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015)", goldSql);

            // Build query using fluent buider (see Sql.cs)

            var predicate = new InExpression(
                new ColumnExpression("Year"),
                new List<SqlExpression>
                {
                    new LiteralExpression(2014),
                    new LiteralExpression(2015)
                },
                null, false
            );

            var query = Sql.Select(Sql.CountStar())
           .From("concert")
           .Where(predicate)
           .Build();

            var sql = query.ToSql(SqlDialects.Sqlite, _options);

            Assert.AreEqual("SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015)", sql);

            // Build query using AST directly

            IReadOnlyList<SqlExpression> args = new List<SqlExpression> { new StarExpression() };
            var s0 = new FunctionCallExpression(new SqlIdentifier("COUNT"), args);
            var whereExpression = new InExpression(
                new ColumnExpression("Year"),
                new List<SqlExpression>
                {
                    new LiteralExpression(2014),
                    new LiteralExpression(2015)
                },
                null, false
            );

            var selectItem = new SelectItem(s0);
            var projections = new List<SelectItem> { selectItem };
            var from = new NamedTable("concert", null);

            SelectStatement selectStatement = new SelectStatement(
                projections,
                from,
                whereExpression
            );

            sql = selectStatement.ToSql(SqlDialects.Sqlite, _options);
            Assert.AreEqual("SELECT COUNT(*) FROM concert WHERE Year IN (2014, 2015)", sql);
        }

    }
}
