using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._2_QueryShape
{
    [TestClass]
    public sealed class RemoveTableAliasRewriterTest : BaseRewriterTest
    {

        [TestMethod]
        public void RemoveTableAlias()
        {
            Assert.AreEqual(
                "SELECT concert.name FROM concert WHERE concert.year = 2014",
                Rewrite("SELECT T1.name FROM concert AS T1 WHERE T1.year = 2014", new RemoveTableAliasRewriter()));
        }

        [TestMethod]
        public void RemoveTableAlias_SelfJoin_KeepsAliases()
        {
            const string sql = "SELECT a.id FROM concert AS a JOIN concert AS b ON a.id = b.id";
            var expected = Rewrite(sql, new LowercaseIdentifiersRewriter());
            Assert.AreEqual(expected, Rewrite(sql, new RemoveTableAliasRewriter()));
        }
    }
}
