# TV1 → TV2 AI Technical Handoff Log (`BLACKSITE-09` — Final Release: Stage 2 + Stage 3A/3B + Academic LaTeX Report)

> **Purpose:** Single authoritative technical handoff for **TV2 & TV2's AI assistant** detailing every architectural invariant, file ownership boundary, Stage 1 (`LV01` + `LV07`), Stage 2 (`LV01..LV10` Full 10-Sector Migration), and **Stage 3A / 3B + Final Release (`release/blacksite09-final`)** implementation details, extension seam contracts, and critical gotchas.

---

## 1. Invariant Header (Non-Negotiable System Guardrails)

| Invariant | Verified Value / Rule |
| :--- | :--- |
| **Git Branch / Base Commit** | `release/blacksite09-final` (commit `664e8a1` + latest handoff commit; evolved from `feat/seamless-classic`) |
| **Unity Engine & Pipeline** | Unity `6000.3.29f1` (`96d2fe17529c`), URP `17.3.0` (`com.unity.render-pipelines.universal`) Forward+ |
| **Core Packages** | Cinemachine `3.1.7` (`Unity.Cinemachine`), InputSystem `1.20.1`, Newtonsoft.Json `3.2.2`, AI Navigation `2.0.16`, uGUI `2.0.0` |
| **Pure Core Isolation** | `0` `using UnityEngine;` directives anywhere in `src/EscapeRoom.Core/` (`netstandard2.1`) |
| **Automated Test Suite** | `dotnet vstest EscapeRoom.Core.Tests.dll` → **44/44 PASS** (`0 Failed, 0 Skipped`, `76 ms`) |
| **Unity Roslyn Compile Check** | `csc.dll` (Unity `6000.3.29f1`): `RT=49` Runtime `_Project` scripts & `ED=5` Editor scripts (`54` total in `Assets/_Project/Scripts/`) → **EXIT=0, 0 errors**, `ORPHAN_METAS=0` |
| **Stage 2 Level Validator** | `validate_stage2_levels.py` → **10/10 PASS** (byte-identical, 6m grid multiples, `PlayerSpawn.Y=0.05`, 100% walkable & BFS-reachable, Drone clearance, `LV10` Core test IDs intact) |
| **Build Scene Count** | Exactly **2 scenes** in `ProjectSettings/EditorBuildSettings.asset`: `Assets/_Project/Scenes/Scene_MainMenu.unity` (0) & `Assets/_Project/Scenes/Scene_Gameplay.unity` (1) |
| **Level Count & Sync** | `10` JSON levels (`LV01..LV10`), **all 10 migrated to 6m `1:1:1` Blacksite Warehouse**, byte-identical between `src/EscapeRoom.Data/Levels/` and `src/EscapeRoom.App/Assets/StreamingAssets/Levels/` |
| **Static Code Guardrails** | `0` `using Cinemachine;`, `0` `CinemachineVirtualCamera`, `0` `FindObjectOfType`, `0` `enableWordWrapping`, `0` `GameObject.Find("PlayerCapsule")`, `0` `_toastView.ShowToast` in `GameplayController.cs`, `0` `LeanTween.cancel(gameObject)` in `MenuButtonHoverFx.cs`, `0` `CreateSpiralNoteSurface` outside `HudView.BuildJournalOverlay`, `0` forbidden glyphs (`◆`/`▾`/`✕`) in `Scripts/UI/`, `0` `UI.Outline` code in `Scripts/UI/`, `0` `??` on `UnityEngine.Object` across all `Assets/_Project/Scripts/**/*.cs` |

---

## 2. TV1 ↔ TV2 File Ownership & Merge-Safety Matrix

To avoid `.scene`, `.prefab`, `.meta`, and Core contract merge conflicts while iterating toward Stage 2/3 and final submission:

| Scope / Path | Owner | Stage 1 + Polish Status | Merge-Safety Rule for TV2's AI |
| :--- | :---: | :--- | :--- |
| `src/EscapeRoom.Core/**` | Shared (TV1/TV2 Core) | **0 changes** | Do **not** add `UnityEngine` refs or break `IAtmDevice`, `IRoomGrid`, `IInputProvider`, `IHudObserver`, `IAudioObserver`, `IScoringStrategy`. |
| `src/EscapeRoom.Data/*.cs` | TV2 | **0 changes** | Untouched (`JsonLevelLoader`, `JsonSaveManager`, `HighScoreBoard`, Exceptions). |
| `tests/EscapeRoom.Core.Tests/**` | TV1 + TV2 | **0 changes** (`44/44 PASS`) | Never rename `LV10` entity IDs or create unreachable Drone waypoints (see Section 6). |
| `src/EscapeRoom.Data/Levels/level_01..10.json` | Stage 2 Complete (Shared) | **All 10 Upgraded** (`12×12`, `18×12`, `18×18`, `PlayerSpawn.Y = 0.05`, 10/10 validator PASS) | Always edit in `src/EscapeRoom.Data/Levels/` and mirror byte-for-byte to `StreamingAssets/Levels/` (or run `sync-to-unity.ps1`). |
| `Assets/Starter Assets/**` | Upstream Package | **0 changes** | Never mutate upstream files; `PlayerRig_Prefab` unpacks a copy into `Assets/_Project/Prefabs/`. |
| `ProjectSettings/EditorBuildSettings.asset` | Shared | **2 scenes preserved** | Keep ONLY `Scene_MainMenu.unity` and `Scene_Gameplay.unity`. *(Note: `com.unity.dt.app-ui` entry added by Unity editor on open.)* |
| `Assets/_Project/Scripts/**` | App Presentation | **54 total `.cs`** (`49` Runtime + `5` Editor, incl. Stage 3A/3B) | Extension seams (`IInteractableView`, `IInteractableModal`, `IDoorPresentation`, `GameplayFeedbackMediator`, `PlayerRigController`, `RoomAnchorPoint`) are locked contracts. |
| `Assets/_Project/Art/Blacksite/**`, `Audio/Blacksite/**`, `Fonts/**` | Stage 1/2 Assets | **Imported** (`0` `.cs` files) | Includes `Warehouse/` (with URP Transparent `Windows.mat` patch), `Keypad/`, `IndustrialProps/`, `Flashlight/`, `Terminal/` (`Terminal_01.fbx`), `ControlPanel/` (`Control Panel.fbx`). |
| `Assets/_Project/Prefabs/Rooms/Room_01..10.prefab` | Stage 2 Complete | **10/10 Unique Sectors Wired** | Generated/updated by `BlacksiteStage2BuilderWindow` (which invokes Stage 1 foundation for `Room_01`/`Room_07` + builds unique `Room_02..06, 08..10` and upserts all 10 into `LevelSceneBuilder._customRoomPrefabs`). |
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
| **Vietnamese Fonts** | `Assets/_Project/Fonts/` (`IBMPlexSans-Regular.ttf`, `ChakraPetch-Bold.ttf`, `JetBrainsMono.ttf`) | Step 1 bakes SDF assets into `Assets/_Project/Fonts/Generated/` and places `IBMPlexSans-Regular SDF` first in `TMP Settings` `m_fallbackFontAssets` (removing legacy `BeVietnamPro-Regular SDF`). |

### 3.4. Stage 2 Full 10-Sector Migration, Anti-Regression & Gameplay Polish

1. **Full 10-Sector Editor Builder (`Assets/_Project/Scripts/Editor/BlacksiteStage2BuilderWindow.cs`):**
   - Menu: `Tools -> EscapeRoom -> Build Blacksite Stage 2 (All 10 Sectors)` (main button `BUILD BLACKSITE STAGE 2 (ALL 10 SECTORS)` + 5 step buttons + Play Mode guard).
   - **Step 1:** Invokes Stage 1 foundation (`BlacksiteStage1BuilderWindow`) for URP/Fonts, material upgrades, gameplay prefabs, `PlayerRig_Prefab`, `MenuBackdrop_Prefab`, `Room_01`, `Room_07`, and scene/audio wiring.
   - **Step 2:** Patches `Warehouse/Art/Materials/Windows.mat` to URP/Lit Transparent (`_Surface=1, _SrcBlend=5, _DstBlend=10, _ZWrite=0, _Cull=0, renderQueue=3000`) and generates emissive accent materials (`Mat_Conduit_LinkedGreen`, `Mat_Skylight_*`, `Mat_ServerStrip_Blue`, `Mat_ServerCore_Dark`).
   - **Step 3:** Builds 8 distinct `6.0m` `1:1:1` Warehouse rooms (`Room_02` Glass Decon Vestibule, `Room_03` Server Monolith Ring, `Room_04` Twin-Wing Specimen Vault, `Room_05` Horizontal Transformer Hall w/ linked conduit, `Room_06` L-Shaped Cryo Sanctuary, `Room_08` Panoramic Glass Watchtower Ring, `Room_09` 90°-Rotated Horizontal Archive Stacks, `Room_10` Cruciform MNEMOS Reactor Cathedral w/ `4.20m` 5-slot `ShapeRailBar`), all on Layer `0`, `<= 13` realtime lights, solid `BackEntryDoor` w/ colliders, upright `Exit Sign`, and fitted `BoxCollider` on `Prop_Desk_*`.
   - **Step 4 & 5:** Upserts all `Room_01..Room_10` into `LevelSceneBuilder._customRoomPrefabs` in `Scene_Gameplay.unity` and runs Full 10-Sector Audit (`[STAGE 2 AUDIT PASS]`).
2. **Stage 1 Anti-Regression & UI/Editor Fixes (8 files):**
   - `MainMenuController.cs`: Replaced Level Select `CreateSpiralNoteSurface` + fixed preview text with `CyberInsetBox` + `ScrollRect` + `RectMask2D` + `ContentSizeFitter`; replaced `◆`/`▾` with `>`; removed `LV01||LV07` `"[3D MỚI]"` tag.
   - `LoadingScreenOverlay.cs`: Added `SetFonts`/`ApplyFonts` + scrollable `CyberInsetBox` lore container so long lore never clips over progress bar.
   - `HudView.cs`: Resized `MissionCrtCard` (`420×188px`), added `[Shift] Chạy` objective hint, wrapped Journal sidebar & `ClueAnalysisNote` in `ScrollRect` + `RectMask2D` + `ContentSizeFitter`, removed dead `_toastView.BuildIntoParent(...)`.
   - `RadioCommsView.cs`: Added active-hierarchy wait + `OnEnable`/`OnDisable` queue pause/resume when modals hide `_hudRoot`, added `RectMask2D` to `feedBox`.
   - `ClueInspectOverlay.cs`: Cached header/hint/close TMP references so `ApplyFontsToTexts()` updates every label after `Awake()`.
   - `EscapeRoomLevelEditorWindow.cs` & `RoomShellGeneratorWindow.cs`: Eliminated all `UnityEngine.Object` `??` usages.
   - `BlacksiteStage1BuilderWindow.cs`: Patched `Windows.mat` transparent URP, stripped colliders on `WalkieTalkie_Prefab`, added fitted `BoxCollider` on `Prop_Desk_Medium`, added collider-less `FloorHazardStrip` on `LaserBeam_Prefab`, put `IBMPlexSans-Regular SDF` first in `TMP Settings` fallbacks, cleared `Room_07` Bay 2 prop space around `ATM_RED (11.52, 9.0)`.
3. **Gameplay, Views, Bridge & Builder Polish (11 files):**
   - `AtmView.cs`: Live current shapes of all `AffectedSlotIndices` rendered directly on WorldSpace `ScreenPanel`.
   - `LaserView.cs`: `SyncCycle(...)` 0.65s pre-activation amber pylon telegraph + audio cue + runtime material cleanup in `OnDestroy()`.
   - `DroneView.cs`: URP `_BaseColor` sync on eye material + `SetAudioSilenced(bool)` for preloaded next-room drones.
   - `WalkieTalkiePickupView.cs` & `CompanionTargetPingVfx.cs`: Cached runtime materials (`_SURFACE_TYPE_TRANSPARENT` + `Transparent` override tag on ping VFX) and proper cleanup in `OnDestroy()`.
   - `RoomAnchorPoint.cs`, `LevelSceneBuilder.cs`, `FacilityLightingPreset.cs`: Instant `__BackEntrySealCollider` on back-door close, delayed `0.45s` previous-room teardown, preloaded room shape/ATM init & drone muting, `FitLaserVisualSpan()`, boosted `FinalExitChamber` daylight, runtime material disposal, and 5 distinct dark `{ESC}` sector lighting tiers (`SectorA_Lv01To02` .. `SectorE_Lv09To10`).
   - `CompanionDirector.cs`, `GameLaunchContext.cs`, `GameplayController.cs`: Split `_sectorFlags` vs `_campaignFlags` (`[R]` retry never mutes K.A.I), multi-slot linked-lock awareness, `[Shift]` sprint & chapter quips, `OnShapeChanged` per-frame dedup, keycard-unlock VFX/K.A.I confirmation, `LaserView.SyncCycle` wiring, `+1.15f` Airlock threshold, `[Esc]`/`[Tab]` responsiveness during transitions, deferred `LV10` Victory overlay until `Player.z >= ExitAnchor.z + 1.2f` inside `FinalExitChamber`, Level Select exit chamber enabled, per-slot radio persistence, 1.5s `[H]` cooldown, and K.A.I laser-death quips.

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

## 5. 10-Level Migration Status Table (`LV01..LV10` — 10/10 Stage 2 Complete)

| LevelId | LevelName | Map Architecture (`6m` `1:1:1` Warehouse) | Grid Size | RoomPrefabName | TimeLimit | Devices (`ATM/Key/Laser/Drone`) | Data == StreamingAssets |
| :---: | :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| **`LV01`** | Phân Khu A1 - Khu Buồng Giam | **Stage 1/2** — Open Containment Cell | `12×12` | `Room_01` | `120s` | `3 / 0 / 0 / 0` | Byte-identical (`3,007 B`) |
| **`LV02`** | Phân Khu A2 - Buồng Khử Trùng | **Stage 2** — Glass Decon Vestibule | `12×12` | `Room_02` | `110s` | `3 / 0 / 0 / 0` | Byte-identical (`3,522 B`) |
| **`LV03`** | Phân Khu B1 - Phòng Máy Chủ | **Stage 2** — Server Monolith 360° Ring | `12×12` | `Room_03` | `105s` | `4 / 0 / 0 / 0` | Byte-identical (`4,499 B`) |
| **`LV04`** | Phân Khu B2 - Kho Mẫu Vật | **Stage 2** — Twin-Wing Specimen Vault | `18×12` | `Room_04` | `130s` | `3 / 1 / 0 / 0` | Byte-identical (`4,251 B`) |
| **`LV05`** | Phân Khu C1 - Phòng Mạch Điện | **Stage 2** — Horizontal Transformer Hall | `18×12` | `Room_05` | `135s` | `3 / 0 / 0 / 0` | Byte-identical (`3,827 B`) |
| **`LV06`** | Phân Khu C2 - Khoang Ngủ Đông | **Stage 2** — L-Shaped Cryo Sanctuary | `18×12` | `Room_06` | `155s` | `4 / 1 / 0 / 0` | Byte-identical (`4,772 B`) |
| **`LV07`** | Phân Khu D1 - Hành Lang Cách Ly Laser | **Stage 1/2** — S-Corridor Laser Quarantine (`ATM_RED` cleared) | `18×18` | `Room_07` | `180s` | `4 / 0 / 2 / 0` | Byte-identical (`5,696 B`) |
| **`LV08`** | Phân Khu D2 - Trạm An Ninh | **Stage 2** — Panoramic Glass Watchtower Ring | `18×18` | `Room_08` | `170s` | `4 / 0 / 0 / 1` | Byte-identical (`6,002 B`) |
| **`LV09`** | Phân Khu E1 - Kho Lưu Trữ Ký Ức | **Stage 2** — Horizontal Archive Stacks (90° rotated) | `18×18` | `Room_09` | `200s` | `4 / 1 / 0 / 1` | Byte-identical (`6,215 B`) |
| **`LV10`** | Phân Khu E2 - Lõi MNEMOS | **Stage 2** — Cruciform Reactor Cathedral (`4.20m` 5-slot rail) | `18×18` | `Room_10` | `240s` | `5 / 2 / 2 / 2` | Byte-identical (`9,059 B`) |

---

## 6. Critical Gotchas for TV2's AI

1. **`sync-to-unity.ps1` SSOT Rule:** `sync-to-unity.ps1` (lines 20–21) overwrites `Assets/StreamingAssets/Levels/*.json` from `src/EscapeRoom.Data/Levels/*.json`. **NEVER edit only `StreamingAssets/Levels/`**!
2. **Do NOT Rename `LV10` IDs:** `tests/EscapeRoom.Core.Tests/DataPersistenceAndExceptionsTests.cs` (`:36-85`) hardcodes `LV10`, `"KEY_01"`, `"KEY_02"`, `"ATM_GREEN"`, `"ATM_CYAN"`, `"DRONE_CHASE"`. Keep these exact IDs when migrating `LV10` in Stage 2.
3. **Walkable Drone Waypoints:** `PuzzleHintSolverTests.cs` (`:108-117`) loads ALL 10 JSONs and asserts every Drone `Waypoint` maps to a walkable `GridCoord`, and `OptimalStepCount > 0`.
4. **Layer `0` (`Default`) Grounding & `PlayerSpawn.Y = 0.05`:** `ThirdPersonController.GroundLayers = 1` (Layer `0` only) and `PlayerRig_Prefab` is on Layer `8` (`Player`). Any new Stage 2 room prefab (`Room_02..06, 08..10`) MUST call `SetLayerRecursively(root, 0)` so floors stay on Layer `0` and `PlayerArmature` grounds cleanly on frame 1 (no floating T-pose!).
5. **Never Use `??` / `?.` on `UnityEngine.Object`:** Unity overrides `==`/`!=` for destroyed/unassigned serialized objects; C# `??`/`?.` bypasses that check (`0` occurrences allowed in `Assets/_Project/Scripts/`).
6. **Rebuild After Code Updates in Unity Editor:** Open `src/EscapeRoom.App` in Unity `6000.3.29f1` → `Ctrl + R` → `Tools -> EscapeRoom -> Build Blacksite Stage 2 (All 10 Sectors)` → click **`BUILD BLACKSITE STAGE 2 (ALL 10 SECTORS)`** to run the full 5-step pipeline (Stage 1 foundation, URP Transparent `Windows.mat` & accent materials, all 10 unique `Room_01..Room_10` prefabs, `Scene_Gameplay.unity` wiring, and `[STAGE 2 AUDIT PASS]`).

---

## 7. Open Handoff Queue

1. **Immediate (User Unity Stage 2 Build & 10-Sector Playtest):** Open `src/EscapeRoom.App` in Unity `6000.3.29f1` → `Ctrl + R` → `Tools -> EscapeRoom -> Build Blacksite Stage 2 (All 10 Sectors)` → click **`BUILD BLACKSITE STAGE 2 (ALL 10 SECTORS)`**, confirm `[STAGE 2 AUDIT PASS]` in Console, and playtest `Scene_MainMenu` → continuous `LV01..LV10` walkthrough (verify glass visibility on `Room_02/04/06/08/09/10`, Laser telegraph & instant death, live ATM screen shapes, K.A.I radio persistence & retry, Drone patrol/chase, and `LV10` `FinalExitChamber` Victory walk).
2. **Stage 3 (Optional Gameplay Modals & Polish):** Plug any new interactive modals (`IInteractableModal`) and HUD mechanics into `GameplayFeedbackMediator` without breaking `EscapeRoom.Core` or Stage 1/2 prefabs.
3. **Final Submission Prep:** Merge UML Class Diagram (`≥20` classes) + `≥4` dynamic diagrams in `docs/`, execute `≥15` cross-playtest cases, clean-room Windows `.exe` build, and 3–5 min demo video.

---

## 8. Stage 3A, Stage 3B & Final Release Delta (`release/blacksite09-final`)

- **Release Branch & Commits:** `release/blacksite09-final` (commit `664e8a1` + latest handoff commit).
- **Latest Verified Metrics:** Roslyn `RT=49 / ED=5 EXIT=0`, `dotnet vstest` `44/44 PASS` (`76 ms`), `ORPHAN_METAS=0`, `0` changes to `EscapeRoom.Core` or `EscapeRoom.Data` C# logic.

### 8.1. Stage 3A — Hologram Hack, Walkie-Phone `[J]`, Unlimited Multi-Slot Saves, Sci-Fi SFX & Packaged Lore

- **New Runtime Scripts & Audio Assets:**
  - `Bridge/SaveSlotRegistry.cs` (wraps `JsonSaveManager`, unlimited custom-named save slots + `autosave` + `.meta.json` + graceful `SaveCorruptedException` handling).
  - `UI/SaveSlotMenuModal.cs` (reusable in both Main Menu `LoadOnly` and Pause Menu `SaveAndLoad` with custom name `TMP_InputField`, `[GHI ĐÈ]`, 2-step `[XÓA]` confirm, `[FILE HỎNG]` recovery).
  - `UI/ComputerHologramModal.cs` (implements `IInteractableModal`; Sci-Fi cyan hologram boot animation using `unscaledDeltaTime`, 1.3s K.A.I. decrypt sequence, 2-column file browser).
  - `UI/WalkiePhoneOverlay.cs` (replaces paper Journal `[J]` with bottom slide-up tactical handset: `DỮ LIỆU ĐÃ HACK`, `HƯỚNG DẪN`, `NHẬT KÝ K.A.I.`).
  - `Views/HackableComputerView.cs` (implements `IInteractableView`; Amber → Emerald LED/light, `ScreenFocusAnchor` for smooth `PlayerRigController.EnterCameraFocus` zoom).
  - 5 new Sci-Fi `.wav` clips in `Assets/_Project/Audio/SciFiUi/`: `sfx_hologram_open.wav`, `sfx_hologram_close.wav`, `sfx_hack_decrypt_loop.wav`, `sfx_hack_success.wav`, `sfx_phone_toggle.wav`.
- **World & Room Polish (`Room_01..Room_10`):**
  - `HackableComputer_Prefab.prefab` (`scifi_computer.fbx` scaled `1.53×`, `-Z` screen front, overhead 3D Amber `!` `ExclamationMarker`, no 3D milky quad) mounted on real desks/consoles across all 10 rooms (`Room_01..Room_10`), replacing wall `ClueBoard_Prefab`.
  - `WalkieTalkie_Prefab` (`1.35×` scale + overhead Amber `!`) placed on the Room 1 industrial `Barrel` along the East/right wall under `Spot_DeskRadio`.
  - `[H]` hints and lock guidance are gated until the current room's computer is hacked (`HintWithoutHack`, `UnreadAtLock`).
  - Top-right `ToastView` K.A.I. HUD feed wired across 8 gameplay result/status events + centered `CrosshairPromptPill`.
- **Packaged Editable Lore Catalog:**
  - `GAME_LORE_AND_DIALOGUE.json` ↔ `Assets/StreamingAssets/Config/game_text_vn.json` (SHA-256 synced, UTF-8 no BOM) holds editable `WalkiePhoneGuide`, `RoomIntroLine`, and per-room `TerminalFiles[]`, exposed via `GameTextCatalog.cs` (`TerminalFileEntry`, `GetWalkiePhoneGuide()`, `GetLevelTerminalFiles(levelId)`, `GetLevelRoomIntro(levelId, fallback)`).
- **Drone Balance & Visual Fix:**
  - Halved all Drone `AlertRadius` values in `level_08..10.json` (mirrored to `StreamingAssets/Levels/` and `GAME_LORE_AND_DIALOGUE.json`): `LV08` `3.8 → 1.9m`, `LV09` `4.4 → 2.2m`, `LV10` `1.9m / 2.2m` (`CatchRadius` unchanged at `1.2m`).
  - Drone radar rings pinned flat to floor at `worldY = _floorY + 0.04f`.
- **Hand-Edited Prefab Safeguard:**
  - `PreserveExistingRoomPrefabs = true` is enabled by default in both `BlacksiteStage1BuilderWindow.cs` and `BlacksiteStage2BuilderWindow.cs` so hand-edited `Room_01..Room_10.prefab` files are never accidentally overwritten!

### 8.2. Stage 3B — `MNEMOS // ADMIN OVERRIDE` (`[F1]` / `[F2]` / `[F3]`)

- `Bridge/AdminModeService.cs` & `UI/AdminConsoleOverlay.cs`: `[F1]` toggles the Admin Dev Console (5 command groups: Teleport `LV01..10`, Solve/Keycards/Unlock Data, GodMode/FreezeTimer/AddTime, Swap Drone AI & Scoring Strategy live, NoClip/Speed/Capture/Reload Lore), `[ADMIN OVERRIDE]` badge, and `Live Telemetry` panel.
- `[F2]` toggles NoClip free-fly & Speed multipliers (`1× / 1.8× / 2.8×`) in `PlayerRigController.cs`.
- `[F3]` toggles Capture Hide HUD in `HudView.cs`.
- Settings toggle exposed in `MainMenuController.cs`.
- Zero changes to `EscapeRoom.Core`, `EscapeRoom.Data`, or `Room_01..Room_10.prefab`.

### 8.3. Lighting Polish & Final Academic LaTeX Report

- **Lighting Fix:** Updated `FacilityLightingPreset.cs` to `AmbientMode.Trilight` + shadowless fill (`0.28`) + capped `Exp2` fog (`<= 0.0095`), tuned `Vol_Gameplay_Base`, and softened Forward+ SSAO in `PC_Renderer.asset`.
- **Final Academic LaTeX Report:** Added self-contained `docs/latex_report/BAO_CAO_MI4090_BLACKSITE09.tex` and 24-page compiled `docs/latex_report/BAO_CAO_MI4090_BLACKSITE09.pdf` (TikZ Package Diagram, 3-level Functional Decomposition Tree, 2-part Master UML Class Diagram covering 28 classes/interfaces and all 6 UML relations, State/Sequence diagrams, 10-sector matrix, and 12-slide presentation outline).
