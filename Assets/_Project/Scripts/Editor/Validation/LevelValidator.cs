using System;
using System.Collections.Generic;
using Hocus.Runtime.Data;
using Hocus.Runtime.Graph;

namespace Hocus.Editor.Validation
{
    /// <summary>
    /// Validates a <see cref="LevelData"/> asset against 11 rules derived from
    /// GDD §11. Returns all errors and warnings as human-readable strings.
    /// </summary>
    /// <remarks>
    /// Prefix convention:
    /// <list type="bullet">
    ///   <item>No prefix — fatal error; level must not ship.</item>
    ///   <item><c>Warning: </c> — non-fatal advisory; level can ship but should be reviewed.</item>
    /// </list>
    /// </remarks>
    public sealed class LevelValidator
    {
        /// <summary>
        /// Validates <paramref name="levelData"/> and returns all discovered
        /// errors and warnings in discovery order. An empty list means the asset
        /// is valid and ship-ready.
        /// </summary>
        /// <returns>
        /// Human-readable error and warning strings. Warnings are prefixed with
        /// <c>"Warning: "</c>; all other entries are fatal errors.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="levelData"/> is <c>null</c>.
        /// </exception>
        public IReadOnlyList<string> Validate(LevelData levelData)
        {
            if (levelData == null) throw new ArgumentNullException(nameof(levelData));

            var messages = new List<string>();

            // ── Rule 2: nodes must exist ──────────────────────────────────────
            // Early exit: every subsequent rule depends on the node array.
            if (levelData.Nodes == null || levelData.Nodes.Length == 0)
            {
                messages.Add("Nodes array is null or empty.");
                return messages;
            }

            // ── Rule 3: node IDs must be unique ───────────────────────────────
            var nodeIds  = new HashSet<int>(levelData.Nodes.Length);
            var reported = new HashSet<int>();     // de-dup: report each duplicate once

            foreach (NodeData node in levelData.Nodes)
            {
                if (!nodeIds.Add(node.Id) && reported.Add(node.Id))
                    messages.Add($"Duplicate node id: {node.Id}.");
            }
            // After this loop, nodeIds is the full set of unique ids in the asset.

            // ── Rules 4 + 5: edge validity ────────────────────────────────────
            EdgeData[] edges = levelData.Edges;
            if (edges != null)
            {
                for (int i = 0; i < edges.Length; i++)
                {
                    EdgeData edge = edges[i];

                    // Rule 5 — self-loops
                    if (edge.FromNodeId == edge.ToNodeId)
                    {
                        messages.Add($"Edge[{i}] is a self-loop (node {edge.FromNodeId}).");
                        continue; // skip endpoint checks for this edge
                    }

                    // Rule 4 — both endpoints must reference existing nodes
                    if (!nodeIds.Contains(edge.FromNodeId))
                        messages.Add($"Edge[{i}] references unknown FromNodeId {edge.FromNodeId}.");
                    if (!nodeIds.Contains(edge.ToNodeId))
                        messages.Add($"Edge[{i}] references unknown ToNodeId {edge.ToNodeId}.");
                }
            }

            // ── Rules 6 + 7: start and goal must exist ────────────────────────
            bool startValid = nodeIds.Contains(levelData.StartNodeId);
            bool goalValid  = nodeIds.Contains(levelData.GoalNodeId);

            if (!startValid)
                messages.Add($"StartNodeId {levelData.StartNodeId} does not exist in Nodes.");
            if (!goalValid)
                messages.Add($"GoalNodeId {levelData.GoalNodeId} does not exist in Nodes.");

            // ── Rule 8: start and goal must differ ────────────────────────────
            if (levelData.StartNodeId == levelData.GoalNodeId)
                messages.Add($"StartNodeId and GoalNodeId are the same ({levelData.StartNodeId}).");

            // ── Rules 9–11: graph/solver checks ──────────────────────────────
            // Prerequisites: start exists, goal exists, start != goal.
            // LevelGraph silently skips invalid edge endpoints (LevelValidator
            // already surfaces those above), so it is safe to build even when
            // edge errors are present.
            if (startValid && goalValid && levelData.StartNodeId != levelData.GoalNodeId)
            {
                var graph  = new LevelGraph(levelData);
                var solver = new LevelSolver(graph);

                // Rule 9 — goal must be reachable from start
                if (!solver.IsReachable(levelData.StartNodeId, levelData.GoalNodeId))
                {
                    messages.Add(
                        $"Goal node {levelData.GoalNodeId} is not reachable from " +
                        $"start node {levelData.StartNodeId}.");
                }
                else
                {
                    int bfsMoves = solver.GetOptimalMoveCount(
                        levelData.StartNodeId, levelData.GoalNodeId);

                    // Rule 11 — OptimalMoves == 0 means the field was never set (warning)
                    if (levelData.OptimalMoves == 0)
                    {
                        messages.Add(
                            $"Warning: OptimalMoves is 0 (unset). " +
                            $"BFS optimal is {bfsMoves}.");
                    }
                    // Rule 10 — stored value must match BFS (only checked when set)
                    else if (levelData.OptimalMoves != bfsMoves)
                    {
                        messages.Add(
                            $"OptimalMoves is {levelData.OptimalMoves} " +
                            $"but BFS computed {bfsMoves}.");
                    }
                }
            }

            return messages;
        }
    }
}
