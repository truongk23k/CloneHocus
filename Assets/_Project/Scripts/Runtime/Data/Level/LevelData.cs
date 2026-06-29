using UnityEngine;

namespace Hocus.Runtime.Data
{
    /// <summary>
    /// Immutable data asset for one puzzle level.
    /// Defines the full graph (nodes + edges), start/goal markers,
    /// and editorial metadata. Contains no runtime logic.
    /// </summary>
    [CreateAssetMenu(fileName = "ch1_lv001", menuName = "Hocus/Level Data", order = 0)]
    public class LevelData : ScriptableObject
    {
        // ── Identity ──────────────────────────────────────────────────────────

        [Header("Identity")]

        [Tooltip("Stable machine-readable key. Format: ch{N}_lv{NNN}. Never change after asset creation.")]
        [SerializeField] private string _id;

        [Tooltip("Human-readable name shown in UI. Safe to change at any time.")]
        [SerializeField] private string _displayName;

        // ── Placement ─────────────────────────────────────────────────────────

        [Header("Placement")]

        [Tooltip("Chapter this level belongs to. 1-based.")]
        [Min(1)]
        [SerializeField] private int _chapter;

        [Tooltip("Position within the chapter. 1-based. Used by LevelRegistry to sort.")]
        [Min(1)]
        [SerializeField] private int _orderInChapter;

        // ── Graph ─────────────────────────────────────────────────────────────

        [Header("Graph")]

        [Tooltip("All junction points in this level. LevelGraph builds its adjacency list from this array.")]
        [SerializeField] private NodeData[] _nodes;

        [Tooltip("All traversable connections between nodes. Every edge is undirected.")]
        [SerializeField] private EdgeData[] _edges;

        [Tooltip("Id of the node where the cube spawns. Must match a NodeData.Id in nodes[].")]
        [SerializeField] private int _startNodeId;

        [Tooltip("Id of the node the player must reach to win. Must match a NodeData.Id in nodes[].")]
        [SerializeField] private int _goalNodeId;

        // ── Metrics ───────────────────────────────────────────────────────────

        [Header("Metrics")]

        [Tooltip("Minimum moves required to reach the goal. Set by LevelSolver via the Level Editor tool. Used to compute star rating post-win.")]
        [Min(0)]
        [SerializeField] private int _optimalMoves;

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Stable machine-readable key. Format: <c>ch{N}_lv{NNN}</c>.
        /// Used as the key in SaveSystem. Never rename after shipping.
        /// </summary>
        public string Id => _id;

        /// <summary>
        /// Display name shown in the chapter-select and HUD.
        /// Not used as an identifier — safe to localise or rename.
        /// </summary>
        public string DisplayName => _displayName;

        /// <summary>
        /// Chapter index this level belongs to. 1-based.
        /// </summary>
        public int Chapter => _chapter;

        /// <summary>
        /// Ordering position within its chapter. 1-based.
        /// LevelRegistry uses this to sort levels for sequential unlock.
        /// </summary>
        public int OrderInChapter => _orderInChapter;

        /// <summary>
        /// All nodes that make up this level's graph.
        /// LevelGraph reads this array once at level load to build its adjacency list.
        /// Do not mutate at runtime.
        /// </summary>
        public NodeData[] Nodes => _nodes;

        /// <summary>
        /// All undirected edges in this level's graph.
        /// LevelGraph registers each edge in both directions.
        /// Do not mutate at runtime.
        /// </summary>
        public EdgeData[] Edges => _edges;

        /// <summary>
        /// The node id where the cube is placed when the level starts.
        /// Must reference a valid id inside <see cref="Nodes"/>.
        /// </summary>
        public int StartNodeId => _startNodeId;

        /// <summary>
        /// The node id the player must reach to win.
        /// Must reference a valid id inside <see cref="Nodes"/>.
        /// </summary>
        public int GoalNodeId => _goalNodeId;

        /// <summary>
        /// BFS-computed minimum move count to reach the goal.
        /// Stored — not computed per load — to avoid runtime solver cost.
        /// Set once by the Level Editor tool when the level is authored.
        /// 0 means unset; LevelValidator will warn.
        /// </summary>
        public int OptimalMoves => _optimalMoves;
    }
}
