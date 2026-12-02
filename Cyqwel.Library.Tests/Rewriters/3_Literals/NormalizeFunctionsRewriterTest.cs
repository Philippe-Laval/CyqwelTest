using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeFunctionsRewriterTest : BaseRewriterTest
    {

        [TestMethod]
        public void NormalizeFunctions_CountOne()
        {
            Assert.AreEqual(
                "SELECT COUNT(*) FROM t",
                Rewrite("SELECT count(1) FROM t", new NormalizeFunctionsRewriter()));
        }

        [TestMethod]
        public void NormalizeFunctions_IfNull()
        {
            Assert.AreEqual(
                "SELECT COALESCE(a, 0) FROM t",
                Rewrite("SELECT IFNULL(a, 0) FROM t", new NormalizeFunctionsRewriter()));
        }
    }
}
