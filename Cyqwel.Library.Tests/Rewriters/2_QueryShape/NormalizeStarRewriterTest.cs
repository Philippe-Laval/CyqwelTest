using Cyqwel.Library.Rewriters;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cyqwel.Library.Tests.Rewriters._2_QueryShape
{
    [TestClass]
    public sealed class NormalizeStarRewriterTest : BaseRewriterTest
    {
        [TestMethod]
        public void Star_WithSchema_IsExpanded()
        {
            Assert.AreEqual("SELECT id, name, email, age, active, code FROM users",
                Rewrite("SELECT * FROM users", new NormalizeStarRewriter(Resolver)));
        }

        [TestMethod]
        public void Star_WithoutSchema_IsKept()
        {
            Assert.AreEqual("SELECT * FROM users",
                Rewrite("SELECT * FROM users", new NormalizeStarRewriter()));
        }

        [TestMethod]
        public void Star_CountNonNullableColumn_BecomesCountStar()
        {
            Assert.AreEqual("SELECT COUNT(*) FROM users",
                Rewrite("SELECT COUNT(age) FROM users", new NormalizeStarRewriter(Resolver)));
        }

        [TestMethod]
        public void Star_CountNullableColumn_IsKept()
        {
            Assert.AreEqual("SELECT COUNT(name) FROM users",
                Rewrite("SELECT COUNT(name) FROM users", new NormalizeStarRewriter(Resolver)));
        }
    }
}
