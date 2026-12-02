using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;
using Cyqwel.Library.Schema;
using Cyqwel.Validation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class Step2TodoRewritersTest : BaseRewriterTest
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

        [TestMethod]
        public void GroupByOrdinal_IsReplaced()
        {
            Assert.AreEqual("SELECT a, COUNT(*) FROM t GROUP BY a",
                Rewrite("SELECT a, COUNT(*) FROM t GROUP BY 1", new NormalizeGroupByOrdinalRewriter()));
        }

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

        [TestMethod]
        public void Exists_ProjectionBecomesOne()
        {
            Assert.AreEqual(
                Rewrite("SELECT a FROM t WHERE EXISTS (SELECT 1 FROM u WHERE u.x = t.a)", new NormalizeExistsRewriter()),
                Rewrite("SELECT a FROM t WHERE EXISTS (SELECT * FROM u WHERE u.x = t.a)", new NormalizeExistsRewriter()));
        }

        [TestMethod]
        public void Hints_AreRemoved()
        {
            Assert.AreEqual("SELECT a FROM t",
                Rewrite("SELECT a FROM t WITH (NOLOCK)", new RemoveTrailingSemicolonAndCommentsRewriter(), SqlDialects.TSql));
        }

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
