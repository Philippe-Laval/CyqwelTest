using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class NormalizeJoinRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeJoin_CommaToJoin()
        {
            var a = Rewrite("SELECT * FROM a, b WHERE a.x = b.x AND a.y = 1", new NormalizeJoinRewriter());
            var b = Rewrite("SELECT * FROM a JOIN b ON a.x = b.x WHERE a.y = 1", new NormalizeJoinRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void NormalizeJoin_InnerJoinEqualsJoin()
        {
            var a = Rewrite("SELECT * FROM a INNER JOIN b ON a.x = b.x", new NormalizeJoinRewriter());
            var b = Rewrite("SELECT * FROM a JOIN b ON a.x = b.x", new NormalizeJoinRewriter());
            Assert.AreEqual(b, a);
        }
    }
}
