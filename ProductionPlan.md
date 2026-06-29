# CloneHocus — Production Plan

> **Based on:** GDD v0.1  
> **Engine:** Unity 2022.3 LTS  
> **Total estimate:** ~28 ngày  
> **Revised:** 2026-06-29

---

## Table of Contents

- [Phase Overview](#phase-overview)
- [P0 — Foundation & Infrastructure](#p0--foundation--infrastructure)
- [P1 — Data Layer](#p1--data-layer)
- [P2 — Rendering Foundation](#p2--rendering-foundation)
- [P3 — Core Gameplay](#p3--core-gameplay)
- [P4 — Scene & Game Management](#p4--scene--game-management)
- [P5 — UI Layer](#p5--ui-layer)
- [P6 — Level Editor Tooling](#p6--level-editor-tooling)
- [P7 — Content Creation](#p7--content-creation)
- [P8 — Polish & Ship Prep](#p8--polish--ship-prep)

---

## Phase Overview

| Phase | Focus | Thời gian | Gate quan trọng |
|-------|-------|-----------|-----------------|
| **P0** | Foundation & Infrastructure | ~2 ngày | Không có deps |
| **P1** | Data Layer | ~3 ngày | Schema phải final trước khi tạo content |
| **P2** | Rendering Foundation | ~3 ngày | Camera angle 35.264° — sai là hỏng illusion |
| **P3** | Core Gameplay | ~5 ngày | Game phải chơi được end-to-end sau phase này |
| **P4** | Scene & Game Management | ~2 ngày | Wiring toàn bộ flow |
| **P5** | UI Layer | ~3 ngày | Move counter ẩn trong gameplay |
| **P6** | Level Editor Tooling | ~5 ngày | **Gate trước P7** — không làm content khi chưa có tool |
| **P7** | Content Creation | Ongoing | Phải có P6 trước |
| **P8** | Polish & Ship Prep | ~5 ngày | 60fps, no crash, ship-ready |
| | **Tổng** | **~28 ngày** | |

---

## P0 — Foundation & Infrastructure

**Thời gian:** ~2 ngày

### Objective

Thiết lập project sạch, folder convention, packages, Git, và assembly definitions. Mọi phase sau đều build trên foundation này — sai ở đây thì refactor tốn công.

### Tasks

- [ ] Tạo Unity project (URP, 2022.3 LTS)
- [ ] Thiết lập folder structure chuẩn:
  - [ ] `Assets/Scripts/Runtime/`
  - [ ] `Assets/Scripts/Editor/`
  - [ ] `Assets/Data/Levels/`
  - [ ] `Assets/Art/Materials/`
  - [ ] `Assets/Prefabs/`
- [ ] Tạo Assembly Definitions (`Hocus.Runtime`, `Hocus.Editor`)
- [ ] Add packages: TextMeshPro, Input System (new)
- [ ] Khởi tạo Git repo + `.gitignore` cho Unity
- [ ] Cấu hình Editor settings: orthographic default, color space Linear
- [ ] Tạo `Bootstrap.unity` scene trống

### Dependencies

Không có — đây là phase đầu tiên.

### Risks

| Level | Risk |
|-------|------|
| Low | Package conflicts — dùng Unity 2022.3 LTS tránh breaking changes |
| Med | Assembly definition sai reference gây compile error ở phase sau — test ngay sau khi tạo |

### Deliverables

- Unity project chạy được, folder sạch
- Assembly definitions tách Editor/Runtime
- Git repo với initial commit

---

## P1 — Data Layer

**Thời gian:** ~3 ngày

### Objective

Build toàn bộ data schema **trước khi viết bất kỳ gameplay code nào**. Data-driven từ ngày đầu — `LevelData`, `LevelGraph`, `LevelRegistry`, validator. Đây là xương sống cho level editor và content pipeline sau này.

### Systems Involved

| File | Mô tả |
|------|-------|
| `LevelData.cs` | ScriptableObject schema |
| `LevelGraph.cs` | Runtime graph representation |
| `LevelRegistry.cs` | Content registry |
| `LevelSolver.cs` | BFS pathfinder |
| `LevelValidator.cs` | Editor validation |
| `LevelSerializer.cs` | JSON / compact string |

### Tasks

- [ ] Implement `NodeData` + `EdgeData` structs
- [ ] Implement `LevelData` ScriptableObject đầy đủ
  - [ ] nodes[], edges[], startNodeId, goalNodeId, optimalMoves
  - [ ] chapter, orderInChapter, displayName, id
- [ ] Implement `LevelGraph` runtime class (adjacency list)
  - [ ] Build từ LevelData khi level load
  - [ ] Method: `GetNeighbors(nodeId)`
  - [ ] Method: `IsConnected(a, b)`
- [ ] Implement `LevelRegistry` ScriptableObject
  - [ ] Ordered list toàn bộ LevelData
  - [ ] Method: `GetLevel(index)`, `GetNextLevel(current)`
- [ ] Implement BFS solver (`LevelSolver.cs`)
  - [ ] Tính optimal moves tự động
  - [ ] Check reachability (goal có đạt được không)
- [ ] Implement `LevelValidator` (Editor-only)
  - [ ] 6 rules từ GDD §11
  - [ ] Chạy auto khi save asset (`AssetPostprocessor`)
- [ ] JSON serialization: `LevelData ↔ JSON string`
- [ ] Compact string encoding cho level sharing
- [ ] Tạo 2–3 level test assets thủ công để verify

### Dependencies

- P0 hoàn thành (folder + Assembly Defs)

### Risks

| Level | Risk |
|-------|------|
| **High** | Schema thay đổi muộn sẽ corrupt existing .asset files — **finalize schema trước khi tạo level content** |
| Med | BFS solver chậm trên level lớn — dùng adjacency list, không phải matrix |
| Low | Compact string format edge case — viết unit test ngay |

### Deliverables

- LevelData ScriptableObject có thể tạo trong Editor
- LevelGraph runtime hoạt động đúng
- Validator chạy auto khi save asset
- 3 test levels hợp lệ trong LevelRegistry
- JSON roundtrip không mất data

---

## P2 — Rendering Foundation

**Thời gian:** ~3 ngày

### Objective

Thiết lập **isometric camera chuẩn**, render pipeline cho level geometry, và Painter's Algorithm sort. Phase quan trọng nhất về mặt visual — nếu camera sai, toàn bộ illusion không hoạt động.

### Systems Involved

| File | Mô tả |
|------|-------|
| `IsometricCamera.cs` | Camera framing |
| `LevelRenderer.cs` | Geometry instantiation |
| `NodeView.cs` | Node visual component |
| `EdgeView.cs` | Edge visual component |
| `IsoDepthSorter.cs` | Painter's sort |

### Tasks

- [ ] Thiết lập Camera: Orthographic, X=35.264°, Y=45°, Z=0°
- [ ] Implement `IsometricCamera.cs`
  - [ ] `FitToLevel(LevelGraph)` — tính AABB, căn chỉnh ortho size
  - [ ] Lerp camera về vị trí mới (0.35s)
- [ ] Tạo Node prefab (placeholder cube/tile)
- [ ] Tạo Edge prefab (placeholder cylinder/box)
- [ ] Implement `LevelRenderer.cs` — instantiate geometry từ LevelData
  - [ ] Spawn node prefabs tại worldPos
  - [ ] Spawn edge prefabs giữa các node pairs
  - [ ] Scale/rotate edge để khớp khoảng cách
- [ ] Implement Painter's Algorithm sort (depth key: `x+y+z`)
  - [ ] Custom SortingGroup hoặc manual Z-order
  - [ ] Verify với test level có overlapping geometry
- [ ] Verify toàn bộ với 3 test levels từ P1
- [ ] Screenshot comparison với game gốc Hocus

### Dependencies

- P1: LevelData + LevelGraph phải hoạt động

### Risks

| Level | Risk |
|-------|------|
| **High** | Render order sai — overlapping geometry bị vẽ ngược, lộ depth. Test kỹ với level có impossible links |
| **High** | Camera angle không đúng chuẩn isometric — đo lại bằng `arctan(1/√2) = 35.2644°`, không phải 35° |
| Med | Edge orientation sai khi 2 nodes ở độ cao khác nhau — cần tính direction vector chính xác |

### Deliverables

- Level hiển thị đúng isometric từ 3 test assets
- Camera auto-fit không clip geometry
- Impossible link trông "impossible" trên screen
- Depth sort đúng, không z-fighting

---

## P3 — Core Gameplay

**Thời gian:** ~5 ngày

### Objective

Implement toàn bộ gameplay loop: input → graph traversal → cube animation → win detection → reset/undo. Sau phase này, game phải **hoàn toàn chơi được** — dù xấu UI, dù placeholder art.

### Systems Involved

| File | Mô tả |
|------|-------|
| `CubeController.cs` | Player movement logic |
| `NodeInputDetector.cs` | Input → node mapping |
| `LevelSession.cs` | Session state |
| `WinHandler.cs` | Win sequence |
| `InputActions.inputactions` | New Input System |

### Tasks — Input & Traversal

- [ ] Setup Unity Input System (new) với Input Actions asset
  - [ ] Action: `Tap/Click` (pointer position)
  - [ ] Action: `Reset` (R key, two-finger tap)
  - [ ] Action: `Undo` (Z key)
- [ ] Implement `NodeInputDetector.cs` — raycast để xác định node/edge được tap
- [ ] Implement `CubeController.cs`
  - [ ] State machine: `Idle | Moving | Won`
  - [ ] Validate move: `LevelGraph.IsConnected(current, target)`
  - [ ] Block input trong khi đang move
  - [ ] Move history stack cho Undo
- [ ] Cube slide animation (lerp, 0.18s, EaseInOut)
- [ ] Move counter (silent, không hiện)

### Tasks — Win / Reset / Undo

- [ ] Win detection: check `currentNode == goalNodeId` sau khi animation hoàn tất
- [ ] Win sequence: goal node pulse → cube glow → delay 0.5s → show win panel
- [ ] Reset: instant teleport về startNode, clear move history, không animation
- [ ] Undo: pop move history, slide cube trở lại previous node
- [ ] Implement `LevelSession.cs`
  - [ ] moveCount, startTime, currentNode
  - [ ] Event: `OnLevelComplete(moveCount)`

### Dependencies

- P1: `LevelGraph.IsConnected()` phải hoạt động
- P2: NodeView phải có Collider để raycast

### Risks

| Level | Risk |
|-------|------|
| **High** | Tap trúng node sai vì screen-space overlap — **dùng graph adjacency, không phải distance**. Nếu raycast hit node không adjacent thì từ chối move |
| Med | Input queue race condition — block tất cả input khi cube đang animate, chỉ queue 1 input |
| Med | Undo stack không đồng bộ với visual — luôn drive position từ stack, không từ animation state |
| Low | Win detect fire sớm — check trong `OnAnimationComplete` callback |

### Deliverables

- Cube di chuyển đúng theo graph — không thể move tới node không adjacent
- Win detection hoạt động, sequence chạy
- Reset instant, Undo đúng
- Game chơi được end-to-end trên 3 test levels

---

## P4 — Scene & Game Management

**Thời gian:** ~2 ngày

### Objective

Wiring toàn bộ flow: Bootstrap → MainMenu → Game → Win → Next Level. Save system, persistent singletons, và level loading pipeline.

### Tasks

- [ ] Bootstrap scene: `GameManager` singleton (DontDestroyOnLoad)
- [ ] `GameManager`: giữ `CurrentLevel` ref, điều phối scene transitions
- [ ] Implement `SceneLoader.cs` — wrapper async scene load với loading overlay
- [ ] Implement `LevelLoader.cs` — trong Game scene, instantiate/destroy level prefab từ LevelData
  - [ ] Destroy current level geometry
  - [ ] Instantiate mới từ LevelData
  - [ ] Trigger camera refit
  - [ ] Khởi tạo LevelSession mới
- [ ] Implement `SaveSystem.cs` (PlayerPrefs)
  - [ ] `SetLevelSolved(levelId)`
  - [ ] `SetLevelStars(levelId, stars)`
  - [ ] `IsLevelUnlocked(levelId)`
- [ ] Tạo MainMenu scene placeholder (chỉ cần button "Play")
- [ ] Verify full flow: Launch → Menu → Play Level → Win → Next Level

### Dependencies

- P3: LevelSession.OnLevelComplete event
- P2: LevelRenderer, IsometricCamera
- P1: LevelRegistry để lấy next level

### Risks

| Level | Risk |
|-------|------|
| Med | Memory leak nếu LevelRenderer không destroy hết geometry — dùng parent transform và DestroyImmediate trong editor |
| Low | PlayerPrefs bị clear khi reinstall — acceptable cho dev; upgrade path đã định sẵn trong GDD |

### Deliverables

- Full flow không crash, không memory leak
- Progress persist qua session restart
- Next level load đúng, camera refit

---

## P5 — UI Layer

**Thời gian:** ~3 ngày

### Objective

Build UI đủ dùng — HUD minimal, win panel, chapter/level select. Tuân thủ thiết kế zen: **không hiện move counter trong gameplay**, không gây pressure.

### Tasks

- [ ] In-game HUD (Canvas, Screen Space Overlay)
  - [ ] Level name/number (top center, TMP)
  - [ ] Reset button (top right)
  - [ ] Undo button (top right)
  - [ ] Menu button (top left)
- [ ] Win Panel (slide in từ bottom)
  - [ ] Level name, "Next Level" button, "Replay", "Levels"
  - [ ] Move count hiển thị sau khi win
  - [ ] Star rating (nếu implement)
- [ ] Chapter Select screen
  - [ ] Grid của level cards (số + lock state)
  - [ ] Hiện stars đã đạt
- [ ] Settings panel (âm lượng, về menu)
- [ ] Transition animations (tween, không dùng Animator cho simple UI)

### Dependencies

- P4: SaveSystem để hiện unlock/star state
- P3: LevelSession.OnLevelComplete để trigger win panel
- P1: LevelRegistry để build chapter select grid

### Risks

| Level | Risk |
|-------|------|
| Med | Canvas depth clipping với isometric geometry — dùng Screen Space Overlay, không World Space |
| Low | Safe area padding cho notch devices — dùng `Screen.safeArea` để offset canvas |

### Deliverables

- HUD không che geometry level
- Win panel animate đúng, buttons hoạt động
- Chapter select hiện đúng lock/unlock state
- Game playable end-to-end với UI thật

---

## P6 — Level Editor Tooling

**Thời gian:** ~5 ngày

### Objective

Build in-engine level editor để content pipeline scalable. **Không tạo level bằng tay trong Inspector**. Editor là investment cho toàn bộ content sau này — 100 levels không thể làm bằng tay.

### Tasks — Editor Window

- [ ] Custom `EditorWindow`: `LevelEditorWindow.cs`
  - [ ] Open via Menu: `Hocus / Level Editor`
  - [ ] Left panel: Node list, Edge list
  - [ ] Right panel: Selected element properties
  - [ ] Bottom: Validate button, Save button, Export JSON
- [ ] Scene View overlay cho level editing
  - [ ] Click vào grid cell → thêm node
  - [ ] Click-drag giữa 2 nodes → thêm edge
  - [ ] Right-click → delete node/edge
  - [ ] Hiện isometric preview real-time
- [ ] Node properties: set làm Start / Goal
- [ ] Highlight "impossible links" tự động (nodes cùng screen-pos, khác height)

### Tasks — Workflow

- [ ] New Level wizard: nhập tên, chapter, order → tạo .asset file
- [ ] Auto-assign vào LevelRegistry đúng vị trí
- [ ] Run BFS solver inline → hiện optimal path overlay
- [ ] Validation panel: hiện tất cả lỗi/warning ngay trong editor window
- [ ] Import JSON → tạo LevelData asset
- [ ] Export LevelData → compact string (copy to clipboard)
- [ ] Play Test button: load level này ngay vào Play mode

### Dependencies

- P1: LevelData schema, LevelValidator, LevelSolver
- P2: LevelRenderer cho preview trong Scene View
- P4: LevelLoader để "Play Test" hoạt động

### Risks

| Level | Risk |
|-------|------|
| **High** | Undo/Redo của Unity Editor conflict với custom tool — dùng `Undo.RecordObject` đúng cách cho mọi thay đổi |
| Med | Scene View picking conflict với Unity's default gizmos — override `OnSceneGUI` và consume event |
| Low | Editor window state mất khi recompile — serialize state vào EditorPrefs hoặc ScriptableSingleton |

### Deliverables — Gate để unlock P7

- Tạo level mới từ zero trong < 5 phút bằng editor tool
- Validation chạy ngay trong editor window
- BFS solver hiện optimal path overlay
- "Play Test" button load level trực tiếp
- JSON import/export hoạt động 2 chiều

---

## P7 — Content Creation

**Thời gian:** Ongoing (song song với P8)

### Objective

Dùng level editor từ P6 để tạo đủ content cho v1. Mục tiêu: **25 levels hoàn chỉnh** (Chapter 1 + 2) trước khi ship alpha. Tutorial phải đặc biệt chú ý — đây là first impression.

### Content Targets — v1 Alpha

- [ ] **Tutorial**: 3 levels (hand-hold, 1 impossible link mỗi level)
- [ ] **Chapter 1**: 10 levels (Easy, giới thiệu dead ends)
- [ ] **Chapter 2**: 12 levels (Medium, giới thiệu cycles)
- [ ] Mỗi level qua validator không lỗi
- [ ] Mỗi level được playtest bởi ít nhất 1 người ngoài
- [ ] Ghi lại optimal moves cho star system

### Level Design Process

1. Sketch trên giấy hoặc grid tool trước
2. Build trong Level Editor, verify BFS path
3. Playtest — mục tiêu: người chơi lần đầu solve trong 1–3 phút (Easy), 3–8 phút (Medium)
4. Adjust nếu quá dễ (thêm dead end) hoặc quá khó (bỏ bớt nhánh)
5. Final review: impossible link có "wow" moment không?

### Dependencies

- P6 phải hoàn thành — **không tạo content khi chưa có editor**

### Risks

| Level | Risk |
|-------|------|
| **High** | Level quá khó khiến người chơi quit — playtesting bên ngoài quan trọng hơn bất kỳ metric nào |
| Med | Level trông giống nhau về shape — vary silhouette, không chỉ vary số nhánh |
| Low | Optimal moves sai — BFS solver sẽ catch, nhưng vẫn verify thủ công |

---

## P8 — Polish & Ship Prep

**Thời gian:** ~5 ngày

### Objective

Final art pass, audio, VFX, performance profiling, và build targets. Ship một build sạch — không phải perfect, nhưng không có crashes và không có gameplay bugs.

### Tasks — Visual Polish

- [ ] Replace placeholder geometry bằng final art (node/edge meshes + materials)
- [ ] Chapter color theme system (mỗi chapter một palette)
- [ ] Goal node highlight + pulse animation
- [ ] Win VFX: particle burst tại goal node
- [ ] Cube glow/trail khi di chuyển (subtle)
- [ ] Ambient background (gradient hoặc subtle texture)

### Tasks — Audio & Build

- [ ] SFX: cube slide, win chime, tap feedback
- [ ] Ambient background music (loopable, zen)
- [ ] AudioManager singleton (volume, mute)
- [ ] Mobile performance profiling (target 60fps trên mid-range)
- [ ] Profile & fix: draw calls, GC allocs trong gameplay loop
- [ ] Build targets: Android (API 26+), iOS (14+)
- [ ] App icon + splash screen
- [ ] Player settings: bundle ID, version, orientation (portrait)
- [ ] Smoke test build trên real device

### Dependencies

- P5: UI hoàn chỉnh để polish animation
- P7: Đủ levels để test progression

### Risks

| Level | Risk |
|-------|------|
| **High** | GC spike từ node instantiation — pool geometry, không destroy/create mỗi level |
| Med | Draw call quá cao trên mobile — dùng GPU instancing cho node/edge materials |
| Low | Audio latency trên Android — dùng `AudioClip.LoadAudioData` async |

### Deliverables — Ship Criteria

- 25 levels không có gameplay bugs
- 60 fps stable trên Android mid-range
- Không crash trong 30 phút session
- Build pass store submission requirements
- Playtest feedback: "fun" rating > 3.5/5 từ external testers
