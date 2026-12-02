using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class NormalizeGroupByOrdinalRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void GroupByOrdinal_IsReplaced()
        {
            Assert.AreEqual("SELECT a, COUNT(*) FROM t GROUP BY a",
                Rewrite("SELECT a, COUNT(*) FROM t GROUP BY 1", new NormalizeGroupByOrdinalRewriter()));
        }
    }
}
