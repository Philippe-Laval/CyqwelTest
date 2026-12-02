using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class FixedPointRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void FixedPoint_StopsWhenStable()
        {
            var rewriter = new FixedPointRewriter([new NormalizeNegationRewriter(), new NormalizeInListRewriter()]);
            Assert.AreEqual("SELECT a FROM t WHERE a = 1",
                Rewrite("SELECT a FROM t WHERE a IN (1, 1) ", rewriter));
        }
    }
}
