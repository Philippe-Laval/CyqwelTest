# Using the database schema (`SqlSchemaCatalog`) in rewriters

Notes on how to use the schema model of Cyqwel (`Cyqwel.Validation`) when writing semantic rewriters.
Source: `cyqwel/src/Cyqwel/Validation/SqlValidationModels.cs`.

## 1. Schema model

```csharp
public sealed record SqlSchemaCatalog(IReadOnlyList<SqlTableSchema> Tables)
{
	public SqlSchemaCatalog(params SqlTableSchema[] tables);
}

public sealed record SqlTableSchema(
	string Name,
	IReadOnlyList<SqlColumnSchema> Columns,
	string? Schema = null,
	IReadOnlyList<string>? Aliases = null,
	IReadOnlyList<string>? PrimaryKey = null,
	IReadOnlyList<IReadOnlyList<string>>? UniqueKeys = null,
	IReadOnlyList<SqlForeignKey>? ForeignKeys = null);

public sealed record SqlColumnSchema(
	string Name,
	string DataType,
	bool? IsNullable = null,
	bool IsPrimaryKey = false,
	bool IsUnique = false,
	SqlColumnReference? References = null);

public sealed record SqlColumnReference(string Table, string Column, string? Schema = null);
public sealed record SqlForeignKey(IReadOnlyList<string> Columns, SqlTableReference References, string? Name = null);
public sealed record SqlTableReference(string Table, IReadOnlyList<string> Columns, string? Schema = null);
```

`SqlTypeFamilies.Classify(string dataType)` maps a raw type (`varchar(20)`, `int4`, `timestamptz`, `Nullable(Int32)`, ...) to a `SqlTypeFamily`:
`Unknown, Boolean, Integer, Numeric, String, Binary, Date, Time, Timestamp, Interval, Json, Uuid, Array, Map, Struct`.

## 2. Creating a catalog

Example from `Cyqwel.Tests/ValidationTestCatalog.cs`:

```csharp
var catalog = new SqlSchemaCatalog(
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
			new("user_id", "integer", References: new SqlColumnReference("users", "id")),
			new("total", "decimal"),
			new("description", "varchar"),
		],
		PrimaryKey: ["id"]));
```

Usage with the validator:

```csharp
var result = SqlValidator.Validate("SELECT id, name, email FROM users", catalog);
Assert.True(result.IsValid);
```

`SqlValidator.Validate(...)` has overloads taking a `SqlSchemaCatalog`, with optional `SqlSchemaValidationOptions`
(`StrictSyntax`, `Semantic`, `Strict`, `CheckTypes`, `CheckReferences`, `ParseOptions`).
The validation engine is `SchemaValidationEngine` (internal).

## 3. Conventions to follow

- **Case-insensitive** name comparison: the engine uses `StringComparer.OrdinalIgnoreCase` for tables, columns and aliases. Do the same in rewriters.
- A table can be matched by `Name`, optionally `Schema`, and any entry of `Aliases`.
- `IsNullable` is a `bool?`: `null` means unknown. Only treat a column as non-nullable when `IsNullable == false`.
- A key is known through `SqlTableSchema.PrimaryKey`, `UniqueKeys`, `SqlColumnSchema.IsPrimaryKey` and `IsUnique`. The engine tests whether a column set covers a key with a set-equality check (see `SchemaValidationEngine`, `PrimaryKey`/`UniqueKeys` around line 2147).
- Foreign keys can be declared at table level (`ForeignKeys`, multi-column) or at column level (`References`).
- All of this is optional metadata: a rewriter must do nothing (be a no-op) when the information it needs is missing.

## 4. Suggested helper: `SchemaResolver`

To avoid duplicating lookup logic in each rewriter, create a small helper in `Cyqwel.Library` that wraps the catalog:

```csharp
public sealed class SchemaResolver(SqlSchemaCatalog catalog)
{
	public SqlTableSchema? FindTable(string name, string? schema = null);
	public SqlColumnSchema? FindColumn(SqlTableSchema table, string name);
	public IReadOnlyList<SqlColumnSchema> GetColumns(SqlTableSchema table);   // ordered, for SELECT * expansion
	public bool IsNonNullable(SqlTableSchema table, string column);           // IsNullable == false or part of PK
	public bool IsUniqueKey(SqlTableSchema table, IEnumerable<string> columns);
	public SqlTypeFamily GetTypeFamily(SqlTableSchema table, string column);
	public SqlForeignKey? FindForeignKey(SqlTableSchema from, SqlTableSchema to);
	// Resolve an unqualified column to a table among the tables of the FROM clause.
	// Returns null when not found or ambiguous.
	public SqlTableSchema? ResolveColumnOwner(string column, IEnumerable<SqlTableSchema> fromTables);
}
```

Rewriters needing the schema would take a `SchemaResolver` (or `SqlSchemaCatalog`) in their constructor and receive `null`/no-op behavior when none is supplied.

## 5. Rewriters from `Rewriters.md` / `Rewriters_step2.md` that benefit from the schema

| Rewriter | Schema information used |
|---|---|
| `QualifyColumnsRewriter` / `UnqualifyColumnsRewriter` | `ResolveColumnOwner`: find which table owns an unqualified column when several tables are in `FROM` (a single table does not need the schema) |
| `NormalizeStarRewriter` | `Columns` (ordered) to expand `SELECT *` / `t.*`; `IsNullable == false` to turn `COUNT(col)` into `COUNT(*)` |
| `NormalizeLiteralTypesRewriter` | `DataType` family of the compared column: remove quotes on `'2014'` when the column is `Integer`/`Numeric`, add them when it is `String` |
| `NormalizeBooleanLiteralsRewriter` | Column family `Boolean`: `1`/`'true'`/`TRUE` become a single form only on boolean columns |
| `NormalizeDateLiteralRewriter` | Column family `Date`/`Timestamp`: only normalize literals compared with date columns |
| `NormalizeIsNullRewriter` | `IsNullable == false`: `x IS NULL` is always false and `x IS NOT NULL` always true |
| `RemoveRedundantDistinctRewriter` | `IsUniqueKey` on the projected columns (PK/unique key included in the projection makes `DISTINCT` useless) |
| `RemoveRedundantGroupByRewriter` | PK/unique key in `GROUP BY` determines the other columns of the same table |
| `SubqueryToJoinRewriter` / `JoinToSubquery` | Uniqueness of the join column: `IN (subquery)` to `JOIN` is only safe if it does not duplicate rows (`IsUniqueKey`) |
| `NormalizeJoinRewriter` | Foreign keys (`ForeignKeys`, `References`): detect the join condition, order the two sides of `ON` (child column first, parent column second) |
| `OuterJoinNormalizationRewriter` | Non-nullable FK to PK: a `LEFT JOIN` on a non-null FK behaves like an `INNER JOIN` |
| `RemoveSchemaPrefixRewriter` | `Schema` of `SqlTableSchema` to check that the prefix is the table's own schema |
| `RemoveTableAliasRewriter` | `Aliases`/`Name` to resolve a qualifier to a canonical table name |
| `LowercaseIdentifiersRewriter` | Replace identifiers by the canonical spelling of `Name` found in the catalog instead of lower-casing blindly |
| `ConstantFoldingRewriter` | `IsNullable` and type family to evaluate comparisons safely |
| `SortProjectionsRewriter` | Optional: sort by the column position in the table definition instead of alphabetically |

## 6. Design recommendations

1. **Schema-free rewriters first, schema-aware rewriters next**: keep two groups in the pipeline so that the pipeline still works without a catalog.
2. **Inject the catalog through the constructor** (`new NormalizeStarRewriter(catalog)`), not through a static, to keep rewriters testable.
3. **Be conservative**: if a table or column is not found, leave the node unchanged (the validator already reports `E200 UnknownTable` / `E201 UnknownColumn`).
4. **Scope handling**: a column name can be resolved against the tables of its own `SELECT` (or an outer one for correlated subqueries). Track CTEs and derived tables, which are not in the catalog.
5. **Optionally validate first**: run `SqlValidator.Validate(sql, catalog)` before rewriting and skip schema-aware rewriters if the query has errors.
6. **Tests**: build a catalog like `ValidationTestCatalog.Create()` in `Cyqwel.Library.Tests` and test each rewriter with and without the catalog.
