using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public class BetweenToRangeRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void BetweenToRange()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE x >= 1 AND x <= 5",
                Rewrite("SELECT * FROM t WHERE x BETWEEN 1 AND 5", new BetweenToRangeRewriter()));
        }

        [TestMethod]
        public void NotBetweenToRange()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE x < 1 OR x > 5",
                Rewrite("SELECT * FROM t WHERE x NOT BETWEEN 1 AND 5", new BetweenToRangeRewriter()));
        }
    }
}
