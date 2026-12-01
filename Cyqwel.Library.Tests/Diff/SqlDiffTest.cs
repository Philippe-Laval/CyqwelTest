using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Library.Diff;

namespace Cyqwel.Library.Tests.Diff
{
    [TestClass]
    public sealed class SqlDiffTest
    {
        private static SqlNode Parse(string sql)
        {
            var document = SqlDialects.Sqlite.Parse(sql);
            var statement = document.Statements.FirstOrDefault();
            Assert.IsNotNull(statement);
            return statement;
        }

        private static IReadOnlyList<SqlEdit> Delta(string gold, string predicted) =>
            SqlDiff.Diff(Parse(gold), Parse(predicted), deltaOnly: true);

        // DbId: concert_singer - Question: How many singers do we have?
        [TestMethod]
        public void Identical_queries_have_no_delta()
        {
            const string gold = "SELECT count(*) FROM singer";

            Assert.AreEqual(0, Delta(gold, gold).Count);
            Assert.IsTrue(SqlDiff.AreEquivalent(Parse(gold), Parse(gold)));
        }

        // DbId: concert_singer - Question: Show name, country, age for all singers ordered by age from the oldest to the youngest.
        [TestMethod]
        public void Keyword_case_and_whitespace_do_not_matter()
        {
            const string gold = "SELECT name ,  country ,  age FROM singer ORDER BY age DESC";
            const string predicted = "select name, country, age from singer order by age desc";

            Assert.AreEqual(0, Delta(gold, predicted).Count);
        }

        // DbId: concert_singer - Question: What is the average, minimum, and maximum age of all singers from France?
        [TestMethod]
        public void Changed_literal_yields_update()
        {
            const string gold = "SELECT avg(age) ,  min(age) ,  max(age) FROM singer WHERE country  =  'France'";
            const string predicted = "SELECT avg(age) ,  min(age) ,  max(age) FROM singer WHERE country  =  'Frances'";

            var edits = Delta(gold, predicted);

            Assert.IsTrue(edits.OfType<Update>().Any(), "A literal update was expected: " + string.Join(" | ", edits));
            Assert.IsFalse(edits.OfType<Insert>().Any());
            Assert.IsFalse(edits.OfType<Remove>().Any());
        }

        // DbId: concert_singer - Question: Show name, country, age for all singers ordered by age from the oldest to the youngest.
        [TestMethod]
        public void Missing_order_by_yields_insert()
        {
            const string gold = "SELECT name ,  country ,  age FROM singer ORDER BY age DESC";
            const string predicted = "SELECT name ,  country ,  age FROM singer";

            var edits = Delta(gold, predicted);

            Assert.IsTrue(edits.OfType<Remove>().Any(), "The ORDER BY of the gold query is missing from the prediction.");
            Assert.IsFalse(edits.OfType<Insert>().Any());
        }

        // DbId: concert_singer - Question: How many concerts are there in year 2014 or 2015?
        [TestMethod]
        public void Extra_condition_yields_insert()
        {
            const string gold = "SELECT count(*) FROM concert WHERE YEAR  =  2014";
            const string predicted = "SELECT count(*) FROM concert WHERE YEAR  =  2014 OR YEAR  =  2015";

            var edits = Delta(gold, predicted);

            Assert.IsTrue(edits.OfType<Insert>().Any());
            Assert.IsFalse(edits.OfType<Remove>().Any());
        }

        // DbId: concert_singer - Question: Show the name and the release year of the song by the youngest singer.
        [TestMethod]
        public void Different_table_yields_edits()
        {
            const string gold = "SELECT song_name ,  song_release_year FROM singer ORDER BY age LIMIT 1";
            const string predicted = "SELECT song_name ,  song_release_year FROM concert ORDER BY age LIMIT 1";

            var edits = Delta(gold, predicted);

            Assert.IsTrue(edits.Count > 0);
            Assert.IsFalse(SqlDiff.AreEquivalent(Parse(gold), Parse(predicted)));
        }

        // DbId: concert_singer - Question: Show the stadium name and the number of concerts in each stadium.
        [TestMethod]
        public void Reordered_projections_are_detected()
        {
            const string gold = "SELECT T2.name ,  count(*) FROM concert AS T1 JOIN stadium AS T2 ON T1.stadium_id  =  T2.stadium_id GROUP BY T1.stadium_id";
            const string predicted = "SELECT count(*) ,  T2.name FROM concert AS T1 JOIN stadium AS T2 ON T1.stadium_id  =  T2.stadium_id GROUP BY T1.stadium_id";

            var edits = Delta(gold, predicted);

            Assert.IsTrue(edits.Count > 0);
            Assert.IsTrue(edits.OfType<Move>().Any(), "A Move was expected for the swapped projections.");
        }

        // DbId: concert_singer - Question: How many singers do we have?
        [TestMethod]
        public void Join_kind_difference_is_detected()
        {
            const string gold = "SELECT T2.name FROM concert AS T1 JOIN stadium AS T2 ON T1.stadium_id  =  T2.stadium_id";
            const string predicted = "SELECT T2.name FROM concert AS T1 LEFT JOIN stadium AS T2 ON T1.stadium_id  =  T2.stadium_id";

            Assert.IsFalse(SqlDiff.AreEquivalent(Parse(gold), Parse(predicted)));
        }
    }
}
