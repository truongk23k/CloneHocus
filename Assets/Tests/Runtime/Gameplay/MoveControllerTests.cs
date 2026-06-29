using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Hocus.Runtime.Data;
using Hocus.Runtime.Graph;
using Hocus.Runtime.View;
using Hocus.Runtime.Gameplay;

namespace Hocus.Tests.Gameplay
{
    /// <summary>
    /// PlayMode tests for <see cref="MoveController"/>.
    /// Pure-logic tests use [Test]. Tests that require coroutine timing use [UnityTest].
    /// </summary>
    [TestFixture]
    public sealed class MoveControllerTests
    {
        // ── Node id constants ─────────────────────────────────────────────────

        private const int NodeA       = 1;   // start node; connected to B
        private const int NodeB       = 2;   // adjacent to A
        private const int NodeC       = 3;   // isolated — no edges
        private const int NodeInvalid = 99;  // absent from the graph

        // ── Fixtures ──────────────────────────────────────────────────────────

        private GameObject     _pawnGO;
        private PlayerPawn     _pawn;
        private LevelGraph     _graph;
        private NodeView       _viewA;
        private NodeView       _viewB;
        private NodeView       _viewC;
        private MoveController _controller;

        [SetUp]
        public void SetUp()
        {
            // Pawn
            _pawnGO = new GameObject("Pawn");
            _pawn   = _pawnGO.AddComponent<PlayerPawn>();

            // Graph: A–B connected; C isolated
            var nodes = new[]
            {
                new NodeData(NodeA, new Vector3Int(0, 0, 0)),
                new NodeData(NodeB, new Vector3Int(1, 0, 0)),
                new NodeData(NodeC, new Vector3Int(2, 0, 0)),
            };
            var edges = new[]
            {
                new EdgeData(NodeA, NodeB),
            };
            _graph = new LevelGraph(nodes, edges);

            // NodeViews
            _viewA = CreateView(NodeA, new Vector3(0f, 0f, 0f));
            _viewB = CreateView(NodeB, new Vector3(1f, 0f, 0f));
            _viewC = CreateView(NodeC, new Vector3(2f, 0f, 0f));

            // Controller
            _controller = new MoveController();
            _controller.Initialize(_pawn, _graph,
                new List<NodeView> { _viewA, _viewB, _viewC });

            // Place pawn at the start node
            _pawn.SnapTo(_viewA);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_pawnGO);
            UnityEngine.Object.DestroyImmediate(_viewA.gameObject);
            UnityEngine.Object.DestroyImmediate(_viewB.gameObject);
            UnityEngine.Object.DestroyImmediate(_viewC.gameObject);
        }

        // ── CanMoveTo ─────────────────────────────────────────────────────────

        [Test]
        public void CanMoveTo_AdjacentNode_ReturnsTrue()
        {
            Assert.IsTrue(_controller.CanMoveTo(NodeB),
                "Pawn at NodeA must be able to move to the directly connected NodeB.");
        }

        [Test]
        public void CanMoveTo_NonAdjacentNode_ReturnsFalse()
        {
            Assert.IsFalse(_controller.CanMoveTo(NodeC),
                "Pawn at NodeA must not be able to move to isolated NodeC.");
        }

        // ── TryMoveTo ─────────────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator TryMoveTo_AdjacentNode_StartsMovement()
        {
            bool moved = _controller.TryMoveTo(NodeB);

            Assert.IsTrue(moved,          "TryMoveTo an adjacent node must return true.");
            Assert.IsTrue(_pawn.IsMoving, "Pawn must enter moving state immediately after a valid TryMoveTo.");

            // Let movement finish so TearDown doesn't kill the coroutine mid-frame.
            yield return new WaitUntil(() => !_pawn.IsMoving);
        }

        [Test]
        public void TryMoveTo_SameNode_ReturnsFalse()
        {
            Assert.IsFalse(_controller.TryMoveTo(NodeA),
                "Moving to the current node must be rejected.");
        }

        [Test]
        public void TryMoveTo_InvalidNode_ReturnsFalse()
        {
            Assert.IsFalse(_controller.TryMoveTo(NodeInvalid),
                "Moving to a node absent from the graph must be rejected.");
        }

        [UnityTest]
        public IEnumerator TryMoveTo_WhilePawnMoving_ReturnsFalse()
        {
            // Kick off a move directly on the pawn to put it in the moving state.
            _pawn.MoveTo(_viewB);
            yield return null; // one frame — coroutine has set IsMoving = true

            Assert.IsTrue(_pawn.IsMoving, "Pre-condition: pawn must be mid-move.");
            Assert.IsFalse(_controller.TryMoveTo(NodeB),
                "TryMoveTo while pawn is already moving must return false.");

            yield return new WaitUntil(() => !_pawn.IsMoving);
        }

        [UnityTest]
        public IEnumerator AfterMovement_Completes_CurrentNodeId_Updates()
        {
            _controller.TryMoveTo(NodeB);

            yield return new WaitUntil(() => !_pawn.IsMoving);

            Assert.AreEqual(NodeB, _pawn.CurrentNodeId,
                "CurrentNodeId must equal NodeB after movement to NodeB completes.");
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static NodeView CreateView(int nodeId, Vector3 position)
        {
            var go   = new GameObject($"Node_{nodeId}");
            var view = go.AddComponent<NodeView>();
            view.Initialize(nodeId, position);
            return view;
        }
    }
}
