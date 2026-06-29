using System;
using UnityEngine;

namespace Hocus.Runtime.Data
{
    /// <summary>
    /// One logical junction point in a level graph.
    /// The cube can rest on a node and traverse edges from it.
    /// </summary>
    [Serializable]
    public struct NodeData
    {
        [SerializeField] private int _id;
        [SerializeField] private Vector3Int _gridPosition;

        /// <summary>
        /// Unique identifier within its level. Used as the key in
        /// LevelGraph's adjacency list and for all graph operations.
        /// Must be ≥ 0. Two nodes in the same level must never share an id.
        /// </summary>
        public int Id => _id;

        /// <summary>
        /// Position on the isometric integer grid (x, y, z).
        /// y = height axis. Two nodes at different y but identical (x,z)
        /// produce the impossible-geometry illusion in isometric projection.
        /// Unit = one isometric grid cell. Never use world-space floats here.
        /// </summary>
        public Vector3Int GridPosition => _gridPosition;

        public NodeData(int id, Vector3Int gridPosition)
        {
            _id          = id;
            _gridPosition = gridPosition;
        }
    }
}
