using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class NormalizeCaseRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Case_ElseNull_IsRemoved()
        {
            Assert.AreEqual("SELECT CASE WHEN a > 1 THEN 2 END FROM t",
                Rewrite("SELECT CASE WHEN a > 1 THEN 2 ELSE NULL END FROM t", new NormalizeCaseRewriter()));
        }

        [TestMethod]
        public void Case_Iif_BecomesCase()
        {
            Assert.AreEqual("SELECT CASE WHEN a > 1 THEN 2 ELSE 3 END FROM t",
                Rewrite("SELECT IIF(a > 1, 2, 3) FROM t", new NormalizeCaseRewriter()));
        }
    }
}
