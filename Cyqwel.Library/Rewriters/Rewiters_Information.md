# Sources of ideas for SQL rewriters

Resources to find ideas for normalization and rewrite rules.
Note: these references are listed from memory; check names and links before relying on them.

## Open source projects

- **Apache Calcite** (Java): hundreds of rewrite rules (`RelOptRule`) such as `FilterMergeRule`, `ProjectRemoveRule`, `ReduceExpressionsRule` (constant folding), `UnionMergeRule`, `AggregateRemoveRule`. Best starting point.
- **SQLGlot** (Python): the `optimizer` module has passes close to our needs: `qualify_columns`, `qualify_tables`, `normalize_identifiers`, `simplify`, `canonicalize`, `eliminate_subqueries`, `eliminate_joins`, `merge_subqueries`, `pushdown_predicates`, `unnest_subqueries`, `normalize`. The pass names also suggest a pipeline order.
- **SQLFluff** (Python): lint rules (casing, aliases, `COUNT(*)`, ordinal `ORDER BY`, etc.) that point to style variations to normalize.
- **Substrait**: specification of canonical, engine-independent plans. Useful to think about a canonical form.
- **Database engines**:
  - PostgreSQL: `src/backend/optimizer/prep`, `parser/analyze.c`.
  - DuckDB: `src/optimizer`, including the expression rewriter.
  - Trino: `sql/planner/iterative/rule`.
- **Text-to-SQL evaluation**: the **Spider** (Yale) and **BIRD** repositories contain evaluation scripts (`evaluation.py`, `exec_eval`) that compare queries through a normalized AST. Matches the gold vs predicted use case. The paper *Test-Suite Accuracy* (Zhong et al., 2020) covers comparison by execution.
- **Query equivalence**: **Cosette** and **SQLSolver** (equivalence checkers), **EvoSQL**.

## Books

- *Database System Concepts* (Silberschatz, Korth, Sudarshan): relational algebra and optimization, equivalence rules.
- *Database Systems: The Complete Book* (Garcia-Molina, Ullman, Widom): algebraic rewrite rules (selection pushdown, joins, etc.).
- *Readings in Database Systems* (the "Red Book", online): foundational optimizer papers.
- *SQL and Relational Theory* (C. J. Date): theory about equivalences, NULLs and SQL pitfalls. Useful to check which rewrites are really safe.
- *SQL Antipatterns* (Bill Karwin): common query shapes to normalize.
- *Modern SQL* (modern-sql.com, Markus Winand): dialect differences and equivalent forms.
- *Use The Index, Luke* (online, Winand): predicate equivalences and their execution impact.

## Reference papers

- Selinger et al., *Access Path Selection in a Relational Database Management System* (1979).
- Graefe, *The Cascades Framework for Query Optimization* (1995).
- Pirahesh, Hellerstein, Hasan, *Extensible/Rule Based Query Rewrite Optimization in Starburst* (1992): reference on rule-based rewriting.
- Chaudhuri, *An Overview of Query Optimization in Relational Systems* (PODS 1998).

## Where to start

1. Read the `optimizer` folder of **SQLGlot**: short and readable, covers normalization, qualification and simplification.
2. Look at the **Calcite** rules for expression simplification and filter merging.
3. Reuse the **Spider** evaluation scripts to see how queries are compared.
4. Keep *SQL and Relational Theory* at hand to check that a rewrite does not change semantics (NULLs, duplicates, ordering).

## Related files

- `Rewriters.md`: first list of normalization rewriters.
- `Rewriters_step2.md`: additional rewriter ideas.
- `SchemaUsage.md`: how to use `SqlSchemaCatalog` in schema-aware rewriters.
