using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._1_Identifiers
{
    [TestClass]
    public sealed class RemoveSchemaPrefixRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void SchemaPrefix_IsRemoved()
        {
            Assert.AreEqual("SELECT users.id FROM users",
                Rewrite("SELECT dbo.users.id FROM dbo.users", new RemoveSchemaPrefixRewriter()));
        }

        [TestMethod]
        public void SchemaPrefix_WithSchema_OwnSchema_IsRemoved()
        {
            Assert.AreEqual("SELECT id FROM users",
                Rewrite("SELECT id FROM dbo.users", new RemoveSchemaPrefixRewriter(Resolver)));
        }

        [TestMethod]
        public void SchemaPrefix_WithSchema_OtherSchema_IsKept()
        {
            Assert.AreEqual("SELECT id FROM other.users",
                Rewrite("SELECT id FROM other.users", new RemoveSchemaPrefixRewriter(Resolver)));
        }
    }
}
