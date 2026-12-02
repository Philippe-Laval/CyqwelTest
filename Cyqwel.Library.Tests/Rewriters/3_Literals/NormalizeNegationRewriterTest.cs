using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeNegationRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Negation_DoubleMinus_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE b = a",
                Rewrite("SELECT a FROM t WHERE b = -(-a)", new NormalizeNegationRewriter()));
        }

        [TestMethod]
        public void Negation_NeutralOperations_AreRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE b = a",
                Rewrite("SELECT a FROM t WHERE b = a * 1 + 0", new NormalizeNegationRewriter()));
        }
    }
}
