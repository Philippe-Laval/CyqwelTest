using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeBooleanLiteralsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeBooleanLiterals()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE a = 1 AND b = 1 AND c = 0",
                Rewrite("SELECT * FROM t WHERE a = TRUE AND b = 'true' AND c = 'False'", new NormalizeBooleanLiteralsRewriter()));
        }
    }
}
