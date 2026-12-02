using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public class BaseRewriterTest
    {
        protected readonly SqlGenerationOptions _options = new()
        {
            PrettyPrint = false,
            UppercaseKeywords = true,
            FunctionNameCase = FunctionNameCase.Upper
        };

        protected static readonly SchemaResolver Resolver = new(new SqlSchemaCatalog(
            new SqlTableSchema(
                "users",
                [
                    new("id", "integer", IsPrimaryKey: true),
                    new("name", "varchar", IsNullable: true),
                    new("email", "varchar", IsUnique: true),
                    new("age", "integer", IsNullable: false),
                    new("active", "boolean"),
                    new("code", "varchar"),
                ],
                PrimaryKey: ["id"],
                Schema: "dbo"),
            new SqlTableSchema(
                "orders",
                [
                    new("order_id", "integer", IsPrimaryKey: true),
                    new("user_id", "integer", IsNullable: false, References: new SqlColumnReference("users", "id")),
                    new("total", "decimal"),
                    new("created", "date"),
                ],
                PrimaryKey: ["order_id"])));

        //protected string Rewrite(string sql, SqlRewriter rewriter)
        //{
        //    var document = SqlDialects.Sqlite.Parse(sql);
        //    SqlStatement? statement = document.Statements.FirstOrDefault();
        //    Assert.IsNotNull(statement);
        //    return statement.Accept(rewriter).ToSql(SqlDialects.Sqlite, _options);
        //}

        protected string Rewrite(string sql, SqlRewriter rewriter, SqlDialect? dialect = null)
        {
            dialect ??= SqlDialects.Sqlite;
            var document = dialect.Parse(sql);
            SqlStatement? statement = document.Statements.FirstOrDefault();
            Assert.IsNotNull(statement);
            return statement.Accept(rewriter).ToSql(dialect, _options);
        }
    }
}
