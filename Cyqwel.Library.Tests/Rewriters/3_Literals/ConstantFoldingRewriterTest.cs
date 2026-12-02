using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class ConstantFoldingRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void ConstantFolding_Arithmetic()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 2",
                Rewrite("SELECT a FROM t WHERE a = 1 + 1", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_AndTrue_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a > 1",
                Rewrite("SELECT a FROM t WHERE a > 1 AND 1 = 1", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_OrFalse_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a > 1",
                Rewrite("SELECT a FROM t WHERE a > 1 OR 1 = 2", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_WhereTrue_IsRemoved()
        {
            Assert.AreEqual("SELECT a FROM t",
                Rewrite("SELECT a FROM t WHERE 1 = 1", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_IntegerDivisionWithRemainder_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 1 / 2",
                Rewrite("SELECT a FROM t WHERE a = 1 / 2", new ConstantFoldingRewriter()));
        }

        [TestMethod]
        public void ConstantFolding_NonNullableColumnEqualsItself_IsTrue()
        {
            Assert.AreEqual("SELECT id FROM users",
                Rewrite("SELECT id FROM users WHERE age = age", new ConstantFoldingRewriter(Resolver)));
        }

        [TestMethod]
        public void ConstantFolding_NullableColumnEqualsItself_IsKept()
        {
            Assert.AreEqual("SELECT id FROM users WHERE name = name",
                Rewrite("SELECT id FROM users WHERE name = name", new ConstantFoldingRewriter(Resolver)));
        }
    }
}
