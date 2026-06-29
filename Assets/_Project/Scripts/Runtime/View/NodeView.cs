using UnityEngine;

namespace Hocus.Runtime.View
{
    /// <summary>
    /// Scene-side proxy for a graph node. Provides world-space position and
    /// node identity to gameplay actors (<see cref="Hocus.Runtime.Gameplay.PlayerPawn"/>).
    /// </summary>
    /// <remarks>
    /// Minimal stub for P3 compilation. Full visual implementation
    /// (mesh, material, highlight, edge renderers) is deferred to P2.
    /// </remarks>
    public class NodeView : MonoBehaviour
    {
        [SerializeField] private int _nodeId;

        /// <summary>World-space position of this node. Mirrors <c>transform.position</c>.</summary>
        public Vector3 Position => transform.position;

        /// <summary>The graph node id this view represents.</summary>
        public int NodeId => _nodeId;

        /// <summary>
        /// Configures this view with a node id and world position.
        /// Called by <c>LevelRenderer</c> when spawning nodes, and by tests.
        /// </summary>
        public void Initialize(int nodeId, Vector3 worldPosition)
        {
            _nodeId = nodeId;
            transform.position = worldPosition;
        }
    }
}
