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

| Rewriter | Effet | Usage du schéma |
|---|---|---|
| `NormalizeLikeRewriter` | `LIKE 'abc'` sans joker devient `= 'abc'`, `NOT LIKE` devient `<>`. | Aucun |
| `NormalizeCastRewriter` | `CONVERT(type, x)` devient `CAST(x AS type)`, les alias de types sont unifiés (`INTEGER`, `INT4` deviennent `INT`). | Aucun |
| `NormalizeCaseRewriter` | `ELSE NULL` est supprimé, `IIF(c, a, b)` devient `CASE WHEN c THEN a ELSE b END`. | Aucun |
| `NormalizeNegationRewriter` | `-(-x)`, `x * 1`, `x / 1`, `x + 0`, `x - 0` deviennent `x`. | Aucun |
| `ParameterizeLiteralsRewriter` | Remplace tous les littéraux (sauf `NULL`) par `?`. | Aucun |
| `NormalizeIdentifierQuotingRewriter` | Retire les guillemets des identifiants simples non réservés. | Aucun |
| `NormalizeSetOperationsRewriter` | Trie les branches de `UNION` / `INTERSECT`. `EXCEPT` n'est pas réordonné. | Aucun |
| `SortJoinsRewriter` | Ordonne les deux tables d'un `INNER JOIN` simple. Ignoré avec une projection `*`. | Aucun |
| `NormalizeGroupByOrdinalRewriter` | `GROUP BY 1` devient l'expression projetée (sauf agrégat). | Aucun |
| `HavingToWhereRewriter` | Déplace dans `WHERE` les conditions de `HAVING` sans agrégat ni alias de projection. | Aucun |
| `NormalizeExistsRewriter` | Remplace la projection d'un `EXISTS` par `1` (sauf agrégat). | Aucun |
| `RemoveTrailingSemicolonAndCommentsRewriter` | Supprime les hints de table et de jointure. Le `;` final et les commentaires sont déjà ignorés par le parseur. | Aucun |
| `CteInliningRewriter` | Remplace par une sous-requête une CTE utilisée une seule fois (hors récursive, avec colonnes ou matérialisation). | Aucun |
| `DerivedTableFlatteningRewriter` | `SELECT * FROM (SELECT ...) x` sans autre clause devient la sous-requête. | Aucun |
| `NormalizeStarRewriter` | Développe `*` et `t.*` en liste de colonnes, `COUNT(col)` devient `COUNT(*)` si `col` est NOT NULL. | Requis : sans schéma, aucun changement. |
| `RemoveRedundantGroupByRewriter` | Retire du `GROUP BY` les colonnes égales à un littéral dans `WHERE`. | Avec schéma, retire aussi les colonnes déterminées par une clé primaire ou unique. |
| `FixedPointRewriter` | Réapplique une séquence de rewriters jusqu'à stabilité du SQL généré. | Aucun |
| `NormalizationLevels` | Pipelines `Syntactic`, `Semantic`, `Structural` et `CanonicalHash` (SHA-256 du SQL normalisé). | Optionnel, transmis aux rewriters concernés. |

Notes :
- `FETCH FIRST n ROWS ONLY` est déjà analysé comme un `LIMIT` par le parseur : `NormalizeTopLimitRewriter` n'a rien à convertir.
- `LEFT OUTER JOIN` et `LEFT JOIN` produisent le même AST : `OuterJoinNormalizationRewriter` n'a rien à convertir.