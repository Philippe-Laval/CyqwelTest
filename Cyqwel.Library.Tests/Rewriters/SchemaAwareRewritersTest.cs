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
    public sealed class SchemaAwareRewritersTest
    {
        private readonly SqlGenerationOptions _options = new()
        {
            PrettyPrint = false,
            UppercaseKeywords = true,
            FunctionNameCase = FunctionNameCase.Upper
        };

        private static readonly SchemaResolver Resolver = new(new SqlSchemaCatalog(
            new SqlTableSchema(
                "users",
                [
                    new("id", "integer", IsPrimaryKey: true),
                    new("name", "varchar"),
                    new("email", "varchar", IsUnique: true),
                    new("age", "integer"),
                    new("active", "boolean"),
                    new("code", "varchar"),
                ],
                PrimaryKey: ["id"]),
            new SqlTableSchema(
                "orders",
                [
                    new("order_id", "integer", IsPrimaryKey: true),
                    new("user_id", "integer"),
                    new("total", "decimal"),
                    new("created", "date"),
                ],
                PrimaryKey: ["order_id"])));

        private string Rewrite(string sql, SqlRewriter rewriter)
        {
            var document = SqlDialects.Sqlite.Parse(sql);
            SqlStatement? statement = document.Statements.FirstOrDefault();
            Assert.IsNotNull(statement);
            return statement.Accept(rewriter).ToSql(SqlDialects.Sqlite, _options);
        }

        // QualifyColumnsRewriter

        [TestMethod]
        public void Qualify_Join_WithoutSchema_IsUnchanged()
        {
            Assert.AreEqual(
                "SELECT name, total FROM users INNER JOIN orders ON users.id = orders.user_id",
                Rewrite("SELECT name, total FROM users JOIN orders ON users.id = orders.user_id", new QualifyColumnsRewriter()));
        }

        [TestMethod]
        public void Qualify_Join_WithSchema_QualifiesEachColumnWithItsOwner()
        {
            Assert.AreEqual(
                "SELECT users.name, orders.total FROM users INNER JOIN orders ON users.id = orders.user_id",
                Rewrite("SELECT name, total FROM users JOIN orders ON users.id = orders.user_id", new QualifyColumnsRewriter(Resolver)));
        }

        [TestMethod]
        public void Qualify_Join_WithSchema_LeavesUnknownColumnsUnchanged()
        {
            Assert.AreEqual(
                "SELECT users.name, mystery FROM users INNER JOIN orders ON users.id = orders.user_id",
                Rewrite("SELECT name, mystery FROM users JOIN orders ON users.id = orders.user_id", new QualifyColumnsRewriter(Resolver)));
        }

        [TestMethod]
        public void Qualify_Join_WithDerivedTable_LeavesUnqualifiedColumnsUnchanged()
        {
            Assert.AreEqual(
                "SELECT name FROM users INNER JOIN (SELECT 1 AS x) AS d ON 1 = 1",
                Rewrite("SELECT name FROM users JOIN (SELECT 1 AS x) AS d ON 1 = 1", new QualifyColumnsRewriter(Resolver)));
        }

        // NormalizeLiteralTypesRewriter

        [TestMethod]
        public void LiteralTypes_NumericColumn_StringLiteralBecomesNumber()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE age = 30",
                Rewrite("SELECT name FROM users WHERE age = '30'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_StringColumn_NumericLiteralBecomesString()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = '2014'",
                Rewrite("SELECT name FROM users WHERE code = 2014", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_StringColumn_NumericStringIsKept()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = '2014'",
                Rewrite("SELECT name FROM users WHERE code = '2014'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_DateColumn_StringLiteralIsKept()
        {
            Assert.AreEqual(
                "SELECT total FROM orders WHERE created = '2014'",
                Rewrite("SELECT total FROM orders WHERE created = '2014'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_LiteralOnLeft_IsHandled()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE '2014' = code",
                Rewrite("SELECT name FROM users WHERE '2014' = code", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_UnknownColumn_FallsBackToDefaultBehavior()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE mystery = 2014",
                Rewrite("SELECT name FROM users WHERE mystery = '2014'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_WithoutSchema_StringBecomesNumber()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = 2014",
                Rewrite("SELECT name FROM users WHERE code = '2014'", new NormalizeLiteralTypesRewriter()));
        }

        // NormalizeBooleanLiteralsRewriter

        [TestMethod]
        public void BooleanLiterals_StringColumn_StringTrueIsKept()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = 'true'",
                Rewrite("SELECT name FROM users WHERE code = 'true'", new NormalizeBooleanLiteralsRewriter(Resolver)));
        }

        [TestMethod]
        public void BooleanLiterals_BooleanColumn_IsNormalized()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE active = 1",
                Rewrite("SELECT name FROM users WHERE active = TRUE", new NormalizeBooleanLiteralsRewriter(Resolver)));
        }

        [TestMethod]
        public void BooleanLiterals_WithoutSchema_StringTrueBecomesOne()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = 1",
                Rewrite("SELECT name FROM users WHERE code = 'true'", new NormalizeBooleanLiteralsRewriter()));
        }

        // RemoveRedundantDistinctRewriter

        [TestMethod]
        public void Distinct_PrimaryKeyProjected_IsRemoved()
        {
            Assert.AreEqual(
                "SELECT id, name FROM users",
                Rewrite("SELECT DISTINCT id, name FROM users", new RemoveRedundantDistinctRewriter(resolver: Resolver)));
        }

        [TestMethod]
        public void Distinct_UniqueColumnProjected_IsRemoved()
        {
            Assert.AreEqual(
                "SELECT email FROM users",
                Rewrite("SELECT DISTINCT email FROM users", new RemoveRedundantDistinctRewriter(resolver: Resolver)));
        }

        [TestMethod]
        public void Distinct_NoKeyProjected_IsKept()
        {
            Assert.AreEqual(
                "SELECT DISTINCT name FROM users",
                Rewrite("SELECT DISTINCT name FROM users", new RemoveRedundantDistinctRewriter(resolver: Resolver)));
        }

        [TestMethod]
        public void Distinct_PrimaryKeyWithJoin_IsKept()
        {
            Assert.AreEqual(
                "SELECT DISTINCT users.id FROM users INNER JOIN orders ON users.id = orders.user_id",
                Rewrite("SELECT DISTINCT users.id FROM users JOIN orders ON users.id = orders.user_id", new RemoveRedundantDistinctRewriter(resolver: Resolver)));
        }

        [TestMethod]
        public void Distinct_PrimaryKeyWithoutSchema_IsKept()
        {
            Assert.AreEqual(
                "SELECT DISTINCT id, name FROM users",
                Rewrite("SELECT DISTINCT id, name FROM users", new RemoveRedundantDistinctRewriter()));
        }

        // NormalizationPipeline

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
    }
}
