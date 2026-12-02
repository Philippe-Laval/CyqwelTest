using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._1_Identifiers
{
    [TestClass]
    public sealed class NormalizeIdentifierQuotingRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void IdentifierQuoting_SimpleNamesAreUnquoted()
        {
            Assert.AreEqual("SELECT name FROM users",
                Rewrite("SELECT \"name\" FROM \"users\"", new NormalizeIdentifierQuotingRewriter()));
        }

        [TestMethod]
        public void IdentifierQuoting_SpecialNamesStayQuoted()
        {
            var result = Rewrite("SELECT \"my col\" FROM t", new NormalizeIdentifierQuotingRewriter());
            StringAssert.Contains(result, "my col");
            StringAssert.Contains(result, "\"");
        }
    }
}
