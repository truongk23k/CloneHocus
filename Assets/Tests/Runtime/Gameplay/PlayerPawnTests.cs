using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Hocus.Runtime.View;
using Hocus.Runtime.Gameplay;

namespace Hocus.Tests.Gameplay
{
    /// <summary>
    /// PlayMode tests for <see cref="PlayerPawn"/>.
    /// Coroutine-based tests use [UnityTest] so they can span multiple frames;
    /// exception tests use [Test] as they complete synchronously.
    /// </summary>
    [TestFixture]
    public sealed class PlayerPawnTests
    {
        private GameObject _pawnGO;
        private PlayerPawn _pawn;
        private NodeView   _nodeA;  // NodeId=1, position (0,0,0)
        private NodeView   _nodeB;  // NodeId=2, position (5,0,5)

        [SetUp]
        public void SetUp()
        {
            _pawnGO = new GameObject("Pawn");
            _pawn   = _pawnGO.AddComponent<PlayerPawn>();

            var goA = new GameObject("NodeA");
            _nodeA  = goA.AddComponent<NodeView>();
            _nodeA.Initialize(1, new Vector3(0f, 0f, 0f));

            var goB = new GameObject("NodeB");
            _nodeB  = goB.AddComponent<NodeView>();
            _nodeB.Initialize(2, new Vector3(5f, 0f, 5f));
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_nodeA.gameObject);
            UnityEngine.Object.DestroyImmediate(_nodeB.gameObject);
            UnityEngine.Object.DestroyImmediate(_pawnGO);
        }

        // ── Exception tests (synchronous) ─────────────────────────────────────

        [Test]
        public void SnapTo_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _pawn.SnapTo(null));
        }

        [Test]
        public void MoveTo_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _pawn.MoveTo(null));
        }

        // ── Play-mode tests ───────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator SnapTo_ValidNode_UpdatesPositionAndCurrentNode()
        {
            _pawn.SnapTo(_nodeA);

            Assert.AreEqual(_nodeA.Position, _pawn.transform.position,
                "Position must match nodeA immediately after SnapTo.");
            Assert.AreEqual(_nodeA.NodeId, _pawn.CurrentNodeId,
                "CurrentNodeId must be updated to nodeA.");

            yield return null;
        }

        [UnityTest]
        public IEnumerator MoveTo_ValidNode_EndsAtTargetPosition()
        {
            _pawn.SnapTo(_nodeA);
            yield return null;

            _pawn.MoveTo(_nodeB);

            yield return new WaitUntil(() => !_pawn.IsMoving);

            Assert.That(_pawn.transform.position.x,
                Is.EqualTo(_nodeB.Position.x).Within(0.001f),
                "X position must match nodeB after movement completes.");
            Assert.That(_pawn.transform.position.y,
                Is.EqualTo(_nodeB.Position.y).Within(0.001f),
                "Y position must match nodeB after movement completes.");
            Assert.That(_pawn.transform.position.z,
                Is.EqualTo(_nodeB.Position.z).Within(0.001f),
                "Z position must match nodeB after movement completes.");
            Assert.AreEqual(_nodeB.NodeId, _pawn.CurrentNodeId,
                "CurrentNodeId must be updated to nodeB.");
        }

        [UnityTest]
        public IEnumerator MoveTo_WhileMoving_IgnoresSecondMove()
        {
            _pawn.SnapTo(_nodeA);
            yield return null;

            _pawn.MoveTo(_nodeB);
            yield return null; // mid-move

            Assert.IsTrue(_pawn.IsMoving, "Pawn must be moving after first MoveTo.");

            _pawn.MoveTo(_nodeA); // ignored — pawn is still moving to nodeB

            yield return new WaitUntil(() => !_pawn.IsMoving);

            Assert.AreEqual(_nodeB.NodeId, _pawn.CurrentNodeId,
                "Pawn must arrive at nodeB; the second MoveTo was silently ignored.");
        }

        [UnityTest]
        public IEnumerator SnapTo_DuringMove_CancelsMovement()
        {
            _pawn.SnapTo(_nodeA);
            yield return null;

            _pawn.MoveTo(_nodeB);
            yield return null; // mid-move

            _pawn.SnapTo(_nodeA); // interrupts the active coroutine

            Assert.IsFalse(_pawn.IsMoving,
                "IsMoving must be false immediately after SnapTo interrupts movement.");
            Assert.AreEqual(_nodeA.Position, _pawn.transform.position,
                "Position must match snap target immediately.");
            Assert.AreEqual(_nodeA.NodeId, _pawn.CurrentNodeId,
                "CurrentNodeId must be updated to the snap target.");

            yield return null;
        }
    }
}
