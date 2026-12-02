using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._3_Literals
{
    [TestClass]
    public sealed class NormalizeDateLiteralRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void DateLiteral_IsUnified()
        {
            Assert.AreEqual("SELECT a FROM t WHERE d = '2014-01-05'",
                Rewrite("SELECT a FROM t WHERE d = '2014-1-5'", new NormalizeDateLiteralRewriter()));
        }

        [TestMethod]
        public void DateLiteral_InvalidDate_IsKept()
        {
            Assert.AreEqual("SELECT a FROM t WHERE d = '2014-13-45'",
                Rewrite("SELECT a FROM t WHERE d = '2014-13-45'", new NormalizeDateLiteralRewriter()));
        }

        [TestMethod]
        public void DateLiteral_WithSchema_OnlyDateColumns()
        {
            Assert.AreEqual(
                "SELECT order_id FROM orders WHERE created = '2014-01-05' AND order_id = '2014-1-5'",
                Rewrite("SELECT order_id FROM orders WHERE created = '2014-1-5' AND order_id = '2014-1-5'", new NormalizeDateLiteralRewriter(Resolver)));
        }
    }
}
