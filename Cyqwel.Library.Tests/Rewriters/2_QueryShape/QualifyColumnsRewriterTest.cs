using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._2_QueryShape
{
    [TestClass]
    public sealed class QualifyColumnsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void QualifyColumns()
        {
            Assert.AreEqual(
                "SELECT concert.name FROM concert WHERE concert.year = 2014",
                Rewrite("SELECT name FROM concert WHERE year = 2014", new QualifyColumnsRewriter()));
        }

        [TestMethod]
        public void QualifyColumns_Join_Unchanged()
        {
            const string sql = "SELECT a.id FROM a JOIN b ON a.id = b.id";
            Assert.AreEqual(Rewrite(sql, new LowercaseIdentifiersRewriter()), Rewrite(sql, new QualifyColumnsRewriter()));
        }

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
    }
}
