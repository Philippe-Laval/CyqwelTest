using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Library.Diff;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Tests.Diff;

/// <summary>
/// Port of sqlglot's tests/test_diff.py (https://github.com/tobymao/sqlglot/blob/main/tests/test_diff.py).
/// Edits are compared as sets of (kind, rendered SQL) tuples, like the upstream tests compare sets of edits.
/// Tests relying on sqlglot-only features (lambdas, quoted UDF names, Oracle KEEP, comments, None args) are
/// adapted to the closest Cyqwel equivalent.
/// </summary>
[TestClass]
public class SqlDiffSqlglotPortTests
{
    private static readonly SqlGenerationOptions Options = new() { PrettyPrint = false };

    private static SqlNode ParseOne(string sql, SqlDialect? dialect = null)
    {
        var document = (dialect ?? SqlDialects.Sqlite).Parse(sql);
        var statement = document.Statements.FirstOrDefault();
        Assert.IsNotNull(statement);
        return statement;
    }

    private static SelectStatement Select(string sql) => (SelectStatement)ParseOne(sql);

    private static SqlExpression Expr(string sql) => Select("SELECT " + sql).Projections[0].Expression;

    private static SelectItem Item(string sql) => Select("SELECT " + sql).Projections[0];

    private static SqlNode Table(string name) => Select("SELECT 1 FROM " + name).From!;

    private static string Text(SqlNode node)
    {
        try
        {
            return node.ToSql(SqlDialects.Sqlite, Options);
        }
        catch (NotSupportedException)
        {
            return node.GetType().Name + "(" + string.Join(",", node.Children().Select(Text)) + ")";
        }
    }

    private static string Describe(SqlEdit edit) => edit switch
    {
        Insert i => "Insert:" + Text(i.Expression),
        Remove r => "Remove:" + Text(r.Expression),
        Move m => "Move:" + Text(m.Source) + "=>" + Text(m.Target),
        Update u => "Update:" + Text(u.Source) + "=>" + Text(u.Target),
        _ => edit.ToString()!,
    };

    private static IReadOnlyList<SqlEdit> DiffDeltaOnly(
        SqlNode source,
        SqlNode target,
        IReadOnlyList<(SqlNode Source, SqlNode Target)>? matchings = null,
        SqlDialect? dialect = null) =>
        SqlDiff.Diff(source, target, matchings, deltaOnly: true, dialect: dialect);

    private static void ValidateDeltaOnly(IReadOnlyList<SqlEdit> actual, params SqlEdit[] expected)
    {
        var actualSet = actual.Select(Describe).ToHashSet();
        var expectedSet = expected.Select(Describe).ToHashSet();
        CollectionAssert.AreEquivalent(expectedSet.ToList(), actualSet.ToList(),
            "Actual: " + string.Join(" | ", actualSet));
    }

    [TestMethod]
    public void Simple()
    {
        ValidateDeltaOnly(
            DiffDeltaOnly(ParseOne("SELECT a + b"), ParseOne("SELECT a - b")),
            // Cyqwel uses a single BinaryExpression node for + and -, so this is an Update (sqlglot: Add/Sub types differ)
            new Update(Expr("a + b"), Expr("a - b")));

        ValidateDeltaOnly(
            DiffDeltaOnly(ParseOne("SELECT a, b, c"), ParseOne("SELECT a, c")),
            new Remove(Item("b")),
            new Remove(Expr("b")));

        ValidateDeltaOnly(
            DiffDeltaOnly(ParseOne("SELECT a, b"), ParseOne("SELECT a, b, c")),
            new Insert(Item("c")),
            new Insert(Expr("c")));

        ValidateDeltaOnly(
            DiffDeltaOnly(ParseOne("SELECT a FROM table_one"), ParseOne("SELECT a FROM table_two")),
            new Update(Table("table_one"), Table("table_two")),
            new Update(Table("table_one").Children().First(), Table("table_two").Children().First()));
    }

    [TestMethod]
    public void Udf()
    {
        ValidateDeltaOnly(
            DiffDeltaOnly(ParseOne("SELECT a, b, my_udf1()"), ParseOne("SELECT a, b, my_udf2()")),
            new Insert(Item("my_udf2()")),
            new Insert(Expr("my_udf2()")),
            new Remove(Item("my_udf1()")),
            new Remove(Expr("my_udf1()")));

        ValidateDeltaOnly(
            DiffDeltaOnly(ParseOne("SELECT a, b, my_udf(x, y, z)"), ParseOne("SELECT a, b, my_udf(x, y, w)")),
            new Insert(Expr("w")),
            new Remove(Expr("z")));
        // Remove/Insert of the Cyqwel SelectItem wrappers are not expected here: the projection is matched.
    }

    [TestMethod]
    public void NodePositionChanged()
    {
        var src = Select("SELECT a, b, c");
        var tgt = Select("SELECT c, a, b");
        ValidateDeltaOnly(
            DiffDeltaOnly(src, tgt),
            new Move(src.Projections[2], tgt.Projections[0]));

        var src2 = Select("SELECT a + b");
        var tgt2 = Select("SELECT b + a");
        ValidateDeltaOnly(
            DiffDeltaOnly(src2, tgt2),
            new Move(((BinaryExpression)src2.Projections[0].Expression).Left, ((BinaryExpression)tgt2.Projections[0].Expression).Right));

        var src3 = Select("SELECT aaaa AND bbbb");
        var tgt3 = Select("SELECT bbbb AND aaaa");
        ValidateDeltaOnly(
            DiffDeltaOnly(src3, tgt3),
            new Move(((BinaryExpression)src3.Projections[0].Expression).Left, ((BinaryExpression)tgt3.Projections[0].Expression).Right));

        var src4 = Select("SELECT aaaa OR bbbb OR cccc");
        var tgt4 = Select("SELECT cccc OR bbbb OR aaaa");
        var srcOr = (BinaryExpression)src4.Projections[0].Expression;
        var tgtOr = (BinaryExpression)tgt4.Projections[0].Expression;
        ValidateDeltaOnly(
            DiffDeltaOnly(src4, tgt4),
            new Move(((BinaryExpression)srcOr.Left).Left, tgtOr.Right),
            new Move(srcOr.Right, ((BinaryExpression)tgtOr.Left).Left));

        var src5 = Select("SELECT a, b FROM t WHERE CONCAT('a', 'b') = 'ab'");
        var tgt5 = Select("SELECT a FROM t WHERE CONCAT('a', 'b', b) = 'ab'");
        var concat = tgt5.Where!.DescendantsAndSelf().OfType<FunctionCallExpression>().First();
        ValidateDeltaOnly(
            DiffDeltaOnly(src5, tgt5),
            new Remove(src5.Projections[1]),
            new Move(src5.Projections[1].Expression, concat.Arguments[^1]));

        var src6 = Select("SELECT a as a, b as b FROM t WHERE CONCAT('a', 'b') = 'ab'");
        var tgt6 = Select("SELECT a as a FROM t WHERE CONCAT('a', 'b', b) = 'ab'");
        var bAlias = src6.Projections[1];
        var concat6 = tgt6.Where!.DescendantsAndSelf().OfType<FunctionCallExpression>().First();
        ValidateDeltaOnly(
            DiffDeltaOnly(src6, tgt6),
            new Remove(bAlias),
            new Move(bAlias.Expression, concat6.Arguments[^1]));
    }

    [TestMethod]
    public void Cte()
    {
        const string src = """
            WITH
                cte1 AS (SELECT a, b, LOWER(c) AS c FROM table_one WHERE d = 'filter'),
                cte2 AS (SELECT d, e, f FROM table_two)
            SELECT a, b, d, e FROM cte1 JOIN cte2 ON f = c
            """;
        const string tgt = """
            WITH
                cte1 AS (SELECT a, b, c FROM table_one WHERE d = 'different_filter'),
                cte2 AS (SELECT d, e, f FROM table_two)
            SELECT a, b, d, e FROM cte1 JOIN cte2 ON f = c
            """;

        var delta = DiffDeltaOnly(ParseOne(src), ParseOne(tgt));
        ValidateDeltaOnly(
            delta,
            new Remove(Expr("LOWER(c)")),
            new Remove(Expr("'filter'")),
            new Insert(Expr("'different_filter'")),
            new Move(Expr("c"), Expr("c")));
    }

    [TestMethod]
    public void Join()
    {
        var src = Select("SELECT a, b FROM t1 LEFT JOIN t2 ON t1.key = t2.key");
        var tgt = Select("SELECT a, b FROM t1 RIGHT JOIN t2 ON t1.key = t2.key");
        var srcJoin = (JoinTable)src.From!;
        var tgtJoin = (JoinTable)tgt.From!;

        ValidateDeltaOnly(
            DiffDeltaOnly(src, tgt),
            new Remove(srcJoin),
            new Insert(tgtJoin),
            new Move(Table("t1"), Table("t1")),
            new Move(Table("t2"), Table("t2")),
            new Move(srcJoin.Condition!, tgtJoin.Condition!));

        var src2 = ParseOne("SELECT a.x FROM a INNER JOIN b ON a.x = b.y LEFT JOIN c ON a.p = c.q");
        var tgt2 = ParseOne("SELECT a.x FROM a inner JOIN b ON a.x = b.y left JOIN c ON a.p = c.q");
        ValidateDeltaOnly(DiffDeltaOnly(src2, tgt2));
    }

    [TestMethod]
    public void WindowFunctions()
    {
        var src = Select("SELECT ROW_NUMBER() OVER (PARTITION BY a ORDER BY b)");
        var tgt = Select("SELECT RANK() OVER (PARTITION BY a ORDER BY b)");

        ValidateDeltaOnly(DiffDeltaOnly(src, src));

        ValidateDeltaOnly(
            DiffDeltaOnly(src, tgt),
            new Remove(Expr("ROW_NUMBER()")),
            new Insert(Expr("RANK()")),
            new Update(src.Projections[0].Expression, tgt.Projections[0].Expression));
    }

    [TestMethod]
    public void PreMatchings()
    {
        var src = Select("SELECT 1");
        var tgt = Select("SELECT 1, 2, 3, 4");

        ValidateDeltaOnly(
            DiffDeltaOnly(src, tgt),
            new Remove(src),
            new Insert(tgt),
            new Insert(Item("2")),
            new Insert(Item("3")),
            new Insert(Item("4")),
            new Insert(Expr("2")),
            new Insert(Expr("3")),
            new Insert(Expr("4")),
            new Move(Item("1"), Item("1")));

        ValidateDeltaOnly(
            DiffDeltaOnly(src, tgt, new[] { ((SqlNode)src, (SqlNode)tgt) }),
            new Insert(Item("2")),
            new Insert(Item("3")),
            new Insert(Item("4")),
            new Insert(Expr("2")),
            new Insert(Expr("3")),
            new Insert(Expr("4")));

        ValidateDeltaOnly(
            DiffDeltaOnly(src, tgt, new[] { ((SqlNode)src, (SqlNode)tgt), ((SqlNode)src, (SqlNode)tgt) }),
            new Insert(Item("2")),
            new Insert(Item("3")),
            new Insert(Item("4")),
            new Insert(Expr("2")),
            new Insert(Expr("3")),
            new Insert(Expr("4")));
    }

    [TestMethod]
    public void Identifier()
    {
        ValidateDeltaOnly(
            DiffDeltaOnly(ParseOne("SELECT a FROM tbl"), ParseOne("SELECT a, tbl.b from tbl")),
            new Insert(Item("tbl.b")),
            new Insert(Expr("tbl.b")));

        var src = Select("SELECT 1 AS c1, 2 AS c2");
        var tgt = Select("SELECT 2 AS c1, 3 AS c2");
        ValidateDeltaOnly(
            DiffDeltaOnly(src, tgt),
            new Remove(Select("SELECT 1 AS c1").Projections[0]),
            new Remove(Expr("1")),
            new Insert(Select("SELECT 3 AS c2").Projections[0]),
            new Insert(Expr("3")));
    }

    [TestMethod]
    public void NonExpressionLeafDelta()
    {
        var src = ParseOne("SELECT a UNION SELECT b");
        var tgt = ParseOne("SELECT a UNION ALL SELECT b");
        ValidateDeltaOnly(DiffDeltaOnly(src, tgt), new Update(src, tgt));

        var src2 = Select("SELECT a FROM t ORDER BY b ASC");
        var tgt2 = Select("SELECT a FROM t ORDER BY b DESC");
        ValidateDeltaOnly(
            DiffDeltaOnly(src2, tgt2),
            new Update(src2.OrderBy![0], tgt2.OrderBy![0]));

        var src3 = Select("SELECT a, b FROM t ORDER BY c ASC");
        var tgt3 = Select("SELECT b, a FROM t ORDER BY c DESC");
        ValidateDeltaOnly(
            DiffDeltaOnly(src3, tgt3),
            new Update(src3.OrderBy![0], tgt3.OrderBy![0]),
            new Move(src3.Projections[0], tgt3.Projections[1]));
    }

    [TestMethod]
    public void EditScriptIsDeterministic()
    {
        var sqlPairs = new[]
        {
            ("SELECT a, b, c FROM t WHERE x > 1", "SELECT a, c, d FROM t WHERE x < 2"),
            (
                "SELECT x + 1 AS p, y + 2 AS q FROM t1 JOIN t2 ON t1.id = t2.id",
                "SELECT x * 3 AS p, y + 2 AS q FROM t1 JOIN t2 ON t1.id = t2.fid"),
            ("WITH c AS (SELECT a FROM t) SELECT a FROM c", "WITH c AS (SELECT b FROM t) SELECT b FROM c"),
        };

        foreach (var (sourceSql, targetSql) in sqlPairs)
        {
            var scripts = new List<List<string>>();
            for (var i = 0; i < 3; i++)
            {
                var edits = DiffDeltaOnly(ParseOne(sourceSql), ParseOne(targetSql));
                scripts.Add(edits.Select(Describe).ToList());
            }

            CollectionAssert.AreEqual(scripts[0], scripts[1], sourceSql);
            CollectionAssert.AreEqual(scripts[1], scripts[2], sourceSql);
        }
    }

    [TestMethod]
    public void CommentsDoNotAffectDiff()
    {
        var src = ParseOne("select a from tbl");
        var tgt = ParseOne("select a from tbl -- this is comment");
        ValidateDeltaOnly(DiffDeltaOnly(src, tgt));
    }
}
