using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Hocus.Runtime.Data;
using Hocus.Runtime.Serialization;

namespace Hocus.Tests.Serialization
{
    [TestFixture]
    public sealed class LevelSerializerTests
    {
        private LevelSerializer       _serializer;
        private readonly List<LevelData> _toDestroy = new List<LevelData>();

        [SetUp]
        public void SetUp()
        {
            _serializer = new LevelSerializer();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (LevelData level in _toDestroy)
            {
                if (level != null) UnityEngine.Object.DestroyImmediate(level);
            }
            _toDestroy.Clear();
        }

        // ── JSON roundtrip ────────────────────────────────────────────────────

        [Test]
        public void Serialize_ThenDeserialize_PreservesAllNodes()
        {
            // Three nodes at distinct grid positions.
            LevelData input = CreateLevel(
                nodes:        new[] { (0, 0, 0, 0), (1, 1, 0, 0), (2, 1, 1, 0) },
                edges:        new[] { (0, 1), (1, 2) },
                startId:      0,
                goalId:       2,
                optimalMoves: 2);

            string json = _serializer.ToJson(input);
            LevelData restored = Track(_serializer.FromJson(json));

            Assert.AreEqual(3, restored.Nodes.Length, "Node count must survive roundtrip.");

            Assert.AreEqual(0, restored.Nodes[0].Id);
            Assert.AreEqual(new Vector3Int(0, 0, 0), restored.Nodes[0].GridPosition);

            Assert.AreEqual(1, restored.Nodes[1].Id);
            Assert.AreEqual(new Vector3Int(1, 0, 0), restored.Nodes[1].GridPosition);

            Assert.AreEqual(2, restored.Nodes[2].Id);
            Assert.AreEqual(new Vector3Int(1, 1, 0), restored.Nodes[2].GridPosition);
        }

        [Test]
        public void Serialize_ThenDeserialize_PreservesAllEdges()
        {
            LevelData input = CreateLevel(
                nodes:        new[] { (0, 0, 0, 0), (1, 1, 0, 0), (2, 1, 1, 0) },
                edges:        new[] { (0, 1), (1, 2) },
                startId:      0,
                goalId:       2,
                optimalMoves: 2);

            string json = _serializer.ToJson(input);
            LevelData restored = Track(_serializer.FromJson(json));

            Assert.AreEqual(2, restored.Edges.Length, "Edge count must survive roundtrip.");

            Assert.AreEqual(0, restored.Edges[0].FromNodeId);
            Assert.AreEqual(1, restored.Edges[0].ToNodeId);

            Assert.AreEqual(1, restored.Edges[1].FromNodeId);
            Assert.AreEqual(2, restored.Edges[1].ToNodeId);
        }

        // ── Compact format ────────────────────────────────────────────────────

        [Test]
        public void ToCompactString_SimpleLevel_MatchesExpectedFormat()
        {
            // Matches the canonical example from the spec.
            LevelData level = CreateLevel(
                nodes:          new[] { (0, 0, 0, 0), (1, 1, 0, 0), (2, 1, 1, 0) },
                edges:          new[] { (0, 1), (1, 2) },
                startId:        0,
                goalId:         2,
                optimalMoves:   2,
                levelId:        "ch1_lv001",
                chapter:        1,
                orderInChapter: 1);

            string compact = _serializer.ToCompactString(level);

            Assert.AreEqual(
                "ch1_lv001|1|1|0|2|2|N[0:0,0,0;1:1,0,0;2:1,1,0]|E[0-1;1-2]",
                compact);
        }

        [Test]
        public void FromCompactString_InvalidFormat_ThrowsFormatException()
        {
            // Fewer than the required 8 pipe-separated parts.
            Assert.Throws<FormatException>(
                () => _serializer.FromCompactString("not_a_valid_compact_string"));

            Assert.Throws<FormatException>(
                () => _serializer.FromCompactString("only|three|parts"));
        }

        [Test]
        public void FromCompactString_ValidFormat_RoundtripPreservesData()
        {
            const string compact =
                "ch1_lv001|1|1|0|2|2|N[0:0,0,0;1:1,0,0;2:1,1,0]|E[0-1;1-2]";

            LevelData level = Track(_serializer.FromCompactString(compact));

            Assert.AreEqual("ch1_lv001", level.Id,             "Id must be preserved.");
            Assert.AreEqual(1,           level.Chapter,         "Chapter must be preserved.");
            Assert.AreEqual(1,           level.OrderInChapter,  "OrderInChapter must be preserved.");
            Assert.AreEqual(0,           level.StartNodeId,     "StartNodeId must be preserved.");
            Assert.AreEqual(2,           level.GoalNodeId,      "GoalNodeId must be preserved.");
            Assert.AreEqual(2,           level.OptimalMoves,    "OptimalMoves must be preserved.");

            Assert.AreEqual(3, level.Nodes.Length, "Node count must be preserved.");
            Assert.AreEqual(0, level.Nodes[0].Id);
            Assert.AreEqual(new Vector3Int(0, 0, 0), level.Nodes[0].GridPosition);
            Assert.AreEqual(1, level.Nodes[1].Id);
            Assert.AreEqual(new Vector3Int(1, 0, 0), level.Nodes[1].GridPosition);
            Assert.AreEqual(2, level.Nodes[2].Id);
            Assert.AreEqual(new Vector3Int(1, 1, 0), level.Nodes[2].GridPosition);

            Assert.AreEqual(2, level.Edges.Length, "Edge count must be preserved.");
            Assert.AreEqual(0, level.Edges[0].FromNodeId);
            Assert.AreEqual(1, level.Edges[0].ToNodeId);
            Assert.AreEqual(1, level.Edges[1].FromNodeId);
            Assert.AreEqual(2, level.Edges[1].ToNodeId);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>
        /// Creates a <see cref="LevelData"/> instance with full node positions
        /// via <see cref="JsonUtility.FromJsonOverwrite"/>. All created instances
        /// are registered for cleanup in <see cref="TearDown"/>.
        /// </summary>
        /// <param name="nodes">Tuples of (nodeId, x, y, z).</param>
        private LevelData CreateLevel(
            (int id, int x, int y, int z)[] nodes,
            (int from, int to)[] edges,
            int startId,
            int goalId,
            int optimalMoves   = 0,
            string levelId     = "test_lv001",
            int chapter        = 1,
            int orderInChapter = 1)
        {
            var nodeParts = new string[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                nodeParts[i] =
                    $"{{\"_id\":{nodes[i].id}," +
                    $"\"_gridPosition\":{{\"x\":{nodes[i].x},\"y\":{nodes[i].y},\"z\":{nodes[i].z}}}}}";
            }

            var edgeParts = new string[edges.Length];
            for (int i = 0; i < edges.Length; i++)
            {
                edgeParts[i] =
                    $"{{\"_fromNodeId\":{edges[i].from},\"_toNodeId\":{edges[i].to}}}";
            }

            string json =
                $"{{" +
                $"\"_id\":\"{levelId}\"," +
                $"\"_displayName\":\"{levelId}\"," +
                $"\"_chapter\":{chapter}," +
                $"\"_orderInChapter\":{orderInChapter}," +
                $"\"_startNodeId\":{startId}," +
                $"\"_goalNodeId\":{goalId}," +
                $"\"_optimalMoves\":{optimalMoves}," +
                $"\"_nodes\":[{string.Join(",", nodeParts)}]," +
                $"\"_edges\":[{string.Join(",", edgeParts)}]" +
                $"}}";

            var data = ScriptableObject.CreateInstance<LevelData>();
            JsonUtility.FromJsonOverwrite(json, data);
            return Track(data);
        }

        /// <summary>
        /// Registers a <see cref="LevelData"/> instance for cleanup in
        /// <see cref="TearDown"/> and returns it unchanged.
        /// </summary>
        private LevelData Track(LevelData level)
        {
            _toDestroy.Add(level);
            return level;
        }
    }
}
