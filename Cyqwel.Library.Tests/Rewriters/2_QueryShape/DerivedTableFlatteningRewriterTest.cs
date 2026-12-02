using Cyqwel.Library.Rewriters;
using Cyqwel.Visitors;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._2_QueryShape
{
    [TestClass]
    public sealed class DerivedTableFlatteningRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void DerivedTable_BareStar_IsFlattened()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a > 1",
                Rewrite("SELECT * FROM (SELECT a FROM t WHERE a > 1) x", new DerivedTableFlatteningRewriter()));
        }

        [TestMethod]
        public void DerivedTable_OuterWhere_IsKept()
        {
            var sql = "SELECT * FROM (SELECT a FROM t) x WHERE a > 1";
            Assert.AreEqual(Rewrite(sql, new IdentityRewriterForTest()), Rewrite(sql, new DerivedTableFlatteningRewriter()));
        }

        private sealed class IdentityRewriterForTest : SqlRewriter
        {
        }
    }
}
