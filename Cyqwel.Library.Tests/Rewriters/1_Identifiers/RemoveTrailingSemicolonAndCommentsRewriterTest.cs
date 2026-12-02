using Cyqwel.Dialects;
using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._1_Identifiers
{
    [TestClass]
    public sealed class RemoveTrailingSemicolonAndCommentsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Hints_AreRemoved()
        {
            Assert.AreEqual("SELECT a FROM t",
                Rewrite("SELECT a FROM t WITH (NOLOCK)", new RemoveTrailingSemicolonAndCommentsRewriter(), SqlDialects.TSql));
        }
    }
}
