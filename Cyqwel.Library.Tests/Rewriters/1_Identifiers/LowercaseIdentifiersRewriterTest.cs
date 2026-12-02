using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._1_Identifiers
{
    [TestClass]
    public sealed class LowercaseIdentifiersRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void LowercaseIdentifiers()
        {
            Assert.AreEqual(
                "SELECT name FROM concert WHERE year = 2014",
                Rewrite("SELECT Name FROM Concert WHERE YEAR = 2014", new LowercaseIdentifiersRewriter()));
        }
    }
}
