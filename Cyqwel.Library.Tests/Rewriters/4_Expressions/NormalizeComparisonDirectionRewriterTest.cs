using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class NormalizeComparisonDirectionRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeComparisonDirection()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE year = 2014 AND x > 5",
                Rewrite("SELECT * FROM t WHERE 2014 = year AND 5 < x", new NormalizeComparisonDirectionRewriter()));
        }
    }
}
