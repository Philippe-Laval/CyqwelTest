using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class OuterJoinNormalizationRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void OuterJoin_LeftOuterJoin_IsLeftJoin()
        {
            Assert.AreEqual(
                Rewrite("SELECT a.x FROM a LEFT JOIN b ON a.x = b.x", new OuterJoinNormalizationRewriter()),
                Rewrite("SELECT a.x FROM a LEFT OUTER JOIN b ON a.x = b.x", new OuterJoinNormalizationRewriter()));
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
    }
}
