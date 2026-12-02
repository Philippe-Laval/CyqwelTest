using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class SortJoinsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void SortJoins_InnerJoinTablesAreOrdered()
        {
            Assert.AreEqual(
                Rewrite("SELECT a.x FROM a JOIN b ON a.x = b.x", new SortJoinsRewriter()),
                Rewrite("SELECT a.x FROM b JOIN a ON a.x = b.x", new SortJoinsRewriter()));
        }

        [TestMethod]
        public void SortJoins_LeftJoinIsNotReordered()
        {
            Assert.AreEqual("SELECT b.x FROM b LEFT JOIN a ON a.x = b.x",
                Rewrite("SELECT b.x FROM b LEFT JOIN a ON a.x = b.x", new SortJoinsRewriter()));
        }
    }
}
