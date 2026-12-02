using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class NormalizeNotRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeNot_Comparison()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE a <> 1",
                Rewrite("SELECT * FROM t WHERE NOT (a = 1)", new NormalizeNotRewriter()));
        }

        [TestMethod]
        public void NormalizeNot_In()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE a NOT IN (1, 2)",
                Rewrite("SELECT * FROM t WHERE NOT (a IN (1, 2))", new NormalizeNotRewriter()));
        }

        [TestMethod]
        public void NormalizeNot_DeMorgan()
        {
            var a = Rewrite("SELECT * FROM t WHERE NOT (a = 1 AND b = 2)", new NormalizeNotRewriter());
            var b = Rewrite("SELECT * FROM t WHERE a <> 1 OR b <> 2", new NormalizeNotRewriter());
            Assert.AreEqual(b, a);
        }
    }
}
