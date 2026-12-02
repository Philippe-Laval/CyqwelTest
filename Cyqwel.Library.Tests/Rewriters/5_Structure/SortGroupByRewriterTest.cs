using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class SortGroupByRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void SortGroupBy()
        {
            var a = Rewrite("SELECT a, b, COUNT(*) FROM t GROUP BY b, a", new SortGroupByRewriter());
            var b = Rewrite("SELECT a, b, COUNT(*) FROM t GROUP BY a, b", new SortGroupByRewriter());
            Assert.AreEqual(b, a);
        }
    }
}
