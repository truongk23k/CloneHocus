using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Hocus.Runtime.Data;
using Hocus.Editor.Validation;

namespace Hocus.Tests.Validation
{
    [TestFixture]
    public sealed class LevelValidatorTests
    {
        private LevelValidator _validator;
        private LevelData      _level;     // destroyed in TearDown after each test

        [SetUp]
        public void SetUp()
        {
            _validator = new LevelValidator();
        }

        [TearDown]
        public void TearDown()
        {
            if (_level != null)
            {
                UnityEngine.Object.DestroyImmediate(_level);
                _level = null;
            }
        }

        // ── Rule 1: null input ────────────────────────────────────────────────

        [Test]
        public void Validate_NullLevel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _validator.Validate(null));
        }

        // ── Rule 2: nodes must exist ──────────────────────────────────────────

        [Test]
        public void Validate_NoNodes_ReturnsError()
        {
            // CreateInstance leaves _nodes null — triggers the "null or empty" guard.
            _level = ScriptableObject.CreateInstance<LevelData>();

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        // ── Rule 3: unique node IDs ───────────────────────────────────────────

        [Test]
        public void Validate_DuplicateNodeIds_ReturnsError()
        {
            // Nodes: 0, 0, 1 — id 0 is duplicated.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 0, 1 },
                edges:        new[] { (0, 1) },
                startId:      0,
                goalId:       1,
                optimalMoves: 1);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        // ── Rules 4 + 5: edge validity ────────────────────────────────────────

        [Test]
        public void Validate_InvalidEdgeReference_ReturnsError()
        {
            // Edge (0 → 999) — node 999 does not exist.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1 },
                edges:        new[] { (0, 999) },
                startId:      0,
                goalId:       1,
                optimalMoves: 0);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        [Test]
        public void Validate_SelfLoopEdge_ReturnsError()
        {
            // Edge (0 → 0) — self-loop.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1 },
                edges:        new[] { (0, 0) },
                startId:      0,
                goalId:       1,
                optimalMoves: 0);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        // ── Rules 6 + 7: start and goal existence ─────────────────────────────

        [Test]
        public void Validate_InvalidStartNode_ReturnsError()
        {
            // StartNodeId 999 is not in the node list.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1 },
                edges:        new[] { (0, 1) },
                startId:      999,
                goalId:       1,
                optimalMoves: 0);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        [Test]
        public void Validate_InvalidGoalNode_ReturnsError()
        {
            // GoalNodeId 999 is not in the node list.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1 },
                edges:        new[] { (0, 1) },
                startId:      0,
                goalId:       999,
                optimalMoves: 0);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        // ── Rule 8: start != goal ─────────────────────────────────────────────

        [Test]
        public void Validate_StartEqualsGoal_ReturnsError()
        {
            // StartNodeId == GoalNodeId == 0.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1 },
                edges:        new[] { (0, 1) },
                startId:      0,
                goalId:       0,
                optimalMoves: 0);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        // ── Rule 9: reachability ──────────────────────────────────────────────

        [Test]
        public void Validate_UnreachableGoal_ReturnsError()
        {
            // Graph: 0──1   2──3  (two disconnected components).
            // Goal 3 is unreachable from start 0.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1, 2, 3 },
                edges:        new[] { (0, 1), (2, 3) },
                startId:      0,
                goalId:       3,
                optimalMoves: 0);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0);
        }

        // ── Rule 10: OptimalMoves matches BFS ────────────────────────────────

        [Test]
        public void Validate_OptimalMovesMismatch_ReturnsError()
        {
            // Graph: 0──1──2 — BFS optimal is 2 moves.
            // OptimalMoves is set to 5 (wrong).
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1, 2 },
                edges:        new[] { (0, 1), (1, 2) },
                startId:      0,
                goalId:       2,
                optimalMoves: 5);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.Greater(errors.Count, 0, "Mismatch between stored and BFS optimal moves must produce an error.");
        }

        // ── Rule 11: OptimalMoves == 0 is a warning ───────────────────────────

        [Test]
        public void Validate_OptimalMovesUnset_ReturnsWarning()
        {
            // Graph: 0──1──2 — valid in every other respect, but OptimalMoves is 0 (unset).
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1, 2 },
                edges:        new[] { (0, 1), (1, 2) },
                startId:      0,
                goalId:       2,
                optimalMoves: 0);

            IReadOnlyList<string> messages = _validator.Validate(_level);

            Assert.AreEqual(1, messages.Count, "Exactly one message expected: the unset warning.");
            StringAssert.StartsWith("Warning: ", messages[0]);
        }

        // ── Happy path ────────────────────────────────────────────────────────

        [Test]
        public void Validate_ValidLevel_ReturnsNoErrors()
        {
            // Graph: 0──1──2
            // Start: 0, Goal: 2, OptimalMoves: 2 — all rules satisfied.
            _level = CreateLevel(
                nodeIds:      new[] { 0, 1, 2 },
                edges:        new[] { (0, 1), (1, 2) },
                startId:      0,
                goalId:       2,
                optimalMoves: 2);

            IReadOnlyList<string> errors = _validator.Validate(_level);

            Assert.AreEqual(0, errors.Count, string.Join("\n", errors));
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>
        /// Creates a <see cref="LevelData"/> ScriptableObject and populates its
        /// private serialized fields via <see cref="JsonUtility.FromJsonOverwrite"/>.
        /// <para>
        /// <c>NodeData</c> and <c>EdgeData</c> are <c>[Serializable]</c> structs,
        /// so JsonUtility serializes them by value including their nested fields.
        /// No reflection is required for this class — only scalar and struct array
        /// fields are set.
        /// </para>
        /// </summary>
        private static LevelData CreateLevel(
            int[] nodeIds,
            (int from, int to)[] edges,
            int startId,
            int goalId,
            int optimalMoves = 0)
        {
            // Build node JSON array — grid positions are irrelevant for validator tests.
            var nodeParts = new string[nodeIds.Length];
            for (int i = 0; i < nodeIds.Length; i++)
            {
                nodeParts[i] =
                    $"{{\"_id\":{nodeIds[i]}," +
                    $"\"_gridPosition\":{{\"x\":0,\"y\":0,\"z\":0}}}}";
            }

            var edgeParts = new string[edges.Length];
            for (int i = 0; i < edges.Length; i++)
            {
                edgeParts[i] =
                    $"{{\"_fromNodeId\":{edges[i].from}," +
                    $"\"_toNodeId\":{edges[i].to}}}";
            }

            string json =
                $"{{" +
                $"\"_nodes\":[{string.Join(",", nodeParts)}]," +
                $"\"_edges\":[{string.Join(",", edgeParts)}]," +
                $"\"_startNodeId\":{startId}," +
                $"\"_goalNodeId\":{goalId}," +
                $"\"_optimalMoves\":{optimalMoves}" +
                $"}}";

            var data = ScriptableObject.CreateInstance<LevelData>();
            JsonUtility.FromJsonOverwrite(json, data);
            return data;
        }
    }
}
