using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeStringQuotesRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeStringQuotes()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE name = 'bob'",
                Rewrite("SELECT * FROM t WHERE name = 'BoB'", new NormalizeStringQuotesRewriter()));
        }
    }
}
