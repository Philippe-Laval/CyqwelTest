using Cyqwel;
using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Visitors;
using CyqwelTest.Rewriters;
using CyqwelTest.Visitors;
using Parlot.Fluent;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Text;
using System.Xml.Linq;

// Look at VisitorTest.cs in Cyqwel.Tests

namespace CyqwelTest
{
    public class VisitorTest
    {
        public void Test1()
        {
            // SELECT u.id, u.name FROM users AS u WHERE u.active = TRUE

            /* PrettyPrint = true, UppercaseKeywords = false
                select
                  u.id, u.name
                from users as u
                where u.active = 1
             */

            // select u.id, u.name from users as u where u.active = 1


            var s1 = new SelectItem(Sql.Col("u.id"), new SqlIdentifier("u_id"));
            var s2 = new SelectItem(Sql.Col("u.name"), new SqlIdentifier("u_name"));

            var query = Sql.Select("u.id", "u.name")
            .From("users", "u")
            .Where(Sql.Col("u.active").EqualTo(Sql.Lit(true)))
            .Build();

            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = false
            };
            Console.WriteLine("Query: " + query.ToSql(SqlDialects.Sqlite, options));


            foreach (var tableName in query.GetTableNames())
            {
                Console.WriteLine("Table: " + tableName);
            }

            foreach (var columnName in query.GetColumnNames())
            {
                Console.WriteLine("Column: " + columnName);
            }

            bool containsBinaryExpression = query.Contains<BinaryExpression>();
            IEnumerable<ColumnExpression> columnExpressions = query.FindAll<ColumnExpression>();
            foreach (var columnExpression in columnExpressions)
            {
                Console.WriteLine("Column Expression: " + columnExpression.ToSql());
            }

        }


        public void Test2()
        {
            // SELECT id, name FROM users
            //var query = Sql.Select("id", "name").From("users").Build();

            // SELECT u.id, u.name FROM users AS u WHERE u.active = TRUE
            var query = Sql.Select("u.id", "u.name")
           .From("users", "u")
           .Where(Sql.Col("u.active").EqualTo(Sql.Lit(true)))
           .Build();

            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true
            };
            Console.WriteLine("Query: " + query.ToSql(SqlDialects.Sqlite, options));

            var visitor = new ColumnCountingVisitor();
            query.Accept(visitor);

            Console.WriteLine("Number of columns: " + visitor.Count);

        }


        public void TestRewrite()
        {
            var query = Sql.Select("id").From("users").Build();

            var query2 = query.Accept(new IdentityRewriter());


            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true
            };
            Console.WriteLine("Query: " + query2.ToSql(SqlDialects.Sqlite, options));
        }

        public void TestRewrite2()
        {
            var source = Sql.Select("u.id").From("users", "u").Build();
            var rewritten = source
                .RenameTable("users", "accounts")
                .RenameColumn("id", "account_id")
                .AddWhere(Sql.Col("u.active").EqualTo(Sql.Lit(true)))
                .SetLimit(25);

            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true
            };
            Console.WriteLine("Query: " + rewritten.ToSql(SqlDialects.Sqlite, options));
        }


        public void Test3()
        {
            // select u.id as u_id, u.name as u_name from users as u where u.active = 1
            var s1 = new SelectItem(Sql.Col("u.id"), new SqlIdentifier("u_id"));
            var s2 = new SelectItem(Sql.Col("u.name"), new SqlIdentifier("u_name"));
            SelectItem[] selectItems = new SelectItem[] { s1, s2 };

            var query = Sql.SelectItems(selectItems)
            .From("users", "u")
            .Where(Sql.Col("u.active").EqualTo(Sql.Lit(true)))
            .Build();

            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = false
            };
            Console.WriteLine("Query: " + query.ToSql(SqlDialects.Sqlite, options));


            var rewriter = new RemoveAliasInSelectItemRewriter();
            var query2 = query.Accept(rewriter);

            Console.WriteLine("Query: " + query2.ToSql(SqlDialects.Sqlite, options));
        }

        public void Test4()
        {
            // select count(*) from users as u where u.active = 1
            var s1 = new SelectItem(new FunctionCallExpression("COUNT", new StarExpression()));

            SelectItem[] selectItems = new SelectItem[] { s1 };

            var query = Sql.SelectItems(selectItems)
            .From("users", "u")
            .Where(Sql.Col("u.active").EqualTo(Sql.Lit(true)))
            .Build();

            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = false,
                FunctionNameCase = FunctionNameCase.Lower
            };
            Console.WriteLine("Query: " + query.ToSql(SqlDialects.Sqlite, options));
        }



        public void Test5()
        {
            SqlDocument sqlDocument = CreateCompleteDocument();

            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = false
            };

            IReadOnlyList<SqlStatement> statements = sqlDocument.Statements;
            foreach (var statement in statements)
            {
                Console.WriteLine("Statement: " + statement.ToSql(SqlDialects.Sqlite, options));
            }
        }


        public SqlDocument CreateCompleteDocument()
        {
            var subquery = SimpleSelect("subquery_source");
            var cteQuery = SimpleSelect("cte_source");
            var derivedQuery = SimpleSelect("derived_source");
            var caseExpression = new CaseExpression(
                new ColumnExpression("status"),
                [
                    new WhenClause(
                    new BetweenExpression(
                        new ColumnExpression("score"),
                        new LiteralExpression(1),
                        new LiteralExpression(10)),
                    new CastExpression(
                        new LiteralExpression("matched"),
                        new SqlDataType("VARCHAR", 20))),
                ],
                new FunctionCallExpression(
                    new SqlIdentifier("COALESCE"),
                    [
                        new ParameterExpression("fallback", DefaultValue: new LiteralExpression("unknown")),
                    new StarExpression([new SqlIdentifier("source")]),
                    ]));

            var select = new SelectStatement(
                [
                    new SelectItem(caseExpression, new SqlIdentifier("category")),
                new SelectItem(new SubqueryExpression(subquery)),
                new SelectItem(new ExistsExpression(subquery)),
                new SelectItem(new ParenthesizedExpression(new ColumnExpression("grouped"))),
                new SelectItem(new WindowExpression(
                    new FunctionCallExpression("ROW_NUMBER"),
                    [new ColumnExpression("region")],
                    [new OrderByItem(new ColumnExpression("created_at"))])),
                new SelectItem(new UnaryExpression(
                    UnaryOperator.Not,
                    new IsNullExpression(new ColumnExpression("deleted_at")))),
                new SelectItem(new InExpression(
                    new ColumnExpression("state"),
                    [new LiteralExpression("active"), new LiteralExpression("pending")])),
                new SelectItem(new InExpression(new ColumnExpression("owner_id"), subquery)),
            ],
                new JoinTable(
                    new NamedTable(new TableName("users"), new SqlIdentifier("u")),
                    new DerivedTable(derivedQuery, new SqlIdentifier("d")),
                    JoinKind.Left,
                    new BinaryExpression(
                        new ColumnExpression("u.id"),
                        BinaryOperator.Equal,
                        new ColumnExpression("d.user_id"))),
                new BinaryExpression(
                    new ColumnExpression("u.enabled"),
                    BinaryOperator.Equal,
                    new LiteralExpression(true)),
                [new ColumnExpression("u.id")],
                new BinaryExpression(
                    new FunctionCallExpression("COUNT", new StarExpression()),
                    BinaryOperator.GreaterThan,
                    new LiteralExpression(0)),
                [new OrderByItem(new ColumnExpression("u.id"), OrderDirection.Descending, NullOrder.Last)],
                new LiteralExpression(10),
                new LiteralExpression(2),
                true,
                [
                    new CommonTableExpression(
                    new SqlIdentifier("recent"),
                    cteQuery,
                    [new SqlIdentifier("id")]),
                ],
                new LiteralExpression(5));

            var set = new SetOperationStatement(
                SimpleSelect("current"),
                SetOperator.Union,
                SimpleSelect("archive"),
                true,
                [new OrderByItem(new ColumnExpression("id"))],
                new LiteralExpression(20),
                new LiteralExpression(4));

            var insert = new InsertStatement(
                new TableName("target"),
                [new SqlIdentifier("id"), new SqlIdentifier("name")],
                [[new LiteralExpression(1), new LiteralExpression("Ada")]],
                SimpleSelect("insert_source"),
                [new ColumnExpression("id")]);

            var update = new UpdateStatement(
                new NamedTable("target", "t"),
                [new Assignment(new ColumnExpression("name"), new LiteralExpression("Grace"))],
                new BinaryExpression(
                    new ColumnExpression("id"),
                    BinaryOperator.Equal,
                    new ParameterExpression("id")),
                [new ColumnExpression("id")]);

            var delete = new DeleteStatement(
                new NamedTable("target"),
                new IsNullExpression(new ColumnExpression("deleted_at"), true),
                [new ColumnExpression("id")]);

            return new SqlDocument(
                select,
                set,
                new ExplainStatement(SimpleSelect("explain_source")),
                insert,
                update,
                delete);
        }

        public SelectStatement SimpleSelect(string table) =>
            new(
                [new SelectItem(new ColumnExpression("id"))],
                new NamedTable(table));




    }
}
