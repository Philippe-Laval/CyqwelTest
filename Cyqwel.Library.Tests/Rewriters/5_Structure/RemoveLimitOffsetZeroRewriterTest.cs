using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class RemoveLimitOffsetZeroRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void RemoveLimitOffsetZero()
        {
            Assert.AreEqual(
                "SELECT * FROM t LIMIT 5",
                Rewrite("SELECT * FROM t LIMIT 5 OFFSET 0", new RemoveLimitOffsetZeroRewriter()));
        }
    }
}
