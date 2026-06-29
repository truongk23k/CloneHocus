using System;
using System.Collections.Generic;

namespace Hocus.Runtime.Graph
{
    /// <summary>
    /// BFS shortest-path solver for a <see cref="LevelGraph"/>.
    /// Stateless per-query: safe to call repeatedly without resetting.
    /// Contains no Unity dependencies and no graph mutation.
    /// </summary>
    public sealed class LevelSolver
    {
        private readonly LevelGraph _graph;

        /// <param name="graph">The graph to solve against. Must not be null.</param>
        /// <exception cref="ArgumentNullException">Thrown when graph is null.</exception>
        public LevelSolver(LevelGraph graph)
        {
            _graph = graph ?? throw new ArgumentNullException(nameof(graph));
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Finds the shortest path from <paramref name="startNodeId"/> to
        /// <paramref name="goalNodeId"/> using BFS.
        /// </summary>
        /// <returns>
        /// <list type="bullet">
        ///   <item>Ordered list of node ids from start (exclusive) to goal (inclusive).</item>
        ///   <item>Empty list when start equals goal.</item>
        ///   <item><c>null</c> when the goal is unreachable.</item>
        /// </list>
        /// </returns>
        public List<int> FindShortestPath(int startNodeId, int goalNodeId)
        {
            if (startNodeId == goalNodeId) return new List<int>();

            if (!_graph.ContainsNode(startNodeId)) return null;
            if (!_graph.ContainsNode(goalNodeId))  return null;

            var visited = new HashSet<int> { startNodeId };
            var parent  = new Dictionary<int, int>();
            var queue   = new Queue<int>();

            queue.Enqueue(startNodeId);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();

                foreach (int neighbor in _graph.GetNeighbors(current))
                {
                    // visited.Add returns false if already present — skip in one call.
                    if (!visited.Add(neighbor)) continue;

                    parent[neighbor] = current;

                    if (neighbor == goalNodeId)
                        return ReconstructPath(parent, startNodeId, goalNodeId);

                    queue.Enqueue(neighbor);
                }
            }

            return null; // goal not reachable from start
        }

        /// <summary>
        /// Returns the minimum number of moves required to reach the goal.
        /// Delegates to <see cref="FindShortestPath"/>.
        /// </summary>
        /// <returns>Move count, or <c>-1</c> if the goal is unreachable.</returns>
        public int GetOptimalMoveCount(int startNodeId, int goalNodeId)
        {
            List<int> path = FindShortestPath(startNodeId, goalNodeId);
            return path != null ? path.Count : -1;
        }

        /// <summary>Returns true if any path exists from start to goal.</summary>
        public bool IsReachable(int startNodeId, int goalNodeId)
        {
            // start == goal is reachable (empty path, not null).
            return FindShortestPath(startNodeId, goalNodeId) != null;
        }

        // ── Private ───────────────────────────────────────────────────────────

        /// <summary>
        /// Walks the parent map from goal back to start, then reverses.
        /// Result: ordered path excluding start, including goal.
        /// </summary>
        private static List<int> ReconstructPath(
            Dictionary<int, int> parent,
            int startNodeId,
            int goalNodeId)
        {
            var path    = new List<int>();
            int current = goalNodeId;

            while (current != startNodeId)
            {
                path.Add(current);
                current = parent[current];
            }

            path.Reverse();
            return path;
        }
    }
}
