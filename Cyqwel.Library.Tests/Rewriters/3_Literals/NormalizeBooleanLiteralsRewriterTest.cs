using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeBooleanLiteralsRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeBooleanLiterals()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE a = 1 AND b = 1 AND c = 0",
                Rewrite("SELECT * FROM t WHERE a = TRUE AND b = 'true' AND c = 'False'", new NormalizeBooleanLiteralsRewriter()));
        }

        [TestMethod]
        public void BooleanLiterals_StringColumn_StringTrueIsKept()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = 'true'",
                Rewrite("SELECT name FROM users WHERE code = 'true'", new NormalizeBooleanLiteralsRewriter(Resolver)));
        }

        [TestMethod]
        public void BooleanLiterals_BooleanColumn_IsNormalized()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE active = 1",
                Rewrite("SELECT name FROM users WHERE active = TRUE", new NormalizeBooleanLiteralsRewriter(Resolver)));
        }

        [TestMethod]
        public void BooleanLiterals_WithoutSchema_StringTrueBecomesOne()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = 1",
                Rewrite("SELECT name FROM users WHERE code = 'true'", new NormalizeBooleanLiteralsRewriter()));
        }
    }
}
