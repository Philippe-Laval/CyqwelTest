using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeCastRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Cast_TypeAliasesAreUnified()
        {
            Assert.AreEqual(
                Rewrite("SELECT CAST(a AS INT) FROM t", new NormalizeCastRewriter()),
                Rewrite("SELECT CAST(a AS INTEGER) FROM t", new NormalizeCastRewriter()));
        }
    }
}
