# rewriters de normalisation

> In Cyqwel.Library.Rewriters, I have created some SqlRewriter. Can you suggest me some usefull SqlRewriter to normalize sql queries. 
> I want to be able to compared the modified sql queries more easely.

Voici des rewriters de normalisation utiles pour comparer des requêtes SQL (par exemple gold vs predicted). Ils sont classés par intérêt.

## Normalisation des identifiants et alias
- 1	LowercaseIdentifiersRewriter : met en minuscules les noms de tables et de colonnes, car Year, YEAR et year sont équivalents.
- 2	RemoveTableAliasRewriter : supprime les alias de table (concert AS T1) et réécrit les colonnes qualifiées (T1.name devient concert.name).
- 3	QualifyColumnsRewriter : qualifie toutes les colonnes avec leur table quand il n'y a qu'une table (name devient concert.name), 
ou l'inverse (UnqualifyColumnsRewriter) pour retirer les préfixes. Il faut choisir une seule convention.
- 4	RemoveAliasInSelectItemRewriter : existe déjà.

## Normalisation des expressions 
- 5	SortCommutativeOperandsRewriter : trie les opérandes des opérateurs commutatifs (=, <>, AND, OR, +, *), ce qui rend a = 1 AND b = 2 et b = 2 AND a = 1 identiques. 
- 6	NormalizeComparisonDirectionRewriter : met le littéral à droite (2014 = Year devient Year = 2014) et remplace > par < en inversant les côtés, par exemple 5 < x devient x > 5. 
- 7	FlattenAndOrRewriter : aplatit les arbres AND/OR imbriqués avant le tri, pour que la forme de l'arbre n'influence plus le résultat. 
- 8	NormalizeNotRewriter : remplace NOT (a = b) par a <> b, NOT IN par la forme équivalente, et applique De Morgan si besoin. 
- 9	BetweenToRangeRewriter : transforme x BETWEEN a AND b en x >= a AND x <= b. 
- 10 RemoveRedundantParenthesesRewriter : utile seulement si ton AST conserve les parenthèses.

## Normalisation des littéraux et fonctions 
- 11 NormalizeLiteralTypesRewriter : met '2014' et 2014 sous la même forme (les modèles de langage mettent souvent des guillemets sur les nombres). 
- 12 NormalizeStringQuotesRewriter : uniformise la casse des littéraux si la comparaison est insensible à la casse. 
- 13 NormalizeFunctionsRewriter : met les noms de fonctions dans une forme unique, par exemple COUNT(1) et COUNT(*), ou IFNULL/COALESCE/ISNULL. 
- 14 NormalizeBooleanLiteralsRewriter : rend équivalents TRUE, 1 et 'true'.

## Normalisation structurelle 
- 15 SortProjectionsRewriter : trie les colonnes du SELECT. À n'utiliser que si l'ordre des colonnes ne compte pas pour la comparaison. 
- 16 SortGroupByRewriter : trie les expressions du GROUP BY. 
- 17 RemoveDefaultOrderDirectionRewriter : supprime ASC, qui est la valeur par défaut. 
- 18 RemoveRedundantDistinctRewriter : supprime les DISTINCT inutiles (UNION déjà distinct, DISTINCT avec GROUP BY sur les mêmes colonnes). 
- 19 NormalizeJoinRewriter : transforme INNER JOIN en JOIN, et un FROM a, b WHERE a.x = b.x en JOIN ... ON. 
- 20 SubqueryToJoinRewriter ou son inverse : ton rewriter IN vers sous-select va dans ce sens. Il faut choisir une forme canonique pour IN, EXISTS et JOIN. 
- 21 RemoveLimitOffsetZeroRewriter : supprime OFFSET 0 et les LIMIT redondants.

## Ordre d'application conseillé
1.	Casse et alias (1, 2, 3)
2.	Littéraux et fonctions (11 à 14)
3.	Expressions (8, 9, 6)
4.	Aplatissement (7)
5.	Tri des opérandes (5)
6.	Structure (15 à 21)

Un point d'architecture : un NormalizationPipeline qui enchaîne une liste de rewriters, avec une méthode Normalize(SqlStatement), serait pratique. 
Tu pourrais l'appliquer aux deux requêtes, puis comparer les SQL générés ou faire une comparaison structurelle de l'AST.