using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeLiteralTypesRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeLiteralTypes()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE year IN (2014, 2015) AND name = 'bob'",
                Rewrite("SELECT * FROM t WHERE year IN ('2014', '2015') AND name = 'bob'", new NormalizeLiteralTypesRewriter()));
        }
    }
}
