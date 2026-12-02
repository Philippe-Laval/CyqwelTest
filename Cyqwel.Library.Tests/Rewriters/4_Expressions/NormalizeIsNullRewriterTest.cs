using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class NormalizeIsNullRewriterTest : BaseRewriterTest
    {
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
    }
}
