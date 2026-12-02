using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._2_QueryShape
{

    [TestClass]
    public sealed class UnqualifyColumnsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void UnqualifyColumns()
        {
            Assert.AreEqual(
                "SELECT name FROM concert WHERE year = 2014",
                Rewrite("SELECT concert.name FROM concert WHERE concert.year = 2014", new UnqualifyColumnsRewriter()));
        }
    }
}
