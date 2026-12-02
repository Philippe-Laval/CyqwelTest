using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeLiteralTypesRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void NormalizeLiteralTypes()
        {
            Assert.AreEqual(
                "SELECT * FROM t WHERE year IN (2014, 2015) AND name = 'bob'",
                Rewrite("SELECT * FROM t WHERE year IN ('2014', '2015') AND name = 'bob'", new NormalizeLiteralTypesRewriter()));
        }

        [TestMethod]
        public void LiteralTypes_NumericColumn_StringLiteralBecomesNumber()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE age = 30",
                Rewrite("SELECT name FROM users WHERE age = '30'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_StringColumn_NumericLiteralBecomesString()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = '2014'",
                Rewrite("SELECT name FROM users WHERE code = 2014", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_StringColumn_NumericStringIsKept()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = '2014'",
                Rewrite("SELECT name FROM users WHERE code = '2014'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_DateColumn_StringLiteralIsKept()
        {
            Assert.AreEqual(
                "SELECT total FROM orders WHERE created = '2014'",
                Rewrite("SELECT total FROM orders WHERE created = '2014'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_LiteralOnLeft_IsHandled()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE '2014' = code",
                Rewrite("SELECT name FROM users WHERE '2014' = code", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_UnknownColumn_FallsBackToDefaultBehavior()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE mystery = 2014",
                Rewrite("SELECT name FROM users WHERE mystery = '2014'", new NormalizeLiteralTypesRewriter(Resolver)));
        }

        [TestMethod]
        public void LiteralTypes_WithoutSchema_StringBecomesNumber()
        {
            Assert.AreEqual(
                "SELECT name FROM users WHERE code = 2014",
                Rewrite("SELECT name FROM users WHERE code = '2014'", new NormalizeLiteralTypesRewriter()));
        }
    }
}
