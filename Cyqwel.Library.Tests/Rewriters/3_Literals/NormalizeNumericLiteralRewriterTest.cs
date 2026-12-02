using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeNumericLiteralRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NumericLiteral_TrailingZerosRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 1 AND b = 1.5",
                Rewrite("SELECT a FROM t WHERE a = 1.00 AND b = 1.50", new NormalizeNumericLiteralRewriter()));
        }
    }
}
