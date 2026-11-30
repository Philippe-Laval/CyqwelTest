using Cyqwel;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using System;
using System.Collections.Generic;
using System.Text;

namespace CyqwelTest
{
    public class GenerationTest
    {
        public void Test1()
        {
            // SELECT u.id, u.name FROM users AS u WHERE u.age > 18 ORDER BY u.name ASC LIMIT 10
            var query = Sql.Select("u.id", "u.name")
               .From("users", "u")
               .Where(Sql.Col("u.age").GreaterThan(Sql.Lit(18)))
               .OrderBy(Sql.Col("u.name"))
               .Limit(10)
               .Build();

            Console.WriteLine(query.ToSql(SqlDialects.Sqlite));
        }

        public void Test2()
        {
            var query = Sql.Select(Sql.Lit(1234.5m), Sql.Lit(6.25d), Sql.Lit(7.75f)).Build();

            // Generates culture invariant numeric literals
            Console.WriteLine(query.ToSql(SqlDialects.Sqlite));

            string dialectName = "Sqlite";
            var dialect = SqlDialectRegistry.Get(dialectName);
            Console.WriteLine(query.ToSql(dialect));
        }

        public void Test3()
        {
            var top = Sql.Select("id")
                .From("users")
                .OrderBy(Sql.Col("id"))
                .Limit(10)
                .Build();
            
            var paged = Sql.Select("id")
                .From("users")
                .OrderBy(Sql.Col("id"))
                .Limit(10)
                .Offset(20)
                .Build();

            string dialectName = "Sqlite";
            var dialect = SqlDialectRegistry.Get(dialectName);
            Console.WriteLine(top.ToSql(dialect));
            Console.WriteLine(paged.ToSql(dialect));
        }


        public void Test4()
        {
            // "INSERT INTO users (id, name) VALUES (1, 'Ada'), (2, 'Grace')"
            string sql = Sql.InsertInto("users")
                .Columns("id", "name")
                .Values(1, "Ada")
                .Values(2, "Grace")
                .ToSql(SqlDialects.Sqlite, new SqlGenerationOptions { PrettyPrint = false });
            Console.WriteLine(sql); 

            // "UPDATE users SET name = 'Ada' WHERE id = 1
            sql = Sql.Update("users")
                .Set("name", "Ada")
                .Where(Sql.Col("id").EqualTo(Sql.Lit(1)))
                .ToSql(SqlDialects.Sqlite, new SqlGenerationOptions { PrettyPrint = false });
            Console.WriteLine(sql);

            // "DELETE FROM users WHERE id = 1"
            sql = Sql.DeleteFrom("users")
                .Where(Sql.Col("id").EqualTo(Sql.Lit(1)))
                .ToSql(SqlDialects.Sqlite, new SqlGenerationOptions { PrettyPrint = false });
            Console.WriteLine(sql);
        }

        public void Test5()
        {
            var category = Sql.Case()
            .When(Sql.Col("score").GreaterThanOrEqualTo(Sql.Lit(90)), "A")
            .Else("B")
            .Build();

            var union = Sql.Select(Sql.Col("id"), category)
                .From("current")
                .Union(Sql.Select("id", "grade").From("archived"), all: true)
                .OrderBy(Sql.Col("id"))
                .Limit(5);

            // Generates:
            // "SELECT id, CASE WHEN score >= 90 THEN 'A' ELSE 'B' END FROM current UNION ALL SELECT id, grade FROM archived ORDER BY id ASC LIMIT 5",
            string sql = union.ToSql(SqlDialects.Sqlite, new SqlGenerationOptions { PrettyPrint = false });
            Console.WriteLine(sql);
        }

    }
}
