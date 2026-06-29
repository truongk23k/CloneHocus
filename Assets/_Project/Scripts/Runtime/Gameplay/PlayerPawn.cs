using System;
using System.Collections;
using UnityEngine;
using Hocus.Runtime.View;

namespace Hocus.Runtime.Gameplay
{
    /// <summary>
    /// The movable cube — the only player-controlled actor in the game.
    /// Supports instant snapping and smooth coroutine-based movement between
    /// <see cref="NodeView"/> positions.
    /// </summary>
    public sealed class PlayerPawn : MonoBehaviour
    {
        [SerializeField] [Min(0f)] private float          _moveDuration = 0.25f;
        [SerializeField] [Min(0f)] private float          _arcHeight    = 0.04f;
        [SerializeField]           private AnimationCurve _moveCurve;

        private Coroutine _moveRoutine;

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>Graph node id the pawn currently occupies. -1 before first placement.</summary>
        public int  CurrentNodeId { get; private set; } = -1;

        /// <summary>True while a <see cref="MoveTo"/> coroutine is in progress.</summary>
        public bool IsMoving      { get; private set; }

        /// <summary>
        /// Instantly places the pawn at <paramref name="nodeView"/> and updates
        /// <see cref="CurrentNodeId"/>. Cancels any in-progress movement.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="nodeView"/> is null.</exception>
        public void SnapTo(NodeView nodeView)
        {
            if (nodeView == null) throw new ArgumentNullException(nameof(nodeView));

            if (_moveRoutine != null)
            {
                StopCoroutine(_moveRoutine);
                _moveRoutine = null;
            }

            IsMoving              = false;
            transform.position    = nodeView.Position;
            CurrentNodeId         = nodeView.NodeId;
        }

        /// <summary>
        /// Starts an animated move to <paramref name="nodeView"/> over
        /// <see cref="_moveDuration"/> seconds. Silently ignored when
        /// <see cref="IsMoving"/> is already true.
        /// <paramref name="onComplete"/> is invoked once the pawn arrives.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="nodeView"/> is null.</exception>
        public void MoveTo(NodeView nodeView, Action onComplete = null)
        {
            if (nodeView == null) throw new ArgumentNullException(nameof(nodeView));
            if (IsMoving) return;

            _moveRoutine = StartCoroutine(MoveRoutine(nodeView, onComplete));
        }

        // ── Private ───────────────────────────────────────────────────────────

        private IEnumerator MoveRoutine(NodeView target, Action onComplete)
        {
            IsMoving = true;

            Vector3 startPos = transform.position;
            Vector3 endPos   = target.Position;

            // Rolling axis: Cross(up, direction) gives the axis around which the
            // cube rotates forward when moving in `direction` (right-hand rule).
            Vector3 flatDir  = new Vector3(endPos.x - startPos.x, 0f, endPos.z - startPos.z);
            Vector3 rollAxis = flatDir.sqrMagnitude > 0.0001f
                ? Vector3.Cross(Vector3.up, flatDir.normalized).normalized
                : Vector3.right;

            Quaternion startRot = transform.rotation;
            float      elapsed  = 0f;

            while (elapsed < _moveDuration)
            {
                elapsed += Time.deltaTime;
                float t     = Mathf.Clamp01(elapsed / _moveDuration);
                float eased = EvaluateCurve(t);

                // Slide position with a subtle arc lift at mid-roll.
                Vector3 pos = Vector3.Lerp(startPos, endPos, eased);
                pos.y += Mathf.Sin(eased * Mathf.PI) * _arcHeight;
                transform.position = pos;

                // Rotate 90° over the move — simulates the cube rolling forward.
                transform.rotation = Quaternion.AngleAxis(90f * eased, rollAxis) * startRot;

                yield return null;
            }

            // Guarantee exact final state; prevents floating-point drift.
            transform.position = endPos;
            transform.rotation = Quaternion.AngleAxis(90f, rollAxis) * startRot;
            CurrentNodeId      = target.NodeId;
            IsMoving           = false;
            _moveRoutine       = null;

            onComplete?.Invoke();
        }

        /// <summary>
        /// Returns curve-evaluated t. Falls back to linear when
        /// <see cref="_moveCurve"/> is unset or has no keys.
        /// </summary>
        private float EvaluateCurve(float t)
        {
            if (_moveCurve == null || _moveCurve.length == 0) return t;
            return _moveCurve.Evaluate(t);
        }
    }
}
