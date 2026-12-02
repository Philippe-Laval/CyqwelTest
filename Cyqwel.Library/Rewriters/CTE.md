# CTE (Common Table Expression)

Une CTE (expression de table commune) est une requête nommée, définie avec `WITH` avant la requête principale, qu'on peut ensuite utiliser comme une table.

```sql
WITH commandes_recentes AS (
	SELECT id, client_id FROM orders WHERE date > '2024-01-01'
)
SELECT client_id FROM commandes_recentes
```

Ici `commandes_recentes` est la CTE. Elle sert à nommer une sous-requête, ce qui rend la requête plus lisible, et elle peut être référencée plusieurs fois.

## CteInliningRewriter

`CteInliningRewriter` remplace une CTE utilisée **une seule fois** par une sous-requête équivalente (table dérivée) :

```sql
SELECT client_id FROM (SELECT id, client_id FROM orders WHERE date > '2024-01-01') AS commandes_recentes
```

Les deux écritures sont équivalentes. En les ramenant à la même forme, on peut les comparer et détecter qu'elles font la même chose.

## Cas non traités

La CTE est laissée en place dans les cas suivants :

- elle est utilisée plusieurs fois (inliner dupliquerait la requête) ;
- elle est récursive (`WITH RECURSIVE`), car elle se référence elle-même ;
- elle a une liste de colonnes ou un indicateur de matérialisation (`MATERIALIZED`).
