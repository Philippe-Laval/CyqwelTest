# Rewriters de normalisation (étape 2)

Idées complémentaires à `Rewriters.md` pour normaliser des requêtes SQL et faciliter leur comparaison.

## Expressions
- **NormalizeInListRewriter** : trie et dédoublonne les valeurs de `IN (3, 1, 2, 1)`, et transforme `x IN (a)` en `x = a`.
- **OrToInRewriter** : transforme `x = 1 OR x = 2` en `x IN (1, 2)`. L'inverse est possible, mais il faut choisir une seule forme.
- **NormalizeIsNullRewriter** : met `x = NULL` / `NULL = x` sous la forme `x IS NULL`, et `NOT x IS NULL` sous la forme `x IS NOT NULL`.
- **NormalizeLikeRewriter** : transforme `LIKE 'abc'` sans joker en `= 'abc'`, et uniformise la casse du motif si la comparaison ignore la casse.
- **ConstantFoldingRewriter** : évalue `1 + 1` en `2`, `1 = 1` en `TRUE`, et simplifie `x AND TRUE` en `x` ou `x OR FALSE` en `x`.
- **NormalizeCastRewriter** : unifie `CAST(x AS INT)`, `x::int` et `CONVERT(INT, x)`, ainsi que les alias de types (`INTEGER`, `INT`, `INT4`).
- **NormalizeCaseRewriter** : transforme `CASE WHEN x THEN a ELSE NULL END` en forme canonique, ou `IIF(c, a, b)` en `CASE`.
- **NormalizeNegationRewriter** : transforme `-(-x)` en `x`, `x * 1` en `x`, `x + 0` en `x`.

## Littéraux et dates
- **NormalizeDateLiteralRewriter** : unifie les formats de dates (`'2014-1-5'`, `'2014-01-05'`, `DATE '2014-01-05'`).
- **NormalizeNumericLiteralRewriter** : met `1.0`, `1.00` et `1` sous la même forme, supprime les zéros inutiles et uniformise `1e3`.
- **ParameterizeLiteralsRewriter** : remplace tous les littéraux par `?`. Utile pour comparer la structure seule, sans les valeurs.
- **NormalizeIdentifierQuotingRewriter** : retire ou uniformise les guillemets des identifiants (`"name"`, `[name]`, `` `name` ``, `name`).

## Structure
- **NormalizeSetOperationsRewriter** : trie les branches de `UNION` / `INTERSECT` (commutatifs) et transforme `UNION` en `UNION DISTINCT`.
- **SortJoinsRewriter** : réordonne les `INNER JOIN` commutatifs et normalise `a JOIN b ON a.x = b.x`, en triant les deux côtés du `ON`.
- **OuterJoinNormalizationRewriter** : transforme `RIGHT JOIN` en `LEFT JOIN` en inversant les tables, et `LEFT OUTER JOIN` en `LEFT JOIN`.
- **CteInliningRewriter** : remplace les CTE utilisées une seule fois par une sous-requête, ou l'inverse. C'est la forme canonique qui compte.
- **DerivedTableFlatteningRewriter** : aplatit `SELECT * FROM (SELECT ... FROM t) x` en `SELECT ... FROM t`.
- **NormalizeStarRewriter** : développe `SELECT *` en liste de colonnes (nécessite le schéma), ou `COUNT(1)` / `COUNT(col)` en `COUNT(*)` si la colonne n'est pas nullable.
- **NormalizeTopLimitRewriter** : transforme `TOP n`, `FETCH FIRST n ROWS ONLY` et `LIMIT n` en une seule forme (`LIMIT n`).
- **NormalizeOrderByRewriter** : remplace les positions ordinales (`ORDER BY 1`) par l'expression, et supprime `ORDER BY` dans les sous-requêtes, `UNION` ou `IN` quand il est sans effet.
- **NormalizeGroupByOrdinalRewriter** : remplace `GROUP BY 1` par l'expression correspondante.
- **RemoveRedundantGroupByRewriter** : retire les colonnes du `GROUP BY` déjà déterminées par une clé primaire ou une égalité avec un littéral.
- **HavingToWhereRewriter** : déplace dans `WHERE` les conditions de `HAVING` qui n'utilisent pas d'agrégat.
- **NormalizeExistsRewriter** : met `EXISTS (SELECT ...)` sous une forme canonique en remplaçant la projection par `1` ou `*`.
- **RemoveSchemaPrefixRewriter** : supprime `dbo.` / `public.` / le nom de base, ou les ajoute partout.
- **RemoveTrailingSemicolonAndCommentsRewriter** : supprime `;`, les commentaires `--` et `/* */`, ainsi que les hints (`WITH (NOLOCK)`).

## Pipeline et comparaison
- **FixedPointRewriter** : réapplique le pipeline jusqu'à ce que l'AST ne change plus. Utile quand un rewriter en rend un autre applicable (ex. : aplatir, puis trier).
- **Niveaux de normalisation** (`Syntactic`, `Semantic`, `Structural`) : permettent de choisir la rigueur de la comparaison (ex. : `ParameterizeLiterals` et `SortProjections` seulement dans le niveau le plus souple).
- **Hash canonique de l'AST** : après normalisation, comparer un hash du SQL généré. C'est rapide pour regrouper des requêtes équivalentes.

## Priorités
1. **Rapport gain/effort élevé** : `NormalizeInList`, `NormalizeIsNull`, `OrToIn`, `NormalizeTopLimit`, `NormalizeOrderByRewriter`, `RemoveSchemaPrefix`.
2. **Pour les requêtes générées par LLM** : `NormalizeDateLiteral`, `NormalizeNumericLiteral`, `ConstantFolding`, `OuterJoinNormalization`.
3. **À réserver au besoin** : `CteInlining`, `DerivedTableFlattening`, `NormalizeStar`, `RemoveRedundantGroupBy`, qui exigent soit le schéma, soit une analyse sémantique.


## Rewriters implémentés

| Rewriter | Effet | Usage du schéma |
|---|---|---|
| `NormalizeInListRewriter` | Trie et déduplique les `IN`. Une liste à une seule valeur devient `=` ou `<>`. | Aucun |
| `OrToInRewriter` | `a=1 OR a=2` devient `a IN (1,2)`. | Aucun |
| `NormalizeIsNullRewriter` | `= NULL` devient `IS NULL`, `NOT x IS NULL` devient `IS NOT NULL`. | Si la colonne est NOT NULL (hors jointure externe), le test devient constant. |
| `NormalizeTopLimitRewriter` | `TOP n` devient `LIMIT n`. | Aucun |
| `NormalizeOrderByRewriter` | `ORDER BY 1` est remplacé par l'expression projetée. L'`ORDER BY` inutile d'une sous-requête est supprimé. | Aucun |
| `RemoveSchemaPrefixRewriter` | Supprime le préfixe de schéma des tables et des qualifieurs de colonnes. | Le préfixe n'est retiré que s'il est le schéma de la table dans le catalogue et qu'aucune autre table n'a le même nom. |
| `NormalizeDateLiteralRewriter` | Uniformise les dates en `yyyy-MM-dd`. | Seules les colonnes de type date ou timestamp sont concernées. |
| `NormalizeNumericLiteralRewriter` | `1.00` devient `1`, `1.50` devient `1.5`. | Aucun |
| `ConstantFoldingRewriter` | Évalue l'arithmétique et les comparaisons constantes, simplifie `AND TRUE` et `OR FALSE`, retire `WHERE TRUE`. | `col = col` devient vrai si la colonne est NOT NULL. |
| `OuterJoinNormalizationRewriter` | `RIGHT JOIN` devient `LEFT JOIN` par échange des tables. | `LEFT JOIN` devient `INNER JOIN` si la clé étrangère est NOT NULL et que la colonne parente est unique. |

## TODO

Rewriters non implémentés :

### Expressions
- [ ] `NormalizeLikeRewriter`
- [ ] `NormalizeCastRewriter`
- [ ] `NormalizeCaseRewriter`
- [ ] `NormalizeNegationRewriter`

### Littéraux
- [ ] `ParameterizeLiteralsRewriter`
- [ ] `NormalizeIdentifierQuotingRewriter`

### Structure
- [ ] `NormalizeSetOperationsRewriter`
- [ ] `SortJoinsRewriter`
- [ ] `CteInliningRewriter`
- [ ] `DerivedTableFlatteningRewriter`
- [ ] `NormalizeStarRewriter`
- [ ] `NormalizeGroupByOrdinalRewriter`
- [ ] `RemoveRedundantGroupByRewriter`
- [ ] `HavingToWhereRewriter`
- [ ] `NormalizeExistsRewriter`
- [ ] `RemoveTrailingSemicolonAndCommentsRewriter`

### Pipeline et comparaison
- [ ] `FixedPointRewriter`
- [ ] Niveaux de normalisation (`Syntactic`, `Semantic`, `Structural`)
- [ ] Hash canonique de l'AST

### Écarts sur les rewriters implémentés
- [ ] `NormalizeTopLimitRewriter` : gérer `FETCH FIRST n ROWS ONLY`.
- [ ] `OuterJoinNormalizationRewriter` : gérer `LEFT OUTER JOIN` → `LEFT JOIN`.
