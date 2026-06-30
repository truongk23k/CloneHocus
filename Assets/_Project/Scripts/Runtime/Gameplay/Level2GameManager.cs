using UnityEngine;
using Hocus.Runtime.Data;

namespace Hocus.Runtime.Gameplay
{
    /// <summary>
    /// Level 2 — "Impossible crossing" illusion.
    ///
    /// The key "ảo" trick:
    ///   Node  0 = (1,0,3)  lives at world Y=0.
    ///   Node  5 = (0,1,2)  lives at world Y=1.
    ///   In isometric projection both nodes map to the EXACT SAME screen pixel:
    ///     screen_x = (x-z)*0.707 = -1.41   (same for both)
    ///     screen_y = (x+z)*0.408 + Y*0.816 = 1.63 (same for both)
    ///   When the cube arrives at node 5 it appears to have teleported
    ///   back to the start — the Hocus impossible-structure illusion.
    ///
    ///   The left column (x-z = -2) holds rails for TWO stacked segments:
    ///     0→1  (Y=0, going DOWN in screen)
    ///     5→6  (Y=1, going UP  in screen)
    ///   They visually fuse into one continuous vertical rail, even though
    ///   they are one floor apart.
    ///
    /// Screen layout (x-z horizontal, x+z+2Y vertical):
    ///
    ///   screen_y=6 :  [6]──[7]──[8]──[9]──[10] GOAL
    ///                   ↑
    ///   screen_y=4 :  [0][5]──[4]        (0 and 5 OVERLAP on screen)
    ///                   ↓    ↑
    ///   screen_y=2 :  [1]──[2]──[3]
    ///
    /// Path:
    ///   0→1  swipe DOWN   (Y=0, left col)
    ///   1→2  swipe RIGHT  (Y=0, bottom)
    ///   2→3  swipe RIGHT  (Y=0, bottom)
    ///   3→4  swipe LEFT   (Y: 0→1, rising ramp — dir XZ=(-1,0,+1))
    ///   4→5  swipe LEFT   (Y=1, left col at upper floor)
    ///   5→6  swipe UP     (Y=1, rises to top row)
    ///   6→7  swipe RIGHT  (Y=1, top row)
    ///   7→8  swipe RIGHT
    ///   8→9  swipe RIGHT
    ///   9→10 swipe RIGHT  → GOAL at right
    /// </summary>
    public sealed class Level2GameManager : HocusLevelBase
    {
        private static readonly NodeData[] _nodes =
        {
            //                        x   y   z
            new NodeData( 0, new Vector3Int(1, 0,  3)),  // START
            new NodeData( 1, new Vector3Int(0, 0,  2)),
            new NodeData( 2, new Vector3Int(1, 0,  1)),
            new NodeData( 3, new Vector3Int(2, 0,  0)),
            new NodeData( 4, new Vector3Int(1, 1,  1)),  // rises to Y=1
            new NodeData( 5, new Vector3Int(0, 1,  2)),  // ← same screen pos as node 0!
            new NodeData( 6, new Vector3Int(1, 1,  3)),
            new NodeData( 7, new Vector3Int(2, 1,  2)),
            new NodeData( 8, new Vector3Int(3, 1,  1)),
            new NodeData( 9, new Vector3Int(4, 1,  0)),
            new NodeData(10, new Vector3Int(5, 1, -1)),  // GOAL (right side)
        };

        private static readonly EdgeData[] _edges =
        {
            new EdgeData(0,  1),
            new EdgeData(1,  2),
            new EdgeData(2,  3),
            new EdgeData(3,  4),
            new EdgeData(4,  5),
            new EdgeData(5,  6),
            new EdgeData(6,  7),
            new EdgeData(7,  8),
            new EdgeData(8,  9),
            new EdgeData(9, 10),
        };

        protected override NodeData[] Nodes   => _nodes;
        protected override EdgeData[] Edges   => _edges;
        protected override int        StartId => 0;
        protected override int        GoalId  => 10;

        // Screen-space centre:
        //   x-z range [-2, 6] → centre x-z = 2
        //   (x+z+2Y) range [2, 6] → centre = 4
        // At Y=0.5: x+z = 3, x-z = 2 → world (2.5, 0.5, 0.5)
        protected override Vector3 CamTarget => new Vector3(2.5f, 0.5f, 0.5f);

        // Level spans 8 screen-x units / √2 ≈ 5.66 world camera-right units.
        // For 16:9: ortho ≥ 5.66 / (16/9) / 2 ≈ 1.6 → use 2.2 with margin.
        protected override float OrthoSize => 2.2f;
    }
}
