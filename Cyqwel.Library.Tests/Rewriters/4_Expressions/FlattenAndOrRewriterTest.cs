using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public class FlattenAndOrRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void FlattenAndOr()
        {
            var nested = new FlattenAndOrRewriter();
            var a = Rewrite("SELECT * FROM t WHERE a = 1 AND (b = 2 AND c = 3)", nested);
            var b = Rewrite("SELECT * FROM t WHERE a = 1 AND b = 2 AND c = 3", nested);
            Assert.AreEqual(b, a);
        }
    }
}
