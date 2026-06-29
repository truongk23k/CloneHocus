using System;
using System.Collections.Generic;
using Hocus.Runtime.Data;

namespace Hocus.Runtime.Graph
{
    /// <summary>
    /// Runtime adjacency-list representation of a level.
    /// Built once from <see cref="LevelData"/> at level load.
    /// Provides O(1) node lookup and O(1) edge queries.
    /// Contains no BFS, no validation, and no Unity dependencies.
    /// </summary>
    public sealed class LevelGraph
    {
        // Returned by GetNeighbors when nodeId does not exist — avoids null.
        private static readonly IReadOnlyCollection<int> EmptyNeighbors =
            new HashSet<int>();

        private readonly Dictionary<int, NodeData>      _nodes;
        private readonly Dictionary<int, HashSet<int>>  _adjacency;
        private readonly int                             _edgeCount;

        /// <summary>Number of nodes in the graph.</summary>
        public int NodeCount => _nodes.Count;

        /// <summary>
        /// Number of unique logical edges (undirected).
        /// Duplicate EdgeData entries in the source asset are counted once.
        /// </summary>
        public int EdgeCount => _edgeCount;

        /// <summary>All node ids present in the graph.</summary>
        public IEnumerable<int> NodeIds => _nodes.Keys;

        // ── Construction ──────────────────────────────────────────────────────

        /// <summary>
        /// Builds the graph from a <see cref="LevelData"/> asset.
        /// Edges whose endpoint ids are absent from nodes[] are silently skipped;
        /// <see cref="Hocus.Editor.Validation.LevelValidator"/> will surface them.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when data is null.</exception>
        public LevelGraph(LevelData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            NodeData[] nodes = data.Nodes ?? Array.Empty<NodeData>();
            EdgeData[] edges = data.Edges ?? Array.Empty<EdgeData>();

            _nodes     = new Dictionary<int, NodeData>(nodes.Length);
            _adjacency = new Dictionary<int, HashSet<int>>(nodes.Length);

            BuildNodes(nodes);
            _edgeCount = BuildEdges(edges);
        }

        /// <summary>
        /// Builds the graph directly from arrays.
        /// Used by unit tests and the level editor preview — avoids requiring
        /// a <see cref="LevelData"/> ScriptableObject instance.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when either array is null.</exception>
        public LevelGraph(NodeData[] nodes, EdgeData[] edges)
        {
            if (nodes == null) throw new ArgumentNullException(nameof(nodes));
            if (edges == null) throw new ArgumentNullException(nameof(edges));

            _nodes     = new Dictionary<int, NodeData>(nodes.Length);
            _adjacency = new Dictionary<int, HashSet<int>>(nodes.Length);

            BuildNodes(nodes);
            _edgeCount = BuildEdges(edges);
        }

        // ── Public Queries ────────────────────────────────────────────────────

        /// <summary>
        /// Returns the ids of all nodes directly connected to <paramref name="nodeId"/>.
        /// Returns an empty collection (never null) if the node does not exist.
        /// </summary>
        public IReadOnlyCollection<int> GetNeighbors(int nodeId)
        {
            return _adjacency.TryGetValue(nodeId, out HashSet<int> neighbors)
                ? neighbors
                : EmptyNeighbors;
        }

        /// <summary>
        /// Returns true if a direct edge exists between <paramref name="a"/>
        /// and <paramref name="b"/> in either direction.
        /// O(1): one dictionary lookup + one HashSet lookup.
        /// </summary>
        public bool IsConnected(int a, int b)
        {
            return _adjacency.TryGetValue(a, out HashSet<int> neighbors)
                && neighbors.Contains(b);
        }

        /// <summary>
        /// Attempts to retrieve the <see cref="NodeData"/> for a given id.
        /// Returns false without throwing if the id is absent.
        /// </summary>
        public bool TryGetNode(int nodeId, out NodeData node)
        {
            return _nodes.TryGetValue(nodeId, out node);
        }

        /// <summary>Returns true if the graph contains a node with this id.</summary>
        public bool ContainsNode(int nodeId)
        {
            return _nodes.ContainsKey(nodeId);
        }

        // ── Private Build ─────────────────────────────────────────────────────

        private void BuildNodes(NodeData[] nodes)
        {
            foreach (NodeData node in nodes)
            {
                _nodes[node.Id]     = node;
                _adjacency[node.Id] = new HashSet<int>();
            }
        }

        private int BuildEdges(EdgeData[] edges)
        {
            int count = 0;

            foreach (EdgeData edge in edges)
            {
                // Skip edges referencing nodes not in this graph.
                // LevelValidator is responsible for flagging these.
                if (!_adjacency.TryGetValue(edge.FromNodeId, out HashSet<int> fromSet)) continue;
                if (!_adjacency.TryGetValue(edge.ToNodeId,   out HashSet<int> toSet))   continue;

                // HashSet.Add returns false when the element already exists.
                // Only count each unique logical edge once.
                bool addedAB = fromSet.Add(edge.ToNodeId);
                bool addedBA = toSet.Add(edge.FromNodeId);

                if (addedAB && addedBA) count++;
            }

            return count;
        }
    }
}
