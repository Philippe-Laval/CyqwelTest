using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class NormalizeSetOperationsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void SetOperations_UnionBranchesAreSorted()
        {
            Assert.AreEqual(
                Rewrite("SELECT a FROM x UNION SELECT a FROM y", new NormalizeSetOperationsRewriter()),
                Rewrite("SELECT a FROM y UNION SELECT a FROM x", new NormalizeSetOperationsRewriter()));
        }

        [TestMethod]
        public void SetOperations_ExceptIsNotReordered()
        {
            Assert.AreEqual("SELECT a FROM y EXCEPT SELECT a FROM x",
                Rewrite("SELECT a FROM y EXCEPT SELECT a FROM x", new NormalizeSetOperationsRewriter()));
        }
    }
}
