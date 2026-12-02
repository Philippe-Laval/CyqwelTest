using Cyqwel.Library.Schema;
using Cyqwel.Validation;

namespace Cyqwel.Library.Tests.Schema
{
    [TestClass]
    public sealed class SchemaResolverTests
    {
        private static readonly SqlTableSchema Users = new SqlTableSchema(
            "users",
            [
                new("id", "integer", IsPrimaryKey: true),
                new("name", "varchar"),
                new("email", "varchar(255)", IsNullable: false, IsUnique: true),
                new("age", "integer", IsNullable: true),
                new("active", "boolean"),
            ],
            Schema: "public",
            Aliases: ["customers"],
            PrimaryKey: ["id"]);

        private static readonly SqlTableSchema Orders = new SqlTableSchema(
            "orders",
            [
                new("id", "integer", IsPrimaryKey: true),
                new("user_id", "integer"),
                new("total", "decimal"),
                new("created_at", "timestamp"),
                new("name", "varchar"),
            ],
            Schema: "public",
            PrimaryKey: ["id"],
            ForeignKeys:
            [
                new SqlForeignKey(["user_id"], new SqlTableReference("users", ["id"], "public"), "fk_orders_users"),
            ]);

        private static readonly SqlTableSchema Items = new SqlTableSchema(
            "items",
            [
                new("order_id", "integer"),
                new("line", "integer"),
                new("sku", "varchar", IsUnique: false),
                new("order_ref", "integer", References: new SqlColumnReference("orders", "id")),
            ],
            PrimaryKey: ["order_id", "line"],
            UniqueKeys: [["sku", "order_ref"]]);

        private static SchemaResolver CreateResolver() => new SchemaResolver(new SqlSchemaCatalog(Users, Orders, Items));

        [TestMethod]
        public void Constructor_NullCatalog_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SchemaResolver(null!));
        }

        [TestMethod]
        public void FindTable_IsCaseInsensitive()
        {
            Assert.AreSame(Users, CreateResolver().FindTable("USERS"));
        }

        [TestMethod]
        public void FindTable_ByAlias()
        {
            Assert.AreSame(Users, CreateResolver().FindTable("Customers"));
        }

        [TestMethod]
        public void FindTable_WithMatchingSchema()
        {
            Assert.AreSame(Orders, CreateResolver().FindTable("orders", "PUBLIC"));
        }

        [TestMethod]
        public void FindTable_WithOtherSchema_ReturnsNull()
        {
            Assert.IsNull(CreateResolver().FindTable("orders", "other"));
        }

        [TestMethod]
        public void FindTable_Unknown_ReturnsNull()
        {
            Assert.IsNull(CreateResolver().FindTable("nothing"));
        }

        [TestMethod]
        public void FindColumn_IsCaseInsensitive()
        {
            var column = CreateResolver().FindColumn(Users, "EMAIL");

            Assert.IsNotNull(column);
            Assert.AreEqual("email", column.Name);
        }

        [TestMethod]
        public void FindColumn_Unknown_ReturnsNull()
        {
            Assert.IsNull(CreateResolver().FindColumn(Users, "missing"));
        }

        [TestMethod]
        public void GetColumns_KeepsDeclarationOrder()
        {
            var names = CreateResolver().GetColumns(Users).Select(c => c.Name).ToArray();

            CollectionAssert.AreEqual(new[] { "id", "name", "email", "age", "active" }, names);
        }

        [TestMethod]
        public void IsNonNullable_PrimaryKeyColumn_IsTrue()
        {
            Assert.IsTrue(CreateResolver().IsNonNullable(Users, "id"));
        }

        [TestMethod]
        public void IsNonNullable_CompositeKeyColumnDeclaredAtTableLevel_IsTrue()
        {
            Assert.IsTrue(CreateResolver().IsNonNullable(Items, "LINE"));
        }

        [TestMethod]
        public void IsNonNullable_ExplicitNotNull_IsTrue()
        {
            Assert.IsTrue(CreateResolver().IsNonNullable(Users, "email"));
        }

        [TestMethod]
        public void IsNonNullable_ExplicitNullable_IsFalse()
        {
            Assert.IsFalse(CreateResolver().IsNonNullable(Users, "age"));
        }

        [TestMethod]
        public void IsNonNullable_UnknownNullability_IsFalse()
        {
            Assert.IsFalse(CreateResolver().IsNonNullable(Users, "name"));
        }

        [TestMethod]
        public void IsNonNullable_UnknownColumn_IsFalse()
        {
            Assert.IsFalse(CreateResolver().IsNonNullable(Users, "missing"));
        }

        [TestMethod]
        public void IsUniqueKey_PrimaryKey_IsTrue()
        {
            Assert.IsTrue(CreateResolver().IsUniqueKey(Users, ["id"]));
        }

        [TestMethod]
        public void IsUniqueKey_SupersetOfPrimaryKey_IsTrue()
        {
            Assert.IsTrue(CreateResolver().IsUniqueKey(Users, ["name", "ID"]));
        }

        [TestMethod]
        public void IsUniqueKey_CompositePrimaryKey_RequiresAllColumns()
        {
            var resolver = CreateResolver();

            Assert.IsFalse(resolver.IsUniqueKey(Items, ["order_id"]));
            Assert.IsTrue(resolver.IsUniqueKey(Items, ["order_id", "line"]));
        }

        [TestMethod]
        public void IsUniqueKey_UniqueColumnFlag_IsTrue()
        {
            Assert.IsTrue(CreateResolver().IsUniqueKey(Users, ["email"]));
        }

        [TestMethod]
        public void IsUniqueKey_CompositeUniqueKey_RequiresAllColumns()
        {
            var resolver = CreateResolver();

            Assert.IsFalse(resolver.IsUniqueKey(Items, ["sku"]));
            Assert.IsTrue(resolver.IsUniqueKey(Items, ["sku", "order_ref"]));
        }

        [TestMethod]
        public void IsUniqueKey_NonKeyColumns_IsFalse()
        {
            Assert.IsFalse(CreateResolver().IsUniqueKey(Users, ["name", "age"]));
        }

        [TestMethod]
        public void IsUniqueKey_EmptyColumns_IsFalse()
        {
            Assert.IsFalse(CreateResolver().IsUniqueKey(Users, []));
        }

        [TestMethod]
        public void GetTypeFamily_ClassifiesDataType()
        {
            var resolver = CreateResolver();

            Assert.AreEqual(SqlTypeFamily.Integer, resolver.GetTypeFamily(Users, "id"));
            Assert.AreEqual(SqlTypeFamily.String, resolver.GetTypeFamily(Users, "email"));
            Assert.AreEqual(SqlTypeFamily.Boolean, resolver.GetTypeFamily(Users, "active"));
            Assert.AreEqual(SqlTypeFamily.Numeric, resolver.GetTypeFamily(Orders, "total"));
            Assert.AreEqual(SqlTypeFamily.Timestamp, resolver.GetTypeFamily(Orders, "created_at"));
        }

        [TestMethod]
        public void GetTypeFamily_UnknownColumn_ReturnsUnknown()
        {
            Assert.AreEqual(SqlTypeFamily.Unknown, CreateResolver().GetTypeFamily(Users, "missing"));
        }

        [TestMethod]
        public void FindForeignKey_TableLevel()
        {
            var foreignKey = CreateResolver().FindForeignKey(Orders, Users);

            Assert.IsNotNull(foreignKey);
            Assert.AreEqual("fk_orders_users", foreignKey.Name);
            CollectionAssert.AreEqual(new[] { "user_id" }, foreignKey.Columns.ToArray());
        }

        [TestMethod]
        public void FindForeignKey_ColumnLevelReference_IsConverted()
        {
            var foreignKey = CreateResolver().FindForeignKey(Items, Orders);

            Assert.IsNotNull(foreignKey);
            CollectionAssert.AreEqual(new[] { "order_ref" }, foreignKey.Columns.ToArray());
            Assert.AreEqual("orders", foreignKey.References.Table);
            CollectionAssert.AreEqual(new[] { "id" }, foreignKey.References.Columns.ToArray());
        }

        [TestMethod]
        public void FindForeignKey_ReferencedViaAlias()
        {
            var table = new SqlTableSchema(
                "payments",
                [new("customer_id", "integer", References: new SqlColumnReference("customers", "id"))]);

            Assert.IsNotNull(CreateResolver().FindForeignKey(table, Users));
        }

        [TestMethod]
        public void FindForeignKey_NoRelationship_ReturnsNull()
        {
            var resolver = CreateResolver();

            Assert.IsNull(resolver.FindForeignKey(Users, Orders));
            Assert.IsNull(resolver.FindForeignKey(Orders, Items));
        }

        [TestMethod]
        public void ResolveColumnOwner_UniqueOwner()
        {
            var owner = CreateResolver().ResolveColumnOwner("TOTAL", [Users, Orders]);

            Assert.AreSame(Orders, owner);
        }

        [TestMethod]
        public void ResolveColumnOwner_AmbiguousColumn_ReturnsNull()
        {
            Assert.IsNull(CreateResolver().ResolveColumnOwner("id", [Users, Orders]));
        }

        [TestMethod]
        public void ResolveColumnOwner_SameTableTwice_IsNotAmbiguous()
        {
            Assert.AreSame(Users, CreateResolver().ResolveColumnOwner("email", [Users, Users]));
        }

        [TestMethod]
        public void ResolveColumnOwner_UnknownColumn_ReturnsNull()
        {
            Assert.IsNull(CreateResolver().ResolveColumnOwner("missing", [Users, Orders]));
        }
    }
}
