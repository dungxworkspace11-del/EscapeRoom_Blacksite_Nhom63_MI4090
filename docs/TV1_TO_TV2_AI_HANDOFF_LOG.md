# TV1 → TV2 AI Technical Handoff Log (`BLACKSITE-09` — Stage 1 Vertical Slice + Polish & AAA UI Overhaul)

> **Purpose:** Single authoritative technical handoff for **TV2 & TV2's AI assistant** detailing every architectural invariant, file ownership boundary, Stage 1 (`LV01` + `LV07`) + Polish & AAA UI Overhaul implementation detail, Stage 3 extension seam contract, and critical gotcha on branch `feat/seamless-classic`.

---

## 1. Invariant Header (Non-Negotiable System Guardrails)

| Invariant | Verified Value / Rule |
| :--- | :--- |
| **Git Branch / Base Commit** | `feat/seamless-classic` (branched from `feat/tv1-checklist-polish` `2828ab8`) |
| **Unity Engine & Pipeline** | Unity `6000.3.29f1` (`96d2fe17529c`), URP `17.3.0` (`com.unity.render-pipelines.universal`) Forward+ |
| **Core Packages** | Cinemachine `3.1.7` (`Unity.Cinemachine`), InputSystem `1.20.1`, Newtonsoft.Json `3.2.2`, AI Navigation `2.0.16`, uGUI `2.0.0` |
| **Pure Core Isolation** | `0` `using UnityEngine;` directives anywhere in `src/EscapeRoom.Core/` (`netstandard2.1`) |
| **Automated Test Suite** | `dotnet test EscapeRoom.sln -m:1 /nodeReuse:false` → **44/44 PASS** (`0 Failed, 0 Skipped`, `106 ms`) |
| **Build Scene Count** | Exactly **2 scenes** in `ProjectSettings/EditorBuildSettings.asset`: `Assets/_Project/Scenes/Scene_MainMenu.unity` (0) & `Assets/_Project/Scenes/Scene_Gameplay.unity` (1) |
| **Level Count & Sync** | `10` JSON levels (`LV01..LV10`), byte-identical between `src/EscapeRoom.Data/Levels/` and `src/EscapeRoom.App/Assets/StreamingAssets/Levels/` |
| **Static Code Guardrails** | `0` `using Cinemachine;`, `0` `CinemachineVirtualCamera`, `0` `FindObjectOfType`, `0` `enableWordWrapping`, `0` `GameObject.Find("PlayerCapsule")`, `0` empty `catch {}` blocks, `0` `??`/`?.` on `UnityEngine.Object` across Stage 1 runtime scripts |

---

## 2. TV1 ↔ TV2 File Ownership & Merge-Safety Matrix

To avoid `.scene`, `.prefab`, `.meta`, and Core contract merge conflicts while iterating toward Stage 2/3 and final submission:

| Scope / Path | Owner | Stage 1 + Polish Status | Merge-Safety Rule for TV2's AI |
| :--- | :---: | :--- | :--- |
| `src/EscapeRoom.Core/**` | Shared (TV1/TV2 Core) | **0 changes** | Do **not** add `UnityEngine` refs or break `IAtmDevice`, `IRoomGrid`, `IInputProvider`, `IHudObserver`, `IAudioObserver`, `IScoringStrategy`. |
| `src/EscapeRoom.Data/*.cs` | TV2 | **0 changes** | Untouched (`JsonLevelLoader`, `JsonSaveManager`, `HighScoreBoard`, Exceptions). |
| `tests/EscapeRoom.Core.Tests/**` | TV1 + TV2 | **0 changes** (`44/44 PASS`) | Never rename `LV10` entity IDs or create unreachable Drone waypoints (see Section 6). |
| `src/EscapeRoom.Data/Levels/level_01.json`, `level_07.json` | Stage 1 (TV1/Shared) | **Upgraded** (`12×12`, `18×18`, `PlayerSpawn.Y = 0.05`) | Always edit in `src/EscapeRoom.Data/Levels/` and mirror byte-for-byte to `StreamingAssets/Levels/` (or run `sync-to-unity.ps1`). |
| `src/EscapeRoom.Data/Levels/level_02..06, 08..10.json` | Legacy (Stage 2 queue) | **Preserved** (Lore updated earlier) | Safe to migrate one-by-one in Stage 2 using the 6m `1:1:1` Warehouse grid formula. |
| `Assets/Starter Assets/**` | Upstream Package | **0 changes** | Never mutate upstream files; `PlayerRig_Prefab` unpacks a copy into `Assets/_Project/Prefabs/`. |
| `ProjectSettings/EditorBuildSettings.asset` | Shared | **2 scenes preserved** | Keep ONLY `Scene_MainMenu.unity` and `Scene_Gameplay.unity`. *(Note: `com.unity.dt.app-ui` entry added by Unity editor on open.)* |
| `Assets/_Project/Scripts/**` | App Presentation | **17 new + 13 modified + 1 Editor** *(39 total `.cs`)* | Extension seams (`IInteractableView`, `IInteractableModal`, `IDoorPresentation`, `GameplayFeedbackMediator`, `PlayerRigController`, `RoomAnchorPoint`) are locked contracts. |
| `Assets/_Project/Art/Blacksite/**`, `Audio/Blacksite/**`, `Fonts/**` | Stage 1 Assets | **Imported** (`0` `.cs` files) | Includes `Warehouse/`, `Keypad/`, `IndustrialProps/`, `Flashlight/`, `Terminal/` (`Terminal_01.fbx`), `ControlPanel/` (`Control Panel.fbx`). Safe to reuse in Stage 2. |
| `Assets/_Project/Prefabs/Rooms/Room_02..06, 08..10.prefab` | Legacy (Stage 2 queue) | **Untouched** | `BlacksiteStage1BuilderWindow` only upserts `Room_01` and `Room_07` in `LevelSceneBuilder._customRoomPrefabs`. |
| `Assets/CGY_ATM/` | Legacy | **Removed** | Deleted by Step 8 of `BlacksiteStage1BuilderWindow` inside Unity Editor. |

---

## 3. Chronological Change Ledger of Stage 1 + Polish (`BLACKSITE-09`)

### 3.1. New Runtime Scripts (`src/EscapeRoom.App/Assets/_Project/Scripts/`) — 17 Stage 1 / Polish Files

| File Path (under `Scripts/`) | Primary Type(s) | Responsibility |
| :--- | :--- | :--- |
| `Interaction/IInteractableView.cs` | `IInteractableView` | Seam #1 contract for world interactables (`EntityId`, `PromptActionLabel`, `CanOpenModal`, `SetHighlight`, `OnInteracted`) |
| `Interaction/IInteractableModal.cs` | `IInteractableModal`, `InteractableModalContext` | Seam #1 contract for 2D modal overlays opened from 3D devices |
| `UI/LockTextLocalizer.cs` | `LockTextLocalizer` | Static Vietnamese localization (`"Nhan [E]"` → `"Nhấn [E]"`, `"may ATM"` → `"Máy tính khóa"`, `"ATM"` → `"Khóa an ninh"`, colors & shapes) |
| `UI/ClueInspectOverlay.cs` | `ClueInspectOverlay` | Implements `IInteractableModal`; obsidian glass inspect card for `ClueBoard` `[E]` |
| `UI/LoadingScreenOverlay.cs` | `LoadingScreenOverlay` | `DontDestroyOnLoad` glass loading overlay (`ChapterTitle`, `LoreTitle`, `LoreBody`, progress bar; zero score UI) |
| `UI/RadioCommsView.cs` | `RadioCommsView` | Typewriter radio comms banner (`40 chars/sec`, `3.5s` auto-hide, dark glass + cyan hairline) |
| `UI/ToastView.cs` | `ToastView` | Queued non-blocking HUD glass toast notifications (`Keycard`, `Success`, `Warning`, `Info`) |
| `UI/MenuButtonHoverFx.cs` | `MenuButtonHoverFx` | Dying Light row hover/select fx (`alpha 0` idle → `#EA7E12` pill + `>` glyph + `+8px` LeanTween slide) |
| `UI/MenuCameraSway.cs` | `MenuCameraSway` | Gentle sine breathing sway on `Scene_MainMenu` `Main Camera` (`±0.14m` X, `±0.05m` Y, `±0.7°` yaw over `14s`) |
| `UI/MenuPortalTransition.cs` | `MenuPortalTransition` | 3-stage menu Play cutscene: CRT vertical collapse (`0–0.28s`) → 24m Corridor Dolly Zoom (`0.12–1.30s` to `(3, 1.55, 20.6)`, FOV `46°`) → Blast Door open + `PortalBurstLight` (`0 → 55`) + flash (`1.05–2.25s`) → `SceneTransitionService` |
| `Player/PlayerRigController.cs` | `PlayerRigController`, `PlayerViewMode` | Seam #5 facade: TPS (`65°` FOV, `2.95m` dist, shoulder `(0.55, 0.32, 0)`) ↔ FPS (`75°` FOV, `1.62m` eye) `[V]`, Flashlight `[F]`, safe teleport |
| `Builder/EmergencyBeaconLight.cs` | `EmergencyBeaconLight` | Rotating hazard beacon (`180°/s`) shifting Red → Green on door unlock |
| `Builder/FacilityLightingPreset.cs` | `FacilityLightingPreset`, `FacilitySectorTier` | `{ESC}` dark atmospheric mood (`AmbientMode.Flat` `(0.012, 0.016, 0.024)`, directional `0`, `Exp2` fog `0.016..0.024`) |
| `Audio/SpatialAudioEmitter.cs` | `SpatialAudioEmitter` | 3D spatial `AudioSource` wrapper synced to `AudioManager` SFX/Mute volume |
| `Bridge/SceneTransitionService.cs` | `SceneTransitionService` | `DontDestroyOnLoad` async scene loader + inter-sector fade transition |
| `Bridge/GameplayFeedbackMediator.cs` | `GameplayFeedbackMediator`, `PenaltyKind` | Seam #4 App-layer event bus implementing `IHudObserver` + `IAudioObserver` |
| `Bridge/GameFeelController.cs` | `GameFeelController` | Cinemachine 3 impulse shake (`0.75f` on laser death), URP `ChromaticAberration` pulse, damage vignette, floating popup (no `ĐIỂM` text) |

*(Plus `Bridge/LevelLoreReader.cs` & `Builder/RoomAnchorPoint.cs` from earlier on `feat/seamless-classic`, updated in Stage 1.)*

### 3.2. Modified Runtime Scripts — 13 Modified Files (+ `LevelLoreReader.cs` & `RoomAnchorPoint.cs`)

| File Path (under `Scripts/`) | Stage 1 + Polish Modifications |
| :--- | :--- |
| `Audio/AudioManager.cs` | 5-bus mixer (`_bgmSourceA`, `_bgmSourceB`, `_ambienceSource`, `_sfxSource`, `_heartbeatSource`), `1.2s` tension crossfade, random pipe hiss, UI/Radio/View/Flashlight SFX helpers, `<15s` heartbeat |
| `Bridge/GameLaunchContext.cs` | Added `LoadIntent`, `LoadingInfo`, `PendingLoadIntent`, `PendingLoadingInfo`, `IsTransitionServiceActive`, `PrepareLoading(...)` |
| `Bridge/LevelLoreReader.cs` | Added `RadioIntro` field parsed from level JSON |
| `Bridge/GameplayController.cs` | Composition root wired to `PlayerRigController`, `GameplayFeedbackMediator`, `GameFeelController`, `FacilityLightingPreset`, `RadioCommsView`, `ToastView`; **Laser hit triggers instant death** (`_hudView.ShowLaserDeathOverlay(...)` + `_session.Pause()` + `[R]` quick retry) in App layer while keeping Core penalty tests intact; `OnShapeChanged` updates `RefreshLockMatchVisuals` + toast; `0` `GameObject.Find("PlayerCapsule")` |
| `Builder/RoomAnchorPoint.cs` | Seam #3 optional `[SerializeField]` anchors: `_clueBoardAnchor`, `_shapeRailAnchor`, `_emergencyBeaconAnchor`, `_extraPropSockets` (`NamedPropSocket`) |
| `Builder/LevelSceneBuilder.cs` | Added `_emergencyBeaconPrefab`, `_matMatchedEmerald`, `ShapeHolderSpacing = 0.62f`, `RefreshLockMatchVisuals(RoomLevel, Material)`, anchor-first placement with legacy fallbacks |
| `Input/UnityInputAdapter.cs` | Added `_playerCapsuleTransform` setter & cleaned rig binding without fragile string lookup |
| `UI/UiElementFactory.cs` | Added `CreateHorizontalGradientSprite()`, `CreateGlassCard(...)`, `ApplyGlassChrome(...)`, `CreateTacticalMenuButton(...)`, `CreateKeycapBadge(...)`; restyled sliders (`#06B6D4`) & toggles (`#EA7E12`) |
| `UI/HudView.cs` | Added `_titleFont`, `_bodyFont`, `_monoFont`, `_radioCommsView`, `_toastView`, `_clueInspectOverlay`; glassmorphism HUD (**0 Score UI**, **0 HighScore UI**, **0 unaccented strings**), `ShowLaserDeathOverlay(...)`, `IsDeathOrGameOverVisible` |
| `UI/MainMenuController.cs` | Dying Light Vertical Spine Rail (`BLACKSITE-09` + page chevron), floating `CreateTacticalMenuButton` rows, glass `2×5` `LevelSelectPanel` (`[1:1:1]` badge) & `SettingsPanel`, removed `BackgroundVignette` slab & `HighScore` UI, wired `_titleFont`/`_bodyFont`/`_monoFont` & `MenuPortalTransition` |
| `Views/AtmView.cs` | Implements `IInteractableView`; fixes `ScreenPanel` black-wall scale bug (`_defaultPanelScale` cached in `Awake()` before `HideImmediate()`); adds `_matchBeaconLight` + `SetMatchState(bool, Material, Material)` shifting beacon to Emerald `#10B981` |
| `Views/ClueBoardView.cs` | Implements `IInteractableView` (`CanOpenModal = true`, `_entityId = "CLUE_BOARD"`) |
| `Views/DoorView.cs` | Implements `IDoorPresentation` (Seam #2); 2-leaf horizontal blast door (`±0.95m`), status bar/light, 3D audio, locked shake, and legacy vertical slide fallback |
| `Views/DroneView.cs` | Added `ScanSpotLight`, `SpatialAudioEmitter` (`_fanLoopClip`), `OnStateChanged` event |
| `Views/LaserView.cs` | Added `SpatialAudioEmitter` (`_beamHumLoopClip`, `_beamToggleClip`), `OnBeamStateChanged` event |

### 3.3. Editor Builder, Level JSONs & Imported Assets

| Category | Exact Paths | Details |
| :--- | :--- | :--- |
| **Editor Builder** | `Assets/_Project/Scripts/Editor/BlacksiteStage1BuilderWindow.cs` | Menu: `Tools -> EscapeRoom -> Build Blacksite Stage 1 (LV01 + LV07)` (8-step pipeline + audit, `SetLayerRecursively(root, 0)` on `MenuBackdrop_Prefab`, `Room_01`, `Room_07`) |
| **Upgraded JSONs** | `src/EscapeRoom.Data/Levels/level_01.json`, `level_07.json` (+ mirrored in `StreamingAssets/Levels/`) | `LV01` (`12×12m`, `120s`, `Room_01`, `PlayerSpawn.Y = 0.05`); `LV07` (`18×18m`, `180s`, `Room_07`, `PlayerSpawn.Y = 0.05`, 24 `BlockedCells`, 2 Lasers, 4 Locks) |
| **Blacksite Art** | `Assets/_Project/Art/Blacksite/{Warehouse,Keypad,IndustrialProps,Flashlight,Terminal,ControlPanel}/` | Includes `Terminal/source/Terminal_01.fbx` (+ `Mat_Terminal_01.mat`), `ControlPanel/Control Panel.fbx` (+ `Mat_ControlPanel.mat`), `Warehouse/`, `Keypad/`, `IndustrialProps/`, `Flashlight/` (`0` `.cs` files) |
| **Blacksite Audio** | `Assets/_Project/Audio/Blacksite/` (`21` clips: `10` `.wav` + `11` `.mp3`) | Preserves 5 existing clips in `Assets/_Project/Audio/` |
| **Vietnamese Fonts** | `Assets/_Project/Fonts/` (`BeVietnamPro-Regular.ttf`, `BeVietnamPro-SemiBold.ttf`, `ChakraPetch-Bold.ttf`, `JetBrainsMono.ttf`) | Step 1 bakes 4 SDF assets into `Assets/_Project/Fonts/Generated/`; Step 7 wires `ChakraPetch-Bold SDF`, `BeVietnamPro-SemiBold SDF`, `JetBrainsMono SDF` onto `MainMenuController` & `HudView` |

---

## 4. Do-Not-Break Prefab, Scene & Extension Seam Contracts

### 4.1. Stage 3 Extension Seams & App-Layer Overrides

1. **`IInteractableView` & `IInteractableModal` (`Scripts/Interaction/`):**
   - `AtmView` (`CanOpenModal = false`) and `ClueBoardView` (`CanOpenModal = true`) implement `IInteractableView`; `ClueInspectOverlay` implements `IInteractableModal`.
2. **`IDoorPresentation` (`Scripts/Views/DoorView.cs`):**
   - Exposes `IsUnlocked`, `OnDoorMotionStarted`, `SetUnlocked(bool, bool immediate)`, `PlayLockedShake()`. Supports 2-leaf horizontal slide (`±0.95m`) + legacy vertical slide fallback.
3. **`RoomAnchorPoint` Named Sockets (`Scripts/Builder/RoomAnchorPoint.cs`):**
   - Required for Airlock Streaming: `_entryAnchor` (**MUST sit at `(entryX, 0, 0)` on South doorway threshold**), `_exitAnchor`, `_backEntryDoor` (mandatory for `LV02..LV10`).
   - Optional sockets: `_clueBoardAnchor`, `_shapeRailAnchor`, `_emergencyBeaconAnchor`, `_extraPropSockets`.
4. **`GameplayFeedbackMediator` (`Scripts/Bridge/GameplayFeedbackMediator.cs`):**
   - Implements `IHudObserver` + `IAudioObserver`; broadcasts App-layer events cleanly.
5. **`PlayerRigController` Option 1A (`Scripts/Player/PlayerRigController.cs`):**
   - `PlayerRig_Prefab` sits on **Layer `8` (`Player`)** while **all room floors/walls/props sit on Layer `0` (`Default`)** (`ThirdPersonController.GroundLayers = 1`, `AvoidObstacles.CollisionFilter = 1`) — critical so `PlayerArmature` starts grounded on `Y=0` without floating T-pose!
   - Defaults to **`PlayerViewMode.FirstPerson`** (`75°` FOV, `1.62m` eye height, `ShadowCastingMode.ShadowsOnly`, flashlight ON); `[V]` toggles `FirstPerson` ↔ `ThirdPerson` (`65°` FOV, `2.95m` distance, shoulder `(0.55, 0.32, 0)`), `[F]` toggles `FlashlightRoot`.
6. **App-Layer Gameplay Presentation Overrides (Core Untouched):**
   - **Hidden Score UI:** `MainMenuController`, `HudView`, `LoadingScreenOverlay`, and `GameFeelController` hide all Score / HighScore / `ĐIỂM` displays from the player while `GameSession` + `ScoreCalculator` continue functioning unchanged in `EscapeRoom.Core` (preserving `44/44` unit tests).
   - **Laser Instant-Death Presentation:** `GameplayController` samples `RuleEngine.CanTriggerLaserPenalty` rising edge (`canLaserBefore && !canLaserAfter`) to trigger `GameFeelController.TriggerLaserDeathFeedback()`, pause `GameSession`, and show `HudView.ShowLaserDeathOverlay` (`[R]` retry / Menu), while `EscapeRoom.Core`'s penalty API remains 100% intact for Core tests.

### 4.2. Exact `6.0m` `1:1:1` SciFi Warehouse Math & Child Names

Every `SciFi Warehouse Kit` tile/wall must stay at `scale = (1, 1, 1)` on **Layer `0` (`Default`)**. Wall prefabs have pivot at `Z = 0`, span local `Z ∈ [0, +6]`, height `Y ∈ [0, 9]`, and **inward face along local `+X`**.

For a room spanning `X ∈ [0, W]`, `Z ∈ [0, H]` (`W = 6*tilesW`, `H = 6*tilesH`):
- **West (`X = 0`):** `pos = (0, 0, 6*k)`, `rot = (0, 0, 0)` (inward `+X`)
- **North (`Z = H`):** `pos = (6*k, 0, H)`, `rot = (0, 90, 0)` (inward `-Z`)
- **East (`X = W`):** `pos = (W, 0, 6*k + 6)`, `rot = (0, 180, 0)` (note **`+6`**! inward `-X`)
- **South (`Z = 0`):** `pos = (6*k + 6, 0, 0)`, `rot = (0, -90, 0)` (note **`+6`**! inward `+Z`)
- **North Wall `Exit Sign`:** `rot = (0, 90, 0)` at `Y = 3.85f`, `Z = H - 0.18f` (reads horizontally inward above `ShapeRail`).

**Required Prefab Child Names & Facing:**
- `CipherLock_Prefab`: `Chassis` (`Terminal_01.fbx`, `1.65m` grounded at `Y=0`, `+Z` facing, **forced Opaque `Mat_Terminal_01.mat`** overriding FBX transparent URP material), `ColorBeacon` (`Y=1.72m`, procedural beacon pulse + chassis mechanical punch on `[E]` in `AtmView`), `ScreenPanel` (`localScale = 0.001f`, `rot=(0,180,0)` -> `+Z`, cached `_defaultPanelScale` in `AtmView.Awake()`), `ScreenText`, `LockBeaconLight` (`SpotLight` wired to `AtmView._matchBeaconLight`).
- `Door_Prefab`: `DoorLeaf_L`, `DoorLeaf_R` (`1.86m` × `2.40m`), `StatusBar` & `StatusLight` (`-Z` facing inward).
- `ClueBoard_Prefab`: `Frame`, `BackingPanel`, `HighlightIndicator`, `ClueCanvas` (`rot=(0,180,0)` -> `+Z`; `ClueBoardAnchor` on West wall rotates `(0,90,0)` -> `+X` inward).
- `Keycard_Prefab`: `PedestalBase`, `PedestalCap`, `CardMesh` (`KeyCardVisual`), `CardSpotLight`.
- `LaserBeam_Prefab`: `Pylon_L` (`X=-2.68`), `Pylon_R` (`X=+2.68`), `BeamVisual` (`Beam_0..3` outside pylons).
- `Drone_Prefab`: `VisualRoot` -> `DroneHull`, `Eye`, `ScanSpotLight`.
- `ShapeHolder_Prefab`: `Cube` (`0.28m`), `Sphere` (`0.28m`), `Cylinder` (`(0.28,0.16,0.28)`), `Capsule` (`(0.24,0.18,0.24)`), spaced `0.62m` at `ShapeRailAnchor` (`H - 0.38f`) in front of `ShapeRailBar` (`H - 0.20f`).
- `EmergencyBeacon_Prefab`: `BaseHousing`, `Bulb`, `Rotor` -> `BeaconLight` (offset left of door at `(doorX - 1.45f, 3.25f, H - 0.24f)`).
- `MenuBackdrop_Prefab`: 24m hallway + `PortalChamber` (`Z=24..28.5m`) with `Mat_Portal_Glow` and `"PortalBurstLight"` (`intensity = 0 -> 55`) wired to `MainMenuController._portalBurstLight`.

### 4.3. Audio & Transition Contracts

- **5-Bus `AudioManager` (`DontDestroyOnLoad`):** `_bgmSourceA` & `_bgmSourceB` (`1.2s` tension crossfade), `_ambienceSource` (`0.55x` scale + `25–45s` pipe hiss), `_sfxSource` (`9` Core `AudioEventType` + UI/Radio/Rig SFX), `_heartbeatSource` (`< 15s` timer urgency).
- **`MenuPortalTransition` → `SceneTransitionService` + `LoadingScreenOverlay`:** Plays CRT collapse + dolly zoom + blast door flash before async loading `Scene_Gameplay`, running `PrepareInitialLevelCoroutine`, and fading out cleanly into `BeginPreparedSession()`.

---

## 5. 10-Level Migration Status Table (`LV01..LV10`)

| LevelId | LevelName | Map Generation | Grid Size | RoomPrefabName | TimeLimit | Devices (`ATM/Key/Laser/Drone`) | Data == StreamingAssets |
| :---: | :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| **`LV01`** | Phân Khu A1 - Khu Buồng Giam | **Stage 1 Blacksite (6m)** | `12×12` | `Room_01` | `120s` | `3 / 0 / 0 / 0` | Byte-identical (`2,484 B`) |
| `LV02` | Chương 2 - Buồng Khử Trùng | Legacy (`Modular_SciFi`) | `6×6` | `Room_02` | `80s` | `3 / 0 / 0 / 0` | Byte-identical (`2,371 B`) |
| `LV03` | Chương 3 - Phòng Máy Chủ | Legacy (`Modular_SciFi`) | `6×6` | `Room_03` | `75s` | `4 / 0 / 0 / 0` | Byte-identical (`2,785 B`) |
| `LV04` | Chương 4 - Kho Mẫu Vật | Legacy (`Modular_SciFi`) | `9×6` | `Room_04` | `90s` | `3 / 1 / 0 / 0` | Byte-identical (`2,529 B`) |
| `LV05` | Chương 5 - Phòng Mạch Điện | Legacy (`Modular_SciFi`) | `9×6` | `Room_05` | `95s` | `3 / 0 / 0 / 0` | Byte-identical (`2,291 B`) |
| `LV06` | Chương 6 - Khoang Ngủ | Legacy (`Modular_SciFi`) | `9×6` | `Room_06` | `110s` | `4 / 1 / 0 / 0` | Byte-identical (`3,029 B`) |
| **`LV07`** | Phân Khu D1 - Hành Lang Cách Ly Laser | **Stage 1 Blacksite (6m)** | `18×18` | `Room_07` | `180s` | `4 / 0 / 2 / 0` | Byte-identical (`4,526 B`) |
| `LV08` | Chương 8 - Trạm An Ninh | Legacy (`Modular_SciFi`) | `9×9` | `Room_08` | `115s` | `4 / 0 / 0 / 1` | Byte-identical (`3,621 B`) |
| `LV09` | Chương 9 - Kho Lưu Trữ Ký Ức | Legacy (`Modular_SciFi`) | `9×9` | `Room_09` | `125s` | `4 / 1 / 0 / 1` | Byte-identical (`4,055 B`) |
| `LV10` | Chương 10 - Lõi MNEMOS | Legacy (`Modular_SciFi`) | `9×9` | `Room_10` | `150s` | `5 / 2 / 2 / 2` | Byte-identical (`5,633 B`) |

---

## 6. Critical Gotchas for TV2's AI

1. **`sync-to-unity.ps1` SSOT Rule:** `sync-to-unity.ps1` (lines 20–21) overwrites `Assets/StreamingAssets/Levels/*.json` from `src/EscapeRoom.Data/Levels/*.json`. **NEVER edit only `StreamingAssets/Levels/`**!
2. **Do NOT Rename `LV10` IDs:** `tests/EscapeRoom.Core.Tests/DataPersistenceAndExceptionsTests.cs` (`:36-85`) hardcodes `LV10`, `"KEY_01"`, `"KEY_02"`, `"ATM_GREEN"`, `"ATM_CYAN"`, `"DRONE_CHASE"`. Keep these exact IDs when migrating `LV10` in Stage 2.
3. **Walkable Drone Waypoints:** `PuzzleHintSolverTests.cs` (`:108-117`) loads ALL 10 JSONs and asserts every Drone `Waypoint` maps to a walkable `GridCoord`, and `OptimalStepCount > 0`.
4. **Layer `0` (`Default`) Grounding & `PlayerSpawn.Y = 0.05`:** `ThirdPersonController.GroundLayers = 1` (Layer `0` only) and `PlayerRig_Prefab` is on Layer `8` (`Player`). Any new Stage 2 room prefab (`Room_02..06, 08..10`) MUST call `SetLayerRecursively(root, 0)` so floors stay on Layer `0` and `PlayerArmature` grounds cleanly on frame 1 (no floating T-pose!).
5. **Never Use `??` / `?.` on `UnityEngine.Object`:** Unity overrides `==`/`!=` for destroyed/unassigned serialized objects; C# `??`/`?.` bypasses that check (`0` occurrences allowed in `Assets/_Project/Scripts/`).
6. **Rebuild After Code Updates in Unity Editor:** Open `src/EscapeRoom.App` in Unity `6000.3.29f1` → `Ctrl + R` → `Tools -> EscapeRoom -> Build Blacksite Stage 1 (LV01 + LV07)` → click **`BUILD BLACKSITE STAGE 1`** to regenerate `Mat_Lock_Emerald`, `Mat_Terminal_01`, `Mat_ControlPanel`, `CipherLock_Prefab` (`Terminal_01.fbx`), `PlayerRig_Prefab`, `MenuBackdrop_Prefab` (`PortalChamber`), `Room_01`, `Room_07`, and scene font/component wiring.

---

## 7. Open Handoff Queue

1. **Immediate (User Unity Re-Build & Playtest):** Re-run `Tools -> EscapeRoom -> Build Blacksite Stage 1 (LV01 + LV07)` in Unity `6000.3.29f1` and playtest `Scene_MainMenu` → `LV01` & `LV07` (verify Dying Light Vertical Spine menu + Portal cutscene, `Terminal_01` lock + Emerald match, grounded TPS/FPS `[V]` + `[F]` flashlight, Laser instant-death `[R]` retry, dark `{ESC}` lighting).
2. **Stage 2 (Map Migration — TV2 / Shared):** Migrate remaining 8 sectors (`LV02..LV06, LV08..LV10`) to `6.0m` `1:1:1` `SciFi Warehouse Kit` shells (`Room_02..06, 08..10`) on Layer `0`, with `EntryAnchor` at `(entryX, 0, 0)` and `BackEntryDoor` sealing on entry.
3. **Stage 3 (Gameplay Overhaul):** Plug new interactive modals (`IInteractableModal`) and HUD mechanics into `GameplayFeedbackMediator` without breaking `EscapeRoom.Core` or Stage 1/2 prefabs.
4. **Final Submission Prep:** Merge UML Class Diagram (`≥20` classes) + `≥4` dynamic diagrams in `docs/`, execute `≥15` cross-playtest cases, clean-room Windows `.exe` build, and 3–5 min demo video.
