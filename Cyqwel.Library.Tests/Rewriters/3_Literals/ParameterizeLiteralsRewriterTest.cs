using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class ParameterizeLiteralsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void ParameterizeLiterals_ReplacesValues()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = ? AND b = ?",
                Rewrite("SELECT a FROM t WHERE a = 1 AND b = 'x'", new ParameterizeLiteralsRewriter()));
        }
    }
}
