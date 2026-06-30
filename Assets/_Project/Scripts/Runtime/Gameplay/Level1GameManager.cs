using UnityEngine;
using Hocus.Runtime.Data;

namespace Hocus.Runtime.Gameplay
{
    /// <summary>
    /// Level 1 — 4-node U-shape.
    ///
    /// Screen layout (iso Y=45°, X=35.264°):
    ///   TL(0)        TR(3) GOAL
    ///     \              /
    ///   BL(1) ── BR(2)
    ///
    /// World positions:
    ///   0 = TL = (1,0, 1)  START
    ///   1 = BL = (0,0, 0)
    ///   2 = BR = (1,0,-1)
    ///   3 = TR = (2,0, 0)  GOAL
    /// </summary>
    public sealed class Level1GameManager : HocusLevelBase
    {
        private static readonly NodeData[] _nodes =
        {
            new NodeData(0, new Vector3Int(1, 0,  1)),  // TL — START
            new NodeData(1, new Vector3Int(0, 0,  0)),  // BL
            new NodeData(2, new Vector3Int(1, 0, -1)),  // BR
            new NodeData(3, new Vector3Int(2, 0,  0)),  // TR — GOAL
        };

        private static readonly EdgeData[] _edges =
        {
            new EdgeData(0, 1),
            new EdgeData(1, 2),
            new EdgeData(2, 3),
        };

        protected override NodeData[] Nodes     => _nodes;
        protected override EdgeData[] Edges     => _edges;
        protected override int        StartId   => 0;
        protected override int        GoalId    => 3;
        protected override Vector3    CamTarget => new Vector3(1f, 0f, 0f);
        protected override float      OrthoSize => 1.2f;
    }
}
