using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class HavingToWhereRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Having_NonAggregateCondition_MovesToWhere()
        {
            Assert.AreEqual("SELECT a, COUNT(*) FROM t WHERE a > 1 GROUP BY a HAVING COUNT(*) > 2",
                Rewrite("SELECT a, COUNT(*) FROM t GROUP BY a HAVING a > 1 AND COUNT(*) > 2", new HavingToWhereRewriter()));
        }

        [TestMethod]
        public void Having_AggregateCondition_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t GROUP BY a HAVING COUNT(*) > 2",
                Rewrite("SELECT a FROM t GROUP BY a HAVING COUNT(*) > 2", new HavingToWhereRewriter()));
        }
    }
}
