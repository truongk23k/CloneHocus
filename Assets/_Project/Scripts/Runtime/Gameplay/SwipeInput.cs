using System;
using UnityEngine;

namespace Hocus.Runtime.Gameplay
{
    /// <summary>
    /// Detects swipe / drag gestures and fires <see cref="OnSwipe"/> with the
    /// dominant 4-directional screen unit vector: Vector2.up/down/left/right.
    /// Supports mouse (editor/desktop) and single-touch (mobile).
    /// </summary>
    public sealed class SwipeInput : MonoBehaviour
    {
        /// <summary>
        /// Fired when a complete swipe gesture is recognised.
        /// Argument is exactly one of: Vector2.up, down, left, right.
        /// </summary>
        public static event Action<Vector2> OnSwipe;

        [Tooltip("Minimum drag distance in screen pixels to register as a swipe.")]
        [SerializeField] [Min(1f)] private float _minSwipePixels = 50f;

        private Vector2 _dragStart;
        private bool    _dragging;

        private void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            PollMouse();
#else
            PollTouch();
#endif
        }

        // ── Platform polling ──────────────────────────────────────────────────

        private void PollMouse()
        {
            if (Input.GetMouseButtonDown(0))
            {
                _dragStart = Input.mousePosition;
                _dragging  = true;
            }
            else if (Input.GetMouseButtonUp(0) && _dragging)
            {
                _dragging = false;
                TryFire((Vector2)Input.mousePosition - _dragStart);
            }
        }

        private void PollTouch()
        {
            if (Input.touchCount == 0) return;
            Touch t = Input.GetTouch(0);

            if (t.phase == TouchPhase.Began)
            {
                _dragStart = t.position;
                _dragging  = true;
            }
            else if (_dragging && (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled))
            {
                _dragging = false;
                TryFire(t.position - _dragStart);
            }
        }

        // ── Gesture recognition ───────────────────────────────────────────────

        private void TryFire(Vector2 delta)
        {
            if (delta.sqrMagnitude < _minSwipePixels * _minSwipePixels) return;

            Vector2 dir = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                ? new Vector2(Mathf.Sign(delta.x), 0f)
                : new Vector2(0f, Mathf.Sign(delta.y));

            OnSwipe?.Invoke(dir);
        }
    }
}
