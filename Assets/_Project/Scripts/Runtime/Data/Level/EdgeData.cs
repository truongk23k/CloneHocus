using System;
using UnityEngine;

namespace Hocus.Runtime.Data
{
    /// <summary>
    /// One undirected connection between two nodes in a level graph.
    /// The cube can traverse this edge in either direction.
    /// </summary>
    [Serializable]
    public struct EdgeData
    {
        [SerializeField] private int _fromNodeId;
        [SerializeField] private int _toNodeId;

        /// <summary>
        /// Id of one endpoint. Matches a NodeData.Id in the same level's nodes array.
        /// The label "from" is editorial — the edge has no inherent direction.
        /// </summary>
        public int FromNodeId => _fromNodeId;

        /// <summary>
        /// Id of the other endpoint. Matches a NodeData.Id in the same level's nodes array.
        /// Must differ from FromNodeId — self-loops are structurally invalid.
        /// </summary>
        public int ToNodeId => _toNodeId;

        public EdgeData(int fromNodeId, int toNodeId)
        {
            _fromNodeId = fromNodeId;
            _toNodeId   = toNodeId;
        }
    }
}
