using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._4_Expressions
{
    [TestClass]
    public sealed class OrToInRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void OrToIn_GroupsEqualities()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IN (1, 2)",
                Rewrite("SELECT a FROM t WHERE a = 1 OR a = 2", new OrToInRewriter()));
        }

        [TestMethod]
        public void OrToIn_DifferentColumns_AreUnchanged()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a = 1 OR b = 2",
                Rewrite("SELECT a FROM t WHERE a = 1 OR b = 2", new OrToInRewriter()));
        }

        [TestMethod]
        public void OrToIn_KeepsOtherTerms()
        {
            Assert.AreEqual("SELECT a FROM t WHERE a IN (1, 2) OR b > 3",
                Rewrite("SELECT a FROM t WHERE a = 1 OR b > 3 OR a = 2", new OrToInRewriter()));
        }
    }
}
