using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class NormalizeExistsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Exists_ProjectionBecomesOne()
        {
            Assert.AreEqual(
                Rewrite("SELECT a FROM t WHERE EXISTS (SELECT 1 FROM u WHERE u.x = t.a)", new NormalizeExistsRewriter()),
                Rewrite("SELECT a FROM t WHERE EXISTS (SELECT * FROM u WHERE u.x = t.a)", new NormalizeExistsRewriter()));
        }
    }
}
