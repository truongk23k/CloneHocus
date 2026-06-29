# CloneHocus — Game Design Document

> **Version:** 0.1 — Draft  
> **Engine:** Unity 2022.3 LTS  
> **Revised:** 2026-06-29

---

## Table of Contents

1. [Game Overview](#1-game-overview)
2. [Gameplay Loop](#2-gameplay-loop)
3. [Core Mechanics](#3-core-mechanics)
   - 3.1 [Movement System](#31-movement-system)
   - 3.2 [Impossible Geometry](#32-impossible-geometry)
4. [Level Structure](#4-level-structure)
5. [Win / Lose Conditions](#5-win--lose-conditions)
6. [Difficulty Progression](#6-difficulty-progression)
7. [Camera System](#7-camera-system)
8. [Level Encoding System](#8-level-encoding-system)
9. [Scene Management](#9-scene-management)
10. [UI / UX Design](#10-ui--ux-design)
11. [Technical Notes](#11-technical-notes)
12. [Glossary](#12-glossary)

---

## 1. Game Overview

**CloneHocus** là một minimalist isometric puzzle game xây dựng xung quanh **impossible geometry**. Người chơi điều hướng một khối cube nhỏ dọc theo các cạnh của những cấu trúc kiến trúc bất khả thi — hình dạng lấy cảm hứng từ tam giác Penrose và cầu thang Escher — trông có vẻ mâu thuẫn về mặt vật lý nhưng hoàn toàn có thể đi qua được từ góc nhìn camera cố định của game.

Game hoàn toàn mang tính chiêm nghiệm: không có bộ đếm thời gian, không có kẻ thù, không có máu. Thử thách duy nhất là tư duy không gian — hiểu con đường nào kết nối, con đường nào là ngõ cụt, và cách thức nghịch lý thị giác của cấu trúc dẫn đến đích.

### Thống kê nhanh

| Chỉ số | Giá trị |
|--------|---------|
| Input actions | 1 (tap/click) |
| Camera | Fixed Isometric |
| Retries | Không giới hạn |
| Death states | 0 |
| Genre | Puzzle / Zen |
| Platform | Mobile-first |

### Core Fantasy

Người chơi cảm thấy như họ đang giải một nghịch lý. Khoảnh khắc họ tìm ra con đường ẩn qua một vật thể "không nên tồn tại" là nhịp cảm xúc cốt lõi — một tiếng "aha" nhẹ nhàng chứ không phải cơn bão adrenaline.

> **Design Pillar:** Mỗi level phải có ít nhất một kết nối trông có vẻ bất khả thi về mặt hình học từ góc nhìn isometric. Đây là điều bất khả xâm phạm — đó là bản sắc của game.

---

## 2. Gameplay Loop

### Macro Loop (Session)

```
Level Select → Load Level → Solve Puzzle → Win State → Next Level
                                ↑                           |
                                └───────────────────────────┘
              (Player có thể quay lại level select hoặc replay bất cứ lúc nào)
```

### Micro Loop (Per Attempt)

1. **Orient** — Người chơi đọc hình dạng, xác định node bắt đầu (được highlight) và node đích (endpoint có màu).
2. **Hypothesize** — Người chơi vạch ra con đường trong đầu từ start đến goal.
3. **Execute** — Người chơi tap các segment liền kề để di chuyển cube từng bước.
4. **Dead End** — Nếu bị kẹt, người chơi có thể undo một bước hoặc tap nút reset để restart level ngay lập tức (không có hình phạt).
5. **Resolve** — Cube đến node đích → animation win phát → tiến tiếp hoặc tap để advance.

> **Key Design Decision:** Không hiện move counter khi đang solve. Move counting diễn ra âm thầm để tính star-rating sau khi giải xong. **Không bao giờ phạt việc khám phá.**

### Retention Loop (Meta)

| Hook | Mechanism | Tần suất |
|------|-----------|----------|
| Progress | Levels unlock tuần tự theo chapter | Mỗi level |
| Collection | Star rating mỗi level (1–3, optional) | Mỗi level |
| Aesthetic drip | Color theme mới mở khóa tại chapter milestones | Mỗi ~10 levels |
| Curiosity | Preview silhouette level tiếp theo hiển thị trên win screen | Mỗi level |

---

## 3. Core Mechanics

| Mechanic | Mô tả |
|----------|-------|
| **Edge Traversal** | Cube di chuyển dọc theo cạnh của graph. Mỗi tap chọn cạnh tiếp theo để đi qua; cube trượt đến node liền kề. |
| **Impossible Links** | Một số cạnh kết nối các node có vẻ như bị ngắt kết nối về mặt thị giác do ảo giác độ sâu isometric. |
| **Dead Ends** | Leaf node không phải goal — dùng để đánh lạc hướng người chơi. |
| **One-Way Loops** | Cyclic path trong graph đưa người chơi trở lại vị trí trước đó — dùng để tạo ra các "con đường vô hạn" giả. |

---

## 3.1 Movement System

### Input Model

| Platform | Input | Action |
|----------|-------|--------|
| Mobile | Tap on edge/node | Di chuyển đến node được tap (nếu adjacent & valid) |
| Desktop | Left-click | Di chuyển đến node được click |
| Desktop | Arrow keys / WASD | Di chuyển theo hướng isometric |
| All | R / two-finger tap | Reset level |
| All | Z / swipe left | Undo bước cuối |

### Cube Animation

| Parameter | Giá trị | Notes |
|-----------|---------|-------|
| Slide duration | 0.18 s | Tune for feel; không được lag |
| Easing | EaseInOut | Ease.InOutQuad |
| Input during move | BLOCKED | Queue tối đa 1 input; discard thêm |
| Reset animation | Instant | Không tween — reset phải crisp |

### Movement Validity

Một move hợp lệ khi và chỉ khi target node **được kết nối trực tiếp** với node hiện tại trong level graph. Khoảng cách thị giác trên màn hình **không bao giờ** được dùng để xác định tính hợp lệ.

> **CRITICAL:** Không bao giờ dẫn xuất tính hợp lệ của move từ khoảng cách screen-space. Luôn dùng edge list của graph. Đây là bug phổ biến nhất trong các clone game và phá vỡ ảo giác impossibility.

---

## 3.2 Impossible Geometry System

Ảo giác được tạo ra bằng cách khai thác **depth ambiguity** của isometric projection. Trong isometric view, trục Y (chiều cao) và trục Z (chiều sâu) có thể trông giống hệt nhau ở một số vị trí nhất định.

### The Core Trick

Hai node A tại `(0,0,0)` và B tại `(2,2,0)`. Trong isometric projection, node B trông như đang ở cùng chiều cao với node C tại `(2,0,2)`. Một cạnh A→C vì vậy trông giống A→B. Người chơi nghĩ họ đi "thẳng" nhưng thực ra đang thay đổi chiều cao.

### Render Order (Painter's Algorithm)

Tất cả geometry phải được render theo thứ tự **back-to-front** dựa trên độ sâu trong isometric space.

| Sort Key | Formula | Direction |
|----------|---------|-----------|
| Isometric depth | `x + y + z` | Ascending (far first) |
| Tie-breaking | `x - z` | Ascending |

> **Design Constraint:** Levels phải được thiết kế sao cho không có kết nối "impossible" nào trông rõ ràng là thay đổi chiều cao. Camera angle phải chính xác **arctan(1/√2) ≈ 35.26°** (true isometric) hoặc **30°** (cabinet). Không được lệch.

---

## 4. Level Structure

### Level as Graph

Mỗi level về cơ bản là một **undirected graph** được nhúng trong isometric 3D space. Người chơi giải bài toán graph traversal từ start node đến goal node.

| Element | Định nghĩa | Visual |
|---------|-----------|--------|
| **Node** | Junction point. Cube có thể dừng ở đây. | Small square tile / corner block |
| **Edge** | Đường đi có thể traverse giữa hai nodes. | Rectangular bar / beam |
| **Start Node** | Nơi cube spawn. Đúng 1 per level. | White/neutral tile |
| **Goal Node** | Win condition. Đúng 1 per level. | Colored tile (accent hue) |
| **Dead-end Node** | Leaf node, không phải goal. | Giống normal node |

### Level Composition Tiers

| Tier | Nodes | Edges | Impossible Links | Dead Ends |
|------|-------|-------|-----------------|-----------|
| Tutorial | 4–6 | 4–6 | 1 | 0 |
| Easy | 6–10 | 6–10 | 1–2 | 1–2 |
| Medium | 10–16 | 10–18 | 2–3 | 2–4 |
| Hard | 14–22 | 16–24 | 3–5 | 3–6 |
| Expert | 20–30 | 22–35 | 4–7 | 4–8 |

### Chapter Organization

| Chapter | Levels | Theme / Shape | New Mechanic |
|---------|--------|---------------|--------------|
| 1 — Intro | 1–10 | L-shapes, simple beams | Basic traversal, first impossible link |
| 2 — Loop | 11–25 | Closed loops, triangles | Cycles, false loops |
| 3 — Tower | 26–45 | Multi-story vertical shapes | Height-jump impossible links |
| 4 — Labyrinth | 46–70 | Dense branching structures | Multiple dead ends, misleading paths |
| 5 — Paradox | 71–100 | Full Penrose / Necker forms | Multiple impossible links per level |

---

## 5. Win / Lose Conditions

### Win Condition

Level được win khi cube của người chơi **vào goal node**. Win detection kích hoạt tại thời điểm animation trượt của cube **hoàn tất** tại vị trí goal (không phải lúc touch/click).

**Win Sequence:**
1. Cube animation hoàn tất tại goal node
2. Goal node pulse (scale bounce, ~0.3s)
3. Cube phát victory idle (gentle float hoặc glow)
4. Win panel slide in từ bottom sau 0.5s delay
5. Stars được tính (nếu move-count system active)
6. Nút "Next Level" được highlight; tap để tiếp tục

### Lose Condition

> **Không có Lose State.** Người chơi không thể fail hoặc die. Không có timer, không có health, không có move limit hiển thị. Hocus là **zen puzzle game** — trạng thái duy nhất là "solved" hoặc "in progress."

### Soft Reset

Bất cứ lúc nào trong level, người chơi có thể reset. Cube tức thì teleport về start node. Không có animation, không có hình phạt, không có dialog xác nhận. Reset phải cảm thấy nhanh nhất có thể.

| State | Trigger | Outcome |
|-------|---------|---------|
| Win | Cube vào goal node | Win sequence → next level unlock |
| Soft Reset | Tap reset / nhấn R | Instant teleport về start |
| Undo | Tap undo / nhấn Z | Cube trượt lại previous node |
| Quit to Menu | Back / ESC | Level progress bị discard; không phạt |

---

## 6. Difficulty Progression

### Difficulty Axes

| Axis | Easy → Hard | Biểu hiện |
|------|-------------|-----------|
| **Path Length** | 3–5 nodes → 15–25 nodes | Cần nhiều bước hơn để đến goal |
| **Visual Density** | Sparse → Dense | Nhiều edges hơn trong view, khó trace hơn |
| **Impossible Link Count** | 1 → 5+ | Nhiều điểm paradox hơn để parse |
| **Misdirection (Dead Ends)** | 0 → 8 | Nhiều con đường sai hợp lý hơn |
| **Cycle Depth** | None → 3+ cycles | Khó biết mình có loop không |
| **Silhouette Ambiguity** | Distinct → Symmetric | Hình dạng trông giống nhau từ nhiều góc nhìn |

### Progression Pacing Rule

Sau mỗi **3 levels khó**, thêm ít nhất **1 level dễ** làm "breather." Độ khó nên là một sóng sawtooth, không phải dốc liên tục.

| Level Band | Difficulty Target | New Mechanic? |
|------------|------------------|---------------|
| 1–3 | Tutorial | Có — một mechanic mới mỗi level |
| 4–10 | Gradual ramp | Kết hợp cơ bản |
| 11–25 | Medium với spikes | Giới thiệu cycles |
| 26–50 | Hard với breathers | Multi-impossible links |
| 51–100 | Hard / Expert | Tất cả axes kết hợp |

### Optional Star Rating

Stars dựa trên **move count** so với optimal solution. Stars được reveal **sau** khi giải, không bao giờ hiển thị như một mục tiêu trong quá trình giải.

| Stars | Moves Used |
|-------|-----------|
| ⭑⭑⭑ | ≤ optimal + 0 |
| ⭑⭑ | ≤ optimal + 3 |
| ⭑ | Bất kỳ lần giải nào |

---

## 7. Camera System

> **NON-NEGOTIABLE:** Camera **không bao giờ rotate, pan, zoom trong gameplay**. Toàn bộ ảo giác impossibility phụ thuộc vào một góc nhìn duy nhất, cố định.

### Projection Parameters

| Parameter | Giá trị | Rationale |
|-----------|---------|-----------|
| Projection | Orthographic | Không có perspective foreshortening — bắt buộc cho illusion |
| Vertical angle | 35.264° (arctan 1/√2) | True isometric — trọng lượng thị giác bằng nhau trên cả 3 axes |
| Horizontal rotation | 45° | Mặt đối diện chéo với screen edges |
| Unity Euler | X: 35.264, Y: 45, Z: 0 | Set trong Camera transform |

### Camera Framing Algorithm

Camera framing mỗi level sao cho toàn bộ structure vừa trong **80% màn hình** với padding bằng nhau ở tất cả phía.

1. Tính world-space AABB của tất cả nodes
2. Project các góc AABB ra screen space
3. Fit orthographic size để projected bounds × 0.8 = screen size
4. Center camera tại AABB center (projected)
5. Lerp về vị trí cuối trong 0.35s khi load level

### Camera Script Interface

```csharp
public class IsometricCamera : MonoBehaviour
{
    public float fitPadding = 0.8f;
    public float lerpDuration = 0.35f;
    public AnimationCurve lerpCurve;

    // Gọi bởi LevelLoader sau khi instantiate level
    public void FitToLevel(LevelGraph graph);

    // Instant snap, dùng bởi level editor
    public void SnapToLevel(LevelGraph graph);
}
```

---

## 8. Level Encoding System

Levels được lưu dưới dạng **JSON ScriptableObjects**. Mỗi level là một graph: danh sách nodes với world-space positions và danh sách edges, cộng với metadata.

### Data Schema

```csharp
[CreateAssetMenu]
public class LevelData : ScriptableObject
{
    public string   id;
    public string   displayName;
    public int      chapter;
    public int      orderInChapter;
    public int      optimalMoves;

    public NodeData[] nodes;
    public EdgeData[] edges;
    public int      startNodeId;
    public int      goalNodeId;
}

[Serializable]
public struct NodeData
{
    public int     id;
    public Vector3 worldPos;  // isometric grid position
}

[Serializable]
public struct EdgeData
{
    public int  from;
    public int  to;
    public bool bidirectional;
}
```

### JSON Example

```json
{
  "id": "ch1_lv001",
  "displayName": "First Step",
  "chapter": 1,
  "orderInChapter": 1,
  "optimalMoves": 4,
  "startNodeId": 0,
  "goalNodeId": 3,
  "nodes": [
    { "id": 0, "worldPos": [0,0,0] },
    { "id": 1, "worldPos": [1,0,0] },
    { "id": 2, "worldPos": [1,1,0] },
    { "id": 3, "worldPos": [0,2,0] }
  ],
  "edges": [
    { "from": 0, "to": 1, "bidirectional": true },
    { "from": 1, "to": 2, "bidirectional": true },
    { "from": 2, "to": 3, "bidirectional": true }
  ]
}
```

### Compact String Encoding (Optional — URL sharing / QR)

```
// Format: N|x,y,z;x,y,z;...|a-b,c-d,...|start|goal
// Example: 4 nodes, 3 edges, start=0, goal=3
"4|0,0,0;1,0,0;1,1,0;0,2,0|0-1,1-2,2-3|0|3"

// Utility methods
public static LevelData FromCompactString(string encoded);
public static string    ToCompactString(LevelData data);
```

### Asset Folder Convention

```
Assets/
  Levels/
    Chapter01/
      ch1_lv001.asset   // LevelData ScriptableObject
      ch1_lv002.asset
      ...
    Chapter02/
    ...
  LevelRegistry.asset   // Ordered list of all LevelData assets
```

---

## 9. Scene Management

| Scene | Build Index | Content |
|-------|-------------|---------|
| `Bootstrap` | 0 | Persistent singletons: GameManager, AudioManager, SaveSystem. Load ngay, không bao giờ unload. |
| `MainMenu` | 1 | Title screen, chapter select, settings. |
| `Game` | 2 | Level gameplay. LevelLoader instantiate level prefab runtime từ LevelData asset. |

### Scene Transition Flow

```csharp
// Bootstrap → MainMenu (auto khi startup)
SceneManager.LoadScene("MainMenu");

// MainMenu → Game (player tap một level)
GameManager.Instance.LoadLevel(levelData);
SceneManager.LoadScene("Game");  // Game scene đọc GameManager.CurrentLevel

// Win → Next Level (in-scene, không reload scene)
LevelLoader.LoadLevel(nextLevelData);

// Game → MainMenu
SceneManager.LoadScene("MainMenu");
```

---

## 10. UI / UX Design

### In-Game HUD

| Element | Position | Always Visible? |
|---------|----------|-----------------|
| Level name / number | Top center | Có |
| Reset button | Top right | Có |
| Undo button | Top right (bên cạnh reset) | Có |
| Menu button | Top left | Có |
| Move counter | Bottom center | Ẩn (chỉ hiện sau khi win) |

> **UX Rule:** Không bao giờ hiện move counter trong khi đang solve. Hiển thị nó tạo áp lực nhận thức và phá vỡ trải nghiệm zen. Chỉ reveal trên win screen như một chi tiết thú vị, không phải đánh giá.

### Win Panel

Slide in từ bottom sau 0.5s delay. Nội dung:

- Level name
- Stars earned (nếu star system active)
- Move count ("You took N steps")
- **"Next Level"** button (primary CTA)
- "Replay" button (secondary)
- "Levels" button (tertiary — về chapter select)

---

## 11. Technical Notes

### Critical Implementation Sequence

1. **Graph runtime** — `LevelGraph` adjacency list + pathfinding (BFS cho solver/validation)
2. **Isometric renderer** — Orthographic camera đúng + Painter's algorithm sort
3. **LevelData ScriptableObject** + LevelRegistry
4. **CubeController** — Input → graph traversal → animation
5. **LevelLoader** — Instantiate level geometry từ LevelData
6. **Win detection**
7. **Level editor tooling** (in-engine) — quan trọng cho content velocity

### Level Validation Rules

| Rule | Check | Severity |
|------|-------|----------|
| Reachable goal | BFS từ start đến goal | **Error** |
| Single start | Đúng 1 startNodeId | **Error** |
| Single goal | Đúng 1 goalNodeId | **Error** |
| Optimal moves set | optimalMoves > 0 | Warning |
| Has impossible link | ≥1 edge với nodes chỉ khác nhau về height (y) | Warning |
| No duplicate nodes | Tất cả node IDs unique | **Error** |

### Save System

Progress được lưu bằng `PlayerPrefs`. Key format: `level_{id}_solved` (bool), `level_{id}_stars` (int 0–3).

> **Upgrade Path:** Nếu cần cloud save sau này, abstract save calls sau một `ISaveProvider` interface từ ngày đầu để `PlayerPrefs` có thể swap cho cloud backend mà không cần chạm vào game logic.

---

## 12. Glossary

| Term | Định nghĩa |
|------|-----------|
| **Node** | Junction point trong level graph nơi cube có thể dừng. |
| **Edge** | Kết nối traversable giữa hai nodes. |
| **Impossible Link** | Cạnh kết nối các nodes trông như bị ngắt kết nối do ảo giác độ sâu isometric. |
| **Dead End** | Leaf node không phải goal — dùng để đánh lạc hướng người chơi. |
| **Painter's Algorithm** | Render back-to-front theo depth để đảm bảo occlusion đúng trong orthographic isometric view. |
| **Isometric Depth** | Sort value `x + y + z` dùng để xác định render order. |
| **LevelData** | ScriptableObject asset định nghĩa tất cả nodes, edges, và metadata cho một level. |
| **LevelRegistry** | ScriptableObject chứa danh sách có thứ tự của tất cả LevelData assets. |
| **LevelGraph** | Runtime representation của LevelData — adjacency list dùng cho traversal logic. |
| **Optimal Moves** | Số lượng edge traversals tối thiểu cần thiết để đến goal từ start. |
| **Zen Mode** | Triết lý thiết kế: không có timers, không có fail states, không có pressure mechanics. |
| **Cabinet Projection** | Isometric variant 30° thay thế; ít "true" hơn nhưng phổ biến hơn trong games. |
