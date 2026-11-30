using Cyqwel.Validation;
using System;
using System.Collections.Generic;
using System.Text;

namespace CyqwelTest
{
    public class SqlSchemaCatalogTest
    {
        public static SqlSchemaCatalog Create(bool withRelationship = false) =>
            new SqlSchemaCatalog(
                new SqlTableSchema(
                    "users",
                    [
                        new("id", "integer", IsPrimaryKey: true),
                        new("name", "varchar"),
                        new("email", "varchar"),
                        new("age", "integer"),
                        new("active", "boolean"),
                    ],
                    PrimaryKey: ["id"]),
                new SqlTableSchema(
                    "orders",
                    [
                        new("id", "integer", IsPrimaryKey: true),
                        new(
                            "user_id",
                            "integer",
                            References: withRelationship
                                ? new SqlColumnReference("users", "id")
                                : null),
                        new("total", "decimal"),
                        new("description", "varchar"),
                    ],
                    PrimaryKey: ["id"]));
    }
}
