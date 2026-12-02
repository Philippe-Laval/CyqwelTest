using Cyqwel.Dialects;
using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class NormalizationLevelsTest : BaseRewriterTest
    {
        [TestMethod]
        public void Hash_EquivalentQueriesHaveSameHash()
        {
            string Hash(string sql, NormalizationLevel level) =>
                NormalizationLevels.CanonicalHash(SqlDialects.Sqlite.Parse(sql).Statements.First(), level);

            Assert.AreEqual(
                Hash("SELECT a FROM t WHERE a = 1 OR a = 2", NormalizationLevel.Semantic),
                Hash("SELECT a FROM t WHERE a IN (2, 1)", NormalizationLevel.Semantic));

            Assert.AreEqual(
                Hash("SELECT a FROM t WHERE x = 1", NormalizationLevel.Structural),
                Hash("SELECT a FROM t WHERE x = 99", NormalizationLevel.Structural));

            Assert.AreNotEqual(
                Hash("SELECT a FROM t WHERE x = 1", NormalizationLevel.Semantic),
                Hash("SELECT a FROM t WHERE x = 99", NormalizationLevel.Semantic));
        }

        [TestMethod]
        public void Levels_StructuralIgnoresProjectionOrder()
        {
            string Hash(string sql, NormalizationLevel level) =>
                NormalizationLevels.CanonicalHash(SqlDialects.Sqlite.Parse(sql).Statements.First(), level);

            Assert.AreEqual(
                Hash("SELECT a, b FROM t", NormalizationLevel.Structural),
                Hash("SELECT b, a FROM t", NormalizationLevel.Structural));
            Assert.AreNotEqual(
                Hash("SELECT a, b FROM t", NormalizationLevel.Syntactic),
                Hash("SELECT b, a FROM t", NormalizationLevel.Syntactic));
        }
    }
}
