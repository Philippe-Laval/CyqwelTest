using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class RemoveRedundantDistinctRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void RemoveRedundantDistinct_GroupBy()
        {
            Assert.AreEqual(
                "SELECT a FROM t GROUP BY a",
                Rewrite("SELECT DISTINCT a FROM t GROUP BY a", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void RemoveRedundantDistinct_Union()
        {
            Assert.AreEqual(
                "SELECT a FROM t UNION SELECT a FROM u",
                Rewrite("SELECT DISTINCT a FROM t UNION SELECT DISTINCT a FROM u", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void RemoveRedundantDistinct_KeepsNeededDistinct()
        {
            Assert.AreEqual(
                "SELECT DISTINCT a FROM t",
                Rewrite("SELECT DISTINCT a FROM t", new RemoveRedundantDistinctRewriter()));
        }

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
    }
}
