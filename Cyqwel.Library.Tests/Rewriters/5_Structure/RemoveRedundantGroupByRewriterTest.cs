using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class RemoveRedundantGroupByRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void GroupBy_ColumnEqualToLiteral_IsRemoved()
        {
            Assert.AreEqual("SELECT a, b FROM t WHERE a = 1 GROUP BY b",
                Rewrite("SELECT a, b FROM t WHERE a = 1 GROUP BY a, b", new RemoveRedundantGroupByRewriter()));
        }

        [TestMethod]
        public void GroupBy_WithPrimaryKey_RemovesOtherColumns()
        {
            Assert.AreEqual("SELECT id, name FROM users GROUP BY id",
                Rewrite("SELECT id, name FROM users GROUP BY id, name", new RemoveRedundantGroupByRewriter(null, Resolver)));
        }

        [TestMethod]
        public void GroupBy_WithoutSchema_IsKept()
        {
            Assert.AreEqual("SELECT id, name FROM users GROUP BY id, name",
                Rewrite("SELECT id, name FROM users GROUP BY id, name", new RemoveRedundantGroupByRewriter()));
        }
    }
}
