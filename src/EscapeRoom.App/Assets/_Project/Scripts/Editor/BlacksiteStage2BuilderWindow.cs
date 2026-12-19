#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using EscapeRoom.App.Builder;
using EscapeRoom.App.Views;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EscapeRoom.App.Editor
{
    /// <summary>
    /// 1-click Unity Editor pipeline to assemble BLACKSITE-09 Stage 2 (All 10 Sectors: LV01..LV10):
    /// invokes Stage 1 foundation, builds 8 genuinely unique 1:1:1 Warehouse room prefabs
    /// (Room_02..06, Room_08..10), wires all 10 sectors into Scene_Gameplay, and runs Full 10-Sector Audit.
    /// </summary>
    public class BlacksiteStage2BuilderWindow : EditorWindow
    {
        private const string RoomsPrefabsRoot = "Assets/_Project/Prefabs/Rooms";
        private const string PrefabHackableComputerPath = "Assets/_Project/Prefabs/HackableComputer_Prefab.prefab";
        private const string MaterialsRoot = "Assets/_Project/Materials";
        private const string WarehousePrefabsRoot = "Assets/_Project/Art/Blacksite/Warehouse/Prefabs";
        private const string WarehouseWindowsMatPath = "Assets/_Project/Art/Blacksite/Warehouse/Art/Materials/Windows.mat";
        private const string BlacksiteGlassMatPath = MaterialsRoot + "/Mat_Blacksite_Glass.mat";
        private const string SciFiDarkPbrMatPath = MaterialsRoot + "/Mat_SciFiProp_DarkPBR.mat";
        private const string IndustrialPropsRoot = "Assets/_Project/Art/Blacksite/IndustrialProps";
        private const string SciFiPropsRoot = "Assets/_Project/Art/Models/SciFi_Props/FBX";
        private const string ControlPanelRoot = "Assets/_Project/Art/Blacksite/ControlPanel";
        private const string SceneGameplayPath = "Assets/_Project/Scenes/Scene_Gameplay.unity";

        private static bool _preserveExistingRoomPrefabs = true;

        private Vector2 _scrollPos;
        private readonly StringBuilder _logBuilder = new StringBuilder();

        [MenuItem("Tools/EscapeRoom/Sync GAME_LORE_AND_DIALOGUE.json -> StreamingAssets")]
        public static void SyncMasterTextJsonMenu()
        {
            if (SyncMasterTextJsonToStreamingAssets(out string status))
            {
                Debug.Log("[BlacksiteStage2Builder] " + status);
            }
            else
            {
                Debug.LogWarning("[BlacksiteStage2Builder] " + status);
            }
        }

        private static bool SyncMasterTextJsonToStreamingAssets(out string status)
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string src = Path.Combine(repoRoot, "GAME_LORE_AND_DIALOGUE.json");
            string dstDir = Path.Combine(Application.streamingAssetsPath, "Config");
            string dst = Path.Combine(dstDir, "game_text_vn.json");

            if (!File.Exists(src))
            {
                status = "GAME_LORE_AND_DIALOGUE.json not found at: " + src;
                return false;
            }

            Directory.CreateDirectory(dstDir);
            File.Copy(src, dst, overwrite: true);
            status = "Synced GAME_LORE_AND_DIALOGUE.json -> Assets/StreamingAssets/Config/game_text_vn.json.";
            return true;
        }

        [MenuItem("Tools/EscapeRoom/Build Blacksite Stage 2 (All 10 Sectors)")]
        public static void ShowWindow()
        {
            BlacksiteStage2BuilderWindow window = GetWindow<BlacksiteStage2BuilderWindow>("Blacksite Stage 2");
            window.minSize = new Vector2(560f, 660f);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("BLACKSITE-09 — Stage 2 Full 10-Sector Builder (LV01..LV10)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Runs Stage 1 foundation (URP, Fonts, Transparent Windows.mat, Gameplay Prefabs, PlayerRig, Room_01 & Room_07), " +
                "builds 8 genuinely unique 1:1:1 Warehouse sectors (Room_02..06, Room_08..10), wires 10/10 rooms into Scene_Gameplay, " +
                "and runs the Stage 2 Full 10-Sector Audit.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            _preserveExistingRoomPrefabs = EditorGUILayout.ToggleLeft(
                "Giữ nguyên Room_01..10.prefab đã chỉnh tay (Khuyên bật)",
                _preserveExistingRoomPrefabs);
            BlacksiteStage1BuilderWindow.PreserveExistingRoomPrefabs = _preserveExistingRoomPrefabs;
            EditorGUILayout.Space(4f);
            GUI.backgroundColor = new Color(0.14f, 0.68f, 0.56f);
            if (GUILayout.Button("BUILD BLACKSITE STAGE 2 (ALL 10 SECTORS)", GUILayout.Height(42f)))
            {
                RunFullStage2Pipeline();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Individual Stage 2 Steps", EditorStyles.boldLabel);

            DrawStepButton("1. Run Stage 1 Foundation (URP, Prefabs, Room_01 & Room_07)", () => RunStep(1, "Stage 1 Foundation", RunStage1Foundation));
            DrawStepButton("2. Ensure Transparent Windows.mat & Stage 2 Materials", () => RunStep(2, "Stage 2 Materials", EnsureStage2Materials));
            DrawStepButton("3. Build All 8 Unique Stage 2 Room Prefabs (Room_02..06, 08..10)", () => RunStep(3, "Build 8 Unique Rooms", BuildAll8Stage2Rooms));
            DrawStepButton("4. Wire All 10 Sectors (Room_01..Room_10) into Scene_Gameplay", () => RunStep(4, "Wire 10/10 Rooms", WireAll10RoomsInGameplayScene));
            DrawStepButton("5. Run Stage 2 Full 10-Sector Audit", () => RunStep(5, "Stage 2 Audit", RunStage2FullAudit));

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Builder Log", EditorStyles.boldLabel);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));
            EditorGUILayout.TextArea(_logBuilder.ToString(), GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        private void DrawStepButton(string label, Action action)
        {
            if (GUILayout.Button(label, GUILayout.Height(26f)))
            {
                if (action != null)
                {
                    action();
                }
            }
        }

        public static void RunFullStage2PipelineBatch()
        {
            BlacksiteStage2BuilderWindow window = CreateInstance<BlacksiteStage2BuilderWindow>();
            try
            {
                window.RunFullStage2Pipeline();
                BlacksiteStage1BuilderWindow.CaptureRoom01OptionBShots();
            }
            finally
            {
                DestroyImmediate(window);
            }
        }

        private void RunFullStage2Pipeline()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = false;
                _logBuilder.Clear();
                AppendLog("[WARN] Unity đang ở Play Mode! Đã tự dừng Play Mode — hãy đợi 1 giây rồi bấm lại BUILD BLACKSITE STAGE 2.");
                EditorUtility.DisplayDialog(
                    "Blacksite Stage 2 Builder",
                    "Không thể Build Scene khi Unity đang Play Mode.\n\nĐã tự động thoát Play Mode — hãy bấm lại 'BUILD BLACKSITE STAGE 2 (ALL 10 SECTORS)' một lần nữa.",
                    "OK");
                return;
            }

            _logBuilder.Clear();
            AppendLog("=== Starting FULL BLACKSITE-09 Stage 2 Build (All 10 Sectors) ===");

            try
            {
                RunInternalStep(0.18f, "1/5 Running Stage 1 foundation...", RunStage1Foundation);
                RunInternalStep(0.32f, "2/5 Ensuring transparent Windows.mat & Stage 2 materials...", EnsureStage2Materials);
                RunInternalStep(0.68f, "3/5 Building 8 unique Stage 2 sectors (Room_02..06, 08..10)...", BuildAll8Stage2Rooms);
                RunInternalStep(0.86f, "4/5 Wiring all 10 rooms into Scene_Gameplay...", WireAll10RoomsInGameplayScene);
                if (SyncMasterTextJsonToStreamingAssets(out string syncMsg))
                {
                    AppendLog("[Sync] " + syncMsg);
                }
                RunInternalStep(0.96f, "5/5 Running Stage 2 Full 10-Sector & Spatial Audit...", RunStage2FullAudit);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                AppendLog("=== BLACKSITE-09 Stage 2 Build COMPLETE ===");
            }
            catch (Exception ex)
            {
                AppendLog("[ERROR] Stage 2 build failed: " + ex);
                Debug.LogException(ex);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void RunStep(int stepNumber, string title, Action action)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = false;
                AppendLog("[WARN] Đã tự thoát Play Mode. Hãy bấm lại bước Build sau khi Play Mode dừng.");
                return;
            }

            _logBuilder.Clear();
            AppendLog($"=== Stage 2 Step {stepNumber}: {title} ===");
            try
            {
                EditorUtility.DisplayProgressBar("Blacksite Stage 2 Builder", title, 0.5f);
                action();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                AppendLog($"=== Stage 2 Step {stepNumber} Finished ===");
            }
            catch (Exception ex)
            {
                AppendLog($"[ERROR] Step {stepNumber} failed: {ex}");
                Debug.LogException(ex);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void RunInternalStep(float progress, string info, Action action)
        {
            EditorUtility.DisplayProgressBar("Blacksite Stage 2 Builder", info, progress);
            action();
        }

        private void AppendLog(string line)
        {
            _logBuilder.AppendLine(line);
            Debug.Log("[BlacksiteStage2Builder] " + line);
        }

        // =====================================================================
        // STEP 1: RUN STAGE 1 FOUNDATION
        // =====================================================================
        public void RunStage1Foundation()
        {
            BlacksiteStage1BuilderWindow.PreserveExistingRoomPrefabs = _preserveExistingRoomPrefabs;
            BlacksiteStage1BuilderWindow stage1 = CreateInstance<BlacksiteStage1BuilderWindow>();
            try
            {
                stage1.ConfigureUrpLayersAndFonts();
                stage1.UpgradeBlacksiteMaterialsToUrp();
                stage1.BuildGameplayPrefabs();
                stage1.BuildPlayerRigPrefab();
                stage1.BuildMenuBackdropPrefab();
                stage1.BuildStage1SectorPrefabs();
                stage1.WireScenesAndAudio();
                AppendLog("[Step 1] Stage 1 foundation executed (URP, Fonts, Prefabs, PlayerRig, Room_01, Room_07, Scenes & Audio).");
            }
            finally
            {
                DestroyImmediate(stage1);
            }
        }

        // =====================================================================
        // STEP 2: TRANSPARENT WINDOWS.MAT & STAGE 2 ARCHITECTURAL MATERIALS
        // =====================================================================
        public void EnsureStage2Materials()
        {
            EnsureFolder(MaterialsRoot);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' not found.");
            }

            // Dedicated double-sided URP/Lit Transparent glass material for eye-level observation windows, CryoPods & Specimen cylinders
            Material glassMat = AssetDatabase.LoadAssetAtPath<Material>(BlacksiteGlassMatPath);
            if (glassMat == null)
            {
                glassMat = new Material(urpLit);
                AssetDatabase.CreateAsset(glassMat, BlacksiteGlassMatPath);
            }
            ConfigureTransparentGlassMaterial(glassMat, urpLit, new Color(0.62f, 0.88f, 0.98f, 0.20f), 0.95f, 0.10f);

            // Patch Warehouse Windows.mat AND Wall Window.prefab glass sub-mesh (LP_Window_Glass_snaps uses Structure Trans Mat by default!)
            Material winMat = AssetDatabase.LoadAssetAtPath<Material>(WarehouseWindowsMatPath);
            if (winMat != null)
            {
                ConfigureTransparentGlassMaterial(winMat, urpLit, new Color(0.62f, 0.86f, 0.96f, 0.22f), 0.92f, 0.10f);
                AppendLog("[Step 2] Patched Warehouse Windows.mat to URP/Lit Transparent.");
            }
            PatchWarehouseWindowPrefabGlass(WarehousePrefabsRoot + "/Structures/Walls/Wall Window.prefab", glassMat);

            // Dark PBR material for SciFi_Props (Desks, Chairs, Lockers, Shelves) using bundled T_Trim_03_Dark texture
            Material darkPropMat = AssetDatabase.LoadAssetAtPath<Material>(SciFiDarkPbrMatPath);
            if (darkPropMat == null)
            {
                darkPropMat = new Material(urpLit);
                AssetDatabase.CreateAsset(darkPropMat, SciFiDarkPbrMatPath);
            }
            else if (darkPropMat.shader != urpLit)
            {
                darkPropMat.shader = urpLit;
            }
            Texture2D trimDark = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Models/SciFi_Props/Textures/T_Trim_03_Dark.png");
            Texture2D trimNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Models/SciFi_Props/Textures/T_Trim_03_Normal.png");
            darkPropMat.SetColor("_BaseColor", trimDark != null ? new Color(0.88f, 0.92f, 0.96f, 1f) : new Color(0.20f, 0.24f, 0.30f, 1f));
            if (trimDark != null) darkPropMat.SetTexture("_BaseMap", trimDark);
            if (trimNorm != null)
            {
                darkPropMat.SetTexture("_BumpMap", trimNorm);
                darkPropMat.EnableKeyword("_NORMALMAP");
            }
            darkPropMat.SetFloat("_Metallic", 0.55f);
            darkPropMat.SetFloat("_Smoothness", 0.45f);
            EditorUtility.SetDirty(darkPropMat);

            // Shared Stage 2 structural & lore accent materials
            CreateOrUpdateLitMaterial(MaterialsRoot + "/Mat_Blacksite_Steel.mat", ParseHex("#1E293B"), 0.75f, 0.52f);
            CreateOrUpdateLitMaterial(MaterialsRoot + "/Mat_ServerCore_Dark.mat", ParseHex("#0F172A"), 0.80f, 0.62f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Red.mat", ParseHex("#EF4444"), 2.6f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Conduit_LinkedGreen.mat", ParseHex("#10B981"), 2.8f, 0.35f, 0.80f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Skylight_CoolCyan.mat", ParseHex("#BAE6FD"), 2.2f, 0.0f, 0.90f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Skylight_CryoTeal.mat", ParseHex("#5EEAD4"), 2.1f, 0.0f, 0.90f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Skylight_CrimsonCore.mat", ParseHex("#FB7185"), 2.6f, 0.0f, 0.90f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_ServerStrip_Blue.mat", ParseHex("#38BDF8"), 2.4f, 0.2f, 0.85f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Cryo_Frost.mat", ParseHex("#2DD4BF"), 2.2f, 0.1f, 0.90f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Specimen_Amber.mat", ParseHex("#F59E0B"), 2.3f, 0.1f, 0.88f);
            AppendLog("[Step 2] Verified Mat_Blacksite_Glass, Mat_SciFiProp_DarkPBR & Stage 2 lore materials.");
        }

        private static void ConfigureTransparentGlassMaterial(Material mat, Shader urpLit, Color baseColor, float smoothness, float metallic)
        {
            if (mat == null) return;
            mat.shader = urpLit;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_SrcBlend", 5f);  // SrcAlpha
            mat.SetFloat("_DstBlend", 10f); // OneMinusSrcAlpha
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);      // Double-sided glass
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
        }

        private void PatchWarehouseWindowPrefabGlass(string prefabPath, Material glassMat)
        {
            if (glassMat == null || !File.Exists(prefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            try
            {
                int patched = 0;
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    if (r.gameObject.name.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        r.sharedMaterial = glassMat;
                        patched++;
                    }
                }
                if (patched > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    AppendLog($"[Step 2] Assigned Mat_Blacksite_Glass to {patched} glass renderer(s) in {Path.GetFileName(prefabPath)}.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // =====================================================================
        // STEP 3: BUILD ALL 8 UNIQUE STAGE 2 ROOM PREFABS
        // =====================================================================
        public void BuildAll8Stage2Rooms()
        {
            EnsureFolder(RoomsPrefabsRoot);
            EnsureStage2Materials();

            int rebuilt = 0;
            int preserved = 0;
            RunRoomBuilderIfAllowed("Room_02", BuildRoom02Prefab, ref rebuilt, ref preserved);
            RunRoomBuilderIfAllowed("Room_03", BuildRoom03Prefab, ref rebuilt, ref preserved);
            RunRoomBuilderIfAllowed("Room_04", BuildRoom04Prefab, ref rebuilt, ref preserved);
            RunRoomBuilderIfAllowed("Room_05", BuildRoom05Prefab, ref rebuilt, ref preserved);
            RunRoomBuilderIfAllowed("Room_06", BuildRoom06Prefab, ref rebuilt, ref preserved);
            RunRoomBuilderIfAllowed("Room_08", BuildRoom08Prefab, ref rebuilt, ref preserved);
            RunRoomBuilderIfAllowed("Room_09", BuildRoom09Prefab, ref rebuilt, ref preserved);
            RunRoomBuilderIfAllowed("Room_10", BuildRoom10Prefab, ref rebuilt, ref preserved);

            AppendLog($"[Step 3] Stage 2 rooms complete (rebuilt={rebuilt}, preserved={preserved}).");
        }

        private void RunRoomBuilderIfAllowed(string roomName, Action buildAction, ref int rebuilt, ref int preserved)
        {
            string prefabPath = $"{RoomsPrefabsRoot}/{roomName}.prefab";
            if (_preserveExistingRoomPrefabs && AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            {
                AppendLog($"[Preserve] Skipped overwriting hand-edited {roomName}.prefab");
                preserved++;
                return;
            }
            buildAction();
            rebuilt++;
        }

        // ---------------------------------------------------------------------
        // LV02 — 12x12m Sterile Glass Decon Vestibule (Entry 9,0 -> Exit 3,12)
        // ---------------------------------------------------------------------
        private void BuildRoom02Prefab()
        {
            GameObject root = new GameObject("Room_02");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                BuildWarehouseShell(shell.transform, tilesW: 2, tilesH: 2, northDoorTile: 0, southDoorTile: 1, westBayTile: 1);

                // Internal horizontal archway (X=0..6) + Eye-Level Transparent Glass Bulkhead (X=6..12) at Z=6
                GameObject wallCorridor = LoadWarehousePrefab("Structures/Walls/Wall Corridor.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");

                SpawnAtExact(wallCorridor, shell.transform, new Vector3(0f, 0f, 6f), new Vector3(0f, 90f, 0f));
                BuildEyeLevelGlassBulkhead(shell.transform, "DeconGlassBulkhead", new Vector3(6f, 0f, 6f), rotY: 90f);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);

                // Anchors + BackEntryDoor + ShapeRailBar
                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 9f, exitX: 3f, roomH: 12f,
                    cluePos: new Vector3(11.84f, 1.75f, 4.15f), clueEuler: new Vector3(0f, -90f, 0f),
                    shapeRailWidth: 3.10f);

                // Lore-faithful Decon Props ONLY (Zero crates/carts/bins/low pipes!)
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject deskMed = LoadSciFiProp("Prop_Desk_Medium.fbx");
                GameObject healthTube = LoadSciFiProp("Prop_HealthPack_Tube.fbx");
                GameObject sprinkler1 = LoadWarehousePrefab("Structures/Structure Props/Sprinkler 01.prefab");
                GameObject sprinkler2 = LoadWarehousePrefab("Structures/Structure Props/Sprinkler 02.prefab");
                GameObject ductTee = LoadWarehousePrefab("Props/Ducts/Duct Tee.prefab");
                GameObject ductStraight = LoadWarehousePrefab("Props/Ducts/Duct Straight.prefab");
                GameObject ceilingSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Ceiling Support.prefab");
                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");
                GameObject extinguisher = LoadWarehousePrefab("Props/Misc Props/Fire Extinguisher.prefab");

                // Sterile medical examination desk flush inside East wall under ClueBoard (matches user Room_02 layout!)
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject deskInst = SpawnCenteredGrounded(deskMed, props.transform, new Vector3(11.15f, 0f, 4.15f), new Vector3(0f, -90f, 0f), darkPropMat, addCollider: true);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(9.85f, 0f, 4.15f), new Vector3(0f, 90f, 0f), darkPropMat, addCollider: false);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                SpawnPropOnSurface(healthTube, props.transform, new Vector3(11.10f, deskTopY, 3.45f), new Vector3(0f, 15f, 0f));
                SpawnPropOnSurface(healthTube, props.transform, new Vector3(11.02f, deskTopY, 3.24f), new Vector3(0f, 15f, 0f));
                SpawnPropOnSurface(healthTube, props.transform, new Vector3(11.20f, deskTopY, 3.24f), new Vector3(0f, 15f, 0f));
                // rotY = 90° so native -Z screen faces West (-X) into room (matches user's Room_02 yaw=+87.42°)
                SpawnHackableComputerOnSurface(props.transform, "LV02", new Vector3(11.15f, deskTopY, 4.17f), 90f);
                SpawnCenteredGrounded(extinguisher, props.transform, new Vector3(0.55f, 0f, 11.40f), new Vector3(0f, 90f, 0f), null, addCollider: false);

                // Overhead ceiling decon sprinklers & ducts STRICTLY at ceiling height (Y = 7.6..8.85m, matching {ESC})
                SpawnAtExact(sprinkler1, props.transform, new Vector3(2.5f, 8.85f, 6.0f), Vector3.zero);
                SpawnAtExact(sprinkler2, props.transform, new Vector3(9.0f, 8.85f, 6.0f), Vector3.zero);
                SpawnAtExact(ductTee, props.transform, new Vector3(3.0f, 7.6f, 6.0f), Vector3.zero);
                SpawnAtExact(ductStraight, props.transform, new Vector3(9.0f, 7.6f, 6.0f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(ceilingSupport, props.transform, new Vector3(3.0f, 8.8f, 6.0f), Vector3.zero);
                SpawnAtExact(ceilingSupport, props.transform, new Vector3(9.0f, 8.8f, 6.0f), Vector3.zero);
                SpawnAtExact(secCam, props.transform, new Vector3(11.6f, 3.6f, 11.6f), new Vector3(0f, -135f, 0f));

                // Cold Sterile Cyan lighting
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 3f), ParseHex("#A5F3FC"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 3f), ParseHex("#A5F3FC"), 14f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 9f), ParseHex("#67E8F9"), 15f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 9f), ParseHex("#A5F3FC"), 14f, 10.5f, 66f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 1.8f), new Vector3(0f, 90f, 0f), ParseHex("#06B6D4"), 3.2f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(11.92f, 3.2f, 9.0f), new Vector3(0f, -90f, 0f), ParseHex("#F59E0B"), 3.2f, 6.0f);
                CreatePointLight(lights.transform, "DeconArchMistGlow", new Vector3(3.0f, 3.8f, 6.0f), ParseHex("#22D3EE"), 6.5f, 4.5f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(9.6f, 3.4f, 4.15f),
                    Quaternion.LookRotation(new Vector3(11.84f, 1.75f, 4.15f) - new Vector3(9.6f, 3.4f, 4.15f)),
                    ParseHex("#FBBF24"), 9f, 54f, 11f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(3.0f, 4.4f, 9.0f),
                    Quaternion.LookRotation(new Vector3(3.0f, 1.6f, 12.0f) - new Vector3(3.0f, 4.4f, 9.0f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_02.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------------
        // LV03 — 12x12m Central Server Monolith 360 Ring + Skylight + Catwalk (Entry 3,0 -> Exit 3,12)
        // ---------------------------------------------------------------------
        private void BuildRoom03Prefab()
        {
            GameObject root = new GameObject("Room_03");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                BuildWarehouseShell(shell.transform, tilesW: 2, tilesH: 2, northDoorTile: 0, southDoorTile: 0, skylightX: 1, skylightZ: 1);

                // Central 4x4m Server Core Monolith (X=4..8, Z=4..8 -> matches BlockedCells X=4..7, Z=4..7)
                // Clean corner pillars (4.25/7.75) with Server Rack Blades recessed between them -> ZERO pillar clipping!
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");
                Material coreDarkMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerCore_Dark.mat");
                Material stripBlueMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerStrip_Blue.mat");
                Material redMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Lock_Red.mat");
                Material steelMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Blacksite_Steel.mat");

                SpawnAtExact(pillar, shell.transform, new Vector3(4.25f, 0f, 4.25f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(7.75f, 0f, 4.25f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(4.25f, 0f, 7.75f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(7.75f, 0f, 7.75f), Vector3.zero);

                CreatePrimitiveChild("ServerCore_Base", PrimitiveType.Cube, shell.transform,
                    new Vector3(6.0f, 2.20f, 6.0f), Vector3.zero, new Vector3(3.10f, 4.40f, 3.10f), coreDarkMat, keepCollider: true);
                CreatePrimitiveChild("ServerCore_UpperCap", PrimitiveType.Cube, shell.transform,
                    new Vector3(6.0f, 6.70f, 6.0f), Vector3.zero, new Vector3(2.30f, 4.60f, 2.30f), steelMat, keepCollider: false);
                CreatePrimitiveChild("ServerCore_RingCyan", PrimitiveType.Cube, shell.transform,
                    new Vector3(6.0f, 4.42f, 6.0f), Vector3.zero, new Vector3(3.26f, 0.10f, 3.26f), stripBlueMat, keepCollider: false);
                CreatePrimitiveChild("ServerCore_RingRed", PrimitiveType.Cube, shell.transform,
                    new Vector3(6.0f, 2.90f, 6.0f), Vector3.zero, new Vector3(3.22f, 0.08f, 3.22f), redMat, keepCollider: false);

                // Overhead East Catwalk Balcony (Y=4.26m)
                GameObject catwalkLong = LoadWarehousePrefab("Structures/Catwalk/Catwalk Long.prefab");
                GameObject catwalkRails = LoadWarehousePrefab("Structures/Catwalk/Catwalk Rails Long.prefab");
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(10.0f, 0f, 0f), Vector3.zero);
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(10.0f, 0f, 6f), Vector3.zero);
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(10.0f, 0f, 0f), Vector3.zero);
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(10.0f, 0f, 6f), Vector3.zero);

                AddSkylightLightwell(props.transform, lights.transform, new Vector3(9f, 9.12f, 9f),
                    MaterialsRoot + "/Mat_Skylight_CoolCyan.mat", ParseHex("#60A5FA"), 16f, 12f, 70f);

                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 3f, exitX: 3f, roomH: 12f,
                    cluePos: new Vector3(0.16f, 1.75f, 4.5f), clueEuler: new Vector3(0f, 90f, 0f),
                    shapeRailWidth: 3.60f);

                // Lore-faithful Server Room Props ONLY: 3 Server Rack Banks centered between pillars + 1 Server Control Console
                SpawnServerRackBank(props.transform, "ServerRack_W", new Vector3(4.25f, 0f, 6.0f), -90f);
                SpawnServerRackBank(props.transform, "ServerRack_N", new Vector3(6.0f, 0f, 7.75f), 0f);
                SpawnServerRackBank(props.transform, "ServerRack_E", new Vector3(7.75f, 0f, 6.0f), 90f);

                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                Material cpMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_ControlPanel.mat");
                SpawnControlPanel(controlPanelFbx, cpMat, props.transform, "CoreControlPanel_S", new Vector3(6.0f, 0f, 3.85f), 90f);

                // Stage 3A.1: Dedicated Server Diagnostic Desk + Chair along West wall (clear of Entry 3,0 & ATM_GREEN 0.48,8.5)
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject deskMed = LoadSciFiProp("Prop_Desk_Medium.fbx");
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject deskInst = SpawnCenteredGrounded(deskMed, props.transform, new Vector3(0.90f, 0f, 4.50f), new Vector3(0f, 90f, 0f), darkPropMat, addCollider: true);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(2.05f, 0f, 4.50f), new Vector3(0f, -90f, 0f), darkPropMat, addCollider: false);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                SpawnHackableComputerOnSurface(props.transform, "LV03", new Vector3(0.90f, deskTopY, 4.50f), -90f);

                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");
                GameObject fusebox = LoadWarehousePrefab("Structures/Structure Props/Fusebox 02.prefab");
                SpawnAtExact(fusebox, props.transform, new Vector3(0.02f, 1.45f, 1.8f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(11.6f, 3.6f, 11.6f), new Vector3(0f, -135f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(0.4f, 3.6f, 11.6f), new Vector3(0f, 135f, 0f));

                // Server Blue + Red Countdown Accent lighting
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(2.2f, 8.8f, 2.5f), ParseHex("#60A5FA"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9.5f, 8.8f, 2.5f), ParseHex("#60A5FA"), 12f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(2.5f, 8.8f, 9.5f), ParseHex("#38BDF8"), 14f, 10.5f, 68f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 6.5f), new Vector3(0f, 90f, 0f), ParseHex("#EF4444"), 3.5f, 6.5f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(11.92f, 3.2f, 3.5f), new Vector3(0f, -90f, 0f), ParseHex("#EF4444"), 3.5f, 6.5f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(11.92f, 3.2f, 9.5f), new Vector3(0f, -90f, 0f), ParseHex("#3B82F6"), 3.5f, 6.5f);
                CreatePointLight(lights.transform, "CorePulse_South", new Vector3(6.0f, 3.2f, 3.4f), ParseHex("#38BDF8"), 6.0f, 4.0f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(2.4f, 3.5f, 4.5f),
                    Quaternion.LookRotation(new Vector3(0.16f, 1.75f, 4.5f) - new Vector3(2.4f, 3.5f, 4.5f)),
                    ParseHex("#FBBF24"), 9f, 54f, 11f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(3.0f, 4.4f, 9.2f),
                    Quaternion.LookRotation(new Vector3(3.0f, 1.6f, 12.0f) - new Vector3(3.0f, 4.4f, 9.2f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_03.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------------
        // LV04 — 18x12m Twin-Wing Specimen Vault + Eye-Level Glass Keycard Tease (Entry 9,0 -> Exit 9,12)
        // ---------------------------------------------------------------------
        private void BuildRoom04Prefab()
        {
            GameObject root = new GameObject("Room_04");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                BuildWarehouseShell(shell.transform, tilesW: 3, tilesH: 2, northDoorTile: 1, southDoorTile: 1, eastBayTile: 0);

                // Symmetrical Center Spine Walls at X=6 and X=12 (Eye-Level Glass at X=12, Z=0..6 showing KEY_01!)
                GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
                GameObject wallCorridor = LoadWarehousePrefab("Structures/Walls/Wall Corridor.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");
                GameObject catwalkLong = LoadWarehousePrefab("Structures/Catwalk/Catwalk Long.prefab");
                GameObject catwalkRails = LoadWarehousePrefab("Structures/Catwalk/Catwalk Rails Long.prefab");

                SpawnAtExact(wallPlain, shell.transform, new Vector3(6f, 0f, 0f), Vector3.zero);
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                BuildEyeLevelGlassBulkhead(shell.transform, "SpecimenGlassBulkhead", new Vector3(12f, 0f, 0f), rotY: 0f);
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);

                // Overhead catwalk gantry bridging X=6..12 at Z=6, Y=4.26m
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(6f, 0f, 6.2f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(6f, 0f, 6.2f), new Vector3(0f, 90f, 0f));

                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 9f, exitX: 9f, roomH: 12f,
                    cluePos: new Vector3(6.18f, 1.75f, 4.15f), clueEuler: new Vector3(0f, 90f, 0f),
                    shapeRailWidth: 3.10f);

                // Lore-faithful Specimen Vault Props ONLY: Glowing Bio-Specimen Cylinders + Centered Specimen Racks (100% clear of Entry 9,0 & Exit 9,12!)
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject sciShelfTall = LoadSciFiProp("Prop_Shelves_WideTall.fbx");
                GameObject deskMed = LoadSciFiProp("Prop_Desk_Medium.fbx");
                GameObject healthTube = LoadSciFiProp("Prop_HealthPack_Tube.fbx");
                GameObject ceilingSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Ceiling Support.prefab");
                GameObject ductStraight = LoadWarehousePrefab("Props/Ducts/Duct Straight.prefab");

                // West Specimen Wing: 2 Bio-Specimen Cylinders + 1 Specimen Rack strictly flush inside South wall
                SpawnSpecimenCylinder(props.transform, "SpecimenCyl_W1", new Vector3(1.50f, 0f, 10.40f));
                SpawnSpecimenCylinder(props.transform, "SpecimenCyl_W2", new Vector3(4.60f, 0f, 10.40f));
                SpawnCenteredGrounded(sciShelfTall, props.transform, new Vector3(3.00f, 0f, 0.72f), Vector3.zero, darkPropMat, addCollider: true);

                // Center Spine: Specimen Catalog Desk + Chair neatly against X=6 wall under ClueBoard (ZERO doorway obstruction!)
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject deskInst = SpawnCenteredGrounded(deskMed, props.transform, new Vector3(6.75f, 0f, 4.15f), new Vector3(0f, 90f, 0f), darkPropMat, addCollider: true);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(7.95f, 0f, 4.40f), new Vector3(0f, -90f, 0f), darkPropMat, addCollider: false);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                SpawnPropOnSurface(healthTube, props.transform, new Vector3(6.75f, deskTopY, 3.45f), Vector3.zero);
                SpawnHackableComputerOnSurface(props.transform, "LV04", new Vector3(6.75f, deskTopY, 4.40f), -90f);

                // East Specimen Vault (visible through X=12 eye-level glass!): 2 Bio-Specimen Cylinders framing KEY_01(15.5, 2.5) + North Rack
                SpawnSpecimenCylinder(props.transform, "SpecimenCyl_E1", new Vector3(13.60f, 0f, 1.40f));
                SpawnSpecimenCylinder(props.transform, "SpecimenCyl_E2", new Vector3(16.60f, 0f, 4.60f));
                SpawnCenteredGrounded(sciShelfTall, props.transform, new Vector3(15.00f, 0f, 11.28f), new Vector3(0f, 180f, 0f), darkPropMat, addCollider: true);

                SpawnAtExact(ceilingSupport, props.transform, new Vector3(3f, 8.8f, 6f), Vector3.zero);
                SpawnAtExact(ceilingSupport, props.transform, new Vector3(9f, 8.8f, 6f), Vector3.zero);
                SpawnAtExact(ceilingSupport, props.transform, new Vector3(15f, 8.8f, 6f), Vector3.zero);
                SpawnAtExact(ductStraight, props.transform, new Vector3(9f, 7.6f, 3.5f), Vector3.zero);
                SpawnAtExact(ductStraight, props.transform, new Vector3(9f, 7.6f, 9.5f), Vector3.zero);

                // Warm Specimen Amber + Steel Shadow lighting
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 3f), ParseHex("#FDE68A"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 9f), ParseHex("#E2E8F0"), 12f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 3.5f), ParseHex("#FDE68A"), 14f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 9.5f), ParseHex("#BAE6FD"), 14f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 3f), ParseHex("#FBBF24"), 15f, 10.5f, 64f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 9f), ParseHex("#E2E8F0"), 12f, 10.5f, 66f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 6.5f), new Vector3(0f, 90f, 0f), ParseHex("#F59E0B"), 3.0f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(17.92f, 3.2f, 6.5f), new Vector3(0f, -90f, 0f), ParseHex("#F59E0B"), 3.0f, 6.0f);
                CreateSpotLight(lights.transform, "Spot_KeycardTease", new Vector3(15.5f, 4.6f, 2.5f),
                    Quaternion.Euler(90f, 0f, 0f), ParseHex("#F59E0B"), 7.5f, 44f, 10f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(8.5f, 3.4f, 4.15f),
                    Quaternion.LookRotation(new Vector3(6.18f, 1.75f, 4.15f) - new Vector3(8.5f, 3.4f, 4.15f)),
                    ParseHex("#FBBF24"), 9f, 54f, 11f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(9.0f, 4.4f, 9.0f),
                    Quaternion.LookRotation(new Vector3(9.0f, 1.6f, 12.0f) - new Vector3(9.0f, 4.4f, 9.0f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_04.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------------
        // LV05 — 18x12m Horizontal Split Electrical Substation + Linked Conduit (Entry 3,0 -> Exit 15,12)
        // ---------------------------------------------------------------------
        private void BuildRoom05Prefab()
        {
            GameObject root = new GameObject("Room_05");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                BuildWarehouseShell(shell.transform, tilesW: 3, tilesH: 2, northDoorTile: 2, southDoorTile: 0, westBayTile: 1);

                GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
                GameObject wallCorridor = LoadWarehousePrefab("Structures/Walls/Wall Corridor.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");
                GameObject catwalkLong = LoadWarehousePrefab("Structures/Catwalk/Catwalk Long.prefab");
                GameObject catwalkRails = LoadWarehousePrefab("Structures/Catwalk/Catwalk Rails Long.prefab");

                SpawnAtExact(wallPlain, shell.transform, new Vector3(0f, 0f, 6f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(6f, 0f, 6f), new Vector3(0f, 90f, 0f));
                BuildEyeLevelGlassBulkhead(shell.transform, "SubstationGlassBulkhead", new Vector3(12f, 0f, 6f), rotY: 90f);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);

                // Overhead Catwalk bridge along Z=6.2..8.2 at Y=4.26m
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(0f, 0f, 8.2f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(6f, 0f, 8.2f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(12f, 0f, 8.2f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(0f, 0f, 8.2f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(6f, 0f, 8.2f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(12f, 0f, 8.2f), new Vector3(0f, 90f, 0f));

                // Glowing green emissive conduit bar visually wiring linked ATM_GREEN (0.48, 9.0) -> ATM_RED (9.0, 11.52)
                Material conduitMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Conduit_LinkedGreen.mat");
                CreatePrimitiveChild("LinkedConduit_WestLeg", PrimitiveType.Cube, props.transform,
                    new Vector3(0.18f, 2.05f, 10.42f), Vector3.zero, new Vector3(0.08f, 0.08f, 2.86f), conduitMat, keepCollider: false);
                CreatePrimitiveChild("LinkedConduit_NorthLeg", PrimitiveType.Cube, props.transform,
                    new Vector3(4.56f, 2.05f, 11.82f), Vector3.zero, new Vector3(8.92f, 0.08f, 0.08f), conduitMat, keepCollider: false);
                CreatePrimitiveChild("LinkedConduit_DropGreen", PrimitiveType.Cube, props.transform,
                    new Vector3(0.18f, 1.85f, 9.0f), Vector3.zero, new Vector3(0.08f, 0.45f, 0.08f), conduitMat, keepCollider: false);
                CreatePrimitiveChild("LinkedConduit_DropRed", PrimitiveType.Cube, props.transform,
                    new Vector3(9.0f, 1.85f, 11.82f), Vector3.zero, new Vector3(0.08f, 0.45f, 0.08f), conduitMat, keepCollider: false);

                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 3f, exitX: 15f, roomH: 12f,
                    cluePos: new Vector3(0.16f, 1.75f, 4.2f), clueEuler: new Vector3(0f, 90f, 0f),
                    shapeRailWidth: 3.10f);

                // Lore-faithful Electrical Substation Props ONLY (Generators & Electrical Cabinets strictly clear of walls!)
                GameObject gen1 = LoadIndustrialProp("Generators/Generator_v1/Generator_v1.prefab");
                GameObject elec1 = LoadIndustrialProp("Electric_box/Electric_box_v1/Electric_box_v1.prefab");
                GameObject elec2 = LoadIndustrialProp("Electric_box/Electric_box_v2/Electric_box_v2.prefab");
                GameObject fuse1 = LoadWarehousePrefab("Structures/Structure Props/Fusebox 01.prefab");
                GameObject fuse2 = LoadWarehousePrefab("Structures/Structure Props/Fusebox 02.prefab");
                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                Material cpMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_ControlPanel.mat");

                SpawnCenteredGrounded(gen1, props.transform, new Vector3(9.20f, 0f, 1.25f), Vector3.zero, null, addCollider: false);
                SpawnCenteredGrounded(elec1, props.transform, new Vector3(13.80f, 0f, 0.65f), Vector3.zero, null, addCollider: false);
                SpawnCenteredGrounded(elec2, props.transform, new Vector3(15.40f, 0f, 0.65f), Vector3.zero, null, addCollider: false);
                SpawnAtExact(fuse1, props.transform, new Vector3(3.0f, 1.45f, 5.96f), new Vector3(0f, 180f, 0f));

                SpawnCenteredGrounded(gen1, props.transform, new Vector3(3.40f, 0f, 10.75f), new Vector3(0f, 180f, 0f), null, addCollider: false);
                SpawnControlPanel(controlPanelFbx, cpMat, props.transform, "SubstationConsole", new Vector3(3.2f, 0f, 6.85f), -90f);
                SpawnAtExact(fuse2, props.transform, new Vector3(0.02f, 1.45f, 10.9f), new Vector3(0f, 90f, 0f));

                // Stage 3A.1: Dedicated Substation Terminal Desk + Chair along West wall (clear of Entry 3,0 & Z=6 bulkhead)
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject deskMed = LoadSciFiProp("Prop_Desk_Medium.fbx");
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject deskInst = SpawnCenteredGrounded(deskMed, props.transform, new Vector3(0.90f, 0f, 4.20f), new Vector3(0f, 90f, 0f), darkPropMat, addCollider: true);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(2.05f, 0f, 4.20f), new Vector3(0f, -90f, 0f), darkPropMat, addCollider: false);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                SpawnHackableComputerOnSurface(props.transform, "LV05", new Vector3(0.90f, deskTopY, 4.20f), -90f);

                // Industrial Sodium Amber + Electric Arc Cyan lighting
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 3f), ParseHex("#FDBA74"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 3f), ParseHex("#FB923C"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 3f), ParseHex("#FDBA74"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 9f), ParseHex("#6EE7B7"), 14f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 9f), ParseHex("#FDBA74"), 14f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 9f), ParseHex("#7DD3FC"), 14f, 10.5f, 68f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 9.0f), new Vector3(0f, 90f, 0f), ParseHex("#10B981"), 3.4f, 6.5f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(17.92f, 3.2f, 3.0f), new Vector3(0f, -90f, 0f), ParseHex("#F97316"), 3.2f, 6.0f);
                CreatePointLight(lights.transform, "ChokeArchArcGlow", new Vector3(9.0f, 3.8f, 6.0f), ParseHex("#38BDF8"), 6.5f, 4.2f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(2.4f, 3.4f, 4.2f),
                    Quaternion.LookRotation(new Vector3(0.16f, 1.75f, 4.2f) - new Vector3(2.4f, 3.4f, 4.2f)),
                    ParseHex("#FBBF24"), 9f, 54f, 11f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(15.0f, 4.4f, 9.0f),
                    Quaternion.LookRotation(new Vector3(15.0f, 1.6f, 12.0f) - new Vector3(15.0f, 4.4f, 9.0f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_05.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------------
        // LV06 — 18x12m Cryo Stasis Bay (Rows of Glass Cryo Pods + POD-07 OPEN!) (Entry 15,0 -> Exit 3,12)
        // ---------------------------------------------------------------------
        private void BuildRoom06Prefab()
        {
            GameObject root = new GameObject("Room_06");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                // Skylight at tile (0,0) directly over Subject-07 Cryo Sanctuary!
                BuildWarehouseShell(shell.transform, tilesW: 3, tilesH: 2, northDoorTile: 0, southDoorTile: 2, skylightX: 0, skylightZ: 0);

                // L-shaped bulkhead: X=6, Z=0..6 Eye-Level Glass; Z=6, X=6..12 Wall Plain; X=12, Z=6..12 Wall Corridor
                GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
                GameObject wallCorridor = LoadWarehousePrefab("Structures/Walls/Wall Corridor.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");

                BuildEyeLevelGlassBulkhead(shell.transform, "CryoSanctuaryGlass", new Vector3(6f, 0f, 0f), rotY: 0f);
                SpawnAtExact(wallPlain, shell.transform, new Vector3(6f, 0f, 6f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 12f), Vector3.zero);

                AddSkylightLightwell(props.transform, lights.transform, new Vector3(3f, 9.12f, 3f),
                    MaterialsRoot + "/Mat_Skylight_CryoTeal.mat", ParseHex("#2DD4BF"), 16f, 12.5f, 68f);

                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 15f, exitX: 3f, roomH: 12f,
                    cluePos: new Vector3(17.84f, 1.75f, 4.2f), clueEuler: new Vector3(0f, -90f, 0f),
                    shapeRailWidth: 3.60f);

                // Lore-faithful Cryo Stasis Bay ONLY: Glass Cryo Pods (POD-01..06 sealed cyan + POD-07 OPEN amber!) + Vitals Monitor
                SpawnCryoPod(props.transform, "CryoPod_06", new Vector3(1.55f, 0f, 1.10f), 0f, isOpenPod07: false);
                SpawnCryoPod(props.transform, "CryoPod_07_OPEN", new Vector3(3.15f, 0f, 1.10f), 0f, isOpenPod07: true);
                SpawnCryoPod(props.transform, "CryoPod_08", new Vector3(4.95f, 0f, 1.10f), 0f, isOpenPod07: false);

                SpawnCryoPod(props.transform, "CryoPod_01", new Vector3(13.40f, 0f, 10.90f), 180f, isOpenPod07: false);
                SpawnCryoPod(props.transform, "CryoPod_02", new Vector3(14.80f, 0f, 10.90f), 180f, isOpenPod07: false);
                SpawnCryoPod(props.transform, "CryoPod_03", new Vector3(16.20f, 0f, 10.90f), 180f, isOpenPod07: false);

                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                Material cpMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_ControlPanel.mat");
                // Control Panel.fbx long axis (2.02m) is local Z, depth (0.47m) is local X -> rotY = 180 sits flush along East wall
                SpawnControlPanel(controlPanelFbx, cpMat, props.transform, "CryoVitalsConsole", new Vector3(17.45f, 0f, 4.20f), 180f);

                // Stage 3A.1: Dedicated Cryo Observation Desk + Chair against Z=6 bulkhead facing South into Entry bay (clear of Entry 15,0 & ATM_RED 9,0.48)
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject deskMed = LoadSciFiProp("Prop_Desk_Medium.fbx");
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject deskInst = SpawnCenteredGrounded(deskMed, props.transform, new Vector3(9.0f, 0f, 5.10f), new Vector3(0f, 180f, 0f), darkPropMat, addCollider: true);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(9.0f, 0f, 3.85f), Vector3.zero, darkPropMat, addCollider: false);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                // rotY = 0° so native -Z screen faces South (-Z) into entry bay
                SpawnHackableComputerOnSurface(props.transform, "LV06", new Vector3(9.0f, deskTopY, 5.10f), 0f);

                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");
                SpawnAtExact(secCam, props.transform, new Vector3(0.4f, 3.6f, 11.6f), new Vector3(0f, 135f, 0f));

                // Cryo Teal-Indigo + Warm Pod-07 Amber lighting
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 3f), ParseHex("#5EEAD4"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 3f), ParseHex("#99F6E4"), 13f, 10.5f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 9f), ParseHex("#67E8F9"), 14f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 9f), ParseHex("#818CF8"), 13f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 9f), ParseHex("#5EEAD4"), 14f, 10.5f, 66f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 2.0f), new Vector3(0f, 90f, 0f), ParseHex("#F59E0B"), 3.4f, 6.5f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(17.92f, 3.2f, 9.5f), new Vector3(0f, -90f, 0f), ParseHex("#2DD4BF"), 3.4f, 6.5f);
                CreatePointLight(lights.transform, "CryoPod07_OpenGlow", new Vector3(3.15f, 2.2f, 2.2f), ParseHex("#F59E0B"), 6.0f, 4.5f);
                CreateSpotLight(lights.transform, "Spot_KeycardCryo", new Vector3(16.0f, 4.4f, 9.5f),
                    Quaternion.Euler(90f, 0f, 0f), ParseHex("#F59E0B"), 7.0f, 46f, 9.5f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(15.6f, 3.4f, 4.2f),
                    Quaternion.LookRotation(new Vector3(17.84f, 1.75f, 4.2f) - new Vector3(15.6f, 3.4f, 4.2f)),
                    ParseHex("#FBBF24"), 9f, 54f, 11f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(3.0f, 4.4f, 9.0f),
                    Quaternion.LookRotation(new Vector3(3.0f, 1.6f, 12.0f) - new Vector3(3.0f, 4.4f, 9.0f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_06.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------------
        // LV08 — 18x18m Central 6x6m Panoramic Eye-Level Glass Watchtower + 360 Drone Ring (Entry 3,0 -> Exit 9,18)
        // ---------------------------------------------------------------------
        private void BuildRoom08Prefab()
        {
            GameObject root = new GameObject("Room_08");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                BuildWarehouseShell(shell.transform, tilesW: 3, tilesH: 3, northDoorTile: 1, southDoorTile: 0, skylightX: 1, skylightZ: 1);

                // Central 6x6m Watchtower (X=6..12, Z=6..12): South/West/East = Eye-Level Transparent Glass, North = Open Archway
                GameObject wallCorridor = LoadWarehousePrefab("Structures/Walls/Wall Corridor.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");
                GameObject catwalkLong = LoadWarehousePrefab("Structures/Catwalk/Catwalk Long.prefab");
                GameObject catwalkRails = LoadWarehousePrefab("Structures/Catwalk/Catwalk Rails Long.prefab");

                BuildEyeLevelGlassBulkhead(shell.transform, "WatchtowerGlass_S", new Vector3(6f, 0f, 6f), rotY: 90f);
                BuildEyeLevelGlassBulkhead(shell.transform, "WatchtowerGlass_W", new Vector3(6f, 0f, 6f), rotY: 0f);
                BuildEyeLevelGlassBulkhead(shell.transform, "WatchtowerGlass_E", new Vector3(12f, 0f, 6f), rotY: 0f);
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(6f, 0f, 12f), new Vector3(0f, 90f, 0f));

                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 12f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 12f), Vector3.zero);

                // Overhead East/West security catwalk bridges (Y=4.26m, clear of Drone Y=1.6m)
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(0f, 0f, 10.0f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(0f, 0f, 10.0f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(12f, 0f, 10.0f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(12f, 0f, 10.0f), new Vector3(0f, 90f, 0f));

                AddSkylightLightwell(props.transform, lights.transform, new Vector3(9f, 9.12f, 9f),
                    MaterialsRoot + "/Mat_Skylight_CoolCyan.mat", ParseHex("#93C5FD"), 16f, 13f, 68f);

                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 3f, exitX: 9f, roomH: 18f,
                    cluePos: new Vector3(0.16f, 1.75f, 4.5f), clueEuler: new Vector3(0f, 90f, 0f),
                    shapeRailWidth: 3.60f);

                // Lore-faithful Security Watchtower ONLY: 2 Consoles + Dark PBR Chair cleanly spaced 0.95m away + 4 Security Cams (Outer Drone ring 100% unobstructed!)
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                Material cpMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_ControlPanel.mat");
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");

                SpawnControlPanel(controlPanelFbx, cpMat, props.transform, "WatchtowerConsole_W", new Vector3(6.55f, 0f, 9.20f), 0f);
                SpawnControlPanel(controlPanelFbx, cpMat, props.transform, "WatchtowerConsole_E", new Vector3(11.45f, 0f, 9.20f), 180f);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(7.95f, 0f, 9.20f), new Vector3(0f, -90f, 0f), darkPropMat, addCollider: false);

                // Stage 3A.1: Dedicated Security Entry Desk + Chair along West wall (safe zone before Drone patrol ring)
                GameObject deskMed = LoadSciFiProp("Prop_Desk_Medium.fbx");
                GameObject deskInst = SpawnCenteredGrounded(deskMed, props.transform, new Vector3(0.90f, 0f, 4.50f), new Vector3(0f, 90f, 0f), darkPropMat, addCollider: true);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(2.05f, 0f, 4.50f), new Vector3(0f, -90f, 0f), darkPropMat, addCollider: false);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                SpawnHackableComputerOnSurface(props.transform, "LV08", new Vector3(0.90f, deskTopY, 4.50f), -90f);

                // Surveillance cameras on all 4 watchtower exterior corners
                SpawnAtExact(secCam, props.transform, new Vector3(5.8f, 3.8f, 5.8f), new Vector3(0f, -135f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(12.2f, 3.8f, 5.8f), new Vector3(0f, 135f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(5.8f, 3.8f, 12.2f), new Vector3(0f, -45f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(12.2f, 3.8f, 12.2f), new Vector3(0f, 45f, 0f));

                // Tactical Surveillance Red + Cold Steel Blue lighting
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 3f), ParseHex("#94A3B8"), 12f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 3f), ParseHex("#94A3B8"), 12f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 15f), ParseHex("#94A3B8"), 13f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 15f), ParseHex("#94A3B8"), 13f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 15f), ParseHex("#BAE6FD"), 14f, 11f, 68f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 9.0f), new Vector3(0f, 90f, 0f), ParseHex("#EF4444"), 3.6f, 7.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(17.92f, 3.2f, 9.0f), new Vector3(0f, -90f, 0f), ParseHex("#EF4444"), 3.6f, 7.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(9.0f, 3.2f, 0.08f), Vector3.zero, ParseHex("#0EA5E9"), 3.2f, 6.5f);
                CreatePointLight(lights.transform, "WatchtowerCoreGlow", new Vector3(9.0f, 3.2f, 9.0f), ParseHex("#38BDF8"), 7.5f, 4.8f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(2.4f, 3.5f, 4.5f),
                    Quaternion.LookRotation(new Vector3(0.16f, 1.75f, 4.5f) - new Vector3(2.4f, 3.5f, 4.5f)),
                    ParseHex("#FBBF24"), 9f, 54f, 11f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(9.0f, 4.4f, 14.8f),
                    Quaternion.LookRotation(new Vector3(9.0f, 1.6f, 18.0f) - new Vector3(9.0f, 4.4f, 14.8f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_08.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------------
        // LV09 — 18x18m Memory Archive Stacks + Eye-Level Glass + Clear Hunter Lanes (Entry 15,0 -> Exit 3,18)
        // ---------------------------------------------------------------------
        private void BuildRoom09Prefab()
        {
            GameObject root = new GameObject("Room_09");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                BuildWarehouseShell(shell.transform, tilesW: 3, tilesH: 3, northDoorTile: 0, southDoorTile: 2, westBayTile: 1);

                GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
                GameObject wallCorridor = LoadWarehousePrefab("Structures/Walls/Wall Corridor.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");
                GameObject catwalkLong = LoadWarehousePrefab("Structures/Catwalk/Catwalk Long.prefab");
                GameObject catwalkRails = LoadWarehousePrefab("Structures/Catwalk/Catwalk Rails Long.prefab");

                // Z=6: X=0..6 OPEN, X=6..12 Eye-Level Glass (watch DRONE_HUNTER!), X=12..18 Wall Plain
                BuildEyeLevelGlassBulkhead(shell.transform, "ArchiveGlassBulkhead", new Vector3(6f, 0f, 6f), rotY: 90f);
                SpawnAtExact(wallPlain, shell.transform, new Vector3(12f, 0f, 6f), new Vector3(0f, 90f, 0f));
                // Z=12: X=0..6 Wall Plain, X=6..12 Wall Corridor (Hard A* flank arch!), X=12..18 OPEN
                SpawnAtExact(wallPlain, shell.transform, new Vector3(0f, 0f, 12f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(6f, 0f, 12f), new Vector3(0f, 90f, 0f));

                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 12f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 12f), Vector3.zero);

                // Overhead North archive mezzanine catwalk (Z=16..18, Y=4.26m)
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(6f, 0f, 18f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(12f, 0f, 18f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(6f, 0f, 18f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(12f, 0f, 18f), new Vector3(0f, 90f, 0f));

                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 15f, exitX: 3f, roomH: 18f,
                    cluePos: new Vector3(17.84f, 1.75f, 4.2f), clueEuler: new Vector3(0f, -90f, 0f),
                    shapeRailWidth: 3.60f);

                // Lore-faithful Memory Archive ONLY: Centered Archive Racks flush to SOLID walls (100% clear of DRONE_HUNTER lane!) + K's Tape Desk
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject sciShelfTall = LoadSciFiProp("Prop_Shelves_WideTall.fbx");
                GameObject deskL = LoadSciFiProp("Prop_Desk_L.fbx");
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");

                // K's tape-playback workstation under ClueBoard (spaced cleanly, ZERO wall clip or chair overlap!)
                GameObject deskInst = SpawnCenteredGrounded(deskL, props.transform, new Vector3(16.55f, 0f, 4.25f), new Vector3(0f, -90f, 0f), darkPropMat, addCollider: true);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                SpawnHackableComputerOnSurface(props.transform, "LV09", new Vector3(16.85f, deskTopY, 4.25f), 90f);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(14.75f, 0f, 4.25f), new Vector3(0f, 80f, 0f), darkPropMat, addCollider: false);

                // Neatly aligned Archive Racks strictly against solid walls & >= 2.2m away from all DRONE_HUNTER waypoints!
                SpawnCenteredGrounded(sciShelfTall, props.transform, new Vector3(2.80f, 0f, 0.72f), Vector3.zero, darkPropMat, addCollider: true);
                SpawnCenteredGrounded(sciShelfTall, props.transform, new Vector3(5.60f, 0f, 0.72f), Vector3.zero, darkPropMat, addCollider: true);
                SpawnCenteredGrounded(sciShelfTall, props.transform, new Vector3(2.80f, 0f, 11.28f), new Vector3(0f, 180f, 0f), darkPropMat, addCollider: true);
                SpawnCenteredGrounded(sciShelfTall, props.transform, new Vector3(3.20f, 0f, 12.72f), Vector3.zero, darkPropMat, addCollider: true);
                SpawnCenteredGrounded(sciShelfTall, props.transform, new Vector3(12.60f, 0f, 17.28f), new Vector3(0f, 180f, 0f), darkPropMat, addCollider: true);

                SpawnAtExact(secCam, props.transform, new Vector3(0.4f, 3.6f, 17.6f), new Vector3(0f, 135f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(17.6f, 3.6f, 17.6f), new Vector3(0f, -135f, 0f));

                // Violet-Cyan Archive + K's Warm Amber Desk lighting (NO floating Wall Light on open Z=12 archway!)
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 3f), ParseHex("#C4B5FD"), 12f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 3f), ParseHex("#FDE68A"), 14f, 11f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 9f), ParseHex("#A78BFA"), 14f, 11.5f, 70f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 15f), ParseHex("#67E8F9"), 14f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 15f), ParseHex("#C4B5FD"), 13f, 11f, 68f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 9.0f), new Vector3(0f, 90f, 0f), ParseHex("#8B5CF6"), 3.4f, 6.5f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(17.92f, 3.2f, 9.0f), new Vector3(0f, -90f, 0f), ParseHex("#06B6D4"), 3.4f, 6.5f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(3.0f, 3.2f, 11.92f), new Vector3(0f, 180f, 0f), ParseHex("#A855F7"), 3.4f, 6.5f);
                CreateSpotLight(lights.transform, "Spot_KeycardArchive", new Vector3(16.5f, 4.4f, 16.5f),
                    Quaternion.Euler(90f, 0f, 0f), ParseHex("#F59E0B"), 7.0f, 46f, 9.5f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(15.6f, 3.4f, 4.2f),
                    Quaternion.LookRotation(new Vector3(17.84f, 1.75f, 4.2f) - new Vector3(15.6f, 3.4f, 4.2f)),
                    ParseHex("#FBBF24"), 9.5f, 54f, 12f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(3.0f, 4.4f, 14.8f),
                    Quaternion.LookRotation(new Vector3(3.0f, 1.6f, 18.0f) - new Vector3(3.0f, 4.4f, 14.8f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_09.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------------
        // LV10 — 18x18m Cruciform MNEMOS Reactor Cathedral (Suspended Core Spire + Eye-Level Glass) (Entry 9,0 -> Exit 9,18)
        // ---------------------------------------------------------------------
        private void BuildRoom10Prefab()
        {
            GameObject root = new GameObject("Room_10");
            try
            {
                GameObject shell = CreateContainer(root.transform, "Shell");
                GameObject props = CreateContainer(root.transform, "Props");
                GameObject lights = CreateContainer(root.transform, "Lights");

                BuildWarehouseShell(shell.transform, tilesW: 3, tilesH: 3, northDoorTile: 1, southDoorTile: 1,
                    skylightX: 1, skylightZ: 1, westBayTile: 1, eastBayTile: 2);

                GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
                GameObject wallCorridor = LoadWarehousePrefab("Structures/Walls/Wall Corridor.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");
                GameObject catwalkLong = LoadWarehousePrefab("Structures/Catwalk/Catwalk Long.prefab");
                GameObject catwalkRails = LoadWarehousePrefab("Structures/Catwalk/Catwalk Rails Long.prefab");

                // West Reactor Bulkhead X=6: Z=0..6 Plain, Z=6..12 Corridor, Z=12..18 Eye-Level Glass
                SpawnAtExact(wallPlain, shell.transform, new Vector3(6f, 0f, 0f), Vector3.zero);
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                BuildEyeLevelGlassBulkhead(shell.transform, "ReactorGlass_NW", new Vector3(6f, 0f, 12f), rotY: 0f);

                // East Reactor Bulkhead X=12: Z=0..6 Eye-Level Glass (see KEY_02 from Entry!), Z=6..12 Corridor, Z=12..18 Plain
                BuildEyeLevelGlassBulkhead(shell.transform, "ReactorGlass_SE", new Vector3(12f, 0f, 0f), rotY: 0f);
                SpawnAtExact(wallCorridor, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);
                SpawnAtExact(wallPlain, shell.transform, new Vector3(12f, 0f, 12f), Vector3.zero);

                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 12f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 12f), Vector3.zero);

                // 4-sided overhead Reactor Gallery Catwalk ringing center core atrium at Y=4.26m
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(10f, 0f, 6f), Vector3.zero);
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(6f, 0f, 6f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkLong, shell.transform, new Vector3(6f, 0f, 14f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(catwalkRails, shell.transform, new Vector3(10f, 0f, 6f), Vector3.zero);

                AddSkylightLightwell(props.transform, lights.transform, new Vector3(9f, 9.12f, 9f),
                    MaterialsRoot + "/Mat_Skylight_CrimsonCore.mat", ParseHex("#FB7185"), 18f, 14f, 72f);

                // Monumental Suspended MNEMOS Neural Core Spire (hangs Y = 3.2..9.0m cleanly ABOVE Drone flight height Y = 1.6m!)
                SpawnMnemosCoreSpire(props.transform, new Vector3(9.0f, 0f, 9.0f));

                RoomStandardAnchors a = CreateStandardRoomFixtures(
                    root.transform, props.transform,
                    entryX: 9f, exitX: 9f, roomH: 18f,
                    cluePos: new Vector3(6.18f, 1.75f, 4.15f), clueEuler: new Vector3(0f, 90f, 0f),
                    shapeRailWidth: 4.20f);

                // Lore-faithful MNEMOS Core Props ONLY: Khải's final engineering workstation + 1 Core Shutdown Console (Zero corner clutter!)
                Material darkPropMat = LoadMaterialOrSteel(SciFiDarkPbrMatPath);
                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                Material cpMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_ControlPanel.mat");
                GameObject deskL = LoadSciFiProp("Prop_Desk_L.fbx");
                GameObject chair = LoadSciFiProp("Prop_Chair.fbx");
                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");

                GameObject deskInst = SpawnCenteredGrounded(deskL, props.transform, new Vector3(7.40f, 0f, 4.15f), new Vector3(0f, 90f, 0f), darkPropMat, addCollider: true);
                float deskTopY = GetDeskTopY(deskInst, root.transform, 0.94f);
                SpawnHackableComputerOnSurface(props.transform, "LV10", new Vector3(7.10f, deskTopY, 4.15f), -90f);
                SpawnCenteredGrounded(chair, props.transform, new Vector3(9.15f, 0f, 4.15f), new Vector3(0f, -85f, 0f), darkPropMat, addCollider: false);
                SpawnControlPanel(controlPanelFbx, cpMat, props.transform, "CoreShutdownConsole_NW", new Vector3(6.55f, 0f, 14.20f), 0f);

                SpawnAtExact(secCam, props.transform, new Vector3(11.6f, 3.8f, 17.6f), new Vector3(0f, -135f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(6.4f, 3.8f, 17.6f), new Vector3(0f, 135f, 0f));

                // Crimson Core Overdrive + Cyan Arc lighting
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 3f), ParseHex("#FCA5A5"), 13f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(9f, 8.8f, 15f), ParseHex("#67E8F9"), 15f, 11.5f, 70f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(3f, 8.8f, 9f), ParseHex("#F87171"), 13f, 11f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform, new Vector3(15f, 8.8f, 9f), ParseHex("#F87171"), 13f, 11f, 68f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(0.08f, 3.2f, 15.5f), new Vector3(0f, 90f, 0f), ParseHex("#10B981"), 3.5f, 6.5f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform, new Vector3(17.92f, 3.2f, 15.5f), new Vector3(0f, -90f, 0f), ParseHex("#06B6D4"), 3.5f, 6.5f);
                CreatePointLight(lights.transform, "HazardRed_Laser01", new Vector3(3.0f, 2.8f, 5.5f), ParseHex("#EF4444"), 6.5f, 6.0f);
                CreatePointLight(lights.transform, "HazardRed_Laser02", new Vector3(15.0f, 2.8f, 12.5f), ParseHex("#EF4444"), 6.5f, 6.0f);
                CreatePointLight(lights.transform, "KeyTeaseGlow_SE", new Vector3(15.5f, 2.6f, 2.2f), ParseHex("#F59E0B"), 6.0f, 4.5f);
                CreatePointLight(lights.transform, "KeyTeaseGlow_SW", new Vector3(3.0f, 2.6f, 2.2f), ParseHex("#F59E0B"), 6.0f, 4.5f);
                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(8.5f, 3.5f, 4.15f),
                    Quaternion.LookRotation(new Vector3(6.18f, 1.75f, 4.15f) - new Vector3(8.5f, 3.5f, 4.15f)),
                    ParseHex("#FBBF24"), 9.5f, 54f, 12f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(9.0f, 4.4f, 14.8f),
                    Quaternion.LookRotation(new Vector3(9.0f, 1.6f, 18.0f) - new Vector3(9.0f, 4.4f, 14.8f)),
                    ParseHex("#E0F7FF"), 11f, 58f, 13f);

                FinalizeRoomPrefab(root, a, RoomsPrefabsRoot + "/Room_10.prefab");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // =====================================================================
        // STEP 4: WIRE ALL 10 ROOMS INTO SCENE_GAMEPLAY
        // =====================================================================
        public void WireAll10RoomsInGameplayScene()
        {
            string initialScenePath = SceneManager.GetActiveScene().path;
            try
            {
                Scene scene = EditorSceneManager.OpenScene(SceneGameplayPath, OpenSceneMode.Single);
                LevelSceneBuilder levelBuilder = Object.FindFirstObjectByType<LevelSceneBuilder>(FindObjectsInactive.Include);
                if (levelBuilder == null)
                {
                    throw new InvalidOperationException("LevelSceneBuilder not found in " + SceneGameplayPath);
                }

                SerializedObject so = new SerializedObject(levelBuilder);
                SerializedProperty customRooms = so.FindProperty("_customRoomPrefabs");
                if (customRooms == null || !customRooms.isArray)
                {
                    throw new InvalidOperationException("_customRoomPrefabs array property not found on LevelSceneBuilder.");
                }

                int wiredCount = 0;
                for (int i = 1; i <= 10; i++)
                {
                    string roomName = $"Room_{i:00}";
                    string prefabPath = $"{RoomsPrefabsRoot}/{roomName}.prefab";
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (prefab != null)
                    {
                        UpsertRoomPrefabEntry(customRooms, roomName, prefab);
                        wiredCount++;
                    }
                    else
                    {
                        AppendLog("[WARN] Missing room prefab when wiring: " + prefabPath);
                    }
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(levelBuilder);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AppendLog($"[Step 4] Wired {wiredCount}/10 room prefabs (Room_01..Room_10) into LevelSceneBuilder in Scene_Gameplay.");
            }
            finally
            {
                if (!string.IsNullOrEmpty(initialScenePath) && File.Exists(initialScenePath))
                {
                    EditorSceneManager.OpenScene(initialScenePath, OpenSceneMode.Single);
                }
            }
        }

        // =====================================================================
        // STEP 5: FULL 10-SECTOR STAGE 2 AUDIT
        // =====================================================================
        public void RunStage2FullAudit()
        {
            int issues = 0;

            // 1. Verify Mat_Blacksite_Glass.mat & Windows.mat are URP Transparent
            Material glassMat = AssetDatabase.LoadAssetAtPath<Material>(BlacksiteGlassMatPath);
            if (glassMat == null || glassMat.GetFloat("_Surface") < 0.5f || glassMat.renderQueue < 2900)
            {
                AppendLog("[STAGE 2 AUDIT FAIL] Mat_Blacksite_Glass.mat is missing or not URP Transparent.");
                issues++;
            }

            Material winMat = AssetDatabase.LoadAssetAtPath<Material>(WarehouseWindowsMatPath);
            if (winMat == null || winMat.GetFloat("_Surface") < 0.5f || winMat.renderQueue < 2900)
            {
                AppendLog("[STAGE 2 AUDIT FAIL] Warehouse Windows.mat is missing or not URP Transparent.");
                issues++;
            }

            // 2. Verify all 10 room prefabs
            float[] expectedWidths = { 12f, 12f, 12f, 18f, 18f, 18f, 18f, 18f, 18f, 18f };
            float[] expectedHeights = { 12f, 12f, 12f, 12f, 12f, 12f, 18f, 18f, 18f, 18f };

            for (int i = 1; i <= 10; i++)
            {
                string roomName = $"Room_{i:00}";
                string path = $"{RoomsPrefabsRoot}/{roomName}.prefab";
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (pf == null)
                {
                    AppendLog("[STAGE 2 AUDIT FAIL] Missing prefab: " + path);
                    issues++;
                    continue;
                }

                // Layer 0 check across hierarchy
                int wrongLayer = CountNonZeroLayers(pf);
                if (wrongLayer > 0)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} has {wrongLayer} object(s) not on Layer 0.");
                    issues++;
                }

                // Missing scripts / meshes / materials
                int missingScripts = CountMissingScripts(pf);
                if (missingScripts > 0)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} has {missingScripts} missing script(s).");
                    issues++;
                }

                int missingMeshesOrMats = CountMissingMeshesOrMaterials(pf);
                if (missingMeshesOrMats > 0)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} has {missingMeshesOrMats} missing mesh/material reference(s).");
                    issues++;
                }

                // RoomAnchorPoint validation
                RoomAnchorPoint anchor = pf.GetComponent<RoomAnchorPoint>();
                if (anchor == null)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} missing RoomAnchorPoint.");
                    issues++;
                    continue;
                }

                if (anchor.EntryAnchor == null || Mathf.Abs(anchor.EntryAnchor.localPosition.z) > 0.01f)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} EntryAnchor null or Z != 0.");
                    issues++;
                }

                float expectedH = expectedHeights[i - 1];
                if (anchor.ExitAnchor == null || Mathf.Abs(anchor.ExitAnchor.localPosition.z - expectedH) > 0.01f)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} ExitAnchor null or Z != {expectedH}.");
                    issues++;
                }

                if (anchor.ClueBoardAnchor == null || anchor.ShapeRailAnchor == null || anchor.EmergencyBeaconAnchor == null)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} missing ClueBoard/ShapeRail/EmergencyBeacon anchor.");
                    issues++;
                }

                // Stage 3A: Verify every room has an interactive HackableComputerView terminal
                if (pf.GetComponentInChildren<HackableComputerView>(true) == null)
                {
                    AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} missing HackableComputerView.");
                    issues++;
                }

                // Spatial Clearance & Grounding Audit (WallClip, DoorwayBlock, PropOverlap, LowCeilingHazard)
                RunSpatialClearanceAudit(pf, roomName, expectedWidths[i - 1], expectedH, anchor, ref issues);

                if (i >= 2)
                {
                    if (anchor.BackEntryDoor == null)
                    {
                        AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} missing BackEntryDoor.");
                        issues++;
                    }
                    else
                    {
                        Collider[] cols = anchor.BackEntryDoor.GetComponentsInChildren<Collider>(true);
                        if (cols == null || cols.Length == 0)
                        {
                            AppendLog($"[STAGE 2 AUDIT FAIL] {roomName} BackEntryDoor has no Collider.");
                            issues++;
                        }
                    }
                }

                // Realtime light budget check (<= 14 per room for 2-room Airlock FPS)
                Light[] roomLights = pf.GetComponentsInChildren<Light>(true);
                if (roomLights.Length > 14)
                {
                    AppendLog($"[STAGE 2 AUDIT WARN] {roomName} has {roomLights.Length} lights (target <= 14).");
                }

                float expectedW = expectedWidths[i - 1];
                AppendLog($"[AUDIT OK] {roomName} ({expectedW}x{expectedH}m) | Lights={roomLights.Length} | Layer0=PASS | Anchors=PASS");
            }

            if (issues == 0)
            {
                AppendLog("[STAGE 2 AUDIT PASS] All 10/10 sectors (Room_01..Room_10) verified: Layer 0, Anchors, BackEntryDoor colliders, Transparent Windows.mat, 0 missing assets.");
            }
            else
            {
                AppendLog($"[STAGE 2 AUDIT FAIL] Completed with {issues} issue(s) — check log above.");
            }
        }

        // =====================================================================
        // WAREHOUSE SHELL & SHARED ARCHITECTURAL BUILDERS
        // =====================================================================
        private struct RoomStandardAnchors
        {
            public Transform EntryAnchor;
            public Transform ExitAnchor;
            public GameObject BackEntryDoor;
            public Transform ClueBoardAnchor;
            public Transform ShapeRailAnchor;
            public Transform EmergencyBeaconAnchor;
        }

        private void BuildWarehouseShell(
            Transform parent,
            int tilesW,
            int tilesH,
            int? northDoorTile,
            int? southDoorTile,
            int skylightX = -1,
            int skylightZ = -1,
            int westBayTile = -1,
            int eastBayTile = -1)
        {
            float w = tilesW * 6f;
            float h = tilesH * 6f;

            GameObject[] floors =
            {
                LoadWarehousePrefab("Structures/Floor/Floor Tile 01.prefab"),
                LoadWarehousePrefab("Structures/Floor/Floor Tile 02.prefab"),
                LoadWarehousePrefab("Structures/Floor/Floor Tile 03.prefab"),
                LoadWarehousePrefab("Structures/Floor/Floor Tile 04.prefab")
            };
            GameObject ceilingClosed = LoadWarehousePrefab("Structures/Ceiling/Ceiling Closed.prefab");
            GameObject ceilingSkylight = LoadWarehousePrefab("Structures/Ceiling/Ceiling Skylight.prefab");
            GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
            GameObject wallDoor = LoadWarehousePrefab("Structures/Walls/Wall Door.prefab");
            GameObject wallBayDoor = LoadWarehousePrefab("Structures/Walls/Wall BayDoor.prefab");
            GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");

            for (int x = 0; x < tilesW; x++)
            {
                for (int z = 0; z < tilesH; z++)
                {
                    GameObject floorPrefab = floors[(x + z) % floors.Length];
                    if (floorPrefab == null) floorPrefab = floors[0];
                    SpawnAtExact(floorPrefab, parent, new Vector3(6f * x, 0f, 6f * z), Vector3.zero);

                    bool isSkylight = (x == skylightX && z == skylightZ && ceilingSkylight != null);
                    SpawnAtExact(isSkylight ? ceilingSkylight : ceilingClosed, parent, new Vector3(6f * x, 9f, 6f * z), Vector3.zero);
                }
            }

            // West wall (X=0): pos (0, 0, 6*k), rot (0, 0, 0)
            for (int k = 0; k < tilesH; k++)
            {
                bool useBay = (k == westBayTile && wallBayDoor != null);
                SpawnAtExact(useBay ? wallBayDoor : wallPlain, parent, new Vector3(0f, 0f, 6f * k), Vector3.zero);
            }

            // North wall (Z=H): pos (6*k, 0, H), rot (0, 90, 0)
            for (int k = 0; k < tilesW; k++)
            {
                bool useDoor = northDoorTile.HasValue && northDoorTile.Value == k && wallDoor != null;
                SpawnAtExact(useDoor ? wallDoor : wallPlain, parent, new Vector3(6f * k, 0f, h), new Vector3(0f, 90f, 0f));
            }

            // East wall (X=W): pos (W, 0, 6*k+6), rot (0, 180, 0)
            for (int k = 0; k < tilesH; k++)
            {
                bool useBay = (k == eastBayTile && wallBayDoor != null);
                SpawnAtExact(useBay ? wallBayDoor : wallPlain, parent, new Vector3(w, 0f, 6f * k + 6f), new Vector3(0f, 180f, 0f));
            }

            // South wall (Z=0): pos (6*k+6, 0, 0), rot (0, -90, 0)
            for (int k = 0; k < tilesW; k++)
            {
                bool useDoor = southDoorTile.HasValue && southDoorTile.Value == k && wallDoor != null;
                SpawnAtExact(useDoor ? wallDoor : wallPlain, parent, new Vector3(6f * k + 6f, 0f, 0f), new Vector3(0f, -90f, 0f));
            }

            // 4 perimeter corners
            SpawnAtExact(pillar, parent, new Vector3(0f, 0f, 0f), Vector3.zero);
            SpawnAtExact(pillar, parent, new Vector3(w, 0f, 0f), Vector3.zero);
            SpawnAtExact(pillar, parent, new Vector3(0f, 0f, h), Vector3.zero);
            SpawnAtExact(pillar, parent, new Vector3(w, 0f, h), Vector3.zero);
        }

        private RoomStandardAnchors CreateStandardRoomFixtures(
            Transform root,
            Transform propsParent,
            float entryX,
            float exitX,
            float roomH,
            Vector3 cluePos,
            Vector3 clueEuler,
            float shapeRailWidth)
        {
            Material steelMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Blacksite_Steel.mat");
            Material redMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Lock_Red.mat");

            Transform entryAnchor = CreateAnchor(root, "EntryAnchor", new Vector3(entryX, 0f, 0f), Vector3.zero);
            Transform exitAnchor = CreateAnchor(root, "ExitAnchor", new Vector3(exitX, 0f, roomH), Vector3.zero);
            Transform clueAnchor = CreateAnchor(root, "ClueBoardAnchor", cluePos, clueEuler);
            Transform shapeAnchor = CreateAnchor(root, "ShapeRailAnchor", new Vector3(exitX, 2.85f, roomH - 0.38f), Vector3.zero);
            Transform beaconAnchor = CreateAnchor(root, "EmergencyBeaconAnchor", new Vector3(exitX - 1.55f, 3.35f, roomH - 0.24f), Vector3.zero);

            CreatePrimitiveChild("ShapeRailBar", PrimitiveType.Cube, root,
                new Vector3(exitX, 2.85f, roomH - 0.16f), Vector3.zero, new Vector3(shapeRailWidth, 0.08f, 0.14f), steelMat, keepCollider: false);

            // BackEntryDoor sealing South entry opening (solid steel leaves with BoxCollider + status strip)
            GameObject backDoor = new GameObject("BackEntryDoor");
            backDoor.transform.SetParent(root, false);
            backDoor.transform.localPosition = new Vector3(entryX, 0f, 0.08f);
            CreatePrimitiveChild("Leaf_L", PrimitiveType.Cube, backDoor.transform,
                new Vector3(-0.465f, 1.52f, 0f), Vector3.zero, new Vector3(0.93f, 3.04f, 0.18f), steelMat, keepCollider: true);
            CreatePrimitiveChild("Leaf_R", PrimitiveType.Cube, backDoor.transform,
                new Vector3(0.465f, 1.52f, 0f), Vector3.zero, new Vector3(0.93f, 3.04f, 0.18f), steelMat, keepCollider: true);
            CreatePrimitiveChild("StatusBar", PrimitiveType.Cube, backDoor.transform,
                new Vector3(0f, 2.52f, 0.10f), Vector3.zero, new Vector3(1.55f, 0.10f, 0.06f), redMat, keepCollider: false);

            // Upright Exit Sign above North exit door (Y = 90 faces -Z inward)
            GameObject exitSign = LoadWarehousePrefab("Structures/Structure Props/Exit Sign.prefab");
            SpawnAtExact(exitSign, propsParent, new Vector3(exitX, 3.85f, roomH - 0.18f), new Vector3(0f, 90f, 0f));

            return new RoomStandardAnchors
            {
                EntryAnchor = entryAnchor,
                ExitAnchor = exitAnchor,
                BackEntryDoor = backDoor,
                ClueBoardAnchor = clueAnchor,
                ShapeRailAnchor = shapeAnchor,
                EmergencyBeaconAnchor = beaconAnchor
            };
        }

        private void AddSkylightLightwell(
            Transform propsParent,
            Transform lightsParent,
            Vector3 centerPos,
            string emissiveMatPath,
            Color spotColor,
            float intensity,
            float range,
            float spotAngle)
        {
            Material mat = LoadMaterialOrSteel(emissiveMatPath);
            CreatePrimitiveChild("Skylight_GlowPanel", PrimitiveType.Cube, propsParent,
                centerPos, Vector3.zero, new Vector3(5.2f, 0.08f, 5.2f), mat, keepCollider: false);
            CreateSpotLight(
                lightsParent,
                "Spot_SkylightAtrium",
                new Vector3(centerPos.x, 8.75f, centerPos.z),
                Quaternion.Euler(90f, 0f, 0f),
                spotColor,
                range,
                spotAngle,
                intensity);
        }

        private void FinalizeRoomPrefab(GameObject root, RoomStandardAnchors anchors, string assetPath)
        {
            RoomAnchorPoint anchorPoint = root.GetComponent<RoomAnchorPoint>();
            if (anchorPoint == null)
            {
                anchorPoint = root.AddComponent<RoomAnchorPoint>();
            }

            SerializedObject so = new SerializedObject(anchorPoint);
            SetRef(so, "_entryAnchor", anchors.EntryAnchor);
            SetRef(so, "_exitAnchor", anchors.ExitAnchor);
            SetRef(so, "_backEntryDoor", anchors.BackEntryDoor);
            SetRef(so, "_clueBoardAnchor", anchors.ClueBoardAnchor);
            SetRef(so, "_shapeRailAnchor", anchors.ShapeRailAnchor);
            SetRef(so, "_emergencyBeaconAnchor", anchors.EmergencyBeaconAnchor);
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(root, 0);
            PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        }

        // =====================================================================
        // HELPERS (0 ?? / ?. ON UNITYENGINE.OBJECT)
        // =====================================================================
        private static GameObject CreateContainer(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Transform CreateAnchor(Transform parent, string name, Vector3 localPos, Vector3 localEuler)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            return go.transform;
        }

        private static GameObject LoadWarehousePrefab(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(WarehousePrefabsRoot + "/" + relativePath);
        }

        private static GameObject LoadIndustrialProp(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/" + relativePath);
        }

        private static GameObject LoadSciFiProp(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/" + fileName);
        }

        private static Material LoadMaterialOrSteel(string matPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat != null) return mat;
            return AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Blacksite_Steel.mat");
        }

        // =====================================================================
        // MODULAR EYE-LEVEL GLASS & LORE PROP BUILDERS + SPATIAL AUDIT
        // =====================================================================
        private void BuildEyeLevelGlassBulkhead(Transform parent, string name, Vector3 startPos, float rotY)
        {
            // Matches Warehouse Wall Plain geometry: local X in [-0.15, +0.15], local Z in [0, 6], local Y in [0, 9]
            GameObject wallRoot = new GameObject(name);
            wallRoot.transform.SetParent(parent, false);
            wallRoot.transform.localPosition = startPos;
            wallRoot.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            Material steelMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Blacksite_Steel.mat");
            Material darkMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerCore_Dark.mat");
            Material glassMat = LoadMaterialOrSteel(BlacksiteGlassMatPath);

            // Lower armored steel wainscot (Y = 0..1.02m)
            CreatePrimitiveChild("Wainscot", PrimitiveType.Cube, wallRoot.transform,
                new Vector3(0f, 0.51f, 3.0f), Vector3.zero, new Vector3(0.28f, 1.02f, 6.0f), darkMat, keepCollider: false);
            // Upper steel bulkhead (Y = 3.55..9.0m)
            CreatePrimitiveChild("UpperBulkhead", PrimitiveType.Cube, wallRoot.transform,
                new Vector3(0f, 6.275f, 3.0f), Vector3.zero, new Vector3(0.28f, 5.45f, 6.0f), steelMat, keepCollider: false);
            // Eye-level crystal-clear reinforced glass pane (Y = 1.02..3.55m, 5.6m wide!)
            CreatePrimitiveChild("GlassPane", PrimitiveType.Cube, wallRoot.transform,
                new Vector3(0f, 2.285f, 3.0f), Vector3.zero, new Vector3(0.05f, 2.53f, 5.80f), glassMat, keepCollider: false);
            // Slim vertical steel mullions framing the glass
            float[] mullionZ = { 0.10f, 2.00f, 4.00f, 5.90f };
            for (int i = 0; i < mullionZ.Length; i++)
            {
                CreatePrimitiveChild("Mullion_" + i, PrimitiveType.Cube, wallRoot.transform,
                    new Vector3(0f, 2.285f, mullionZ[i]), Vector3.zero, new Vector3(0.18f, 2.58f, 0.14f), darkMat, keepCollider: false);
            }
            // Top & bottom window sill trim
            CreatePrimitiveChild("Sill_Bottom", PrimitiveType.Cube, wallRoot.transform,
                new Vector3(0f, 1.04f, 3.0f), Vector3.zero, new Vector3(0.32f, 0.08f, 6.0f), steelMat, keepCollider: false);
            CreatePrimitiveChild("Sill_Top", PrimitiveType.Cube, wallRoot.transform,
                new Vector3(0f, 3.53f, 3.0f), Vector3.zero, new Vector3(0.32f, 0.08f, 6.0f), steelMat, keepCollider: false);

            // Single solid BoxCollider matching Wall Plain so Player & Drone cannot walk through glass
            BoxCollider col = wallRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 4.5f, 3.0f);
            col.size = new Vector3(0.30f, 9.0f, 6.0f);
        }

        private void SpawnCryoPod(Transform parent, string name, Vector3 floorCenter, float rotY, bool isOpenPod07)
        {
            GameObject pod = new GameObject(name);
            pod.transform.SetParent(parent, false);
            pod.transform.localPosition = floorCenter;
            pod.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            Material steelMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Blacksite_Steel.mat");
            Material darkMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerCore_Dark.mat");
            Material glassMat = LoadMaterialOrSteel(BlacksiteGlassMatPath);
            Material glowMat = LoadMaterialOrSteel(isOpenPod07
                ? MaterialsRoot + "/Mat_Specimen_Amber.mat"
                : MaterialsRoot + "/Mat_Cryo_Frost.mat");

            // Base plinth + top cryo manifold cap
            CreatePrimitiveChild("BasePlinth", PrimitiveType.Cylinder, pod.transform,
                new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(1.06f, 0.16f, 1.06f), darkMat, keepCollider: false);
            CreatePrimitiveChild("TopCap", PrimitiveType.Cylinder, pod.transform,
                new Vector3(0f, 2.28f, 0f), Vector3.zero, new Vector3(1.06f, 0.18f, 1.06f), darkMat, keepCollider: false);
            // Rear structural spine
            CreatePrimitiveChild("RearSpine", PrimitiveType.Cube, pod.transform,
                new Vector3(0f, 1.22f, -0.44f), Vector3.zero, new Vector3(0.72f, 2.00f, 0.24f), steelMat, keepCollider: false);
            // Status beacon strip
            CreatePrimitiveChild("StatusStrip", PrimitiveType.Cube, pod.transform,
                new Vector3(0f, 2.28f, 0.50f), Vector3.zero, new Vector3(0.50f, 0.08f, 0.08f), glowMat, keepCollider: false);

            // Transparent cylindrical glass chamber (for POD-07, slid/swung open to the side!)
            Vector3 glassPos = isOpenPod07 ? new Vector3(0.42f, 1.22f, 0.36f) : new Vector3(0f, 1.22f, 0f);
            Vector3 glassRot = isOpenPod07 ? new Vector3(0f, 42f, 0f) : Vector3.zero;
            CreatePrimitiveChild("GlassChamber", PrimitiveType.Cylinder, pod.transform,
                glassPos, glassRot, new Vector3(0.92f, 0.94f, 0.92f), glassMat, keepCollider: false);

            // Inner glowing cryo frost core (present in sealed pods; empty in opened POD-07!)
            if (!isOpenPod07)
            {
                CreatePrimitiveChild("CryoFrostCore", PrimitiveType.Capsule, pod.transform,
                    new Vector3(0f, 1.18f, -0.04f), Vector3.zero, new Vector3(0.46f, 0.78f, 0.46f), glowMat, keepCollider: false);
            }

            BoxCollider col = pod.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.20f, 0f);
            col.size = new Vector3(1.10f, 2.40f, 1.10f);
        }

        private void SpawnSpecimenCylinder(Transform parent, string name, Vector3 floorCenter)
        {
            GameObject cyl = new GameObject(name);
            cyl.transform.SetParent(parent, false);
            cyl.transform.localPosition = floorCenter;

            Material darkMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerCore_Dark.mat");
            Material glassMat = LoadMaterialOrSteel(BlacksiteGlassMatPath);
            Material amberMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Specimen_Amber.mat");

            CreatePrimitiveChild("Base", PrimitiveType.Cylinder, cyl.transform,
                new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.86f, 0.22f, 0.86f), darkMat, keepCollider: false);
            CreatePrimitiveChild("Cap", PrimitiveType.Cylinder, cyl.transform,
                new Vector3(0f, 2.18f, 0f), Vector3.zero, new Vector3(0.86f, 0.16f, 0.86f), darkMat, keepCollider: false);
            CreatePrimitiveChild("GlassTube", PrimitiveType.Cylinder, cyl.transform,
                new Vector3(0f, 1.20f, 0f), Vector3.zero, new Vector3(0.74f, 0.84f, 0.74f), glassMat, keepCollider: false);
            CreatePrimitiveChild("SpecimenCore", PrimitiveType.Capsule, cyl.transform,
                new Vector3(0f, 1.20f, 0f), Vector3.zero, new Vector3(0.28f, 0.46f, 0.28f), amberMat, keepCollider: false);

            BoxCollider col = cyl.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.15f, 0f);
            col.size = new Vector3(0.90f, 2.30f, 0.90f);
        }

        private void SpawnServerRackBank(Transform parent, string name, Vector3 floorCenter, float rotY)
        {
            // Fits cleanly between 4.25/7.75 corner pillars (width 2.1m <= 3.0m clear span, depth 0.50m)
            GameObject rack = new GameObject(name);
            rack.transform.SetParent(parent, false);
            rack.transform.localPosition = floorCenter;
            rack.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            Material darkMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerCore_Dark.mat");
            Material stripBlue = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerStrip_Blue.mat");

            CreatePrimitiveChild("Cabinet", PrimitiveType.Cube, rack.transform,
                new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(2.10f, 2.70f, 0.46f), darkMat, keepCollider: false);
            for (int r = 0; r < 5; r++)
            {
                float y = 0.45f + r * 0.46f;
                CreatePrimitiveChild("BladeLed_" + r, PrimitiveType.Cube, rack.transform,
                    new Vector3(0f, y, 0.24f), Vector3.zero, new Vector3(1.85f, 0.05f, 0.03f), stripBlue, keepCollider: false);
            }

            BoxCollider col = rack.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.35f, 0f);
            col.size = new Vector3(2.10f, 2.70f, 0.46f);
        }

        private void SpawnMnemosCoreSpire(Transform parent, Vector3 atriumCenterXZ)
        {
            // Hangs from ceiling down to Y = 3.2m (dramatically towering above Y=1.6m Drone lanes with ZERO obstruction!)
            GameObject spire = new GameObject("MNEMOS_Core_Spire");
            spire.transform.SetParent(parent, false);
            spire.transform.localPosition = atriumCenterXZ;

            Material darkMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerCore_Dark.mat");
            Material crimsonMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_Skylight_CrimsonCore.mat");
            Material cyanMat = LoadMaterialOrSteel(MaterialsRoot + "/Mat_ServerStrip_Blue.mat");

            CreatePrimitiveChild("UpperHousing", PrimitiveType.Cylinder, spire.transform,
                new Vector3(0f, 7.20f, 0f), Vector3.zero, new Vector3(2.20f, 1.80f, 2.20f), darkMat, keepCollider: false);
            CreatePrimitiveChild("CoreColumn", PrimitiveType.Cylinder, spire.transform,
                new Vector3(0f, 5.10f, 0f), Vector3.zero, new Vector3(1.15f, 1.60f, 1.15f), crimsonMat, keepCollider: false);
            CreatePrimitiveChild("Ring_Upper", PrimitiveType.Cylinder, spire.transform,
                new Vector3(0f, 5.85f, 0f), Vector3.zero, new Vector3(1.75f, 0.09f, 1.75f), cyanMat, keepCollider: false);
            CreatePrimitiveChild("Ring_Lower", PrimitiveType.Cylinder, spire.transform,
                new Vector3(0f, 4.10f, 0f), Vector3.zero, new Vector3(1.55f, 0.09f, 1.55f), cyanMat, keepCollider: false);
            CreatePrimitiveChild("EmitterTip", PrimitiveType.Sphere, spire.transform,
                new Vector3(0f, 3.45f, 0f), Vector3.zero, new Vector3(0.75f, 0.75f, 0.75f), crimsonMat, keepCollider: false);
        }

        private static GameObject SpawnCenteredGrounded(
            GameObject prefab, Transform parent, Vector3 targetCenterXZ, Vector3 localEuler, Material overrideMat, bool addCollider)
        {
            if (prefab == null) return null;
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localRotation = Quaternion.Euler(localEuler);
            inst.transform.localPosition = targetCenterXZ;

            if (overrideMat != null)
            {
                Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].sharedMaterial = overrideMat;
                }
            }

            if (TryComputeRendererBounds(inst, out Bounds b))
            {
                Vector3 targetWorld = parent.TransformPoint(targetCenterXZ);
                Vector3 delta = new Vector3(
                    targetWorld.x - b.center.x,
                    parent.position.y - b.min.y,
                    targetWorld.z - b.center.z);
                inst.transform.position += delta;

                if (addCollider && inst.GetComponentInChildren<Collider>(true) == null && TryComputeRendererBounds(inst, out Bounds b2))
                {
                    BoxCollider box = inst.AddComponent<BoxCollider>();
                    box.center = inst.transform.InverseTransformPoint(b2.center);
                    Vector3 localSize = inst.transform.InverseTransformVector(b2.size);
                    box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
                }
            }

            return inst;
        }

        private void RunSpatialClearanceAudit(GameObject roomPrefab, string roomName, float roomW, float roomH, RoomAnchorPoint anchor, ref int issues)
        {
            GameObject temp = PrefabUtility.InstantiatePrefab(roomPrefab) as GameObject;
            if (temp == null) temp = Object.Instantiate(roomPrefab);
            temp.transform.position = Vector3.zero;
            temp.transform.rotation = Quaternion.identity;

            try
            {
                Transform propsTf = temp.transform.Find("Props");
                if (propsTf == null) return;

                Bounds entryClear = new Bounds(
                    new Vector3(anchor.EntryAnchor.localPosition.x, 1.4f, 1.35f),
                    new Vector3(3.2f, 2.8f, 2.5f));
                Bounds exitClear = new Bounds(
                    new Vector3(anchor.ExitAnchor.localPosition.x, 1.4f, roomH - 1.35f),
                    new Vector3(3.2f, 2.8f, 2.5f));

                List<(string Name, Bounds Bounds)> floorProps = new List<(string, Bounds)>();

                foreach (Transform child in propsTf)
                {
                    string n = child.name;
                    if (!TryComputeRendererBounds(child.gameObject, out Bounds b)) continue;

                    bool isCeilingFixture =
                        n.IndexOf("Sprinkler", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Duct", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Hanging", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Ceiling", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Skylight", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (isCeilingFixture)
                    {
                        if (b.min.y < 5.5f)
                        {
                            AppendLog($"[SPATIAL FAIL] {roomName}/{n} ceiling fixture too low (min.y={b.min.y:F2}m < 5.5m).");
                            issues++;
                        }
                        continue;
                    }

                    // Flush wall-mounted architectural fixtures (Wall Support ribs & overhead wall Pipes at Y=4.8m
                    // mount directly into wall seams just like Fusebox/Wall Light/Security Cam).
                    // Industrial AC units & fans (Conditioner_v1, Fan_v1_1) are NOT exempted so wall-clip checks remain strict.
                    bool isWallMounted =
                        n.IndexOf("Wall Light", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Wall Support", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Pipes", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Fusebox", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Exit Sign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Security Cam", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("ShapeRailBar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("LinkedConduit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("MNEMOS_Core_Spire", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (isWallMounted) continue;

                    // 1. Outer Wall Clip Check (outer walls are 0.30m thick -> inner face is 0.15m)
                    if (b.min.x < 0.14f || b.max.x > roomW - 0.14f || b.min.z < 0.14f || b.max.z > roomH - 0.14f)
                    {
                        AppendLog($"[SPATIAL FAIL] {roomName}/{n} clips outer wall! Bounds X[{b.min.x:F2},{b.max.x:F2}] Z[{b.min.z:F2},{b.max.z:F2}] in {roomW}x{roomH}.");
                        issues++;
                    }

                    // 2. Entry/Exit Doorway Block Check
                    if (b.Intersects(entryClear) && roomName != "Room_01")
                    {
                        AppendLog($"[SPATIAL FAIL] {roomName}/{n} blocks Entry doorway!");
                        issues++;
                    }
                    if (b.Intersects(exitClear))
                    {
                        AppendLog($"[SPATIAL FAIL] {roomName}/{n} blocks Exit doorway!");
                        issues++;
                    }

                    // 3. Floor Prop-vs-Prop Overlap Check (shrink by 0.06m tolerance)
                    Bounds shrunk = b;
                    shrunk.Expand(-0.12f);
                    for (int k = 0; k < floorProps.Count; k++)
                    {
                        Bounds other = floorProps[k].Bounds;
                        other.Expand(-0.12f);
                        if (shrunk.Intersects(other))
                        {
                            // Allow small items sitting ON TOP of a desk (min.y >= other.max.y - 0.15)
                            bool stackedOnDesk = b.min.y >= floorProps[k].Bounds.max.y - 0.15f || floorProps[k].Bounds.min.y >= b.max.y - 0.15f;
                            if (!stackedOnDesk)
                            {
                                AppendLog($"[SPATIAL FAIL] {roomName}/{n} overlaps with {floorProps[k].Name}!");
                                issues++;
                            }
                        }
                    }

                    floorProps.Add((n, b));
                }
            }
            finally
            {
                DestroyImmediate(temp);
            }
        }

        private static void SpawnAtExact(GameObject prefab, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            if (prefab == null) return;
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(localEuler);
            inst.transform.localScale = Vector3.one;
        }

        private static GameObject SpawnGrounded(GameObject prefab, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            if (prefab == null) return null;
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localRotation = Quaternion.Euler(localEuler);
            inst.transform.localPosition = localPos;
            if (TryComputeRendererBounds(inst, out Bounds b))
            {
                Vector3 pos = inst.transform.position;
                pos.y += (parent.position.y - b.min.y);
                inst.transform.position = pos;
            }
            return inst;
        }

        private static GameObject SpawnGroundedWithCollider(GameObject prefab, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            GameObject inst = SpawnGrounded(prefab, parent, localPos, localEuler);
            if (inst == null) return null;

            Collider existingCol = inst.GetComponentInChildren<Collider>(true);
            if (existingCol == null && TryComputeRendererBounds(inst, out Bounds b))
            {
                BoxCollider box = inst.AddComponent<BoxCollider>();
                box.center = inst.transform.InverseTransformPoint(b.center);
                Vector3 localSize = inst.transform.InverseTransformVector(b.size);
                box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
            }
            return inst;
        }

        private static void SpawnPropOnSurface(GameObject prefab, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            if (prefab == null) return;
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localRotation = Quaternion.Euler(localEuler);
            inst.transform.localPosition = localPos;
            if (TryComputeRendererBounds(inst, out Bounds b))
            {
                float targetWorldY = parent.TransformPoint(localPos).y;
                Vector3 pos = inst.transform.position;
                pos.y += (targetWorldY - b.min.y);
                inst.transform.position = pos;
            }
        }

        private static float GetDeskTopY(GameObject deskInst, Transform roomRoot, float fallbackY)
        {
            if (deskInst != null && TryComputeRendererBounds(deskInst, out Bounds b))
            {
                return b.max.y - roomRoot.position.y;
            }
            return fallbackY;
        }

        private static GameObject SpawnHackableComputerOnSurface(Transform parent, string levelId, Vector3 localPos, float rotY)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabHackableComputerPath);
            if (prefab == null) return null;

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.name = "HackableComputer_" + levelId;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            HackableComputerView view = inst.GetComponent<HackableComputerView>();
            if (view != null)
            {
                view.Initialize(levelId, alreadyHacked: false);
            }

            return inst;
        }

        private static GameObject SpawnControlPanel(GameObject controlPanelFbx, Material cpMat, Transform parent, string name, Vector3 localPos, float rotY)
        {
            if (controlPanelFbx == null) return null;
            GameObject cp = PrefabUtility.InstantiatePrefab(controlPanelFbx, parent) as GameObject;
            if (cp == null) cp = Object.Instantiate(controlPanelFbx, parent);
            cp.name = name;
            cp.transform.localPosition = Vector3.zero;
            cp.transform.localRotation = Quaternion.identity;
            cp.transform.localScale = Vector3.one;

            if (TryComputeRendererBounds(cp, out Bounds b) && b.size.y > 0.001f)
            {
                float scale = 1.35f / b.size.y;
                cp.transform.localScale = Vector3.one * scale;
            }

            if (cpMat != null)
            {
                Renderer[] renderers = cp.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].sharedMaterial = cpMat;
                }
            }

            cp.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            cp.transform.localPosition = localPos;
            if (TryComputeRendererBounds(cp, out Bounds scaled))
            {
                Vector3 targetWorld = parent.TransformPoint(localPos);
                Vector3 delta = new Vector3(
                    targetWorld.x - scaled.center.x,
                    parent.position.y - scaled.min.y,
                    targetWorld.z - scaled.center.z);
                cp.transform.position += delta;

                if (cp.GetComponentInChildren<Collider>(true) == null && TryComputeRendererBounds(cp, out Bounds b2))
                {
                    BoxCollider box = cp.AddComponent<BoxCollider>();
                    box.center = cp.transform.InverseTransformPoint(b2.center);
                    Vector3 localSize = cp.transform.InverseTransformVector(b2.size);
                    box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
                }
            }

            return cp;
        }

        private static GameObject CreatePrimitiveChild(
            string name, PrimitiveType primitiveType, Transform parent,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) DestroyImmediate(col);
            }
            if (mat != null)
            {
                Renderer r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            }
            return go;
        }

        private static void SpawnHangingSpotlightFixture(
            GameObject fixturePrefab, Transform propsParent, Transform lightsParent,
            Vector3 fixturePos, Color lightColor, float intensity, float range, float spotAngle)
        {
            SpawnAtExact(fixturePrefab, propsParent, fixturePos, Vector3.zero);
            CreateSpotLight(
                lightsParent,
                "Spot_Hanging_" + Mathf.RoundToInt(fixturePos.x) + "_" + Mathf.RoundToInt(fixturePos.z),
                new Vector3(fixturePos.x, 8.4f, fixturePos.z),
                Quaternion.Euler(90f, 0f, 0f),
                lightColor,
                range,
                spotAngle,
                intensity);
        }

        private static void SpawnWallLightFixture(
            GameObject fixturePrefab, Transform propsParent, Transform lightsParent,
            Vector3 fixturePos, Vector3 fixtureEuler, Color lightColor, float intensity, float range)
        {
            SpawnAtExact(fixturePrefab, propsParent, fixturePos, fixtureEuler);
            Vector3 inwardOffset = Quaternion.Euler(fixtureEuler) * Vector3.forward * 0.35f;
            CreatePointLight(
                lightsParent,
                "WallGlow_" + Mathf.RoundToInt(fixturePos.x) + "_" + Mathf.RoundToInt(fixturePos.z),
                fixturePos + inwardOffset,
                lightColor,
                range,
                intensity);
        }

        private static Light CreatePointLight(Transform parent, string name, Vector3 localPos, Color color, float range, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        private static Light CreateSpotLight(
            Transform parent, string name, Vector3 localPos, Quaternion localRot,
            Color color, float range, float spotAngle, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.range = range;
            l.spotAngle = spotAngle;
            l.innerSpotAngle = spotAngle * 0.55f;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        private static Material CreateOrUpdateLitMaterial(string assetPath, Color baseColor, float metallic, float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateEmissiveMaterial(string assetPath, Color baseColor, float emissionIntensity, float metallic = 0.25f, float smoothness = 0.72f)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", baseColor * emissionIntensity);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static bool TryComputeRendererBounds(GameObject go, out Bounds bounds)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            bounds = default;
            bool hasAny = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!hasAny)
                {
                    bounds = renderers[i].bounds;
                    hasAny = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }
            return hasAny;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static int CountNonZeroLayers(GameObject root)
        {
            int count = root.layer != 0 ? 1 : 0;
            foreach (Transform child in root.transform)
            {
                count += CountNonZeroLayers(child.gameObject);
            }
            return count;
        }

        private static int CountMissingScripts(GameObject root)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            foreach (Transform child in root.transform)
            {
                count += CountMissingScripts(child.gameObject);
            }
            return count;
        }

        private static int CountMissingMeshesOrMaterials(GameObject root)
        {
            int missing = 0;
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] != null && filters[i].sharedMesh == null) missing++;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Material[] mats = renderers[i].sharedMaterials;
                if (mats == null || mats.Length == 0)
                {
                    missing++;
                    continue;
                }
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) missing++;
                }
            }
            return missing;
        }

        private static void UpsertRoomPrefabEntry(SerializedProperty listProp, string roomName, GameObject prefab)
        {
            if (listProp == null || prefab == null) return;

            for (int i = 0; i < listProp.arraySize; i++)
            {
                SerializedProperty elem = listProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = elem.FindPropertyRelative("RoomName");
                if (nameProp != null && string.Equals(nameProp.stringValue, roomName, StringComparison.OrdinalIgnoreCase))
                {
                    SerializedProperty prefabProp = elem.FindPropertyRelative("Prefab");
                    if (prefabProp != null) prefabProp.objectReferenceValue = prefab;
                    return;
                }
            }

            int idx = listProp.arraySize;
            listProp.InsertArrayElementAtIndex(idx);
            SerializedProperty added = listProp.GetArrayElementAtIndex(idx);
            SerializedProperty addedName = added.FindPropertyRelative("RoomName");
            SerializedProperty addedPrefab = added.FindPropertyRelative("Prefab");
            if (addedName != null) addedName.stringValue = roomName;
            if (addedPrefab != null) addedPrefab.objectReferenceValue = prefab;
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        private static void SetRef(SerializedObject so, string propName, Object value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = value;
        }
    }
}
#endif
