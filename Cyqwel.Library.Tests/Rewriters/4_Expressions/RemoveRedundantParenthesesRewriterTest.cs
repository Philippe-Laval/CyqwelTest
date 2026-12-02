using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public class RemoveRedundantParenthesesRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void RemoveRedundantParentheses()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE x = 1",
                Rewrite("SELECT * FROM t WHERE (x) = (1)", new RemoveRedundantParenthesesRewriter()));
        }
    }
}
