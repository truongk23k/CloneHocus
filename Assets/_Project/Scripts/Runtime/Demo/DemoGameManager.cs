// Alias prevents ambiguity between Hocus.Runtime.Camera namespace and UnityEngine.Camera type.
using UCamera = UnityEngine.Camera;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hocus.Runtime.Data;
using Hocus.Runtime.Graph;
using Hocus.Runtime.View;
using Hocus.Runtime.Gameplay;
using Hocus.Runtime.Camera;

namespace Hocus.Runtime.Demo
{
    /// <summary>
    /// Hocus-faithful demo: dark square-tube rails on a light grey background.
    ///
    /// Level geometry note — isometric projection at (35.264°, 45°, 0°):
    ///   world (1,0, 1) direction → appears VERTICAL   in screen (pure up)
    ///   world (1,0,-1) direction → appears HORIZONTAL in screen (pure right)
    ///
    /// The eight nodes are arranged so the two rails sit exactly on the
    /// vertical screen axis and the four rungs sit on the horizontal axis,
    /// producing the tall "ladder" look seen in the original Hocus screenshots.
    ///
    /// Screen layout (top = high y_screen):
    ///
    ///   6──────7   ← GOAL = 6
    ///   │      │
    ///   4──────5
    ///   │      │
    ///   2──────3
    ///   │      │
    ///   0──────1   ← START = 1
    ///
    /// Node world positions (x, 0, z):
    ///   0=(0,0,1)  1=(1,0,0)
    ///   2=(1,0,2)  3=(2,0,1)
    ///   4=(2,0,3)  5=(3,0,2)
    ///   6=(3,0,4)  7=(4,0,3)
    /// </summary>
    public sealed class DemoGameManager : MonoBehaviour
    {
        // ── Level definition ──────────────────────────────────────────────────

        // Rails go in direction (1,0,1) — vertical in iso screen.
        // Rungs go in direction (1,0,-1) — horizontal in iso screen.
        private static readonly NodeData[] DemoNodes =
        {
            new NodeData(0, new Vector3Int(0, 0, 1)),
            new NodeData(1, new Vector3Int(1, 0, 0)),  // START
            new NodeData(2, new Vector3Int(1, 0, 2)),
            new NodeData(3, new Vector3Int(2, 0, 1)),
            new NodeData(4, new Vector3Int(2, 0, 3)),
            new NodeData(5, new Vector3Int(3, 0, 2)),
            new NodeData(6, new Vector3Int(3, 0, 4)),  // GOAL
            new NodeData(7, new Vector3Int(4, 0, 3)),
        };

        private static readonly EdgeData[] DemoEdges =
        {
            // Rungs — direction (1,0,-1): appear horizontal in screen
            new EdgeData(0, 1), new EdgeData(2, 3),
            new EdgeData(4, 5), new EdgeData(6, 7),
            // Left rail — direction (1,0,1): appear vertical in screen
            new EdgeData(0, 2), new EdgeData(2, 4), new EdgeData(4, 6),
            // Right rail
            new EdgeData(1, 3), new EdgeData(3, 5), new EdgeData(5, 7),
        };

        private const int StartNodeId = 1;
        private const int GoalNodeId  = 6;

        // ── Tube / cube sizes ─────────────────────────────────────────────────
        private const float Tube  = 0.26f;   // square cross-section of each rail / junction cap
        private const float PawnY = Tube;    // pawn centre: one tube-width above the ground plane

        // ── Hocus palette ─────────────────────────────────────────────────────
        private static readonly Color ColBg        = new Color(0.82f, 0.82f, 0.83f);
        private static readonly Color ColStructure = new Color(0.46f, 0.46f, 0.50f);
        private static readonly Color ColPawn      = new Color(0.97f, 0.97f, 0.97f); // near-white
        private static readonly Color ColGoal      = new Color(0.92f, 0.22f, 0.10f); // Hocus red
        private static readonly Color ColWin       = new Color(0.92f, 0.22f, 0.10f); // pawn turns red on win

        // ── Runtime state ─────────────────────────────────────────────────────
        private LevelGraph                _graph;
        private MoveController            _controller;
        private PlayerPawn                _pawn;
        private Renderer                  _pawnRenderer;
        private IsometricCamera           _isoCamera;
        private Dictionary<int, NodeView> _nodeViews;
        private GameObject                _goalCube;
        private bool                      _won;

        // ── Lifecycle ─────────────────────────────────────────────────────────

        private void Start()
        {
            _graph = new LevelGraph(DemoNodes, DemoEdges);

            SpawnStructure();
            SpawnGoalCube();
            SpawnPawn();
            InitCamera();
            InitController();

            _pawn.SnapTo(_nodeViews[StartNodeId]);

            Debug.Log("[Demo] Move the WHITE cube to the RED cube to win!");
        }

        private void Update()
        {
            if (_won) return;
            HandleMouseClick();
        }

        // ── Spawn ─────────────────────────────────────────────────────────────

        private void SpawnStructure()
        {
            _nodeViews = new Dictionary<int, NodeView>(DemoNodes.Length);

            for (int i = 0; i < DemoNodes.Length; i++)
            {
                NodeData data = DemoNodes[i];
                float    x    = data.GridPosition.x;
                float    z    = data.GridPosition.z;

                // Junction cap — carries the NodeView and a BoxCollider for click input.
                GameObject cap = MakeCube($"Node_{data.Id}",
                    new Vector3(x, 0f, z),
                    Vector3.one * Tube,
                    keepCollider: true);

                NodeView view = cap.AddComponent<NodeView>();
                view.Initialize(data.Id, new Vector3(x, PawnY, z));
                _nodeViews[data.Id] = view;
            }

            // Rail bars — no collider so raycasts fall through to the caps.
            for (int i = 0; i < DemoEdges.Length; i++)
            {
                EdgeData edge = DemoEdges[i];
                if (!_nodeViews.TryGetValue(edge.FromNodeId, out NodeView a)) continue;
                if (!_nodeViews.TryGetValue(edge.ToNodeId,   out NodeView b)) continue;

                SpawnRail(
                    new Vector3(a.Position.x, 0f, a.Position.z),
                    new Vector3(b.Position.x, 0f, b.Position.z));
            }
        }

        private void SpawnRail(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            if (dir.sqrMagnitude < 0.0001f) return;

            float   len    = dir.magnitude;
            Vector3 center = (from + to) * 0.5f;

            GameObject bar = MakeCube("Rail", center,
                new Vector3(Tube, Tube, len),
                keepCollider: false);

            bar.transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        private void SpawnGoalCube()
        {
            if (!_nodeViews.TryGetValue(GoalNodeId, out NodeView v)) return;
            _goalCube = MakeCube("GoalCube",
                new Vector3(v.Position.x, PawnY, v.Position.z),
                Vector3.one * Tube,
                keepCollider: false);
            SetColor(_goalCube.GetComponent<Renderer>(), ColGoal);
        }

        private void SpawnPawn()
        {
            GameObject go = MakeCube("PlayerPawn",
                Vector3.zero,
                Vector3.one * Tube,
                keepCollider: false); // raycasts must reach the caps below

            _pawnRenderer = go.GetComponent<Renderer>();
            SetColor(_pawnRenderer, ColPawn);
            _pawn = go.AddComponent<PlayerPawn>();
        }

        // ── Systems ───────────────────────────────────────────────────────────

        private void InitCamera()
        {
            UCamera cam = UCamera.main;
            if (cam != null)
            {
                cam.clearFlags      = CameraClearFlags.SolidColor;
                cam.backgroundColor = ColBg;
            }

            _isoCamera = FindObjectOfType<IsometricCamera>();
            if (_isoCamera == null) return;

            _isoCamera.ApplyIsometricRotation();

            // FitToLevel over-zooms because the node AABB has phantom corners on
            // the diagonal. Snap manually instead.
            //
            // With Y=45° isometric: screen-up contribution = 0.408*X + 0.816*Y + 0.408*Z.
            // Junction caps span screen-up [0.41, 2.86]; pawn/goal cubes add 0.21 each.
            // Full content range [0.30, 3.17]; centre ≈ 1.74 → world snap (2, 0, 2.25).
            _isoCamera.SnapTo(new Vector3(2f, 0f, 2.25f));
            if (cam != null) cam.orthographicSize = 1.7f;
        }

        private void InitController()
        {
            var views = new List<NodeView>(DemoNodes.Length);
            foreach (KeyValuePair<int, NodeView> kvp in _nodeViews)
                views.Add(kvp.Value);

            _controller = new MoveController();
            _controller.Initialize(_pawn, _graph, views);
        }

        // ── Input ─────────────────────────────────────────────────────────────

        private void HandleMouseClick()
        {
            if (_pawn.IsMoving)              return;
            if (!Input.GetMouseButtonDown(0)) return;

            UCamera cam = UCamera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit)) return;

            NodeView target = hit.collider.GetComponent<NodeView>();
            if (target == null) return;

            if (_controller.TryMoveTo(target.NodeId))
                StartCoroutine(AwaitMoveComplete());
        }

        private IEnumerator AwaitMoveComplete()
        {
            yield return new WaitUntil(() => !_pawn.IsMoving);

            if (_pawn.CurrentNodeId == GoalNodeId)
            {
                _won = true;
                SetColor(_pawnRenderer, ColWin);
                if (_goalCube != null) _goalCube.SetActive(false);
                Debug.Log("[Demo] YOU WIN!");
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private GameObject MakeCube(string goName, Vector3 pos, Vector3 scale, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = goName;
            go.transform.SetParent(transform);
            go.transform.position   = pos;
            go.transform.localScale = scale;

            if (!keepCollider) Destroy(go.GetComponent<Collider>());

            SetColor(go.GetComponent<Renderer>(), ColStructure);
            return go;
        }

        private static void SetColor(Renderer rend, Color color)
        {
            // MaterialPropertyBlock bypasses material instancing and works with
            // both URP (_BaseColor) and Built-in (_Color) without creating
            // duplicate material assets.
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            mpb.SetColor("_Color",     color);
            rend.SetPropertyBlock(mpb);
        }
    }
}
