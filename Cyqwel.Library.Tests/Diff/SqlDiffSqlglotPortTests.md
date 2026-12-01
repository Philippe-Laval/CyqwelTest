# SqlDiffSqlglotPortTests

`SqlDiffSqlglotPortTests.cs` is an MSTest port of sqlglot's
[`tests/test_diff.py`](https://github.com/tobymao/sqlglot/blob/main/tests/test_diff.py), run against `SqlDiff`
(see `Cyqwel.Library/Diff/SqlDiff.md`).

Edits are compared as sets of `(kind, rendered SQL)` tuples, like the upstream tests compare sets of edits.
All 11 tests pass.

## Ported tests

| C# test | sqlglot test |
|---|---|
| `Simple` | `test_simple` |
| `Udf` | `test_udf` |
| `NodePositionChanged` | `test_node_position_changed` |
| `Cte` | `test_cte` |
| `Join` | `test_join` |
| `WindowFunctions` | `test_window_functions` |
| `PreMatchings` | `test_pre_matchings` |
| `Identifier` | `test_identifier` |
| `NonExpressionLeafDelta` | `test_non_expression_leaf_delta` |
| `EditScriptIsDeterministic` | determinism test (3 runs give the same edit sequence) |
| `CommentsDoNotAffectDiff` | `test_comments_do_not_affect_diff` |

## Adaptations to the Cyqwel AST

- **`SelectItem` wrappers**: Cyqwel wraps every projection in a `SelectItem`, so expectations also include the
  edits on that node, in addition to the edits on the expression itself.
- **`Simple`**: `a + b` vs `a - b` yields a single `Update`, because Cyqwel uses one `BinaryExpression` node for
  `+` and `-`. sqlglot has distinct node types and yields Remove + Insert + Move.
- **`Identifier`**: the aliases `c1`/`c2` yield Remove/Insert, without the alias `Update` expected by sqlglot.
- **Table renames**: the `Update` targets the `TableName` node and its inner identifier.
- **`CommentsDoNotAffectDiff`**: only checks that there is no delta. It does not check that the comment is parsed,
  because Cyqwel's comment API is not equivalent.
- **Fragments**: `SqlNode.ToSql` only supports statements/expressions as roots, so the test helper falls back to a
  structural rendering (node type + children) for other nodes.

## Not ported

These rely on sqlglot-only features:

- the `lambda` test;
- quoted UDF names;
- Oracle `MAX(x) KEEP (DENSE_RANK LAST ...)`;
- `test_dialect_aware_diff`;
- `test_none_args_are_not_treated_as_leaves`.
