# SqlDiff

`SqlDiff.cs` is a port of sqlglot's [`diff.py`](https://github.com/tobymao/sqlglot/blob/main/sqlglot/diff.py), following it function by function. It computes the edit script between two SQL ASTs (for example gold vs predicted) with the Change Distiller algorithm. Unit tests are in `Cyqwel.Library.Tests/Diff/SqlDiffTest.cs`.

- [`sql_diff.md`](https://github.com/tobymao/sqlglot/blob/main/posts/sql_diff.md)
- [`diff.py`](https://github.com/tobymao/sqlglot/blob/main/sqlglot/diff.py)

## What is taken from `diff.py`

- **API**: the edits are `Insert`, `Remove`, `Move`, `Update` and `Keep`. `SqlDiff.Diff(source, target, matchings, deltaOnly, f, t, dialect)` corresponds to `diff()`, and the public `ChangeDistiller` class to sqlglot's one.
- **Pre-matching**: the `matchings` parameter is supported.
- **Algorithm**: the methods keep the same names and logic:
  - `ComputeMatchingSet`, `ComputeLeafMatchingSet`
  - `GenerateEditScript`, `GenerateMoveEdits`
  - `DiceCoefficient` with the bigram histogram cache
  - `ParentSimilarityScore`
  - `Lcs`
  - `GetExpressionLeaves`
  - `GetNonExpressionLeaves`
- **Rules**:
  - `SqlIdentifier` nodes are ignored as leaves (equivalent of `exp.Identifier`).
  - The `adjusted_t` threshold is 0.4 when there are 4 leaves or fewer.
  - `Move` edits are generated when the parent of an identical node has changed.
  - `Update` edits are generated when the node's own values differ.
- **Edit order**: it follows the breadth-first traversal, as in sqlglot.

## What differs because of the Cyqwel AST

- **Parent**: Cyqwel nodes have no parent pointer, so each node is wrapped in a private class that carries it. Each node also gets an integer identifier, in place of Python's `id()`.
- **Equality**: `source == target` is replaced by a comparison of the generated SQL. Cyqwel records compare their lists by reference and include `Span`, so their equality is not reliable.
- **Own values** (`_get_non_expression_leaves`): they are read by reflection. This is the only place where reflection remains.
- **Node types**: `Join` (side) becomes `JoinTable.Kind`, `Anonymous` becomes `FunctionCallExpression` (name compared case-insensitively), and `UPDATABLE` uses the Cyqwel equivalents (column, literal, table, data type, window). No equivalent was identified for `Alias`, `Boolean` and `Lambda`.
- **Tree copy**: the defensive copy when source and target share nodes is not ported, because the distinct wrappers make this case harmless.
- **Fragment rendering**: the Cyqwel SQL generator only accepts statements and expressions as root nodes. For other fragments (table names, clauses...), a structural rendering (node type, own values, children) is used instead. It only serves for similarity computation and identical-node detection.
