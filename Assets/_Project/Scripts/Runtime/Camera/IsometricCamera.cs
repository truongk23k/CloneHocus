// Alias prevents ambiguity between the Hocus.Runtime.Camera namespace
// and the UnityEngine.Camera component type.
using UCamera = UnityEngine.Camera;
using UnityEngine;
using Hocus.Runtime.Data;
using Hocus.Runtime.Graph;

namespace Hocus.Runtime.Camera
{
    /// <summary>
    /// Orthographic isometric camera controller.
    /// Enforces the standard isometric rotation (X ≈ 35.264°, Y = 45°, Z = 0°)
    /// and fits the view to a <see cref="LevelGraph"/> by computing the AABB of
    /// all node positions and adjusting <see cref="UCamera.orthographicSize"/>.
    /// </summary>
    [RequireComponent(typeof(UCamera))]
    public sealed class IsometricCamera : MonoBehaviour
    {
        // arctan(1/√2) — the exact dimetric elevation angle for true isometric view.
        private const float IsometricAngleX = 35.264389f;
        private const float IsometricAngleY = 45f;

        // Distance along the camera's forward axis used when repositioning.
        // For orthographic projection this only affects which geometry falls
        // between the near/far clip planes — it has no perspective effect.
        private const float CameraDepth = 100f;

        [Header("Framing")]
        [Tooltip("Extra world-unit margin added to the computed orthographic size.")]
        [SerializeField] [Min(0f)] private float _padding = 2f;

        [Tooltip("Floor for orthographic size; prevents over-zooming on tiny levels.")]
        [SerializeField] [Min(0f)] private float _minSize = 5f;

        private UCamera _camera;

        private void Awake()
        {
            _camera = GetComponent<UCamera>();
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Sets the camera's rotation to the exact standard isometric angles:
        /// X = 35.264389°, Y = 45°, Z = 0°.
        /// Call once on scene load or whenever the rotation is reset.
        /// </summary>
        public void ApplyIsometricRotation()
        {
            transform.rotation = Quaternion.Euler(IsometricAngleX, IsometricAngleY, 0f);
        }

        /// <summary>
        /// Re-centers the camera on <paramref name="graph"/> and adjusts
        /// <see cref="UCamera.orthographicSize"/> so all nodes fit in view.
        /// Node <see cref="NodeData.GridPosition"/> values are treated as
        /// world-space positions (assumes renderer uses a 1:1 grid scale).
        /// Does nothing when <paramref name="graph"/> is null or empty.
        /// </summary>
        public void FitToLevel(LevelGraph graph, float padding, float minSize)
        {
            float savedPadding = _padding;
            float savedMinSize = _minSize;
            _padding = padding;
            _minSize = minSize;
            FitToLevel(graph);
            _padding = savedPadding;
            _minSize = savedMinSize;
        }

        public void FitToLevel(LevelGraph graph)
        {
            if (graph == null || graph.NodeCount == 0) return;

            Bounds bounds = CalculateBounds(graph);

            // Project all 8 corners of the AABB onto the camera's local right
            // and up axes. This gives the visible extent of the level from the
            // current (isometric) view angle without needing screen-space math.
            Vector3[] corners = GetCorners(bounds);
            Vector3 camRight  = transform.right;
            Vector3 camUp     = transform.up;

            float minR = float.MaxValue, maxR = float.MinValue;
            float minU = float.MaxValue, maxU = float.MinValue;

            foreach (Vector3 corner in corners)
            {
                float r = Vector3.Dot(corner, camRight);
                float u = Vector3.Dot(corner, camUp);
                if (r < minR) minR = r;
                if (r > maxR) maxR = r;
                if (u < minU) minU = u;
                if (u > maxU) maxU = u;
            }

            float halfWidth  = (maxR - minR) * 0.5f;
            float halfHeight = (maxU - minU) * 0.5f;

            // orthographicSize is half the vertical world-unit height.
            // Divide the horizontal extent by aspect to express it in the same
            // units, then take the larger of the two so nothing is clipped.
            float requiredSize = Mathf.Max(halfHeight, halfWidth / _camera.aspect) + _padding;
            _camera.orthographicSize = Mathf.Max(requiredSize, _minSize);

            // Push the camera back from the bounds centre along its own forward
            // axis — orthographic projection is unaffected by this distance.
            transform.position = bounds.center - transform.forward * CameraDepth;
        }

        /// <summary>
        /// Instantly re-centers the camera on <paramref name="target"/> while
        /// preserving the current rotation and <see cref="UCamera.orthographicSize"/>.
        /// </summary>
        public void SnapTo(Vector3 target)
        {
            transform.position = target - transform.forward * CameraDepth;
        }

        // ── Private helpers ───────────────────────────────────────────────────

        /// <summary>
        /// Computes the axis-aligned bounding box of all nodes in
        /// <paramref name="graph"/> using their <see cref="NodeData.GridPosition"/>.
        /// </summary>
        private static Bounds CalculateBounds(LevelGraph graph)
        {
            bool   initialized = false;
            Bounds bounds      = default;

            foreach (int id in graph.NodeIds)
            {
                if (!graph.TryGetNode(id, out NodeData node)) continue;

                Vector3 pos = node.GridPosition; // Vector3Int → Vector3 (implicit)

                if (!initialized)
                {
                    bounds      = new Bounds(pos, Vector3.zero);
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(pos);
                }
            }

            return bounds;
        }

        /// <summary>
        /// Returns all 8 corners of <paramref name="b"/> in world space.
        /// </summary>
        private static Vector3[] GetCorners(Bounds b)
        {
            Vector3 mn = b.min;
            Vector3 mx = b.max;

            return new[]
            {
                new Vector3(mn.x, mn.y, mn.z),
                new Vector3(mx.x, mn.y, mn.z),
                new Vector3(mn.x, mx.y, mn.z),
                new Vector3(mx.x, mx.y, mn.z),
                new Vector3(mn.x, mn.y, mx.z),
                new Vector3(mx.x, mn.y, mx.z),
                new Vector3(mn.x, mx.y, mx.z),
                new Vector3(mx.x, mx.y, mx.z),
            };
        }
    }
}
