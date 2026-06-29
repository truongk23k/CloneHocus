using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Hocus.Runtime.Data;
using Hocus.Runtime.Graph;

namespace Hocus.Tests.Graph
{
    [TestFixture]
    public sealed class LevelSolverTests
    {
        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>
        /// Builds a LevelGraph from parallel id arrays and (from,to) edge pairs.
        /// Node grid positions are irrelevant for solver tests — all set to zero.
        /// </summary>
        private static LevelGraph BuildGraph(int[] nodeIds, (int from, int to)[] edgePairs)
        {
            var nodes = new NodeData[nodeIds.Length];
            for (int i = 0; i < nodeIds.Length; i++)
                nodes[i] = new NodeData(nodeIds[i], Vector3Int.zero);

            var edges = new EdgeData[edgePairs.Length];
            for (int i = 0; i < edgePairs.Length; i++)
                edges[i] = new EdgeData(edgePairs[i].from, edgePairs[i].to);

            return new LevelGraph(nodes, edges);
        }

        private static LevelSolver BuildSolver(int[] nodeIds, (int from, int to)[] edgePairs)
            => new LevelSolver(BuildGraph(nodeIds, edgePairs));

        // ── FindShortestPath ──────────────────────────────────────────────────

        [Test]
        public void FindShortestPath_LinearGraph_ReturnsOptimalPath()
        {
            // Graph: 0 ── 1 ── 2 ── 3
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2, 3 },
                new[] { (0, 1), (1, 2), (2, 3) });

            List<int> path = solver.FindShortestPath(0, 3);

            Assert.IsNotNull(path);
            Assert.AreEqual(3,  path.Count, "Linear path 0→3 takes 3 moves.");
            Assert.AreEqual(1,  path[0]);
            Assert.AreEqual(2,  path[1]);
            Assert.AreEqual(3,  path[2]);
        }

        [Test]
        public void FindShortestPath_UnreachableGoal_ReturnsNull()
        {
            // Graph: 0 ── 1   2 ── 3  (two disconnected components)
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2, 3 },
                new[] { (0, 1), (2, 3) });

            List<int> path = solver.FindShortestPath(0, 3);

            Assert.IsNull(path);
        }

        [Test]
        public void FindShortestPath_StartEqualsGoal_ReturnsEmptyPath()
        {
            // Graph: single isolated node
            LevelSolver solver = BuildSolver(
                new[] { 0 },
                new (int, int)[0]);

            List<int> path = solver.FindShortestPath(0, 0);

            Assert.IsNotNull(path, "Start == goal is reachable — must return empty list, not null.");
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void FindShortestPath_BranchingGraph_ChoosesShortestPath()
        {
            // Graph:  0 ── 1 ── 3
            //          \       /
            //           2 ── /
            // Both branches 0→1→3 and 0→2→3 have length 2.
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2, 3 },
                new[] { (0, 1), (1, 3), (0, 2), (2, 3) });

            List<int> path = solver.FindShortestPath(0, 3);

            Assert.IsNotNull(path);
            Assert.AreEqual(2, path.Count, "Shortest path has 2 hops regardless of branch taken.");
            Assert.AreEqual(3, path[path.Count - 1], "Path must end at goal node 3.");
        }

        [Test]
        public void FindShortestPath_CycleGraph_DoesNotInfiniteLoop()
        {
            // Graph: triangle 0 ── 1 ── 2 ── 0
            // As undirected: edge (2,0) also registers 0→2,
            // so BFS finds goal 2 as a direct neighbor of start 0.
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2 },
                new[] { (0, 1), (1, 2), (2, 0) });

            List<int> path = solver.FindShortestPath(0, 2);

            Assert.IsNotNull(path, "Goal 2 is reachable from 0.");
            Assert.AreEqual(2, path[path.Count - 1], "Path must end at goal node 2.");
            // BFS must terminate — test will time-out rather than hang if it loops.
        }

        // ── GetOptimalMoveCount ───────────────────────────────────────────────

        [Test]
        public void GetOptimalMoveCount_ValidPath_ReturnsCorrectCount()
        {
            // Graph: 0 ── 1 ── 2 ── 3  →  3 moves
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2, 3 },
                new[] { (0, 1), (1, 2), (2, 3) });

            int count = solver.GetOptimalMoveCount(0, 3);

            Assert.AreEqual(3, count);
        }

        [Test]
        public void GetOptimalMoveCount_UnreachableGoal_ReturnsMinusOne()
        {
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2, 3 },
                new[] { (0, 1), (2, 3) });

            int count = solver.GetOptimalMoveCount(0, 3);

            Assert.AreEqual(-1, count);
        }

        // ── IsReachable ───────────────────────────────────────────────────────

        [Test]
        public void IsReachable_ConnectedNodes_ReturnsTrue()
        {
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2 },
                new[] { (0, 1), (1, 2) });

            Assert.IsTrue(solver.IsReachable(0, 2));
        }

        [Test]
        public void IsReachable_DisconnectedNodes_ReturnsFalse()
        {
            LevelSolver solver = BuildSolver(
                new[] { 0, 1, 2, 3 },
                new[] { (0, 1), (2, 3) });

            Assert.IsFalse(solver.IsReachable(0, 3));
        }
    }
}
