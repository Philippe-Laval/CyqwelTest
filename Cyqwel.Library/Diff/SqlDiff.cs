using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Cyqwel.Ast;
using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Visitors;

namespace Cyqwel.Library.Diff
{
    /// <summary>Base type of all edits produced by <see cref="SqlDiff"/>.</summary>
    public abstract record SqlEdit;

    /// <summary>Indicates that a new node has been inserted.</summary>
    public sealed record Insert(SqlNode Expression) : SqlEdit;

    /// <summary>Indicates that an existing node has been removed.</summary>
    public sealed record Remove(SqlNode Expression) : SqlEdit;

    /// <summary>Indicates that an existing node's position within the tree has changed.</summary>
    public sealed record Move(SqlNode Source, SqlNode Target) : SqlEdit;

    /// <summary>Indicates that an existing node has been updated.</summary>
    public sealed record Update(SqlNode Source, SqlNode Target) : SqlEdit;

    /// <summary>Indicates that an existing node hasn't been changed.</summary>
    public sealed record Keep(SqlNode Source, SqlNode Target) : SqlEdit;

    /// <summary>
    /// Port of sqlglot's <c>diff.py</c>: computes the edit script between two SQL ASTs.
    /// </summary>
    public static class SqlDiff
    {
        /// <summary>
        /// Returns the list of changes between the source and the target expressions.
        /// </summary>
        /// <param name="source">The source expression.</param>
        /// <param name="target">The target expression against which the diff is calculated.</param>
        /// <param name="matchings">Pre-matched node pairs (same node instances as in the trees) used to help the heuristics.</param>
        /// <param name="deltaOnly">Excludes all <see cref="Keep"/> edits from the diff.</param>
        /// <param name="f">Dice coefficient threshold (see <see cref="ChangeDistiller"/>).</param>
        /// <param name="t">Leaf similarity threshold (see <see cref="ChangeDistiller"/>).</param>
        /// <param name="dialect">Dialect used to generate SQL for similarity computation.</param>
        public static IReadOnlyList<SqlEdit> Diff(
            SqlNode source,
            SqlNode target,
            IReadOnlyList<(SqlNode Source, SqlNode Target)>? matchings = null,
            bool deltaOnly = false,
            double f = 0.6,
            double t = 0.6,
            SqlDialect? dialect = null)
        {
            return new ChangeDistiller(f, t, dialect).Diff(source, target, matchings, deltaOnly);
        }

        /// <summary>Returns true when the two trees produce no edit other than <see cref="Keep"/>.</summary>
        public static bool AreEquivalent(SqlNode source, SqlNode target, SqlDialect? dialect = null) =>
            Diff(source, target, deltaOnly: true, dialect: dialect).Count == 0;
    }

    /// <summary>
    /// The implementation of the Change Distiller algorithm described by Beat Fluri and Martin Pinzger in
    /// their paper https://ieeexplore.ieee.org/document/4339230, which in turn is based on the algorithm by
    /// Chawathe et al. described in http://ilpubs.stanford.edu:8090/115/1/1995-46.pdf.
    /// </summary>
    public sealed class ChangeDistiller
    {
        private static readonly SqlGenerationOptions GenerationOptions = new() { PrettyPrint = false };

        private readonly double _f;
        private readonly double _t;
        private readonly SqlDialect _dialect;

        private DNode _source = null!;
        private DNode _target = null!;
        private Dictionary<int, DNode> _sourceIndex = [];
        private Dictionary<int, DNode> _targetIndex = [];
        private HashSet<int> _unmatchedSourceNodes = [];
        private HashSet<int> _unmatchedTargetNodes = [];
        private Dictionary<int, Dictionary<string, int>> _bigramHistoCache = [];

        public ChangeDistiller(double f = 0.6, double t = 0.6, SqlDialect? dialect = null)
        {
            _f = f;
            _t = t;
            _dialect = dialect ?? SqlDialects.Sqlite;
        }

        /// <summary>
        /// Wrapper around a <see cref="SqlNode"/> carrying the parent link and a unique id
        /// (the Cyqwel AST is immutable and has no parent pointer, unlike sqlglot expressions).
        /// </summary>
        private sealed class DNode
        {
            public DNode(int id, SqlNode node, DNode? parent)
            {
                Id = id;
                Node = node;
                Parent = parent;
            }

            public int Id { get; }
            public SqlNode Node { get; }
            public DNode? Parent { get; }
            public List<DNode> Children { get; } = [];
            public string? Sql { get; set; }

            public IEnumerable<DNode> Bfs()
            {
                var queue = new Queue<DNode>();
                queue.Enqueue(this);
                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    yield return current;
                    foreach (var child in current.Children)
                    {
                        queue.Enqueue(child);
                    }
                }
            }

            /// <summary>Equivalent of sqlglot's <c>iter_expressions()</c>.</summary>
            public IEnumerable<DNode> IterExpressions() => Children;
        }

        private static DNode Build(SqlNode node, DNode? parent, ref int nextId)
        {
            var result = new DNode(nextId++, node, parent);
            foreach (var child in node.Children())
            {
                result.Children.Add(Build(child, result, ref nextId));
            }

            return result;
        }

        // Counterpart of sqlglot's IGNORED_LEAF_EXPRESSION_TYPES (exp.Identifier).
        private static bool IsIgnoredLeaf(DNode node) => node.Node is SqlIdentifier;

        // Counterpart of sqlglot's UPDATABLE_EXPRESSION_TYPES.
        private static bool IsUpdatable(SqlNode node) =>
            node is ColumnExpression or LiteralExpression or TableName or NamedTable or SqlDataType or WindowExpression;

        public IReadOnlyList<SqlEdit> Diff(
            SqlNode source,
            SqlNode target,
            IReadOnlyList<(SqlNode Source, SqlNode Target)>? matchings = null,
            bool deltaOnly = false)
        {
            var nextId = 0;
            _source = Build(source, null, ref nextId);
            _target = Build(target, null, ref nextId);

            _sourceIndex = _source.Bfs().Where(n => !IsIgnoredLeaf(n)).ToDictionary(n => n.Id);
            _targetIndex = _target.Bfs().Where(n => !IsIgnoredLeaf(n)).ToDictionary(n => n.Id);

            var preMatchedNodes = new Dictionary<int, int>();
            if (matchings is not null)
            {
                var sourceByRef = new Dictionary<SqlNode, int>(ReferenceEqualityComparer.Instance);
                foreach (var n in _sourceIndex.Values)
                {
                    sourceByRef.TryAdd(n.Node, n.Id);
                }

                var targetByRef = new Dictionary<SqlNode, int>(ReferenceEqualityComparer.Instance);
                foreach (var n in _targetIndex.Values)
                {
                    targetByRef.TryAdd(n.Node, n.Id);
                }

                foreach (var (s, tg) in matchings)
                {
                    preMatchedNodes[sourceByRef[s]] = targetByRef[tg];
                }
            }

            _unmatchedSourceNodes = [.. _sourceIndex.Keys.Except(preMatchedNodes.Keys)];
            _unmatchedTargetNodes = [.. _targetIndex.Keys.Except(preMatchedNodes.Values)];
            _bigramHistoCache = [];

            var matchingSet = ComputeMatchingSet();
            matchingSet.UnionWith(preMatchedNodes.Select(kv => (kv.Key, kv.Value)));

            var matchingDict = new Dictionary<int, int>();
            foreach (var (s, tg) in matchingSet)
            {
                matchingDict[s] = tg;
            }

            return GenerateEditScript(matchingDict, deltaOnly);
        }

        private List<SqlEdit> GenerateEditScript(Dictionary<int, int> matchings, bool deltaOnly)
        {
            var editScript = new List<SqlEdit>();

            foreach (var removedNodeId in _sourceIndex.Keys)
            {
                if (_unmatchedSourceNodes.Contains(removedNodeId))
                {
                    editScript.Add(new Remove(_sourceIndex[removedNodeId].Node));
                }
            }

            foreach (var insertedNodeId in _targetIndex.Keys)
            {
                if (_unmatchedTargetNodes.Contains(insertedNodeId))
                {
                    editScript.Add(new Insert(_targetIndex[insertedNodeId].Node));
                }
            }

            foreach (var keptSourceNodeId in _sourceIndex.Keys)
            {
                if (!matchings.TryGetValue(keptSourceNodeId, out var keptTargetNodeId))
                {
                    continue;
                }

                var sourceNode = _sourceIndex[keptSourceNodeId];
                var targetNode = _targetIndex[keptTargetNodeId];

                // Cyqwel nodes are records with reference-based list equality and a Span: compare generated SQL instead.
                var identicalNodes = SqlOf(sourceNode) == SqlOf(targetNode);

                if (!IsUpdatable(sourceNode.Node) || identicalNodes)
                {
                    if (identicalNodes)
                    {
                        var sourceParent = sourceNode.Parent;
                        var targetParent = targetNode.Parent;

                        if ((sourceParent is not null && targetParent is null)
                            || (sourceParent is null && targetParent is not null)
                            || (sourceParent is not null
                                && targetParent is not null
                                && !(matchings.TryGetValue(sourceParent.Id, out var matchedParent)
                                    && matchedParent == targetParent.Id)))
                        {
                            editScript.Add(new Move(sourceNode.Node, targetNode.Node));
                        }
                    }
                    else
                    {
                        editScript.AddRange(GenerateMoveEdits(sourceNode, targetNode, matchings));
                    }

                    var sourceNonExpressionLeaves = GetNonExpressionLeaves(sourceNode.Node);
                    var targetNonExpressionLeaves = GetNonExpressionLeaves(targetNode.Node);

                    if (!DictionaryEquals(sourceNonExpressionLeaves, targetNonExpressionLeaves))
                    {
                        editScript.Add(new Update(sourceNode.Node, targetNode.Node));
                    }
                    else if (!deltaOnly)
                    {
                        editScript.Add(new Keep(sourceNode.Node, targetNode.Node));
                    }
                }
                else
                {
                    editScript.Add(new Update(sourceNode.Node, targetNode.Node));
                }
            }

            return editScript;
        }

        private List<Move> GenerateMoveEdits(DNode source, DNode target, Dictionary<int, int> matchings)
        {
            var sourceArgs = ExpressionOnlyArgs(source).Select(e => e.Id).ToList();
            var targetArgs = ExpressionOnlyArgs(target).Select(e => e.Id).ToList();

            var argsLcs = Lcs(sourceArgs, targetArgs, (l, r) => matchings.TryGetValue(l, out var m) && m == r).ToHashSet();

            var moveEdits = new List<Move>();
            foreach (var a in sourceArgs)
            {
                if (!argsLcs.Contains(a) && !_unmatchedSourceNodes.Contains(a))
                {
                    moveEdits.Add(new Move(_sourceIndex[a].Node, _targetIndex[matchings[a]].Node));
                }
            }

            return moveEdits;
        }

        private HashSet<(int, int)> ComputeMatchingSet()
        {
            var leavesMatchingSet = ComputeLeafMatchingSet();
            var matchingSet = new HashSet<(int, int)>(leavesMatchingSet);

            var matchedTargetLeaves = new Dictionary<int, List<int>>();
            foreach (var (sourceLeafId, targetLeafId) in leavesMatchingSet)
            {
                if (!matchedTargetLeaves.TryGetValue(sourceLeafId, out var list))
                {
                    matchedTargetLeaves[sourceLeafId] = list = [];
                }

                list.Add(targetLeafId);
            }

            var orderedUnmatchedSourceNodes = _source.Bfs().Select(n => n.Id)
                .Where(_unmatchedSourceNodes.Contains).ToList();
            var orderedUnmatchedTargetNodes = _target.Bfs().Select(n => n.Id)
                .Where(_unmatchedTargetNodes.Contains).ToList();

            var targetLeafIdsCache = new Dictionary<int, HashSet<int>>();

            foreach (var sourceNodeId in orderedUnmatchedSourceNodes)
            {
                var sourceNode = _sourceIndex[sourceNodeId];
                HashSet<int>? sourceLeafIds = null;
                var sourceLeavesNum = 0;
                List<int> candidateTargetLeafIds = [];

                foreach (var targetNodeId in orderedUnmatchedTargetNodes)
                {
                    var targetNode = _targetIndex[targetNodeId];
                    if (!IsSameType(sourceNode, targetNode))
                    {
                        continue;
                    }

                    if (sourceLeafIds is null)
                    {
                        sourceLeafIds = GetExpressionLeaves(sourceNode).Select(l => l.Id).ToHashSet();
                        sourceLeavesNum = sourceLeafIds.Count;
                        candidateTargetLeafIds = sourceLeafIds
                            .SelectMany(id => matchedTargetLeaves.TryGetValue(id, out var l) ? l : [])
                            .ToList();
                    }

                    if (!targetLeafIdsCache.TryGetValue(targetNodeId, out var targetLeafIds))
                    {
                        targetLeafIds = GetExpressionLeaves(targetNode).Select(l => l.Id).ToHashSet();
                        targetLeafIdsCache[targetNodeId] = targetLeafIds;
                    }

                    var targetLeavesNum = targetLeafIds.Count;
                    var maxLeavesNum = Math.Max(sourceLeavesNum, targetLeavesNum);
                    double leafSimilarityScore;
                    if (maxLeavesNum > 0)
                    {
                        var commonLeavesNum = candidateTargetLeafIds.Count(targetLeafIds.Contains);
                        leafSimilarityScore = (double)commonLeavesNum / maxLeavesNum;
                    }
                    else
                    {
                        leafSimilarityScore = 0.0;
                    }

                    var adjustedT = Math.Min(sourceLeavesNum, targetLeavesNum) > 4 ? _t : 0.4;

                    if (leafSimilarityScore >= 0.8
                        || (leafSimilarityScore >= adjustedT && DiceCoefficient(sourceNode, targetNode) >= _f))
                    {
                        matchingSet.Add((sourceNodeId, targetNodeId));
                        _unmatchedSourceNodes.Remove(sourceNodeId);
                        _unmatchedTargetNodes.Remove(targetNodeId);
                        orderedUnmatchedTargetNodes.Remove(targetNodeId);
                        targetLeafIdsCache.Remove(targetNodeId);
                        break;
                    }
                }
            }

            return matchingSet;
        }

        private HashSet<(int, int)> ComputeLeafMatchingSet()
        {
            var candidateMatchings = new PriorityQueue<(DNode Source, DNode Target), (double, int, int)>();
            var sourceExpressionLeaves = GetExpressionLeaves(_source).ToList();
            var targetExpressionLeaves = GetExpressionLeaves(_target).ToList();
            var count = 0;
            foreach (var sourceLeaf in sourceExpressionLeaves)
            {
                foreach (var targetLeaf in targetExpressionLeaves)
                {
                    if (IsSameType(sourceLeaf, targetLeaf))
                    {
                        var similarityScore = DiceCoefficient(sourceLeaf, targetLeaf);
                        if (similarityScore >= _f)
                        {
                            candidateMatchings.Enqueue(
                                (sourceLeaf, targetLeaf),
                                (-similarityScore, -ParentSimilarityScore(sourceLeaf, targetLeaf), count++));
                        }
                    }
                }
            }

            // Pick best matchings based on the highest score
            var matchingSet = new HashSet<(int, int)>();
            while (candidateMatchings.TryDequeue(out var pair, out _))
            {
                var (sourceLeaf, targetLeaf) = pair;
                if (_unmatchedSourceNodes.Contains(sourceLeaf.Id) && _unmatchedTargetNodes.Contains(targetLeaf.Id))
                {
                    matchingSet.Add((sourceLeaf.Id, targetLeaf.Id));
                    _unmatchedSourceNodes.Remove(sourceLeaf.Id);
                    _unmatchedTargetNodes.Remove(targetLeaf.Id);
                }
            }

            return matchingSet;
        }

        private double DiceCoefficient(DNode source, DNode target)
        {
            var sourceHisto = BigramHisto(source);
            var targetHisto = BigramHisto(target);

            var totalGrams = sourceHisto.Values.Sum() + targetHisto.Values.Sum();
            if (totalGrams == 0)
            {
                return SqlOf(source) == SqlOf(target) ? 1.0 : 0.0;
            }

            var overlapLen = 0;
            foreach (var g in sourceHisto.Keys.Intersect(targetHisto.Keys))
            {
                overlapLen += Math.Min(sourceHisto[g], targetHisto[g]);
            }

            return 2.0 * overlapLen / totalGrams;
        }

        private Dictionary<string, int> BigramHisto(DNode expression)
        {
            if (_bigramHistoCache.TryGetValue(expression.Id, out var cached))
            {
                return cached;
            }

            var expressionStr = SqlOf(expression);
            var count = Math.Max(0, expressionStr.Length - 1);
            var bigramHisto = new Dictionary<string, int>();
            for (var i = 0; i < count; i++)
            {
                var gram = expressionStr.Substring(i, 2);
                bigramHisto[gram] = bigramHisto.GetValueOrDefault(gram) + 1;
            }

            _bigramHistoCache[expression.Id] = bigramHisto;
            return bigramHisto;
        }

        private string SqlOf(DNode node) => node.Sql ??= Render(node);

        // The SQL generator only accepts statements / expressions as root nodes: other fragments
        // (table names, clauses...) fall back to a structural rendering used for similarity only.
        private string Render(DNode node)
        {
            try
            {
                return node.Node.ToSql(_dialect, GenerationOptions);
            }
            catch (NotSupportedException)
            {
                var values = string.Join(",", GetNonExpressionLeaves(node.Node).Select(kv => $"{kv.Key}={kv.Value}"));
                var children = string.Join(",", node.Children.Select(SqlOf));
                return $"{node.Node.GetType().Name}[{values}]({children})";
            }
        }

        private static IEnumerable<DNode> GetExpressionLeaves(DNode expression)
        {
            var hasChildExprs = false;

            foreach (var node in expression.IterExpressions())
            {
                if (!IsIgnoredLeaf(node))
                {
                    hasChildExprs = true;
                    foreach (var leaf in GetExpressionLeaves(node))
                    {
                        yield return leaf;
                    }
                }
            }

            if (!hasChildExprs)
            {
                yield return expression;
            }
        }

        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> ScalarProperties = new();

        private static bool IsNodeType(Type type)
        {
            if (typeof(SqlNode).IsAssignableFrom(type))
            {
                return true;
            }

            if (type == typeof(string))
            {
                return false;
            }

            var enumerable = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                ? type
                : type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
            return enumerable is not null && IsNodeType(enumerable.GetGenericArguments()[0]);
        }

        /// <summary>
        /// Equivalent of sqlglot's <c>_get_non_expression_leaves</c>: the node's own values that are not child nodes.
        /// </summary>
        private static Dictionary<string, string> GetNonExpressionLeaves(SqlNode node)
        {
            var properties = ScalarProperties.GetOrAdd(node.GetType(), static type => type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetIndexParameters().Length == 0 && p.Name != nameof(SqlNode.Span) && !IsNodeType(p.PropertyType))
                .ToArray());

            var result = new Dictionary<string, string>();
            foreach (var property in properties)
            {
                var value = property.GetValue(node);
                if (value is null)
                {
                    continue;
                }

                result[property.Name] = value is not string && value is IEnumerable items
                    ? string.Join(",", items.Cast<object?>())
                    : value.ToString() ?? string.Empty;
            }

            return result;
        }

        private static bool DictionaryEquals(Dictionary<string, string> a, Dictionary<string, string> b) =>
            a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out var v) && v == kv.Value);

        private static bool IsSameType(DNode source, DNode target)
        {
            if (source.Node.GetType() == target.Node.GetType())
            {
                if (source.Node is JoinTable sourceJoin)
                {
                    return sourceJoin.Kind == ((JoinTable)target.Node).Kind;
                }

                if (source.Node is FunctionCallExpression sourceFunction)
                {
                    return string.Equals(
                        sourceFunction.Name.Value,
                        ((FunctionCallExpression)target.Node).Name.Value,
                        StringComparison.OrdinalIgnoreCase);
                }

                return true;
            }

            return false;
        }

        private static int ParentSimilarityScore(DNode? source, DNode? target)
        {
            if (source is null || target is null || source.Node.GetType() != target.Node.GetType())
            {
                return 0;
            }

            return 1 + ParentSimilarityScore(source.Parent, target.Parent);
        }

        private static IEnumerable<DNode> ExpressionOnlyArgs(DNode expression) =>
            expression.IterExpressions().Where(arg => !IsIgnoredLeaf(arg));

        /// <summary>Calculates the longest common subsequence.</summary>
        private static List<T> Lcs<T>(IReadOnlyList<T> seqA, IReadOnlyList<T> seqB, Func<T, T, bool> equal)
        {
            var lenA = seqA.Count;
            var lenB = seqB.Count;
            var lcsResult = new List<T>[lenA + 1, lenB + 1];

            for (var i = 0; i <= lenA; i++)
            {
                for (var j = 0; j <= lenB; j++)
                {
                    if (i == 0 || j == 0)
                    {
                        lcsResult[i, j] = [];
                    }
                    else if (equal(seqA[i - 1], seqB[j - 1]))
                    {
                        lcsResult[i, j] = [.. lcsResult[i - 1, j - 1], seqA[i - 1]];
                    }
                    else
                    {
                        lcsResult[i, j] = lcsResult[i - 1, j].Count > lcsResult[i, j - 1].Count
                            ? lcsResult[i - 1, j]
                            : lcsResult[i, j - 1];
                    }
                }
            }

            return lcsResult[lenA, lenB];
        }
    }
}
