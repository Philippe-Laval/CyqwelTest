using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._2_QueryShape
{
    [TestClass]
    public sealed class QualifyColumnsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void QualifyColumns()
        {
            Assert.AreEqual(
                "SELECT concert.name FROM concert WHERE concert.year = 2014",
                Rewrite("SELECT name FROM concert WHERE year = 2014", new QualifyColumnsRewriter()));
        }

        [TestMethod]
        public void QualifyColumns_Join_Unchanged()
        {
            const string sql = "SELECT a.id FROM a JOIN b ON a.id = b.id";
            Assert.AreEqual(Rewrite(sql, new LowercaseIdentifiersRewriter()), Rewrite(sql, new QualifyColumnsRewriter()));
        }
    }
}
