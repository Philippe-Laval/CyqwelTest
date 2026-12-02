using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class NormalizeOrderByRewriterTest : BaseRewriterTest
    {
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
    }
}
