using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class SortProjectionsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void SortProjections()
        {
            var a = Rewrite("SELECT b, a FROM t", new SortProjectionsRewriter());
            var b = Rewrite("SELECT a, b FROM t", new SortProjectionsRewriter());
            Assert.AreEqual(b, a);
        }
    }
}
