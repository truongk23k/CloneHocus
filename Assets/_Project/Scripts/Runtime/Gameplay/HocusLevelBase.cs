using UCamera = UnityEngine.Camera;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hocus.Runtime.Data;
using Hocus.Runtime.Graph;
using Hocus.Runtime.View;
using Hocus.Runtime.Camera;

namespace Hocus.Runtime.Gameplay
{
    /// <summary>
    /// Shared base for all Hocus levels. Subclasses supply level data only.
    /// </summary>
    public abstract class HocusLevelBase : MonoBehaviour
    {
        // ── Level data — supplied by subclass ─────────────────────────────────

        protected abstract NodeData[] Nodes      { get; }
        protected abstract EdgeData[] Edges      { get; }
        protected abstract int        StartId    { get; }
        protected abstract int        GoalId     { get; }
        protected abstract Vector3    CamTarget  { get; }   // world-space centre
        protected abstract float      OrthoSize  { get; }

        // ── Isometric swipe map ────────────────────────────────────────────────

        private static readonly (Vector2 screen, Vector3 world)[] IsoDirections =
        {
            (Vector2.up,    new Vector3( 1f, 0f,  1f).normalized),
            (Vector2.down,  new Vector3(-1f, 0f, -1f).normalized),
            (Vector2.right, new Vector3( 1f, 0f, -1f).normalized),
            (Vector2.left,  new Vector3(-1f, 0f,  1f).normalized),
        };

        // ── Visual constants ──────────────────────────────────────────────────

        protected const float Tube  = 0.26f;
        protected const float GoalH = 0.04f;
        protected const float PawnY = Tube;

        protected static readonly Color ColBg        = new Color(0.82f, 0.82f, 0.83f);
        protected static readonly Color ColStructure = new Color(0.46f, 0.46f, 0.50f);
        protected static readonly Color ColGoal      = new Color(0.92f, 0.22f, 0.10f);
        protected static readonly Color ColPawn      = new Color(0.97f, 0.97f, 0.97f);
        protected static readonly Color ColPawnWin   = new Color(0.92f, 0.22f, 0.10f);

        // ── Runtime state ─────────────────────────────────────────────────────

        private LevelGraph                _graph;
        private MoveController            _controller;
        private PlayerPawn                _pawn;
        private Renderer                  _pawnRenderer;
        private IsometricCamera           _isoCamera;
        private Dictionary<int, NodeView> _nodeViews;
        private bool                      _won;

        // ── Lifecycle ─────────────────────────────────────────────────────────

        private void Start()
        {
            _graph = new LevelGraph(Nodes, Edges);

            SpawnStructure();
            SpawnPawn();
            InitCamera();
            InitController();

            _pawn.SnapTo(_nodeViews[StartId]);
            SwipeInput.OnSwipe += HandleSwipe;
            Debug.Log($"[{name}] Swipe to roll the cube to the RED tile!");
        }

        private void OnDestroy()
        {
            SwipeInput.OnSwipe -= HandleSwipe;
        }

        // ── Spawn ─────────────────────────────────────────────────────────────

        private void SpawnStructure()
        {
            _nodeViews = new Dictionary<int, NodeView>(Nodes.Length);

            foreach (NodeData data in Nodes)
            {
                float x      = data.GridPosition.x;
                float y      = data.GridPosition.y;   // world-Y of this grid floor
                float z      = data.GridPosition.z;
                bool  isGoal = (data.Id == GoalId);

                GameObject cap;
                if (isGoal)
                {
                    // Flat diamond pressed flush onto rail top surface at this floor.
                    cap = MakeBox($"Node_{data.Id}",
                        new Vector3(x, y + Tube * 0.5f - GoalH * 0.5f, z),
                        new Vector3(Tube, GoalH, Tube),
                        ColGoal, yRotate45: true);
                }
                else
                {
                    cap = MakeCap($"Node_{data.Id}", new Vector3(x, y, z), ColStructure);
                    cap.GetComponent<Renderer>().enabled = false;
                }

                NodeView view = cap.AddComponent<NodeView>();
                view.Initialize(data.Id, new Vector3(x, y + PawnY, z));
                _nodeViews[data.Id] = view;
            }

            foreach (EdgeData edge in Edges)
            {
                if (!_nodeViews.TryGetValue(edge.FromNodeId, out NodeView a)) continue;
                if (!_nodeViews.TryGetValue(edge.ToNodeId,   out NodeView b)) continue;
                // a.Position.y = gridY + PawnY → rail surface Y = a.Position.y - PawnY
                SpawnRail(
                    new Vector3(a.Position.x, a.Position.y - PawnY, a.Position.z),
                    new Vector3(b.Position.x, b.Position.y - PawnY, b.Position.z));
            }
        }

        private void SpawnRail(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            if (dir.sqrMagnitude < 0.001f) return;

            float   len    = dir.magnitude + Tube;  // overlap Tube/2 at each end
            Vector3 center = (from + to) * 0.5f;

            GameObject bar = MakeBox("Rail", center,
                new Vector3(Tube, Tube, len),
                ColStructure, yRotate45: false);
            bar.transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        private void SpawnPawn()
        {
            GameObject go = MakeCap("PlayerPawn", Vector3.zero, ColPawn);
            _pawnRenderer = go.GetComponent<Renderer>();
            _pawn         = go.AddComponent<PlayerPawn>();
        }

        // ── Systems ───────────────────────────────────────────────────────────

        private void InitCamera()
        {
            UCamera cam = UCamera.main;
            if (cam != null)
            {
                cam.orthographic    = true;
                cam.clearFlags      = CameraClearFlags.SolidColor;
                cam.backgroundColor = ColBg;
            }

            _isoCamera = FindObjectOfType<IsometricCamera>();
            if (_isoCamera == null) return;

            _isoCamera.ApplyIsometricRotation();
            _isoCamera.SnapTo(CamTarget);
            if (cam != null) cam.orthographicSize = OrthoSize;
        }

        private void InitController()
        {
            var views = new List<NodeView>(Nodes.Length);
            foreach (KeyValuePair<int, NodeView> kvp in _nodeViews)
                views.Add(kvp.Value);

            _controller = new MoveController();
            _controller.Initialize(_pawn, _graph, views);
        }

        // ── Swipe input ───────────────────────────────────────────────────────

        private void HandleSwipe(Vector2 screenDir)
        {
            if (_won || _pawn.IsMoving) return;

            Vector3 worldDir = ScreenToIsoWorld(screenDir);
            int     targetId = FindNeighborInDirection(_pawn.CurrentNodeId, worldDir);
            if (targetId < 0) return;

            if (_controller.TryMoveTo(targetId))
                StartCoroutine(AwaitWin());
        }

        private static Vector3 ScreenToIsoWorld(Vector2 screenDir)
        {
            float   best      = float.MinValue;
            Vector3 bestWorld = Vector3.zero;
            foreach ((Vector2 s, Vector3 w) in IsoDirections)
            {
                float d = Vector2.Dot(screenDir, s);
                if (d > best) { best = d; bestWorld = w; }
            }
            return bestWorld;
        }

        private int FindNeighborInDirection(int currentId, Vector3 worldDir)
        {
            if (!_graph.TryGetNode(currentId, out NodeData cur)) return -1;

            Vector3 curPos = new Vector3(cur.GridPosition.x, 0f, cur.GridPosition.z);
            int   best    = -1;
            float bestDot = 0.5f;

            foreach (int nid in _graph.GetNeighbors(currentId))
            {
                if (!_graph.TryGetNode(nid, out NodeData nb)) continue;
                Vector3 nbPos = new Vector3(nb.GridPosition.x, 0f, nb.GridPosition.z);
                float dot = Vector3.Dot((nbPos - curPos).normalized, worldDir);
                if (dot > bestDot) { bestDot = dot; best = nid; }
            }
            return best;
        }

        private IEnumerator AwaitWin()
        {
            yield return new WaitUntil(() => !_pawn.IsMoving);
            if (_pawn.CurrentNodeId != GoalId) yield break;

            _won = true;
            SetColor(_pawnRenderer, ColPawnWin);
            Debug.Log($"[{name}] YOU WIN!");
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private GameObject MakeCap(string goName, Vector3 pos, Color color)
            => MakeBox(goName, pos, Vector3.one * Tube, color, yRotate45: true);

        private GameObject MakeBox(string goName, Vector3 pos, Vector3 scale,
                                   Color color, bool yRotate45)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name                 = goName;
            go.transform.SetParent(transform);
            go.transform.position   = pos;
            go.transform.localScale = scale;
            if (yRotate45) go.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            Destroy(go.GetComponent<Collider>());
            SetColor(go.GetComponent<Renderer>(), color);
            return go;
        }

        protected static void SetColor(Renderer rend, Color color)
        {
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            mpb.SetColor("_Color",     color);
            rend.SetPropertyBlock(mpb);
        }
    }
}
