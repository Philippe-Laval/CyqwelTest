using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class NormalizeInListRewriterTest : BaseRewriterTest
    {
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
    }
}
