using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._2_QueryShape
{
    [TestClass]
    public sealed class CteInliningRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Cte_UsedOnce_IsInlined()
        {
            Assert.AreEqual("SELECT x FROM (SELECT a AS x FROM t) AS c",
                Rewrite("WITH c AS (SELECT a AS x FROM t) SELECT x FROM c", new CteInliningRewriter()));
        }

        [TestMethod]
        public void Cte_UsedTwice_IsKept()
        {
            var sql = "WITH c AS (SELECT a AS x FROM t) SELECT c1.x FROM c AS c1 JOIN c AS c2 ON c1.x = c2.x";
            StringAssert.StartsWith(Rewrite(sql, new CteInliningRewriter()), "WITH");
        }
    }
}
