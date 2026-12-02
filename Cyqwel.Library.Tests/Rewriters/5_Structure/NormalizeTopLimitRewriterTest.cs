using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._5_Structure
{
    [TestClass]
    public sealed class NormalizeTopLimitRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void TopLimit_TopBecomesLimit()
        {
            var statement = SqlDialects.TSql.Parse("SELECT TOP 5 a FROM t").Statements.First();
            var result = (SelectStatement)statement.Accept(new NormalizeTopLimitRewriter());
            Assert.IsNull(result.Top);
            Assert.IsNotNull(result.Limit);
        }

        [TestMethod]
        public void TopLimit_FetchFirst_IsParsedAsLimit()
        {
            Assert.AreEqual(
                Rewrite("SELECT a FROM t LIMIT 5", new NormalizeTopLimitRewriter()),
                Rewrite("SELECT a FROM t FETCH FIRST 5 ROWS ONLY", new NormalizeTopLimitRewriter(), SqlDialects.PostgreSql));
        }
    }
}
