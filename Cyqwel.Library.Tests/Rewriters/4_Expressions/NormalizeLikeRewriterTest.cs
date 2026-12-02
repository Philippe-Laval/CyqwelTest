using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class NormalizeLikeRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Like_WithoutWildcard_BecomesEquality()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 'abc'",
                Rewrite("SELECT a FROM t WHERE a LIKE 'abc'", new NormalizeLikeRewriter()));
        }

        [TestMethod]
        public void Like_WithWildcard_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a LIKE 'ab%'",
                Rewrite("SELECT a FROM t WHERE a LIKE 'ab%'", new NormalizeLikeRewriter()));
        }

        [TestMethod]
        public void Like_NotLike_BecomesInequality()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a <> 'abc'",
                Rewrite("SELECT a FROM t WHERE a NOT LIKE 'abc'", new NormalizeLikeRewriter()));
        }
    }
}
