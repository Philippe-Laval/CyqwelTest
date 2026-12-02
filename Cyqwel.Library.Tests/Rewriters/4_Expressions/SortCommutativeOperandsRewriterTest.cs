using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public class SortCommutativeOperandsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void SortCommutativeOperands()
        {
            var a = Rewrite("SELECT * FROM t WHERE b = 2 AND a = 1 AND c = 3", new SortCommutativeOperandsRewriter());
            var b = Rewrite("SELECT * FROM t WHERE c = 3 AND b = 2 AND a = 1", new SortCommutativeOperandsRewriter());
            Assert.AreEqual(a, b);
        }
    }
}
