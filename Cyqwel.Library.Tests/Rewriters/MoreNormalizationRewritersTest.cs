using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class MoreNormalizationRewritersTest : BaseRewriterTest
    {
        

        

        

        [TestMethod]
        public void RemoveRedundantDistinct_GroupBy()
        {
            Assert.AreEqual(
                "SELECT a FROM t GROUP BY a",
                Rewrite("SELECT DISTINCT a FROM t GROUP BY a", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void RemoveRedundantDistinct_Union()
        {
            Assert.AreEqual(
                "SELECT a FROM t UNION SELECT a FROM u",
                Rewrite("SELECT DISTINCT a FROM t UNION SELECT DISTINCT a FROM u", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void RemoveRedundantDistinct_KeepsNeededDistinct()
        {
            Assert.AreEqual(
                "SELECT DISTINCT a FROM t",
                Rewrite("SELECT DISTINCT a FROM t", new RemoveRedundantDistinctRewriter()));
        }

        [TestMethod]
        public void NormalizeJoin_CommaToJoin()
        {
            var a = Rewrite("SELECT * FROM a, b WHERE a.x = b.x AND a.y = 1", new NormalizeJoinRewriter());
            var b = Rewrite("SELECT * FROM a JOIN b ON a.x = b.x WHERE a.y = 1", new NormalizeJoinRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void NormalizeJoin_InnerJoinEqualsJoin()
        {
            var a = Rewrite("SELECT * FROM a INNER JOIN b ON a.x = b.x", new NormalizeJoinRewriter());
            var b = Rewrite("SELECT * FROM a JOIN b ON a.x = b.x", new NormalizeJoinRewriter());
            Assert.AreEqual(b, a);
        }

        [TestMethod]
        public void RemoveLimitOffsetZero()
        {
            Assert.AreEqual(
                "SELECT * FROM t LIMIT 5",
                Rewrite("SELECT * FROM t LIMIT 5 OFFSET 0", new RemoveLimitOffsetZeroRewriter()));
        }
    }
}
