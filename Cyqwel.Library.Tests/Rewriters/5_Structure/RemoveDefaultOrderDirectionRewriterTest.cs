using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class RemoveDefaultOrderDirectionRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void RemoveDefaultOrderDirection()
        {
            var a = Rewrite("SELECT * FROM t ORDER BY id ASC", new RemoveDefaultOrderDirectionRewriter());
            var b = Rewrite("SELECT * FROM t ORDER BY id", new RemoveDefaultOrderDirectionRewriter());
            Assert.AreEqual(b, a);
            Assert.DoesNotContain("ASC", a);
        }
    }
}
