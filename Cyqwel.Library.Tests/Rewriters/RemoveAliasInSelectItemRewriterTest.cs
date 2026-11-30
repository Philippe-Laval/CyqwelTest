using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Rewriters;

namespace Cyqwel.Library.Tests.Rewriters
{
    [TestClass]
    public sealed class RemoveAliasInSelectItemRewriterTest
    {
        [TestMethod]
        public void TestAccept()
        {
            // select u.id as u_id, u.name as u_name from users as u where u.active = 1
            var s1 = new SelectItem(Sql.Col("u.id"), new SqlIdentifier("u_id"));
            var s2 = new SelectItem(Sql.Col("u.name"), new SqlIdentifier("u_name"));
            SelectItem[] selectItems = new SelectItem[] { s1, s2 };

            var query = Sql.SelectItems(selectItems)
            .From("users", "u")
            .Where(Sql.Col("u.active").EqualTo(Sql.Lit(true)))
            .Build();

            SqlGenerationOptions options = new SqlGenerationOptions
            {
                PrettyPrint = false,
                UppercaseKeywords = true
            };

            Assert.AreEqual(
                "SELECT u.id AS u_id, u.name AS u_name FROM users AS u WHERE u.active = 1",
                query.ToSql(SqlDialects.Sqlite, options));

            var rewriter = new RemoveAliasInSelectItemRewriter();
            var query2 = query.Accept(rewriter);

            Assert.AreEqual(
                "SELECT u.id, u.name FROM users AS u WHERE u.active = 1",
                query2.ToSql(SqlDialects.Sqlite, options));
        }




    }
}
