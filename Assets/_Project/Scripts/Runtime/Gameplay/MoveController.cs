using System;
using System.Collections.Generic;
using Hocus.Runtime.Graph;
using Hocus.Runtime.View;

namespace Hocus.Runtime.Gameplay
{
    /// <summary>
    /// Validates and dispatches move requests on behalf of a <see cref="PlayerPawn"/>.
    /// Owns the node-id → <see cref="NodeView"/> lookup and bridges raw "tap node id"
    /// input events to the pawn's <see cref="PlayerPawn.MoveTo"/> coroutine.
    /// Plain C# — no MonoBehaviour dependency.
    /// </summary>
    /// <remarks>
    /// Call <see cref="Initialize"/> once after a level is loaded.
    /// All methods are safe to call before initialisation — they return false
    /// rather than throwing.
    /// </remarks>
    public sealed class MoveController
    {
        private PlayerPawn _pawn;
        private LevelGraph _graph;

        // Pre-allocated; rebuilt by Initialize. Readonly prevents accidental reassignment.
        private readonly Dictionary<int, NodeView> _nodeViews = new Dictionary<int, NodeView>();

        // ── Initialization ────────────────────────────────────────────────────

        /// <summary>
        /// Binds the controller to a pawn, a graph, and the scene-side node views.
        /// Safe to call more than once — rebinds to new data without allocation.
        /// </summary>
        /// <param name="pawn">The pawn to move. Must not be null.</param>
        /// <param name="graph">Runtime adjacency graph for the level. Must not be null.</param>
        /// <param name="nodeViews">
        /// All <see cref="NodeView"/> instances spawned for the level.
        /// Null entries are silently ignored. Must not be null.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="pawn"/>, <paramref name="graph"/>, or
        /// <paramref name="nodeViews"/> is null.
        /// </exception>
        public void Initialize(PlayerPawn pawn, LevelGraph graph, IReadOnlyList<NodeView> nodeViews)
        {
            if (pawn      == null) throw new ArgumentNullException(nameof(pawn));
            if (graph     == null) throw new ArgumentNullException(nameof(graph));
            if (nodeViews == null) throw new ArgumentNullException(nameof(nodeViews));

            _pawn  = pawn;
            _graph = graph;

            _nodeViews.Clear();
            for (int i = 0; i < nodeViews.Count; i++)
            {
                NodeView view = nodeViews[i];
                if (view != null) _nodeViews[view.NodeId] = view;
            }
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Returns true when the pawn may legally move to <paramref name="nodeId"/>
        /// right now. Zero heap allocations — safe to call every input frame.
        /// </summary>
        /// <remarks>
        /// Returns false when any of the following apply:
        /// <list type="bullet">
        ///   <item>Controller not yet initialised (pawn or graph null).</item>
        ///   <item>The pawn is already mid-move (<see cref="PlayerPawn.IsMoving"/>).</item>
        ///   <item>No <see cref="NodeView"/> registered for <paramref name="nodeId"/>.</item>
        ///   <item><paramref name="nodeId"/> equals the pawn's current node.</item>
        ///   <item>No direct edge exists between the current node and <paramref name="nodeId"/>.</item>
        /// </list>
        /// </remarks>
        public bool CanMoveTo(int nodeId)
        {
            if (_pawn == null || _graph == null)   return false;

            // Check IsMoving early — most common runtime rejection, cheapest test.
            if (_pawn.IsMoving)                    return false;

            if (!_nodeViews.ContainsKey(nodeId))   return false;
            if (nodeId == _pawn.CurrentNodeId)     return false;

            // IsConnected: one dict lookup + HashSet.Contains — O(1), no allocation.
            return _graph.IsConnected(_pawn.CurrentNodeId, nodeId);
        }

        /// <summary>
        /// Attempts to move the pawn to <paramref name="nodeId"/>.
        /// Starts the movement coroutine and returns true when the move is legal;
        /// returns false with no side-effects otherwise.
        /// </summary>
        public bool TryMoveTo(int nodeId)
        {
            if (!CanMoveTo(nodeId)) return false;

            _pawn.MoveTo(_nodeViews[nodeId]);
            return true;
        }
    }
}
