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
    public sealed class Step2RewritersTest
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
                    new("name", "varchar", IsNullable: true),
                    new("age", "integer", IsNullable: false),
                ],
                PrimaryKey: ["id"],
                Schema: "dbo"),
            new SqlTableSchema(
                "orders",
                [
                    new("order_id", "integer", IsPrimaryKey: true),
                    new("user_id", "integer", IsNullable: false, References: new SqlColumnReference("users", "id")),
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

        [TestMethod]
        public void InList_SortedAndDeduplicated()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IN (1, 2, 3)",
                Rewrite("SELECT a FROM t WHERE a IN (3, 1, 2, 1)", new NormalizeInListRewriter()));
        }

        [TestMethod]
        public void InList_SingleValue_BecomesEquality()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 1",
                Rewrite("SELECT a FROM t WHERE a IN (1, 1)", new NormalizeInListRewriter()));
        }

        [TestMethod]
        public void InList_Negated_SingleValue_BecomesInequality()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a <> 1",
                Rewrite("SELECT a FROM t WHERE a NOT IN (1)", new NormalizeInListRewriter()));
        }

        [TestMethod]
        public void OrToIn_GroupsEqualities()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IN (1, 2)",
                Rewrite("SELECT a FROM t WHERE a = 1 OR a = 2", new OrToInRewriter()));
        }

        [TestMethod]
        public void OrToIn_DifferentColumns_AreUnchanged()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 1 OR b = 2",
                Rewrite("SELECT a FROM t WHERE a = 1 OR b = 2", new OrToInRewriter()));
        }

        [TestMethod]
        public void OrToIn_KeepsOtherTerms()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IN (1, 2) OR b > 3",
                Rewrite("SELECT a FROM t WHERE a = 1 OR b > 3 OR a = 2", new OrToInRewriter()));
        }

        [TestMethod]
        public void IsNull_EqualsNull_BecomesIsNull()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IS NULL",
                Rewrite("SELECT a FROM t WHERE a = NULL", new NormalizeIsNullRewriter()));
        }

        [TestMethod]
        public void IsNull_NotEqualsNull_BecomesIsNotNull()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IS NOT NULL",
                Rewrite("SELECT a FROM t WHERE NULL <> a", new NormalizeIsNullRewriter()));
        }

        [TestMethod]
        public void IsNull_NotIsNull_BecomesIsNotNull()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IS NOT NULL",
                Rewrite("SELECT a FROM t WHERE NOT a IS NULL", new NormalizeIsNullRewriter()));
        }

        [TestMethod]
        public void IsNull_NonNullableColumn_IsFolded()
        {
            Assert.AreEqual(
                "SELECT id FROM users WHERE 0",
                Rewrite("SELECT id FROM users WHERE age IS NULL", new NormalizeIsNullRewriter(Resolver)));
        }

        [TestMethod]
        public void IsNull_NullableColumn_IsKept()
        {
            Assert.AreEqual("SELECT id FROM users WHERE name IS NULL",
                Rewrite("SELECT id FROM users WHERE name IS NULL", new NormalizeIsNullRewriter(Resolver)));
        }

        [TestMethod]
        public void IsNull_NonNullableColumn_WithoutSchema_IsKept()
        {
            Assert.AreEqual("SELECT id FROM users WHERE age IS NULL",
                Rewrite("SELECT id FROM users WHERE age IS NULL", new NormalizeIsNullRewriter()));
        }

        [TestMethod]
        public void IsNull_NonNullableColumn_UnderOuterJoin_IsKept()
        {
            var sql = "SELECT users.id FROM users LEFT JOIN orders ON users.id = orders.user_id WHERE orders.user_id IS NULL";
            Assert.AreEqual(
                "SELECT users.id FROM users LEFT JOIN orders ON users.id = orders.user_id WHERE orders.user_id IS NULL",
                Rewrite(sql, new NormalizeIsNullRewriter(Resolver)));
        }

        [TestMethod]
        public void TopLimit_TopBecomesLimit()
        {
            var statement = SqlDialects.TSql.Parse("SELECT TOP 5 a FROM t").Statements.First();
            var result = (SelectStatement)statement.Accept(new NormalizeTopLimitRewriter());
            Assert.IsNull(result.Top);
            Assert.IsNotNull(result.Limit);
        }

        [TestMethod]
        public void OrderBy_OrdinalIsReplaced()
        {
            Assert.AreEqual("SELECT a, b FROM t ORDER BY b",
                Rewrite("SELECT a, b FROM t ORDER BY 2", new NormalizeOrderByRewriter()));
        }

        [TestMethod]
        public void OrderBy_InSubquery_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IN (SELECT b FROM u)",
                Rewrite("SELECT a FROM t WHERE a IN (SELECT b FROM u ORDER BY b)", new NormalizeOrderByRewriter()));
        }

        [TestMethod]
        public void OrderBy_InSubqueryWithLimit_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IN (SELECT b FROM u ORDER BY b LIMIT 3)",
                Rewrite("SELECT a FROM t WHERE a IN (SELECT b FROM u ORDER BY b LIMIT 3)", new NormalizeOrderByRewriter()));
        }

        [TestMethod]
        public void OrderBy_TopLevel_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t ORDER BY a",
                Rewrite("SELECT a FROM t ORDER BY a", new NormalizeOrderByRewriter()));
        }

        [TestMethod]
        public void SchemaPrefix_IsRemoved()
        {
            Assert.AreEqual("SELECT users.id FROM users",
                Rewrite("SELECT dbo.users.id FROM dbo.users", new RemoveSchemaPrefixRewriter()));
        }

        [TestMethod]
        public void SchemaPrefix_WithSchema_OwnSchema_IsRemoved()
        {
            Assert.AreEqual("SELECT id FROM users",
                Rewrite("SELECT id FROM dbo.users", new RemoveSchemaPrefixRewriter(Resolver)));
        }

        [TestMethod]
        public void SchemaPrefix_WithSchema_OtherSchema_IsKept()
        {
            Assert.AreEqual("SELECT id FROM other.users",
                Rewrite("SELECT id FROM other.users", new RemoveSchemaPrefixRewriter(Resolver)));
        }

        [TestMethod]
        public void DateLiteral_IsUnified()
        {
            Assert.AreEqual("SELECT a FROM t WHERE d = '2014-01-05'",
                Rewrite("SELECT a FROM t WHERE d = '2014-1-5'", new NormalizeDateLiteralRewriter()));
        }

        [TestMethod]
        public void DateLiteral_InvalidDate_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t WHERE d = '2014-13-45'",
                Rewrite("SELECT a FROM t WHERE d = '2014-13-45'", new NormalizeDateLiteralRewriter()));
        }

        [TestMethod]
        public void DateLiteral_WithSchema_OnlyDateColumns()
        {
            Assert.AreEqual(
                "SELECT order_id FROM orders WHERE created = '2014-01-05' AND order_id = '2014-1-5'",
                Rewrite("SELECT order_id FROM orders WHERE created = '2014-1-5' AND order_id = '2014-1-5'", new NormalizeDateLiteralRewriter(Resolver)));
        }

        [TestMethod]
        public void NumericLiteral_TrailingZerosRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 1 AND b = 1.5",
                Rewrite("SELECT a FROM t WHERE a = 1.00 AND b = 1.50", new NormalizeNumericLiteralRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_Arithmetic()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 2",
                Rewrite("SELECT a FROM t WHERE a = 1 + 1", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_AndTrue_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a > 1",
                Rewrite("SELECT a FROM t WHERE a > 1 AND 1 = 1", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_OrFalse_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a > 1",
                Rewrite("SELECT a FROM t WHERE a > 1 OR 1 = 2", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_WhereTrue_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t",
                Rewrite("SELECT a FROM t WHERE 1 = 1", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_IntegerDivisionWithRemainder_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 1 / 2",
                Rewrite("SELECT a FROM t WHERE a = 1 / 2", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_NonNullableColumnEqualsItself_IsTrue()
        {
            Assert.AreEqual("SELECT id FROM users",
                Rewrite("SELECT id FROM users WHERE age = age", new ConstantFoldingRewriter(Resolver)));
        }

        [TestMethod]
        public void ConstantFolding_NullableColumnEqualsItself_IsKept()
        {
            Assert.AreEqual("SELECT id FROM users WHERE name = name",
                Rewrite("SELECT id FROM users WHERE name = name", new ConstantFoldingRewriter(Resolver)));
        }

        [TestMethod]
        public void OuterJoin_RightBecomesLeft()
        {
            Assert.AreEqual("SELECT a.x FROM b LEFT JOIN a ON a.x = b.x",
                Rewrite("SELECT a.x FROM a RIGHT JOIN b ON a.x = b.x", new OuterJoinNormalizationRewriter()));
        }

        [TestMethod]
        public void OuterJoin_NonNullableForeignKey_BecomesInner()
        {
            Assert.AreEqual(
                "SELECT orders.order_id FROM orders INNER JOIN users ON orders.user_id = users.id",
                Rewrite("SELECT orders.order_id FROM orders LEFT JOIN users ON orders.user_id = users.id", new OuterJoinNormalizationRewriter(Resolver)));
        }

        [TestMethod]
        public void OuterJoin_ParentToChild_StaysLeft()
        {
            Assert.AreEqual(
                "SELECT users.id FROM users LEFT JOIN orders ON orders.user_id = users.id",
                Rewrite("SELECT users.id FROM users LEFT JOIN orders ON orders.user_id = users.id", new OuterJoinNormalizationRewriter(Resolver)));
        }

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
