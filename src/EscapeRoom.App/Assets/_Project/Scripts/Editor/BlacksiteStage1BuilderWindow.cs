#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Builder;
using EscapeRoom.App.Input;
using EscapeRoom.App.Player;
using EscapeRoom.App.UI;
using EscapeRoom.App.Views;
using StarterAssets;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EscapeRoom.App.Editor
{
    /// <summary>
    /// 1-click Unity Editor pipeline to assemble BLACKSITE-09 Stage 1 Vertical Slice (LV01 + LV07):
    /// URP HDR, Layer 8, Vietnamese TMP SDF fonts, URP materials, 8 gameplay prefabs, FPS/TPS PlayerRig,
    /// 24m MainMenu backdrop, 1:1:1 Room_01/Room_07 sector prefabs, Scene/Audio wiring, and validation.
    /// </summary>
    public class BlacksiteStage1BuilderWindow : EditorWindow
    {
        private const string PrefabsRoot = "Assets/_Project/Prefabs";
        private const string RoomsPrefabsRoot = "Assets/_Project/Prefabs/Rooms";
        private const string SettingsRoot = "Assets/_Project/Settings";
        private const string MaterialsRoot = "Assets/_Project/Materials";
        private const string FontsSourceRoot = "Assets/_Project/Fonts";
        private const string FontsGeneratedRoot = "Assets/_Project/Fonts/Generated";
        private const string AudioBlacksiteRoot = "Assets/_Project/Audio/Blacksite";
        private const string AudioRoot = "Assets/_Project/Audio";
        private const string WarehousePrefabsRoot = "Assets/_Project/Art/Blacksite/Warehouse/Prefabs";
        private const string IndustrialPropsRoot = "Assets/_Project/Art/Blacksite/IndustrialProps";
        private const string SciFiPropsRoot = "Assets/_Project/Art/Models/SciFi_Props/FBX";
        private const string TerminalRoot = "Assets/_Project/Art/Blacksite/Terminal";
        private const string ControlPanelRoot = "Assets/_Project/Art/Blacksite/ControlPanel";
        private const string RadioArtRoot = "Assets/_Project/Art/Blacksite/Radio";

        private const string SceneGameplayPath = "Assets/_Project/Scenes/Scene_Gameplay.unity";
        private const string SceneMainMenuPath = "Assets/_Project/Scenes/Scene_MainMenu.unity";
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string LiberationFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string StarterPlayerSourcePath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/NestedParentArmature_Unpack.prefab";

        private const string VolGameplayPath = SettingsRoot + "/Vol_Gameplay_Base.asset";
        private const string VolMainMenuPath = SettingsRoot + "/Vol_MainMenu.asset";

        private const string PrefabCipherLockPath = PrefabsRoot + "/CipherLock_Prefab.prefab";
        private const string PrefabDoorPath = PrefabsRoot + "/Door_Prefab.prefab";
        private const string PrefabKeycardPath = PrefabsRoot + "/Keycard_Prefab.prefab";
        private const string PrefabLaserBeamPath = PrefabsRoot + "/LaserBeam_Prefab.prefab";
        private const string PrefabDronePath = PrefabsRoot + "/Drone_Prefab.prefab";
        private const string PrefabClueBoardPath = PrefabsRoot + "/ClueBoard_Prefab.prefab";
        private const string PrefabShapeHolderPath = PrefabsRoot + "/ShapeHolder_Prefab.prefab";
        private const string PrefabEmergencyBeaconPath = PrefabsRoot + "/EmergencyBeacon_Prefab.prefab";
        private const string PrefabWalkieTalkiePath = PrefabsRoot + "/WalkieTalkie_Prefab.prefab";
        private const string PrefabPlayerRigPath = PrefabsRoot + "/PlayerRig_Prefab.prefab";
        private const string PrefabMenuBackdropPath = PrefabsRoot + "/MenuBackdrop_Prefab.prefab";
        private const string PrefabRoom01Path = RoomsPrefabsRoot + "/Room_01.prefab";
        private const string PrefabRoom07Path = RoomsPrefabsRoot + "/Room_07.prefab";

        private const string FontRegularSdfPath = FontsGeneratedRoot + "/IBMPlexSans-Regular SDF.asset";
        private const string FontSemiBoldSdfPath = FontsGeneratedRoot + "/IBMPlexSans-SemiBold SDF.asset";
        private const string FontBoldSdfPath = FontsGeneratedRoot + "/IBMPlexSans-Bold SDF.asset";
        private const string FontMonoSdfPath = FontsGeneratedRoot + "/JetBrainsMono SDF.asset";

        private const int PlayerLayerIndex = 8;
        private const string PlayerLayerName = "Player";

        private static readonly string VietnameseAndAsciiGlyphs = BuildGlyphSet();

        private Vector2 _scrollPos;
        private readonly StringBuilder _logBuilder = new StringBuilder();

        [MenuItem("Tools/EscapeRoom/Build Blacksite Stage 1 (LV01 + LV07)")]
        public static void ShowWindow()
        {
            BlacksiteStage1BuilderWindow window = GetWindow<BlacksiteStage1BuilderWindow>("Blacksite Stage 1");
            window.minSize = new Vector2(540f, 640f);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("BLACKSITE-09 — Stage 1 Vertical Slice Builder (LV01 + LV07)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Builds URP HDR profiles, Layer 8 (Player), Vietnamese SDF fonts, URP materials, 8 gameplay prefabs, " +
                "FPS/TPS PlayerRig, 24m MenuBackdrop, 1:1:1 Room_01 & Room_07 sectors, Scene/Audio wiring, and removes legacy CGY_ATM.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            GUI.backgroundColor = new Color(0.18f, 0.72f, 0.52f);
            if (GUILayout.Button("BUILD BLACKSITE STAGE 1", GUILayout.Height(40f)))
            {
                RunFullPipeline();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Individual Pipeline Steps", EditorStyles.boldLabel);

            DrawStepButton("1. Configure URP, Layer 8 & Vietnamese Fonts", () => RunStep(1, "Configure URP & Fonts", ConfigureUrpLayersAndFonts));
            DrawStepButton("2. Upgrade Blacksite Materials to URP + Lock Mats", () => RunStep(2, "Upgrade URP Materials", UpgradeBlacksiteMaterialsToUrp));
            DrawStepButton("3. Build 8 Gameplay Prefabs", () => RunStep(3, "Build Gameplay Prefabs", BuildGameplayPrefabs));
            DrawStepButton("4. Build PlayerRig_Prefab (TPS/FPS + Flashlight)", () => RunStep(4, "Build PlayerRig Prefab", BuildPlayerRigPrefab));
            DrawStepButton("5. Build MenuBackdrop_Prefab (24m Hallway)", () => RunStep(5, "Build MenuBackdrop", BuildMenuBackdropPrefab));
            DrawStepButton("6. Build Room_01 & Room_07 Prefabs (1:1:1)", () => RunStep(6, "Build Stage 1 Rooms", BuildStage1SectorPrefabs));
            DrawStepButton("7. Wire Gameplay & MainMenu Scenes + Audio", () => RunStep(7, "Wire Scenes & Audio", WireScenesAndAudio));
            DrawStepButton("8. Delete Legacy CGY_ATM & Run Audit", () => RunStep(8, "Delete Legacy ATM & Validate", DeleteLegacyAtmAndValidate));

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
                action?.Invoke();
            }
        }

        private void RunFullPipeline()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = false;
                _logBuilder.Clear();
                AppendLog("[WARN] Unity đang ở Play Mode! Hệ thống vừa tự dừng Play Mode — hãy đợi 1 giây rồi bấm lại BUILD BLACKSITE STAGE 1.");
                EditorUtility.DisplayDialog(
                    "Blacksite Stage 1 Builder",
                    "Không thể Build Scene khi Unity đang Play Mode.\n\nĐã tự động thoát Play Mode — hãy bấm lại 'BUILD BLACKSITE STAGE 1' một lần nữa.",
                    "OK");
                return;
            }

            _logBuilder.Clear();
            AppendLog("=== Starting FULL BLACKSITE-09 Stage 1 Build ===");

            try
            {
                RunInternalStep(0.10f, "1/8 Configuring URP, Layer 8 & Fonts...", ConfigureUrpLayersAndFonts);
                RunInternalStep(0.22f, "2/8 Upgrading materials to URP/Lit...", UpgradeBlacksiteMaterialsToUrp);
                RunInternalStep(0.38f, "3/8 Building 8 gameplay prefabs...", BuildGameplayPrefabs);
                RunInternalStep(0.52f, "4/8 Building PlayerRig_Prefab...", BuildPlayerRigPrefab);
                RunInternalStep(0.64f, "5/8 Building MenuBackdrop_Prefab...", BuildMenuBackdropPrefab);
                RunInternalStep(0.76f, "6/8 Building Room_01 & Room_07 prefabs...", BuildStage1SectorPrefabs);
                RunInternalStep(0.90f, "7/8 Wiring Scene_Gameplay & Scene_MainMenu + Audio...", WireScenesAndAudio);
                RunInternalStep(0.98f, "8/8 Cleaning legacy CGY_ATM & running audit...", DeleteLegacyAtmAndValidate);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                AppendLog("=== BLACKSITE-09 Stage 1 Build COMPLETE ===");
            }
            catch (Exception ex)
            {
                AppendLog("[ERROR] Build failed: " + ex);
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
            AppendLog($"=== Step {stepNumber}: {title} ===");
            try
            {
                EditorUtility.DisplayProgressBar("Blacksite Stage 1 Builder", title, 0.5f);
                action();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                AppendLog($"=== Step {stepNumber} Finished ===");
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
            EditorUtility.DisplayProgressBar("Blacksite Stage 1 Builder", info, progress);
            action();
        }

        private void AppendLog(string line)
        {
            _logBuilder.AppendLine(line);
            Debug.Log("[BlacksiteStage1Builder] " + line);
        }

        // =====================================================================
        // STEP 1: URP HDR, LAYER 8, VOLUME PROFILES & VIETNAMESE TMP FONTS
        // =====================================================================
        public void ConfigureUrpLayersAndFonts()
        {
            EnsureFolder(SettingsRoot);
            EnsureFolder(FontsGeneratedRoot);

            // 1A. TagManager Layer 8 = "Player"
            Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (tagAssets != null && tagAssets.Length > 0)
            {
                SerializedObject tagSo = new SerializedObject(tagAssets[0]);
                SerializedProperty layersProp = tagSo.FindProperty("layers");
                if (layersProp != null && layersProp.arraySize > PlayerLayerIndex)
                {
                    SerializedProperty layer8 = layersProp.GetArrayElementAtIndex(PlayerLayerIndex);
                    layer8.stringValue = PlayerLayerName;
                    tagSo.ApplyModifiedPropertiesWithoutUndo();
                    AppendLog($"[Step 1] Layer {PlayerLayerIndex} set to '{PlayerLayerName}'.");
                }
            }

            // 1B. PC_RPAsset HDR + ColorGradingMode = HDR (1)
            UniversalRenderPipelineAsset rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            if (rpAsset != null)
            {
                SerializedObject rpSo = new SerializedObject(rpAsset);
                SetIntIfFound(rpSo, "m_ColorGradingMode", 1);
                SetBoolIfFound(rpSo, "m_SupportsHDR", true);
                rpSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rpAsset);
                AppendLog("[Step 1] PC_RPAsset HDR & ColorGradingMode = HDR configured.");
            }
            else
            {
                AppendLog("[WARN] PC_RPAsset.asset not found at " + PcRpAssetPath);
            }

            // 1C. Volume Profiles
            CreateOrRebuildVolumeProfile(VolGameplayPath, isMainMenu: false);
            CreateOrRebuildVolumeProfile(VolMainMenuPath, isMainMenu: true);
            AppendLog("[Step 1] Created/updated Vol_Gameplay_Base & Vol_MainMenu.");

            // 1D. Vietnamese SDF Fonts (IBM Plex Sans + JetBrains Mono, 2048x2048 single-atlas)
            TMP_FontAsset regularSdf = CreateOrUpdateSdfFontAsset(
                FontsSourceRoot + "/IBMPlexSans-Regular.ttf",
                FontRegularSdfPath);
            CreateOrUpdateSdfFontAsset(
                FontsSourceRoot + "/IBMPlexSans-SemiBold.ttf",
                FontSemiBoldSdfPath);
            CreateOrUpdateSdfFontAsset(
                FontsSourceRoot + "/IBMPlexSans-Bold.ttf",
                FontBoldSdfPath);
            CreateOrUpdateSdfFontAsset(
                FontsSourceRoot + "/JetBrainsMono.ttf",
                FontMonoSdfPath);

            if (regularSdf != null)
            {
                RegisterTmpFallbackFont(regularSdf);
            }

            // 1E. Export Retro CRT & RPG Iron-Parchment 9-Slice PNG Sprites
            UiSpriteGenerator.ExportAllThemeSprites();
            AppendLog("[Step 1] Exported 9-slice UI sprites to " + UiSpriteGenerator.OutputFolder);
        }

        private static void CreateOrRebuildVolumeProfile(string assetPath, bool isMainMenu)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(assetPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, assetPath);
            }
            else
            {
                for (int i = profile.components.Count - 1; i >= 0; i--)
                {
                    VolumeComponent existing = profile.components[i];
                    if (existing != null)
                    {
                        AssetDatabase.RemoveObjectFromAsset(existing);
                        Object.DestroyImmediate(existing, true);
                    }
                }
                profile.components.Clear();
            }

            Tonemapping tonemap = AddVolumeOverride<Tonemapping>(profile);
            tonemap.mode.Override(TonemappingMode.ACES);

            Bloom bloom = AddVolumeOverride<Bloom>(profile);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(isMainMenu ? 0.55f : 0.45f);
            bloom.scatter.Override(0.68f);
            bloom.highQualityFiltering.Override(true);

            Vignette vignette = AddVolumeOverride<Vignette>(profile);
            vignette.intensity.Override(isMainMenu ? 0.34f : 0.28f);
            vignette.smoothness.Override(0.45f);

            ColorAdjustments colorAdj = AddVolumeOverride<ColorAdjustments>(profile);
            colorAdj.postExposure.Override(isMainMenu ? 0.10f : 0.05f);
            colorAdj.contrast.Override(12f);
            colorAdj.saturation.Override(-8f);
            colorAdj.colorFilter.Override(new Color(0.94f, 0.97f, 1.0f, 1f));

            ChromaticAberration chroma = AddVolumeOverride<ChromaticAberration>(profile);
            chroma.intensity.Override(0.06f);

            FilmGrain grain = AddVolumeOverride<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(isMainMenu ? 0.18f : 0.14f);
            grain.response.Override(0.6f);

            if (isMainMenu)
            {
                DepthOfField dof = AddVolumeOverride<DepthOfField>(profile);
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(6.5f);
                dof.focalLength.Override(50f);
                dof.aperture.Override(4.5f);
            }

            EditorUtility.SetDirty(profile);
        }

        private static T AddVolumeOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T comp = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
            return comp;
        }

        private TMP_FontAsset CreateOrUpdateSdfFontAsset(string sourceTtfPath, string outputAssetPath)
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(sourceTtfPath);
            if (sourceFont == null)
            {
                AppendLog("[WARN] Missing source TTF: " + sourceTtfPath);
                return null;
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outputAssetPath);
            if (existing != null)
            {
                bool needsRebuild = existing.sourceFontFile != sourceFont || existing.atlasWidth < 2048 || existing.atlasHeight < 2048;
                if (!needsRebuild)
                {
                    existing.TryAddCharacters(VietnameseAndAsciiGlyphs, out string missingExisting);
                    EditorUtility.SetDirty(existing);
                    AppendLog($"[Step 1] Updated SDF Font '{outputAssetPath}' (unbaked: {missingExisting?.Length ?? 0}).");
                    return existing;
                }

                AssetDatabase.DeleteAsset(outputAssetPath);
            }

            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                56,
                6,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);

            if (created == null)
            {
                AppendLog("[WARN] TMP_FontAsset.CreateFontAsset returned null for " + sourceTtfPath);
                return null;
            }

            created.name = Path.GetFileNameWithoutExtension(outputAssetPath);
            AssetDatabase.CreateAsset(created, outputAssetPath);

            if (created.atlasTexture != null)
            {
                created.atlasTexture.name = created.name + " Atlas";
                created.atlasTexture.filterMode = FilterMode.Bilinear;
                AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
            }

            if (created.material != null)
            {
                created.material.name = created.name + " Material";
                AssetDatabase.AddObjectToAsset(created.material, created);
            }

            created.TryAddCharacters(VietnameseAndAsciiGlyphs, out string missingCreated);
            EditorUtility.SetDirty(created);
            AppendLog($"[Step 1] Created SDF Font '{outputAssetPath}' (unbaked: {missingCreated?.Length ?? 0}).");
            return created;
        }

        private void RegisterTmpFallbackFont(TMP_FontAsset fallbackFont)
        {
            TMP_Settings tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (tmpSettings != null)
            {
                SerializedObject settingsSo = new SerializedObject(tmpSettings);
                SetRef(settingsSo, "m_defaultFontAsset", fallbackFont);
                SerializedProperty fallbackList = settingsSo.FindProperty("m_fallbackFontAssets");
                AddFontToSerializedListIfMissing(fallbackList, fallbackFont);
                settingsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(tmpSettings);
            }

            TMP_FontAsset liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationFontPath);
            if (liberation != null)
            {
                if (liberation.fallbackFontAssetTable == null)
                {
                    liberation.fallbackFontAssetTable = new List<TMP_FontAsset>();
                }
                if (!liberation.fallbackFontAssetTable.Contains(fallbackFont))
                {
                    liberation.fallbackFontAssetTable.Add(fallbackFont);
                }
                EditorUtility.SetDirty(liberation);
            }

            AppendLog("[Step 1] Registered IBMPlexSans-Regular SDF as default & fallback font.");
        }

        private static void AddFontToSerializedListIfMissing(SerializedProperty listProp, TMP_FontAsset font)
        {
            if (listProp == null || font == null)
            {
                return;
            }

            for (int i = 0; i < listProp.arraySize; i++)
            {
                if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == font)
                {
                    return;
                }
            }

            int idx = listProp.arraySize;
            listProp.InsertArrayElementAtIndex(idx);
            listProp.GetArrayElementAtIndex(idx).objectReferenceValue = font;
        }

        // =====================================================================
        // STEP 2: UPGRADE MATERIALS TO URP/LIT & LOCK MATERIALS
        // =====================================================================
        public void UpgradeBlacksiteMaterialsToUrp()
        {
            EnsureFolder(MaterialsRoot);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' not found.");
            }

            string[] searchFolders =
            {
                "Assets/_Project/Art/Blacksite",
                "Assets/_Project/Art/Models"
            };

            List<string> validFolders = new List<string>();
            foreach (string folder in searchFolders)
            {
                if (AssetDatabase.IsValidFolder(folder))
                {
                    validFolders.Add(folder);
                }
            }

            int convertedCount = 0;
            if (validFolders.Count > 0)
            {
                string[] matGuids = AssetDatabase.FindAssets("t:Material", validFolders.ToArray());
                foreach (string guid in matGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null || mat.shader == urpLit)
                    {
                        continue;
                    }

                    ConvertMaterialToUrpLit(mat, urpLit);
                    convertedCount++;
                }
            }

            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Green.mat", ParseHex("#10B981"), 2.4f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Emerald.mat", ParseHex("#10B981"), 2.8f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Red.mat", ParseHex("#EF4444"), 2.6f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Purple.mat", ParseHex("#A855F7"), 2.4f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Yellow.mat", ParseHex("#F59E0B"), 2.4f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Cyan.mat", ParseHex("#06B6D4"), 2.4f);
            CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Portal_Glow.mat", ParseHex("#E0F7FF"), 4.5f, 0f, 0.9f);
            EnsureTerminalAndControlPanelMaterials();

            AppendLog($"[Step 2] Converted {convertedCount} materials to URP/Lit and verified Lock/Terminal/ControlPanel/Portal materials.");
        }

        private static (Material terminalMat, Material controlPanelMat) EnsureTerminalAndControlPanelMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // Ensure DirectX normal map is imported as NormalMap before assigning to _BumpMap
            string normalPath = TerminalRoot + "/textures/Material__27_Normal_DirectX.png";
            TextureImporter normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
            {
                normalImporter.textureType = TextureImporterType.NormalMap;
                normalImporter.SaveAndReimport();
            }

            Material terminalMat = LoadOrCreateUrpLitMaterial(MaterialsRoot + "/Mat_Terminal_01.mat", urpLit);
            Texture termBase = AssetDatabase.LoadAssetAtPath<Texture>(TerminalRoot + "/textures/Material__27_Base_color.png");
            Texture termNormal = AssetDatabase.LoadAssetAtPath<Texture>(normalPath);
            Texture termMetal = AssetDatabase.LoadAssetAtPath<Texture>(TerminalRoot + "/textures/Material__27_Metallic.png");
            Texture termAo = AssetDatabase.LoadAssetAtPath<Texture>(TerminalRoot + "/textures/Material__27_Mixed_AO.png");

            terminalMat.SetColor("_BaseColor", Color.white);
            EnforceOpaqueUrpSettings(terminalMat);
            if (termBase != null) terminalMat.SetTexture("_BaseMap", termBase);
            if (termNormal != null)
            {
                terminalMat.SetTexture("_BumpMap", termNormal);
                terminalMat.SetFloat("_BumpScale", 1.0f);
                terminalMat.EnableKeyword("_NORMALMAP");
            }
            if (termMetal != null)
            {
                terminalMat.SetTexture("_MetallicGlossMap", termMetal);
                terminalMat.SetFloat("_Metallic", 0.85f);
                terminalMat.SetFloat("_Smoothness", 0.55f);
                terminalMat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                terminalMat.SetFloat("_Metallic", 0.65f);
                terminalMat.SetFloat("_Smoothness", 0.55f);
            }
            if (termAo != null)
            {
                terminalMat.SetTexture("_OcclusionMap", termAo);
                terminalMat.SetFloat("_OcclusionStrength", 1.0f);
            }
            EditorUtility.SetDirty(terminalMat);

            Material controlPanelMat = LoadOrCreateUrpLitMaterial(MaterialsRoot + "/Mat_ControlPanel.mat", urpLit);
            Texture cpBase = AssetDatabase.LoadAssetAtPath<Texture>(ControlPanelRoot + "/Control Panel.fbm/Base.png");
            Texture cpEmissive = AssetDatabase.LoadAssetAtPath<Texture>(ControlPanelRoot + "/Control Panel.fbm/emissive.png");
            controlPanelMat.SetColor("_BaseColor", Color.white);
            EnforceOpaqueUrpSettings(controlPanelMat);
            controlPanelMat.SetFloat("_Metallic", 0.45f);
            controlPanelMat.SetFloat("_Smoothness", 0.55f);
            if (cpBase != null) controlPanelMat.SetTexture("_BaseMap", cpBase);
            if (cpEmissive != null)
            {
                controlPanelMat.EnableKeyword("_EMISSION");
                controlPanelMat.SetTexture("_EmissionMap", cpEmissive);
                controlPanelMat.SetColor("_EmissionColor", Color.white * 1.8f);
                controlPanelMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(controlPanelMat);

            return (terminalMat, controlPanelMat);
        }

        private static Material LoadOrCreateUrpLitMaterial(string assetPath, Shader urpLit)
        {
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
            return mat;
        }

        private static void ConvertMaterialToUrpLit(Material mat, Shader urpLit)
        {
            Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            Vector2 texScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
            Vector2 texOffset = mat.HasProperty("_MainTex") ? mat.GetTextureOffset("_MainTex") : Vector2.zero;
            Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
            float bumpScale = mat.HasProperty("_BumpScale") ? mat.GetFloat("_BumpScale") : 1f;
            float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
            float smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.35f;
            Texture emissionMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;
            Color emissionColor = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
            bool wasEmissive = mat.IsKeywordEnabled("_EMISSION") || emissionColor.maxColorComponent > 0.01f || emissionMap != null;

            mat.shader = urpLit;
            mat.SetColor("_BaseColor", color);
            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
                mat.SetTextureScale("_BaseMap", texScale);
                mat.SetTextureOffset("_BaseMap", texOffset);
            }
            if (bumpMap != null)
            {
                mat.SetTexture("_BumpMap", bumpMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (wasEmissive)
            {
                mat.EnableKeyword("_EMISSION");
                if (emissionMap != null)
                {
                    mat.SetTexture("_EmissionMap", emissionMap);
                }
                mat.SetColor("_EmissionColor", emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(mat);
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

        // =====================================================================
        // STEP 3: BUILD 8 GAMEPLAY PREFABS
        // =====================================================================
        public void BuildGameplayPrefabs()
        {
            EnsureFolder(PrefabsRoot);
            EnsureFolder(MaterialsRoot);

            Material darkSteelMat = CreateOrUpdateLitMaterial(MaterialsRoot + "/Mat_Blacksite_Steel.mat", ParseHex("#1E293B"), 0.75f, 0.52f);
            Material darkSlateMat = CreateOrUpdateLitMaterial(MaterialsRoot + "/Mat_Blacksite_Slate.mat", ParseHex("#0F172A"), 0.20f, 0.35f);
            Material laserBeamMat = CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Blacksite_Laser.mat", ParseHex("#FF2233"), 4.2f, 0f, 0.9f);
            Material shapeNeutralMat = CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Shape_Neutral.mat", ParseHex("#38BDF8"), 1.6f, 0.3f, 0.8f);
            Material keycardGlowMat = CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Keycard_Glow.mat", ParseHex("#F59E0B"), 1.8f, 0.4f, 0.85f);

            Material matRed = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Red.mat");
            if (matRed == null) matRed = CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Red.mat", ParseHex("#EF4444"), 2.6f);
            Material matCyan = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Cyan.mat");
            if (matCyan == null) matCyan = CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Cyan.mat", ParseHex("#06B6D4"), 2.4f);

            TMP_FontAsset fontRegular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontRegularSdfPath);
            TMP_FontAsset fontMono = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontMonoSdfPath);
            if (fontMono == null) fontMono = fontRegular;

            BuildCipherLockPrefab(darkSteelMat, darkSlateMat, matCyan, fontMono);
            BuildDoorPrefab(darkSteelMat, matRed);
            BuildKeycardPrefab(darkSteelMat, keycardGlowMat);
            BuildLaserBeamPrefab(darkSteelMat, laserBeamMat, matRed);
            BuildDronePrefab(darkSteelMat, matRed);
            BuildClueBoardPrefab(darkSteelMat, darkSlateMat, matCyan, fontRegular);
            BuildShapeHolderPrefab(shapeNeutralMat);
            BuildEmergencyBeaconPrefab(darkSteelMat, matRed);
            BuildWalkieTalkiePrefab(darkSteelMat, darkSlateMat, keycardGlowMat, matCyan);

            AppendLog("[Step 3] Built all 9 gameplay prefabs in " + PrefabsRoot);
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

        private void BuildCipherLockPrefab(Material steelMat, Material slateMat, Material cyanMat, TMP_FontAsset font)
        {
            GameObject root = new GameObject("CipherLock_Prefab");
            try
            {
                (Material terminalMat, Material _) = EnsureTerminalAndControlPanelMaterials();

                BoxCollider col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.85f, 0f);
                col.size = new Vector3(1.05f, 1.70f, 0.85f);

                // Grounded Terminal_01.fbx computer lock station at Y=0, front facing +Z inward
                GameObject chassisPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TerminalRoot + "/source/Terminal_01.fbx");
                if (chassisPrefab == null)
                {
                    chassisPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_Computer.fbx");
                }
                GameObject chassis = InstantiateOrCreateFallback(chassisPrefab, root.transform, "Chassis", PrimitiveType.Cube, terminalMat, new Vector3(0.90f, 1.65f, 0.60f));
                NormalizeAndGroundOnY(chassis, 1.65f, true);
                ForceApplyMaterial(chassis, terminalMat);

                // Glowing ColorBeacon strip cleanly above terminal
                GameObject beacon = CreatePrimitiveChild("ColorBeacon", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 1.72f, 0.18f), Vector3.zero, new Vector3(0.76f, 0.07f, 0.07f), cyanMat);
                MeshRenderer beaconRenderer = beacon.GetComponent<MeshRenderer>();

                // ScreenPanel (WorldSpace Canvas rotated 180 on Y so TMP -Z faces +Z inward toward player)
                GameObject screenPanel = new GameObject("ScreenPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                screenPanel.transform.SetParent(root.transform, false);
                screenPanel.transform.localPosition = new Vector3(0f, 1.28f, 0.34f);
                screenPanel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                screenPanel.transform.localScale = Vector3.one * 0.001f;

                RectTransform canvasRt = screenPanel.GetComponent<RectTransform>();
                canvasRt.sizeDelta = new Vector2(560f, 260f);
                Canvas canvas = screenPanel.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;

                // Outer #38BDF8 border frame + inner dark slate glass panel
                GameObject borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
                borderGo.transform.SetParent(screenPanel.transform, false);
                RectTransform borderRt = borderGo.GetComponent<RectTransform>();
                borderRt.anchorMin = Vector2.zero;
                borderRt.anchorMax = Vector2.one;
                borderRt.offsetMin = Vector2.zero;
                borderRt.offsetMax = Vector2.zero;
                borderGo.GetComponent<Image>().color = ParseHex("#38BDF8");

                GameObject screenBg = new GameObject("Background", typeof(RectTransform), typeof(Image));
                screenBg.transform.SetParent(screenPanel.transform, false);
                RectTransform bgRt = screenBg.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = new Vector2(5f, 5f);
                bgRt.offsetMax = new Vector2(-5f, -5f);
                screenBg.GetComponent<Image>().color = new Color(0.025f, 0.055f, 0.095f, 0.96f);

                GameObject textGo = new GameObject("ScreenText", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGo.transform.SetParent(screenPanel.transform, false);
                RectTransform textRt = textGo.GetComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(22f, 16f);
                textRt.offsetMax = new Vector2(-22f, -16f);

                TextMeshProUGUI screenTmp = textGo.GetComponent<TextMeshProUGUI>();
                if (font != null)
                {
                    screenTmp.font = font;
                }
                screenTmp.text = "LOCKED\n[E] ACCESS";
                screenTmp.fontSize = 40f;
                screenTmp.enableAutoSizing = true;
                screenTmp.fontSizeMin = 22f;
                screenTmp.fontSizeMax = 46f;
                screenTmp.textWrappingMode = TextWrappingModes.Normal;
                screenTmp.alignment = TextAlignmentOptions.Center;
                screenTmp.color = ParseHex("#38BDF8");

                // Focused SpotLight aimed at terminal screen for dark {ESC} visibility
                Light matchBeaconLight = CreateSpotLight(
                    root.transform,
                    "LockBeaconLight",
                    new Vector3(0f, 2.35f, 0.85f),
                    Quaternion.LookRotation(new Vector3(0f, 1.25f, 0.15f) - new Vector3(0f, 2.35f, 0.85f)),
                    ParseHex("#06B6D4"),
                    5.0f,
                    56f,
                    6.5f);

                AtmView atmView = root.AddComponent<AtmView>();
                SerializedObject so = new SerializedObject(atmView);
                SetRef(so, "_screenPanel", screenPanel);
                SetRef(so, "_screenText", screenTmp);
                SetRef(so, "_accentRenderer", beaconRenderer);
                SetRef(so, "_matchBeaconLight", matchBeaconLight);
                SetRef(so, "_chassisTransform", chassis.transform);
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabCipherLockPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildDoorPrefab(Material steelMat, Material redMat)
        {
            GameObject root = new GameObject("Door_Prefab");
            try
            {
                SpatialAudioEmitter emitter = ConfigureSpatialAudioEmitter(root, 2f, 18f, 0.85f);

                GameObject leftLeaf = CreatePrimitiveChild("DoorLeaf_L", PrimitiveType.Cube, root.transform,
                    new Vector3(-0.465f, 1.20f, 0f), Vector3.zero, new Vector3(0.93f, 2.40f, 0.18f), steelMat);
                GameObject rightLeaf = CreatePrimitiveChild("DoorLeaf_R", PrimitiveType.Cube, root.transform,
                    new Vector3(0.465f, 1.20f, 0f), Vector3.zero, new Vector3(0.93f, 2.40f, 0.18f), steelMat);

                GameObject statusBar = CreatePrimitiveChild("StatusBar", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 2.46f, -0.11f), Vector3.zero, new Vector3(1.55f, 0.12f, 0.08f), redMat);

                Light statusLight = CreatePointLight(root.transform, "StatusLight", new Vector3(0f, 2.50f, -0.25f), ParseHex("#EF4444"), 3.2f, 2.0f);

                AudioClip slideClip = LoadAudioClip(AudioBlacksiteRoot + "/enginestart.wav");
                AudioClip lockedClip = LoadAudioClip(AudioBlacksiteRoot + "/incorrect-sfx.mp3");

                DoorView doorView = root.AddComponent<DoorView>();
                SerializedObject so = new SerializedObject(doorView);
                SetRef(so, "_leftWing", leftLeaf.transform);
                SetRef(so, "_rightWing", rightLeaf.transform);
                SetFloatIfFound(so, "_wingSlideDistance", 0.95f);
                SetRef(so, "_statusBarRenderer", statusBar.GetComponent<MeshRenderer>());
                SetRef(so, "_statusLight", statusLight);
                SetRef(so, "_audioEmitter", emitter);
                SetRef(so, "_doorSlideClip", slideClip);
                SetRef(so, "_doorLockedClip", lockedClip);
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabDoorPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildKeycardPrefab(Material steelMat, Material glowMat)
        {
            GameObject root = new GameObject("Keycard_Prefab");
            try
            {
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.85f, 0f);
                col.size = new Vector3(0.85f, 1.50f, 0.85f);

                // Grounded pedestal (Y=0..0.72) so keycard never floats in empty air
                CreatePrimitiveChild("PedestalBase", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.36f, 0f), Vector3.zero, new Vector3(0.42f, 0.36f, 0.42f), steelMat);
                CreatePrimitiveChild("PedestalCap", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(0.48f, 0.03f, 0.48f), glowMat);

                GameObject cardPivot = new GameObject("CardMesh");
                cardPivot.transform.SetParent(root.transform, false);
                cardPivot.transform.localPosition = new Vector3(0f, 0.95f, 0f);

                GameObject cardModel = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_KeyCard.fbx");
                GameObject cardVisual = InstantiateOrCreateFallback(cardModel, cardPivot.transform, "KeyCardVisual", PrimitiveType.Cube, glowMat, new Vector3(0.24f, 0.16f, 0.02f));
                FitToMaxDimension(cardVisual, 0.34f);
                cardVisual.transform.localPosition = Vector3.zero;
                cardVisual.transform.localRotation = Quaternion.Euler(22f, 0f, 12f);

                CreateSpotLight(root.transform, "CardSpotLight", new Vector3(0f, 1.85f, 0f),
                    Quaternion.Euler(90f, 0f, 0f), ParseHex("#F59E0B"), 3.2f, 45f, 3.6f);

                KeycardView keycardView = root.AddComponent<KeycardView>();
                SerializedObject so = new SerializedObject(keycardView);
                SetRef(so, "_cardMeshTransform", cardPivot.transform);
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabKeycardPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildLaserBeamPrefab(Material steelMat, Material laserMat, Material redMat)
        {
            GameObject root = new GameObject("LaserBeam_Prefab");
            try
            {
                SpatialAudioEmitter emitter = ConfigureSpatialAudioEmitter(root, 1.8f, 14f, 0.55f);

                // Pylons sit OUTSIDE BeamVisual so pylons remain visible when laser cycles OFF
                BuildLaserPylon("Pylon_L", -2.68f, root.transform, steelMat, redMat);
                BuildLaserPylon("Pylon_R", 2.68f, root.transform, steelMat, redMat);

                GameObject beamVisual = new GameObject("BeamVisual");
                beamVisual.transform.SetParent(root.transform, false);

                float[] beamHeights = { 0.45f, 0.95f, 1.45f, 1.95f };
                for (int i = 0; i < beamHeights.Length; i++)
                {
                    CreatePrimitiveChild("Beam_" + i, PrimitiveType.Cube, beamVisual.transform,
                        new Vector3(0f, beamHeights[i], 0f), Vector3.zero, new Vector3(5.36f, 0.045f, 0.045f), laserMat);
                }

                AudioClip humClip = LoadAudioClip(AudioBlacksiteRoot + "/background_rumble.wav");
                AudioClip toggleClip = LoadAudioClip(AudioBlacksiteRoot + "/pressure_release_01.wav");

                LaserView laserView = root.AddComponent<LaserView>();
                SerializedObject so = new SerializedObject(laserView);
                SetRef(so, "_beamVisual", beamVisual);
                SetRef(so, "_audioEmitter", emitter);
                SetRef(so, "_beamHumLoopClip", humClip);
                SetRef(so, "_beamToggleClip", toggleClip);
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabLaserBeamPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private static void BuildLaserPylon(string name, float xPos, Transform parent, Material steelMat, Material redMat)
        {
            GameObject pylon = CreatePrimitiveChild(name, PrimitiveType.Cube, parent,
                new Vector3(xPos, 1.20f, 0f), Vector3.zero, new Vector3(0.18f, 2.40f, 0.18f), steelMat);
            CreatePrimitiveChild("BeaconCap", PrimitiveType.Sphere, pylon.transform,
                new Vector3(0f, 0.52f, 0f), Vector3.zero, new Vector3(0.65f, 0.07f, 0.65f), redMat);
        }

        private void BuildDronePrefab(Material steelMat, Material redMat)
        {
            GameObject root = new GameObject("Drone_Prefab");
            try
            {
                SpatialAudioEmitter emitter = ConfigureSpatialAudioEmitter(root, 2.0f, 16f, 0.70f);

                GameObject visualRoot = new GameObject("VisualRoot");
                visualRoot.transform.SetParent(root.transform, false);

                GameObject droneFbx = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Enemy_EyeDrone.fbx");
                GameObject hull = InstantiateOrCreateFallback(droneFbx, visualRoot.transform, "DroneHull", PrimitiveType.Sphere, steelMat, new Vector3(0.68f, 0.68f, 0.68f));
                FitToMaxDimension(hull, 0.78f);
                hull.transform.localPosition = new Vector3(0f, 1.60f, 0f);

                GameObject eye = CreatePrimitiveChild("Eye", PrimitiveType.Sphere, visualRoot.transform,
                    new Vector3(0f, 1.60f, 0.34f), Vector3.zero, new Vector3(0.20f, 0.20f, 0.16f), redMat);

                Light scanSpot = CreateSpotLight(visualRoot.transform, "ScanSpotLight", new Vector3(0f, 1.45f, 0.22f),
                    Quaternion.Euler(75f, 0f, 0f), ParseHex("#EF4444"), 9.5f, 48f, 4.5f);

                AudioClip fanLoop = LoadAudioClip(AudioBlacksiteRoot + "/Fan_St.wav");

                DroneView droneView = root.AddComponent<DroneView>();
                SerializedObject so = new SerializedObject(droneView);
                SetRef(so, "_eyeRenderer", eye.GetComponent<MeshRenderer>());
                SetRef(so, "_visualRoot", visualRoot.transform);
                SetRef(so, "_scanSpotLight", scanSpot);
                SetRef(so, "_audioEmitter", emitter);
                SetRef(so, "_fanLoopClip", fanLoop);
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabDronePath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildClueBoardPrefab(Material steelMat, Material slateMat, Material cyanMat, TMP_FontAsset font)
        {
            GameObject root = new GameObject("ClueBoard_Prefab");
            try
            {
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.center = Vector3.zero;
                col.size = new Vector3(1.56f, 1.00f, 0.24f);

                CreatePrimitiveChild("Frame", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0f, -0.03f), Vector3.zero, new Vector3(1.54f, 0.98f, 0.05f), steelMat);
                CreatePrimitiveChild("BackingPanel", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0f, -0.005f), Vector3.zero, new Vector3(1.44f, 0.88f, 0.02f), slateMat);

                GameObject highlight = CreatePrimitiveChild("HighlightIndicator", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0.47f, 0.01f), Vector3.zero, new Vector3(1.48f, 0.04f, 0.03f), cyanMat);

                // WorldSpace Canvas rotated (0,180,0) so TMP front (-Z) faces +Z (away from wall into room)
                GameObject clueCanvasGo = new GameObject("ClueCanvas", typeof(RectTransform), typeof(Canvas));
                clueCanvasGo.transform.SetParent(root.transform, false);
                clueCanvasGo.transform.localPosition = new Vector3(0f, 0f, 0.025f);
                clueCanvasGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                clueCanvasGo.transform.localScale = Vector3.one * 0.001f;

                RectTransform canvasRt = clueCanvasGo.GetComponent<RectTransform>();
                canvasRt.sizeDelta = new Vector2(1400f, 840f);
                clueCanvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

                GameObject textGo = new GameObject("ClueText", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGo.transform.SetParent(clueCanvasGo.transform, false);
                RectTransform textRt = textGo.GetComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(48f, 40f);
                textRt.offsetMax = new Vector2(-48f, -40f);

                TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
                if (font != null)
                {
                    tmp.font = font;
                }
                tmp.text = "BLACKSITE-09 — BRIEFING";
                tmp.fontSize = 44f;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 24f;
                tmp.fontSizeMax = 52f;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.alignment = TextAlignmentOptions.Left;
                tmp.color = ParseHex("#E2E8F0");

                ClueBoardView clueView = root.AddComponent<ClueBoardView>();
                SerializedObject so = new SerializedObject(clueView);
                SetRef(so, "_clueText", tmp);
                SetRef(so, "_highlightIndicator", highlight);
                SetStringIfFound(so, "_entityId", "CLUE_BOARD");
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabClueBoardPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildShapeHolderPrefab(Material shapeMat)
        {
            GameObject root = new GameObject("ShapeHolder_Prefab");
            try
            {
                GameObject cube = CreatePrimitiveChild("Cube", PrimitiveType.Cube, root.transform,
                    Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), shapeMat);
                GameObject sphere = CreatePrimitiveChild("Sphere", PrimitiveType.Sphere, root.transform,
                    Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), shapeMat);
                GameObject cylinder = CreatePrimitiveChild("Cylinder", PrimitiveType.Cylinder, root.transform,
                    Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.16f, 0.28f), shapeMat);
                GameObject capsule = CreatePrimitiveChild("Capsule", PrimitiveType.Capsule, root.transform,
                    Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.18f, 0.24f), shapeMat);

                ShapeHolderView view = root.AddComponent<ShapeHolderView>();
                SerializedObject so = new SerializedObject(view);
                SetRef(so, "_cubeObject", cube);
                SetRef(so, "_sphereObject", sphere);
                SetRef(so, "_cylinderObject", cylinder);
                SetRef(so, "_capsuleObject", capsule);
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabShapeHolderPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildWalkieTalkiePrefab(Material steelMat, Material slateMat, Material amberMat, Material cyanMat)
        {
            GameObject root = new GameObject("WalkieTalkie_Root");
            GameObject customModel = null;
            if (AssetDatabase.IsValidFolder(RadioArtRoot))
            {
                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { RadioArtRoot });
                if (guids != null && guids.Length > 0)
                {
                    string modelPath = AssetDatabase.GUIDToAssetPath(guids[0]);
                    customModel = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                }
            }

            if (customModel != null)
            {
                GameObject meshInst = PrefabUtility.InstantiatePrefab(customModel, root.transform) as GameObject;
                if (meshInst == null) meshInst = Object.Instantiate(customModel, root.transform);
                meshInst.name = "WalkieTalkie_Mesh";
                NormalizeAndGroundOnY(meshInst, 0.26f, centerXZ: true);
                ApplyMaterialIfMissingOrNonUrp(meshInst, steelMat);
            }
            else
            {
                // Multi-part tactical walkie-talkie with base strictly at y = 0.000m (zero floating)
                CreatePrimitiveChild("Body", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.085f, 0f), Vector3.zero, new Vector3(0.075f, 0.17f, 0.045f), slateMat);
                CreatePrimitiveChild("GripSide", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.060f, 0f), Vector3.zero, new Vector3(0.080f, 0.09f, 0.036f), steelMat);
                CreatePrimitiveChild("LcdScreen", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.125f, 0.021f), Vector3.zero, new Vector3(0.052f, 0.038f, 0.006f), cyanMat);
                CreatePrimitiveChild("SpeakerGrille", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.060f, 0.021f), Vector3.zero, new Vector3(0.054f, 0.058f, 0.005f), steelMat);
                CreatePrimitiveChild("PttButton", PrimitiveType.Cube, root.transform, new Vector3(-0.040f, 0.105f, 0f), Vector3.zero, new Vector3(0.010f, 0.038f, 0.022f), amberMat);
                CreatePrimitiveChild("Knob_Freq", PrimitiveType.Cylinder, root.transform, new Vector3(0.016f, 0.180f, 0f), Vector3.zero, new Vector3(0.018f, 0.012f, 0.018f), steelMat);
                CreatePrimitiveChild("Antenna", PrimitiveType.Cylinder, root.transform, new Vector3(-0.022f, 0.240f, -0.006f), Vector3.zero, new Vector3(0.010f, 0.075f, 0.010f), slateMat);
            }

            GameObject ledObj = CreatePrimitiveChild("SignalLed", PrimitiveType.Sphere, root.transform, new Vector3(0.026f, 0.162f, 0.022f), Vector3.zero, new Vector3(0.014f, 0.014f, 0.014f), amberMat);
            Light ledLight = CreatePointLight(root.transform, "LedGlow", new Vector3(0f, 0.20f, 0.06f), ParseHex("#F59E0B"), 1.8f, 2.0f);

            GameObject highlight = CreatePrimitiveChild("HighlightHalo", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.005f, 0f), Vector3.zero, new Vector3(0.24f, 0.004f, 0.24f), cyanMat);
            Collider haloCol = highlight.GetComponent<Collider>();
            if (haloCol != null) DestroyImmediate(haloCol);
            highlight.SetActive(false);

            SpatialAudioEmitter emitter = ConfigureSpatialAudioEmitter(root, minDist: 1.5f, maxDist: 12f, volume: 0.55f);
            WalkieTalkiePickupView pickupView = root.AddComponent<WalkieTalkiePickupView>();
            SerializedObject pvSo = new SerializedObject(pickupView);
            SetRef(pvSo, "_ledLight", ledLight);
            SetRef(pvSo, "_ledRenderer", ledObj.GetComponent<Renderer>());
            SetRef(pvSo, "_highlightIndicator", highlight);
            SetRef(pvSo, "_spatialEmitter", emitter);
            pvSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabWalkieTalkiePath);
            DestroyImmediate(root);
        }

        private void BuildEmergencyBeaconPrefab(Material steelMat, Material redMat)
        {
            GameObject root = new GameObject("EmergencyBeacon_Prefab");
            try
            {
                CreatePrimitiveChild("BaseHousing", PrimitiveType.Cylinder, root.transform,
                    Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.04f, 0.24f), steelMat);
                GameObject bulb = CreatePrimitiveChild("Bulb", PrimitiveType.Sphere, root.transform,
                    new Vector3(0f, 0.09f, 0f), Vector3.zero, new Vector3(0.16f, 0.18f, 0.16f), redMat);

                GameObject rotor = new GameObject("Rotor");
                rotor.transform.SetParent(root.transform, false);
                rotor.transform.localPosition = new Vector3(0f, 0.10f, 0f);

                Light beaconLight = CreateSpotLight(rotor.transform, "BeaconLight", Vector3.zero,
                    Quaternion.Euler(15f, 0f, 0f), ParseHex("#EF4444"), 11f, 55f, 3.2f);

                EmergencyBeaconLight beacon = root.AddComponent<EmergencyBeaconLight>();
                SerializedObject so = new SerializedObject(beacon);
                SetRef(so, "_rotorTransform", rotor.transform);
                SetRef(so, "_beaconLight", beaconLight);
                SetRef(so, "_bulbRenderer", bulb.GetComponent<MeshRenderer>());
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PrefabEmergencyBeaconPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // =====================================================================
        // STEP 4: BUILD PLAYERRIG PREFAB (TPS/FPS + FLASHLIGHT + LAYER 8)
        // =====================================================================
        public void BuildPlayerRigPrefab()
        {
            EnsureFolder(PrefabsRoot);
            GameObject starterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StarterPlayerSourcePath);
            if (starterPrefab == null)
            {
                throw new FileNotFoundException("Starter Assets player prefab not found: " + StarterPlayerSourcePath);
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(starterPrefab) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException("Failed to instantiate NestedParentArmature_Unpack.prefab.");
            }

            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = "PlayerRig_Prefab";

                // Remove StarterAssets UI_EventSystem so Scene_Gameplay keeps a single EventSystem
                Transform oldEventSystem = instance.transform.Find("UI_EventSystem");
                if (oldEventSystem != null)
                {
                    DestroyImmediate(oldEventSystem.gameObject);
                }

                Transform armatureTf = instance.transform.Find("PlayerArmature");
                if (armatureTf == null)
                {
                    throw new InvalidOperationException("PlayerArmature child missing inside NestedParentArmature_Unpack.");
                }

                Transform camRootTf = armatureTf.Find("PlayerCameraRoot");
                if (camRootTf == null)
                {
                    GameObject camRootGo = new GameObject("PlayerCameraRoot");
                    camRootTf = camRootGo.transform;
                    camRootTf.SetParent(armatureTf, false);
                }
                camRootTf.localPosition = new Vector3(0f, 1.375f, 0f);

                // Layer 8 = Player on root & PlayerArmature (avoids camera obstacle self-collision)
                instance.layer = PlayerLayerIndex;
                SetLayerRecursively(armatureTf.gameObject, PlayerLayerIndex);

                // CharacterController & ThirdPersonController tuning
                CharacterController cc = armatureTf.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.radius = 0.28f;
                    cc.height = 1.80f;
                    cc.center = new Vector3(0f, 0.93f, 0f);
                }

                ThirdPersonController tpc = armatureTf.GetComponent<ThirdPersonController>();
                if (tpc != null)
                {
                    tpc.MoveSpeed = 3.4f;
                    tpc.SprintSpeed = 5.4f;
                    tpc.JumpHeight = 0f;
                    tpc.TopClamp = 80f;
                    tpc.BottomClamp = -80f;
                    tpc.GroundedOffset = -0.14f;
                    tpc.GroundedRadius = 0.28f;
                    tpc.GroundLayers = 1; // Layer 0 Default
                    tpc.FootstepAudioVolume = 0.45f;
                    tpc.CinemachineCameraTarget = camRootTf.gameObject;

                    AudioClip step1 = LoadAudioClip(AudioBlacksiteRoot + "/footstep.wav");
                    AudioClip step2 = LoadAudioClip(AudioBlacksiteRoot + "/walk-on-gravel-sfx.mp3");
                    List<AudioClip> clips = new List<AudioClip>();
                    if (step1 != null) clips.Add(step1);
                    if (step2 != null) clips.Add(step2);
                    if (clips.Count > 0)
                    {
                        tpc.FootstepAudioClips = clips.ToArray();
                    }

                    AudioClip landClip = LoadAudioClip(AudioBlacksiteRoot + "/landing-sfx.mp3");
                    if (landClip != null)
                    {
                        tpc.LandingAudioClip = landClip;
                    }

                    // Persist via SerializedObject so Unity prefab serializer guarantees all values stay intact
                    SerializedObject tpcSo = new SerializedObject(tpc);
                    SetFloatIfFound(tpcSo, "MoveSpeed", 3.4f);
                    SetFloatIfFound(tpcSo, "SprintSpeed", 5.4f);
                    SetFloatIfFound(tpcSo, "JumpHeight", 0f);
                    SetFloatIfFound(tpcSo, "TopClamp", 80f);
                    SetFloatIfFound(tpcSo, "BottomClamp", -80f);
                    SetFloatIfFound(tpcSo, "GroundedOffset", -0.14f);
                    SetFloatIfFound(tpcSo, "GroundedRadius", 0.28f);
                    SetIntIfFound(tpcSo, "GroundLayers.m_Bits", 1);
                    tpcSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // Restore StarterAssets.inputactions on PlayerInput (UnpackPrefabInstance clears m_Actions)
                PlayerInput playerInput = armatureTf.GetComponent<PlayerInput>();
                InputActionAsset starterActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                    "Assets/Starter Assets/Runtime/InputSystem/StarterAssets.inputactions");
                if (playerInput != null && starterActions != null)
                {
                    playerInput.actions = starterActions;
                    playerInput.defaultActionMap = "Player";
                    playerInput.defaultControlScheme = "KeyboardMouse";
                    playerInput.notificationBehavior = PlayerNotifications.SendMessages;
                    playerInput.neverAutoSwitchControlSchemes = false;

                    SerializedObject piSo = new SerializedObject(playerInput);
                    SetRef(piSo, "m_Actions", starterActions);
                    SerializedProperty defaultMapProp = piSo.FindProperty("m_DefaultActionMap");
                    if (defaultMapProp != null) defaultMapProp.stringValue = "Player";
                    SerializedProperty defaultSchemeProp = piSo.FindProperty("m_DefaultControlScheme");
                    if (defaultSchemeProp != null) defaultSchemeProp.stringValue = "KeyboardMouse";
                    piSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(playerInput);
                }

                // Flashlight attached to PlayerCameraRoot so pitch tracks view cleanly
                GameObject flashlightRoot = new GameObject("FlashlightRoot");
                flashlightRoot.transform.SetParent(camRootTf, false);
                flashlightRoot.transform.localPosition = new Vector3(0.28f, -0.26f, 0.30f);
                flashlightRoot.transform.localRotation = Quaternion.identity;

                GameObject flashlightModel = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Art/Blacksite/Flashlight/Misc/Flashlight.FBX");
                if (flashlightModel != null)
                {
                    GameObject meshGo = InstantiateOrCreateFallback(flashlightModel, flashlightRoot.transform, "FlashlightMesh", PrimitiveType.Cylinder, null, new Vector3(0.04f, 0.11f, 0.04f));
                    FitToMaxDimension(meshGo, 0.24f);
                    meshGo.transform.localPosition = Vector3.zero;
                    meshGo.transform.localRotation = Quaternion.Euler(86f, -8f, 0f);
                    SetLayerRecursively(meshGo, PlayerLayerIndex);
                }

                CreateSpotLight(flashlightRoot.transform, "FlashlightSpot", new Vector3(0f, 0f, 0.16f),
                    Quaternion.identity, ParseHex("#FFF7E6"), 24f, 54f, 18f, LightShadows.Soft);

                // Cinemachine 3 PlayerFollowCamera
                Transform vcamTf = instance.transform.Find("PlayerFollowCamera");
                CinemachineCamera vcam = vcamTf != null ? vcamTf.GetComponent<CinemachineCamera>() : null;
                CinemachineThirdPersonFollow tpsFollow = null;
                if (vcam != null)
                {
                    vcam.Target.TrackingTarget = camRootTf;
                    LensSettings lens = vcam.Lens;
                    lens.FieldOfView = 65f;
                    lens.NearClipPlane = 0.1f;
                    lens.FarClipPlane = 200f;
                    vcam.Lens = lens;

                    tpsFollow = vcam.GetComponent<CinemachineThirdPersonFollow>();
                    if (tpsFollow != null)
                    {
                        tpsFollow.CameraDistance = 2.95f;
                        tpsFollow.ShoulderOffset = new Vector3(0.55f, 0.32f, 0f);
                        tpsFollow.CameraSide = 1f;
                        tpsFollow.AvoidObstacles.Enabled = true;
                        tpsFollow.AvoidObstacles.CollisionFilter = 1; // Layer 0 Default only
                    }

                    CinemachineBasicMultiChannelPerlin perlin = vcam.GetComponent<CinemachineBasicMultiChannelPerlin>();
                    if (perlin != null)
                    {
                        perlin.AmplitudeGain = 0f;
                        perlin.FrequencyGain = 0f;
                    }

                    CinemachineImpulseListener impulseListener = vcam.GetComponent<CinemachineImpulseListener>();
                    if (impulseListener == null)
                    {
                        impulseListener = vcam.gameObject.AddComponent<CinemachineImpulseListener>();
                    }
                    impulseListener.Gain = 1f;
                    impulseListener.ChannelMask = 1;
                }

                // MainCamera URP Post-Processing + SMAA + Dithering
                Transform mainCamTf = instance.transform.Find("MainCamera");
                Camera mainCam = mainCamTf != null ? mainCamTf.GetComponent<Camera>() : null;
                if (mainCam != null)
                {
                    mainCam.fieldOfView = 65f;
                    mainCam.nearClipPlane = 0.1f;
                    mainCam.farClipPlane = 200f;
                    mainCam.allowHDR = true;

                    UniversalAdditionalCameraData camData = mainCam.GetUniversalAdditionalCameraData();
                    camData.renderPostProcessing = true;
                    camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    camData.dithering = true;
                }

                // Collect geometry renderers on PlayerArmature for FPS hide/show
                List<Renderer> bodyRenderers = new List<Renderer>();
                Transform geomTf = armatureTf.Find("Geometry");
                if (geomTf != null)
                {
                    bodyRenderers.AddRange(geomTf.GetComponentsInChildren<Renderer>(true));
                }
                else
                {
                    foreach (Renderer r in armatureTf.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!r.transform.IsChildOf(flashlightRoot.transform))
                        {
                            bodyRenderers.Add(r);
                        }
                    }
                }

                PlayerRigController rigController = instance.GetComponent<PlayerRigController>();
                if (rigController == null)
                {
                    rigController = instance.AddComponent<PlayerRigController>();
                }

                SerializedObject rigSo = new SerializedObject(rigController);
                SetRef(rigSo, "_playerRoot", armatureTf);
                SetRef(rigSo, "_cameraRoot", camRootTf);
                SetRef(rigSo, "_followCamera", vcam);
                SetRef(rigSo, "_tpsFollow", tpsFollow);
                SetObjectArray(rigSo, "_bodyRenderers", bodyRenderers.ToArray());
                SetRef(rigSo, "_flashlightRoot", flashlightRoot);
                SetRef(rigSo, "_movementBehaviour", tpc);
                SetRef(rigSo, "_mainCamera", mainCam);
                SetFloatIfFound(rigSo, "_tpsFov", 65f);
                SetFloatIfFound(rigSo, "_tpsNearClip", 0.1f);
                SetFloatIfFound(rigSo, "_tpsDistance", 2.95f);
                SetVector3IfFound(rigSo, "_tpsShoulderOffset", new Vector3(0.55f, 0.32f, 0f));
                SetFloatIfFound(rigSo, "_tpsCameraSide", 1f);
                SetFloatIfFound(rigSo, "_fpsFov", 75f);
                SetFloatIfFound(rigSo, "_fpsNearClip", 0.08f);
                SetFloatIfFound(rigSo, "_fpsEyeHeight", 1.62f);
                SetBoolIfFound(rigSo, "_autoFlashlightInFps", true);
                SetIntIfFound(rigSo, "_initialViewMode", (int)PlayerViewMode.FirstPerson);
                SetBoolIfFound(rigSo, "_initialFlashlightOn", true);
                rigSo.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(instance, PrefabPlayerRigPath);
                AppendLog("[Step 4] Saved PlayerRig_Prefab with Layer 8, Flashlight, Cinemachine 3, and URP SMAA.");
            }
            finally
            {
                DestroyImmediate(instance);
            }
        }

        // =====================================================================
        // STEP 5: BUILD MENU BACKDROP PREFAB (24m HALLWAY + PORTAL CHAMBER)
        // =====================================================================
        public void BuildMenuBackdropPrefab()
        {
            EnsureFolder(PrefabsRoot);
            GameObject root = new GameObject("MenuBackdrop_Prefab");
            try
            {
                GameObject shell = new GameObject("Shell_24m");
                shell.transform.SetParent(root.transform, false);
                BuildWarehouseShell(shell.transform, tilesW: 1, tilesH: 4, northDoorTile: 0, southDoorTile: null);

                GameObject props = new GameObject("Props");
                props.transform.SetParent(root.transform, false);
                GameObject lights = new GameObject("MoodLights");
                lights.transform.SetParent(root.transform, false);

                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                GameObject exitSign = LoadWarehousePrefab("Structures/Structure Props/Exit Sign.prefab");
                GameObject wallSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Wall Support.prefab");
                GameObject ceilingSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Ceiling Support.prefab");
                GameObject ductStraight = LoadWarehousePrefab("Props/Ducts/Duct Straight.prefab");
                GameObject ductVent = LoadWarehousePrefab("Props/Ducts/Duct Vent.prefab");
                GameObject sprinkler1 = LoadWarehousePrefab("Structures/Structure Props/Sprinkler 01.prefab");
                GameObject wallFan = LoadWarehousePrefab("Structures/Walls/Wall Fan.prefab");
                GameObject pipes1 = LoadWarehousePrefab("Structures/Structure Props/Pipes 01.prefab");
                GameObject pipes3 = LoadWarehousePrefab("Structures/Structure Props/Pipes 03.prefab");
                GameObject shelfVar2 = LoadWarehousePrefab("Props/Shelves/Shelf Variation 02.prefab");
                GameObject shelfVar4 = LoadWarehousePrefab("Props/Shelves/Shelf Variation 04.prefab");
                GameObject palletVar2 = LoadWarehousePrefab("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 02.prefab");
                GameObject palletVar4 = LoadWarehousePrefab("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 04.prefab");
                GameObject cart = LoadWarehousePrefab("Props/Misc Props/Cart.prefab");
                GameObject extinguisher = LoadWarehousePrefab("Props/Misc Props/Fire Extinguisher.prefab");
                GameObject bin = LoadWarehousePrefab("Props/Misc Props/Garbage Bin.prefab");
                GameObject elecBox2 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Electric_box/Electric_box_v2/Electric_box_v2.prefab");
                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                (_, Material controlPanelMat) = EnsureTerminalAndControlPanelMaterials();

                for (int k = 0; k < 4; k++)
                {
                    float zMid = 3.0f + k * 6.0f;
                    SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                        new Vector3(3f, 8.8f, zMid), new Color(0.82f, 0.92f, 1.0f), 16f, 11f, 66f);

                    Color wallTint = (k % 2 == 0) ? ParseHex("#0EA5E9") : ParseHex("#F59E0B");
                    SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                        new Vector3(0.08f, 3.2f, zMid), new Vector3(0f, 90f, 0f), wallTint, 4.2f, 6.5f);
                    SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                        new Vector3(5.92f, 3.2f, zMid), new Vector3(0f, -90f, 0f), wallTint, 4.2f, 6.5f);

                    SpawnAtExact(pipes1, props.transform, new Vector3(0.15f, 4.8f, zMid), Vector3.zero);
                    SpawnAtExact(pipes3, props.transform, new Vector3(5.85f, 4.8f, zMid), new Vector3(0f, 180f, 0f));
                    SpawnAtExact(ductStraight, props.transform, new Vector3(1.6f, 7.6f, zMid), Vector3.zero);
                    SpawnAtExact(sprinkler1, props.transform, new Vector3(3.0f, 8.7f, zMid + 1.5f), Vector3.zero);
                    SpawnAtExact(ceilingSupport, props.transform, new Vector3(3f, 8.8f, 6f * k + 6f), Vector3.zero);
                    SpawnAtExact(wallSupport, props.transform, new Vector3(0.1f, 0f, 6f * k + 6f), Vector3.zero);
                    SpawnAtExact(wallSupport, props.transform, new Vector3(5.9f, 0f, 6f * k + 6f), new Vector3(0f, 180f, 0f));
                }

                SpawnAtExact(ductVent, props.transform, new Vector3(4.6f, 7.4f, 12f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(wallFan, props.transform, new Vector3(0.08f, 5.4f, 15f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(exitSign, props.transform, new Vector3(3f, 3.55f, 23.82f), new Vector3(0f, 90f, 0f));

                // Side flanks kept tight (< 1.1m from walls) so center corridor X=1.3..4.7 stays wide open
                SpawnGrounded(shelfVar2, props.transform, new Vector3(0.70f, 0f, 7.5f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(shelfVar4, props.transform, new Vector3(5.30f, 0f, 14.5f), new Vector3(0f, -90f, 0f));
                SpawnGrounded(palletVar2, props.transform, new Vector3(0.78f, 0f, 17.2f), new Vector3(0f, 10f, 0f));
                SpawnGrounded(palletVar4, props.transform, new Vector3(5.22f, 0f, 8.2f), new Vector3(0f, -14f, 0f));
                SpawnGrounded(cart, props.transform, new Vector3(5.15f, 0f, 19.0f), new Vector3(0f, -95f, 0f));
                SpawnGrounded(extinguisher, props.transform, new Vector3(0.32f, 0f, 21.8f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(bin, props.transform, new Vector3(5.65f, 0f, 4.4f), Vector3.zero);
                SpawnGrounded(elecBox2, props.transform, new Vector3(0.36f, 0f, 12.2f), new Vector3(0f, 90f, 0f));
                if (controlPanelFbx != null)
                {
                    GameObject cp = InstantiateOrCreateFallback(controlPanelFbx, props.transform, "MenuControlPanel", PrimitiveType.Cube, controlPanelMat, Vector3.one);
                    NormalizeAndGroundOnY(cp, 1.35f, true);
                    ForceApplyMaterial(cp, controlPanelMat);
                    cp.transform.localPosition = new Vector3(5.45f, cp.transform.localPosition.y, 11.4f);
                    cp.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                }

                // Blast door + Emergency beacon at far North portal (Z=24)
                GameObject doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDoorPath);
                if (doorPrefab != null)
                {
                    SpawnAtExact(doorPrefab, props.transform, new Vector3(3f, 0f, 24f), Vector3.zero);
                }
                GameObject beaconPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabEmergencyBeaconPath);
                if (beaconPrefab != null)
                {
                    SpawnAtExact(beaconPrefab, props.transform, new Vector3(1.55f, 3.25f, 23.76f), Vector3.zero);
                }

                // Enclosed glowing PortalChamber behind Z=24 blast door (revealed on Play cutscene)
                Material portalGlowMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Portal_Glow.mat");
                if (portalGlowMat == null)
                {
                    portalGlowMat = CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Portal_Glow.mat", ParseHex("#E0F7FF"), 4.5f, 0f, 0.9f);
                }

                GameObject portalChamber = new GameObject("PortalChamber");
                portalChamber.transform.SetParent(root.transform, false);
                CreatePrimitiveChild("Portal_Back", PrimitiveType.Cube, portalChamber.transform, new Vector3(3f, 2.1f, 28.5f), Vector3.zero, new Vector3(4.2f, 4.4f, 0.2f), portalGlowMat);
                CreatePrimitiveChild("Portal_WallL", PrimitiveType.Cube, portalChamber.transform, new Vector3(1.1f, 2.1f, 26.25f), Vector3.zero, new Vector3(0.2f, 4.4f, 4.7f), portalGlowMat);
                CreatePrimitiveChild("Portal_WallR", PrimitiveType.Cube, portalChamber.transform, new Vector3(4.9f, 2.1f, 26.25f), Vector3.zero, new Vector3(0.2f, 4.4f, 4.7f), portalGlowMat);
                CreatePrimitiveChild("Portal_Floor", PrimitiveType.Cube, portalChamber.transform, new Vector3(3f, -0.05f, 26.25f), Vector3.zero, new Vector3(4.2f, 0.1f, 4.7f), portalGlowMat);
                CreatePrimitiveChild("Portal_Ceiling", PrimitiveType.Cube, portalChamber.transform, new Vector3(3f, 4.25f, 26.25f), Vector3.zero, new Vector3(4.2f, 0.1f, 4.7f), portalGlowMat);

                // Named "PortalBurstLight" (starts at intensity 0; MenuPortalTransition ramps 0 -> 55 on Play)
                CreatePointLight(portalChamber.transform, "PortalBurstLight", new Vector3(3f, 1.8f, 25.4f), ParseHex("#E0F7FF"), 18f, 0f);

                SetLayerRecursively(root, 0);
                SavePrefab(root, PrefabMenuBackdropPath);
                AppendLog("[Step 5] Saved MenuBackdrop_Prefab (24m dark {ESC} corridor + PortalChamber).");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        // =====================================================================
        // STEP 6: BUILD ROOM_01 & ROOM_07 PREFABS (EXACT 1:1:1 PLACEMENT)
        // =====================================================================
        public void BuildStage1SectorPrefabs()
        {
            EnsureFolder(RoomsPrefabsRoot);
            BuildRoom01Prefab();
            BuildRoom07Prefab();
            AppendLog("[Step 6] Built Room_01.prefab (12x12m) & Room_07.prefab (18x18m).");
        }

        private void BuildRoom01Prefab()
        {
            GameObject root = new GameObject("Room_01");
            try
            {
                GameObject shell = new GameObject("Shell");
                shell.transform.SetParent(root.transform, false);
                // 12x12m = 2x2 tiles, Exit North tile 1 (X=6..12 -> center X=9, Z=12)
                BuildWarehouseShell(shell.transform, tilesW: 2, tilesH: 2, northDoorTile: 1, southDoorTile: null);

                // Anchors (ShapeRail pulled out -0.38m from North wall so shapes never clip)
                Transform entryAnchor = CreateAnchor(root.transform, "EntryAnchor", new Vector3(3f, 0f, 0f), Vector3.zero);
                Transform exitAnchor = CreateAnchor(root.transform, "ExitAnchor", new Vector3(9f, 0f, 12f), Vector3.zero);
                Transform clueAnchor = CreateAnchor(root.transform, "ClueBoardAnchor", new Vector3(0.16f, 1.75f, 4.5f), new Vector3(0f, 90f, 0f));
                Transform shapeAnchor = CreateAnchor(root.transform, "ShapeRailAnchor", new Vector3(9f, 2.85f, 11.62f), Vector3.zero);
                Transform beaconAnchor = CreateAnchor(root.transform, "EmergencyBeaconAnchor", new Vector3(7.45f, 3.35f, 11.76f), Vector3.zero);

                Material steelMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Blacksite_Steel.mat");
                if (steelMat == null)
                {
                    steelMat = CreateOrUpdateLitMaterial(MaterialsRoot + "/Mat_Blacksite_Steel.mat", ParseHex("#1E293B"), 0.75f, 0.52f);
                }

                // Physical wall mounting bar behind ShapeRailAnchor
                CreatePrimitiveChild("ShapeRailBar", PrimitiveType.Cube, root.transform,
                    new Vector3(9f, 2.85f, 11.84f), Vector3.zero, new Vector3(3.10f, 0.08f, 0.14f), steelMat);

                // Grounded Props & Rich Dark {ESC} Industrial Dressing
                GameObject props = new GameObject("Props");
                props.transform.SetParent(root.transform, false);
                GameObject lights = new GameObject("Lights");
                lights.transform.SetParent(root.transform, false);

                GameObject desk = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_Desk_Medium.fbx");
                GameObject chair = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_Chair.fbx");
                GameObject locker = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_Locker.fbx");
                GameObject crateLong = LoadWarehousePrefab("Props/Crates Barrels Pallets/Crate Long.prefab");
                GameObject crateShort = LoadWarehousePrefab("Props/Crates Barrels Pallets/Crate Short.prefab");
                GameObject barrel = LoadWarehousePrefab("Props/Crates Barrels Pallets/Barrel.prefab");
                GameObject palletVar2 = LoadWarehousePrefab("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 02.prefab");
                GameObject shelfVar2 = LoadWarehousePrefab("Props/Shelves/Shelf Variation 02.prefab");
                GameObject shelfVar4 = LoadWarehousePrefab("Props/Shelves/Shelf Variation 04.prefab");
                GameObject cart = LoadWarehousePrefab("Props/Misc Props/Cart.prefab");
                GameObject extinguisher = LoadWarehousePrefab("Props/Misc Props/Fire Extinguisher.prefab");
                GameObject bin = LoadWarehousePrefab("Props/Misc Props/Garbage Bin.prefab");
                GameObject fusebox = LoadWarehousePrefab("Structures/Structure Props/Fusebox 01.prefab");
                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                GameObject exitSign = LoadWarehousePrefab("Structures/Structure Props/Exit Sign.prefab");
                GameObject wallSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Wall Support.prefab");
                GameObject ceilingSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Ceiling Support.prefab");
                GameObject ductStraight = LoadWarehousePrefab("Props/Ducts/Duct Straight.prefab");
                GameObject ductVent = LoadWarehousePrefab("Props/Ducts/Duct Vent.prefab");
                GameObject pipes1 = LoadWarehousePrefab("Structures/Structure Props/Pipes 01.prefab");
                GameObject pipes3 = LoadWarehousePrefab("Structures/Structure Props/Pipes 03.prefab");
                GameObject sprinkler1 = LoadWarehousePrefab("Structures/Structure Props/Sprinkler 01.prefab");
                GameObject wallFan = LoadWarehousePrefab("Structures/Walls/Wall Fan.prefab");
                GameObject generator1 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Generators/Generator_v1/Generator_v1.prefab");
                GameObject elecBox2 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Electric_box/Electric_box_v2/Electric_box_v2.prefab");
                GameObject conditioner1 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Conditioners/Conditioner_v1/Conditioner_v1.prefab");
                GameObject fanWall1 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Fans/Fan_v1/Fan_v1_1.prefab");
                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                (_, Material controlPanelMat) = EnsureTerminalAndControlPanelMaterials();

                // Perimeter props kept strictly clear of PlayerSpawn(3,2.5), ATM_GREEN(0.48,8.5), ATM_RED(3.5,11.52), ATM_PURPLE(11.52,6.5), Exit(9,12)
                SpawnGrounded(locker, props.transform, new Vector3(0.52f, 0f, 1.25f), new Vector3(0f, 90f, 0f));
                GameObject deskInst = SpawnGrounded(desk, props.transform, new Vector3(1.05f, 0f, 4.5f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(chair, props.transform, new Vector3(1.78f, 0f, 4.2f), new Vector3(0f, -75f, 0f));

                GameObject walkiePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabWalkieTalkiePath);
                if (walkiePrefab != null)
                {
                    float deskTopY = 0.78f;
                    if (deskInst != null && TryComputeRendererBounds(deskInst, out Bounds deskBounds))
                    {
                        deskTopY = deskBounds.max.y - root.transform.position.y;
                    }

                    GameObject walkieInst = PrefabUtility.InstantiatePrefab(walkiePrefab, props.transform) as GameObject;
                    if (walkieInst == null) walkieInst = Object.Instantiate(walkiePrefab, props.transform);
                    walkieInst.name = "WalkieTalkie_Desk";
                    walkieInst.transform.localPosition = new Vector3(1.16f, deskTopY, 4.24f);
                    walkieInst.transform.localRotation = Quaternion.Euler(0f, 52f, 0f);

                    CreateSpotLight(
                        lights.transform,
                        "Spot_DeskRadio",
                        new Vector3(1.16f, deskTopY + 1.35f, 4.24f),
                        Quaternion.Euler(90f, 0f, 0f),
                        ParseHex("#F59E0B"),
                        3.2f,
                        48f,
                        3.4f);
                }
                SpawnGrounded(elecBox2, props.transform, new Vector3(0.35f, 0f, 6.2f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(extinguisher, props.transform, new Vector3(0.32f, 0f, 11.2f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(fusebox, props.transform, new Vector3(0.08f, 1.40f, 10.4f), new Vector3(0f, 90f, 0f));

                SpawnGrounded(shelfVar2, props.transform, new Vector3(6.4f, 0f, 0.72f), Vector3.zero);
                if (controlPanelFbx != null)
                {
                    GameObject cp = InstantiateOrCreateFallback(controlPanelFbx, props.transform, "RoomControlPanel", PrimitiveType.Cube, controlPanelMat, Vector3.one);
                    NormalizeAndGroundOnY(cp, 1.35f, true);
                    ForceApplyMaterial(cp, controlPanelMat);
                    cp.transform.localPosition = new Vector3(8.55f, cp.transform.localPosition.y, 0.60f);
                    cp.transform.localRotation = Quaternion.identity;
                }
                SpawnGrounded(generator1, props.transform, new Vector3(10.7f, 0f, 1.15f), new Vector3(0f, -90f, 0f));
                SpawnGrounded(crateLong, props.transform, new Vector3(10.95f, 0f, 2.95f), new Vector3(0f, -12f, 0f));
                SpawnGrounded(barrel, props.transform, new Vector3(11.15f, 0f, 4.15f), Vector3.zero);

                SpawnGrounded(shelfVar4, props.transform, new Vector3(11.25f, 0f, 4.95f), new Vector3(0f, -90f, 0f));
                SpawnGrounded(cart, props.transform, new Vector3(11.15f, 0f, 9.2f), new Vector3(0f, -105f, 0f));
                SpawnGrounded(palletVar2, props.transform, new Vector3(11.15f, 0f, 10.95f), new Vector3(0f, 8f, 0f));
                SpawnGrounded(crateShort, props.transform, new Vector3(1.55f, 0f, 10.95f), new Vector3(0f, 20f, 0f));
                SpawnGrounded(bin, props.transform, new Vector3(6.75f, 0f, 11.48f), Vector3.zero);

                // Overhead structures, pipes, ducts, wall fans, security cams & upright Exit Sign (Y = 90 faces -Z)
                SpawnAtExact(wallSupport, props.transform, new Vector3(0.10f, 0f, 6.0f), Vector3.zero);
                SpawnAtExact(wallSupport, props.transform, new Vector3(11.90f, 0f, 6.0f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(ceilingSupport, props.transform, new Vector3(3.0f, 8.8f, 6.0f), Vector3.zero);
                SpawnAtExact(ceilingSupport, props.transform, new Vector3(9.0f, 8.8f, 6.0f), Vector3.zero);
                SpawnAtExact(pipes1, props.transform, new Vector3(0.15f, 4.8f, 3.0f), Vector3.zero);
                SpawnAtExact(pipes1, props.transform, new Vector3(0.15f, 4.8f, 9.0f), Vector3.zero);
                SpawnAtExact(pipes3, props.transform, new Vector3(11.85f, 4.8f, 3.0f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(pipes3, props.transform, new Vector3(11.85f, 4.8f, 9.0f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(ductStraight, props.transform, new Vector3(3.0f, 7.6f, 3.5f), Vector3.zero);
                SpawnAtExact(ductStraight, props.transform, new Vector3(3.0f, 7.6f, 9.5f), Vector3.zero);
                SpawnAtExact(ductVent, props.transform, new Vector3(9.0f, 7.4f, 6.0f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(sprinkler1, props.transform, new Vector3(3.0f, 8.7f, 6.0f), Vector3.zero);
                SpawnAtExact(sprinkler1, props.transform, new Vector3(9.0f, 8.7f, 6.0f), Vector3.zero);
                SpawnAtExact(wallFan, props.transform, new Vector3(0.08f, 5.4f, 6.0f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(wallFan, props.transform, new Vector3(11.92f, 5.4f, 6.0f), new Vector3(0f, -90f, 0f));
                SpawnAtExact(conditioner1, props.transform, new Vector3(1.5f, 2.8f, 11.82f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(fanWall1, props.transform, new Vector3(6.2f, 3.2f, 11.82f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(11.6f, 3.6f, 11.6f), new Vector3(0f, -135f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(0.4f, 3.6f, 11.6f), new Vector3(0f, 135f, 0f));
                SpawnAtExact(exitSign, props.transform, new Vector3(9f, 3.85f, 11.82f), new Vector3(0f, 90f, 0f));

                // Dark {ESC} Atmospheric Spot Pools (no ambient floodlights!)
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(3.0f, 8.8f, 3.0f), new Color(0.78f, 0.88f, 1.0f), 14f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(9.0f, 8.8f, 3.0f), new Color(0.78f, 0.88f, 1.0f), 12f, 10.0f, 64f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(3.0f, 8.8f, 9.0f), new Color(0.78f, 0.88f, 1.0f), 14f, 10.5f, 68f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(9.0f, 8.8f, 9.0f), new Color(0.82f, 0.92f, 1.0f), 15f, 10.5f, 68f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(0.08f, 3.2f, 2.0f), new Vector3(0f, 90f, 0f), ParseHex("#0EA5E9"), 3.4f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(0.08f, 3.2f, 10.2f), new Vector3(0f, 90f, 0f), ParseHex("#F59E0B"), 3.4f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(11.92f, 3.2f, 3.0f), new Vector3(0f, -90f, 0f), ParseHex("#F59E0B"), 3.4f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(11.92f, 3.2f, 10.0f), new Vector3(0f, -90f, 0f), ParseHex("#0EA5E9"), 3.4f, 6.0f);

                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(2.4f, 3.5f, 4.5f),
                    Quaternion.LookRotation(new Vector3(0.16f, 1.75f, 4.5f) - new Vector3(2.4f, 3.5f, 4.5f)),
                    ParseHex("#FBBF24"), 9f, 56f, 12f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(9.0f, 4.4f, 9.0f),
                    Quaternion.LookRotation(new Vector3(9.0f, 1.6f, 12.0f) - new Vector3(9.0f, 4.4f, 9.0f)),
                    ParseHex("#38BDF8"), 10f, 56f, 11f);

                WireRoomAnchorPoint(root, entryAnchor, exitAnchor, backEntryDoor: null, clueAnchor, shapeAnchor, beaconAnchor);
                SetLayerRecursively(root, 0);
                SavePrefab(root, PrefabRoom01Path);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildRoom07Prefab()
        {
            GameObject root = new GameObject("Room_07");
            try
            {
                GameObject shell = new GameObject("Shell");
                shell.transform.SetParent(root.transform, false);
                // 18x18m = 3x3 tiles, South entry tile 0 (3,0,0), North exit tile 2 (15,0,18)
                BuildWarehouseShell(shell.transform, tilesW: 3, tilesH: 3, northDoorTile: 2, southDoorTile: 0);

                // Internal S-Partitions (1:1:1 Wall Plain + Pillar junctions = 0mm gaps)
                GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
                GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");

                // Partition A: X=6, Z=0..12
                SpawnAtExact(wallPlain, shell.transform, new Vector3(6f, 0f, 0f), Vector3.zero);
                SpawnAtExact(wallPlain, shell.transform, new Vector3(6f, 0f, 6f), Vector3.zero);
                SpawnAtExact(pillar, shell.transform, new Vector3(6f, 0f, 12f), Vector3.zero);

                // Partition B: X=12, Z=6..18
                SpawnAtExact(wallPlain, shell.transform, new Vector3(12f, 0f, 12f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(wallPlain, shell.transform, new Vector3(12f, 0f, 18f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(pillar, shell.transform, new Vector3(12f, 0f, 6f), Vector3.zero);

                // Anchors (ShapeRail pulled out -0.38m from North wall so shapes never clip)
                Transform entryAnchor = CreateAnchor(root.transform, "EntryAnchor", new Vector3(3f, 0f, 0f), Vector3.zero);
                Transform exitAnchor = CreateAnchor(root.transform, "ExitAnchor", new Vector3(15f, 0f, 18f), Vector3.zero);
                Transform clueAnchor = CreateAnchor(root.transform, "ClueBoardAnchor", new Vector3(0.16f, 1.75f, 4.5f), new Vector3(0f, 90f, 0f));
                Transform shapeAnchor = CreateAnchor(root.transform, "ShapeRailAnchor", new Vector3(15f, 2.85f, 17.62f), Vector3.zero);
                Transform beaconAnchor = CreateAnchor(root.transform, "EmergencyBeaconAnchor", new Vector3(13.45f, 3.35f, 17.76f), Vector3.zero);

                // BackEntryDoor sealing South tile 0 opening (3,0,0)
                Material steelMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Blacksite_Steel.mat");
                if (steelMat == null)
                {
                    steelMat = CreateOrUpdateLitMaterial(MaterialsRoot + "/Mat_Blacksite_Steel.mat", ParseHex("#1E293B"), 0.75f, 0.52f);
                }
                Material redMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Red.mat");
                if (redMat == null)
                {
                    redMat = CreateOrUpdateEmissiveMaterial(MaterialsRoot + "/Mat_Lock_Red.mat", ParseHex("#EF4444"), 2.6f);
                }

                // Physical wall mounting bar behind ShapeRailAnchor
                CreatePrimitiveChild("ShapeRailBar", PrimitiveType.Cube, root.transform,
                    new Vector3(15f, 2.85f, 17.84f), Vector3.zero, new Vector3(3.60f, 0.08f, 0.14f), steelMat);

                GameObject backDoor = new GameObject("BackEntryDoor");
                backDoor.transform.SetParent(root.transform, false);
                backDoor.transform.localPosition = new Vector3(3f, 0f, 0.08f);
                CreatePrimitiveChild("Leaf_L", PrimitiveType.Cube, backDoor.transform, new Vector3(-0.465f, 1.20f, 0f), Vector3.zero, new Vector3(0.93f, 2.40f, 0.16f), steelMat);
                CreatePrimitiveChild("Leaf_R", PrimitiveType.Cube, backDoor.transform, new Vector3(0.465f, 1.20f, 0f), Vector3.zero, new Vector3(0.93f, 2.40f, 0.16f), steelMat);
                CreatePrimitiveChild("StatusBar", PrimitiveType.Cube, backDoor.transform, new Vector3(0f, 2.46f, 0.09f), Vector3.zero, new Vector3(1.55f, 0.10f, 0.06f), redMat);

                // Grounded Props & Rich Dark {ESC} Industrial Dressing across all 3 bays
                GameObject props = new GameObject("Props");
                props.transform.SetParent(root.transform, false);
                GameObject lights = new GameObject("Lights");
                lights.transform.SetParent(root.transform, false);

                GameObject desk = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_Desk_Medium.fbx");
                GameObject chair = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_Chair.fbx");
                GameObject locker = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPropsRoot + "/Prop_Locker.fbx");
                GameObject shelfVar2 = LoadWarehousePrefab("Props/Shelves/Shelf Variation 02.prefab");
                GameObject shelfVar4 = LoadWarehousePrefab("Props/Shelves/Shelf Variation 04.prefab");
                GameObject crateShort = LoadWarehousePrefab("Props/Crates Barrels Pallets/Crate Short.prefab");
                GameObject barrel = LoadWarehousePrefab("Props/Crates Barrels Pallets/Barrel.prefab");
                GameObject palletVar2 = LoadWarehousePrefab("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 02.prefab");
                GameObject palletVar4 = LoadWarehousePrefab("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 04.prefab");
                GameObject cart = LoadWarehousePrefab("Props/Misc Props/Cart.prefab");
                GameObject extinguisher = LoadWarehousePrefab("Props/Misc Props/Fire Extinguisher.prefab");
                GameObject bin = LoadWarehousePrefab("Props/Misc Props/Garbage Bin.prefab");
                GameObject fusebox = LoadWarehousePrefab("Structures/Structure Props/Fusebox 01.prefab");
                GameObject secCam = LoadWarehousePrefab("Props/Misc Props/Security Cam.prefab");
                GameObject hangingLight = LoadWarehousePrefab("Props/Misc Props/Hanging Light.prefab");
                GameObject wallLight = LoadWarehousePrefab("Props/Misc Props/Wall Light.prefab");
                GameObject exitSign = LoadWarehousePrefab("Structures/Structure Props/Exit Sign.prefab");
                GameObject wallSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Wall Support.prefab");
                GameObject ceilingSupport = LoadWarehousePrefab("Structures/Pillars and Beams/Ceiling Support.prefab");
                GameObject ductStraight = LoadWarehousePrefab("Props/Ducts/Duct Straight.prefab");
                GameObject ductVent = LoadWarehousePrefab("Props/Ducts/Duct Vent.prefab");
                GameObject pipes1 = LoadWarehousePrefab("Structures/Structure Props/Pipes 01.prefab");
                GameObject pipes3 = LoadWarehousePrefab("Structures/Structure Props/Pipes 03.prefab");
                GameObject sprinkler1 = LoadWarehousePrefab("Structures/Structure Props/Sprinkler 01.prefab");
                GameObject wallFan = LoadWarehousePrefab("Structures/Walls/Wall Fan.prefab");
                GameObject generator1 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Generators/Generator_v1/Generator_v1.prefab");
                GameObject elecBox1 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Electric_box/Electric_box_v1/Electric_box_v1.prefab");
                GameObject elecBox2 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Electric_box/Electric_box_v2/Electric_box_v2.prefab");
                GameObject conditioner1 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Conditioners/Conditioner_v1/Conditioner_v1.prefab");
                GameObject fanWall1 = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialPropsRoot + "/Fans/Fan_v1/Fan_v1_1.prefab");
                GameObject controlPanelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ControlPanelRoot + "/Control Panel.fbx");
                (_, Material controlPanelMat) = EnsureTerminalAndControlPanelMaterials();

                // Bay 1 (West X=0..6): avoid PlayerSpawn(3,2.5), LASER_01(3,8.5), ATM_GREEN(0.48,15)
                SpawnGrounded(desk, props.transform, new Vector3(1.05f, 0f, 4.5f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(chair, props.transform, new Vector3(1.78f, 0f, 4.2f), new Vector3(0f, -75f, 0f));
                SpawnGrounded(locker, props.transform, new Vector3(5.35f, 0f, 2.2f), new Vector3(0f, -90f, 0f));
                SpawnGrounded(elecBox1, props.transform, new Vector3(5.60f, 0f, 5.2f), new Vector3(0f, -90f, 0f));
                SpawnGrounded(extinguisher, props.transform, new Vector3(0.32f, 0f, 11.8f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(shelfVar2, props.transform, new Vector3(2.4f, 0f, 17.25f), new Vector3(0f, 180f, 0f));
                SpawnGrounded(palletVar2, props.transform, new Vector3(4.8f, 0f, 16.9f), new Vector3(0f, 12f, 0f));

                // Bay 2 (Mid X=6..12): avoid ATM_RED(6.55,9), ATM_PURPLE(9,0.48)
                SpawnAtExact(fusebox, props.transform, new Vector3(6.10f, 1.35f, 5.0f), new Vector3(0f, 90f, 0f));
                if (controlPanelFbx != null)
                {
                    GameObject cp = InstantiateOrCreateFallback(controlPanelFbx, props.transform, "Bay2ControlPanel", PrimitiveType.Cube, controlPanelMat, Vector3.one);
                    NormalizeAndGroundOnY(cp, 1.35f, true);
                    ForceApplyMaterial(cp, controlPanelMat);
                    cp.transform.localPosition = new Vector3(6.62f, cp.transform.localPosition.y, 14.5f);
                    cp.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                }
                SpawnGrounded(shelfVar4, props.transform, new Vector3(7.2f, 0f, 17.25f), new Vector3(0f, 180f, 0f));
                SpawnGrounded(generator1, props.transform, new Vector3(11.15f, 0f, 16.2f), new Vector3(0f, -90f, 0f));
                SpawnGrounded(cart, props.transform, new Vector3(11.10f, 0f, 11.2f), new Vector3(0f, -95f, 0f));
                SpawnAtExact(conditioner1, props.transform, new Vector3(9.0f, 3.0f, 17.82f), new Vector3(0f, 180f, 0f));

                // Bay 3 (East X=12..18): avoid LASER_02(15,8.5), ATM_YELLOW(17.52,12.5), Exit(15,18)
                SpawnGrounded(palletVar4, props.transform, new Vector3(14.2f, 0f, 0.95f), new Vector3(0f, -8f, 0f));
                SpawnGrounded(crateShort, props.transform, new Vector3(16.8f, 0f, 1.6f), new Vector3(0f, 15f, 0f));
                SpawnGrounded(barrel, props.transform, new Vector3(16.95f, 0f, 3.2f), Vector3.zero);
                SpawnGrounded(extinguisher, props.transform, new Vector3(12.35f, 0f, 11.6f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(elecBox2, props.transform, new Vector3(12.38f, 0f, 15.0f), new Vector3(0f, 90f, 0f));
                SpawnGrounded(bin, props.transform, new Vector3(12.55f, 0f, 17.42f), Vector3.zero);
                SpawnAtExact(fanWall1, props.transform, new Vector3(17.82f, 3.2f, 15.6f), new Vector3(0f, -90f, 0f));

                // Overhead structures, pipes, ducts, wall fans, security cams & upright Exit Sign (Y = 90 faces -Z)
                float[] bayCenters = { 3f, 9f, 15f };
                float[] zRibs = { 6f, 12f };
                for (int b = 0; b < bayCenters.Length; b++)
                {
                    float cx = bayCenters[b];
                    for (int r = 0; r < zRibs.Length; r++)
                    {
                        SpawnAtExact(ceilingSupport, props.transform, new Vector3(cx, 8.8f, zRibs[r]), Vector3.zero);
                    }
                    SpawnAtExact(ductStraight, props.transform, new Vector3(cx - 1.2f, 7.6f, 4.5f), Vector3.zero);
                    SpawnAtExact(ductStraight, props.transform, new Vector3(cx - 1.2f, 7.6f, 13.5f), Vector3.zero);
                    SpawnAtExact(sprinkler1, props.transform, new Vector3(cx, 8.7f, 6.0f), Vector3.zero);
                    SpawnAtExact(sprinkler1, props.transform, new Vector3(cx, 8.7f, 12.0f), Vector3.zero);
                }

                SpawnAtExact(wallSupport, props.transform, new Vector3(0.10f, 0f, 6f), Vector3.zero);
                SpawnAtExact(wallSupport, props.transform, new Vector3(0.10f, 0f, 12f), Vector3.zero);
                SpawnAtExact(wallSupport, props.transform, new Vector3(17.90f, 0f, 6f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(wallSupport, props.transform, new Vector3(17.90f, 0f, 12f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(pipes1, props.transform, new Vector3(0.15f, 4.8f, 6f), Vector3.zero);
                SpawnAtExact(pipes1, props.transform, new Vector3(0.15f, 4.8f, 12f), Vector3.zero);
                SpawnAtExact(pipes3, props.transform, new Vector3(17.85f, 4.8f, 6f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(pipes3, props.transform, new Vector3(17.85f, 4.8f, 12f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(ductVent, props.transform, new Vector3(9.0f, 7.4f, 9.0f), new Vector3(0f, 180f, 0f));
                SpawnAtExact(wallFan, props.transform, new Vector3(0.08f, 5.4f, 9.0f), new Vector3(0f, 90f, 0f));
                SpawnAtExact(wallFan, props.transform, new Vector3(17.92f, 5.4f, 9.0f), new Vector3(0f, -90f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(5.6f, 3.6f, 17.6f), new Vector3(0f, -135f, 0f));
                SpawnAtExact(secCam, props.transform, new Vector3(17.6f, 3.6f, 17.6f), new Vector3(0f, -135f, 0f));
                SpawnAtExact(exitSign, props.transform, new Vector3(15f, 3.85f, 17.82f), new Vector3(0f, 90f, 0f));

                // Dark {ESC} Focused Bay Lighting (no global Fill_Bay* wash!)
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(3f, 8.8f, 4.5f), new Color(0.78f, 0.88f, 1.0f), 14f, 11.0f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(3f, 8.8f, 14.5f), new Color(0.78f, 0.88f, 1.0f), 14f, 11.0f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(9f, 8.8f, 4.5f), new Color(0.78f, 0.88f, 1.0f), 13f, 11.0f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(9f, 8.8f, 13.5f), new Color(0.78f, 0.88f, 1.0f), 13f, 11.0f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(15f, 8.8f, 4.5f), new Color(0.78f, 0.88f, 1.0f), 13f, 11.0f, 66f);
                SpawnHangingSpotlightFixture(hangingLight, props.transform, lights.transform,
                    new Vector3(15f, 8.8f, 14.0f), new Color(0.82f, 0.92f, 1.0f), 15f, 11.0f, 68f);

                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(0.08f, 3.2f, 2.2f), new Vector3(0f, 90f, 0f), ParseHex("#0EA5E9"), 3.2f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(6.08f, 3.2f, 3.0f), new Vector3(0f, 90f, 0f), ParseHex("#F59E0B"), 3.0f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(12.08f, 3.2f, 15.0f), new Vector3(0f, 90f, 0f), ParseHex("#0EA5E9"), 3.2f, 6.0f);
                SpawnWallLightFixture(wallLight, props.transform, lights.transform,
                    new Vector3(17.92f, 3.2f, 5.0f), new Vector3(0f, -90f, 0f), ParseHex("#F59E0B"), 3.0f, 6.0f);

                CreatePointLight(lights.transform, "HazardRed_WestLaser", new Vector3(3f, 3.0f, 8.5f), ParseHex("#EF4444"), 7.5f, 6.5f);
                CreatePointLight(lights.transform, "HazardRed_EastLaser", new Vector3(15f, 3.0f, 8.5f), ParseHex("#EF4444"), 7.5f, 6.5f);

                CreateSpotLight(lights.transform, "Spot_ClueBoard", new Vector3(2.4f, 3.5f, 4.5f),
                    Quaternion.LookRotation(new Vector3(0.16f, 1.75f, 4.5f) - new Vector3(2.4f, 3.5f, 4.5f)),
                    ParseHex("#FBBF24"), 9f, 56f, 12f);
                CreateSpotLight(lights.transform, "Spot_ExitPortal", new Vector3(15f, 4.4f, 14.5f),
                    Quaternion.LookRotation(new Vector3(15f, 1.6f, 18f) - new Vector3(15f, 4.4f, 14.5f)),
                    ParseHex("#06B6D4"), 10f, 58f, 11f);

                WireRoomAnchorPoint(root, entryAnchor, exitAnchor, backDoor, clueAnchor, shapeAnchor, beaconAnchor);
                SetLayerRecursively(root, 0);
                SavePrefab(root, PrefabRoom07Path);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private void BuildWarehouseShell(Transform parent, int tilesW, int tilesH, int? northDoorTile, int? southDoorTile)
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
            GameObject ceiling = LoadWarehousePrefab("Structures/Ceiling/Ceiling Closed.prefab");
            GameObject wallPlain = LoadWarehousePrefab("Structures/Walls/Wall Plain.prefab");
            GameObject wallDoor = LoadWarehousePrefab("Structures/Walls/Wall Door.prefab");
            GameObject pillar = LoadWarehousePrefab("Structures/Pillars and Beams/Pillar.prefab");

            for (int x = 0; x < tilesW; x++)
            {
                for (int z = 0; z < tilesH; z++)
                {
                    GameObject floorPrefab = floors[(x + z) % floors.Length];
                    if (floorPrefab == null) floorPrefab = floors[0];
                    SpawnAtExact(floorPrefab, parent, new Vector3(6f * x, 0f, 6f * z), Vector3.zero);
                    SpawnAtExact(ceiling, parent, new Vector3(6f * x, 9f, 6f * z), Vector3.zero);
                }
            }

            // West wall (X=0): pos (0, 0, 6*k), rot (0, 0, 0)
            for (int k = 0; k < tilesH; k++)
            {
                SpawnAtExact(wallPlain, parent, new Vector3(0f, 0f, 6f * k), Vector3.zero);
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
                SpawnAtExact(wallPlain, parent, new Vector3(w, 0f, 6f * k + 6f), new Vector3(0f, 180f, 0f));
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

        private static Transform CreateAnchor(Transform parent, string name, Vector3 localPos, Vector3 localEuler)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            return go.transform;
        }

        private static void WireRoomAnchorPoint(
            GameObject roomRoot,
            Transform entryAnchor,
            Transform exitAnchor,
            GameObject backEntryDoor,
            Transform clueAnchor,
            Transform shapeAnchor,
            Transform beaconAnchor)
        {
            RoomAnchorPoint anchorPoint = roomRoot.GetComponent<RoomAnchorPoint>();
            if (anchorPoint == null)
            {
                anchorPoint = roomRoot.AddComponent<RoomAnchorPoint>();
            }

            SerializedObject so = new SerializedObject(anchorPoint);
            SetRef(so, "_entryAnchor", entryAnchor);
            SetRef(so, "_exitAnchor", exitAnchor);
            SetRef(so, "_backEntryDoor", backEntryDoor);
            SetRef(so, "_clueBoardAnchor", clueAnchor);
            SetRef(so, "_shapeRailAnchor", shapeAnchor);
            SetRef(so, "_emergencyBeaconAnchor", beaconAnchor);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =====================================================================
        // STEP 7: WIRE SCENE_GAMEPLAY, SCENE_MAINMENU & AUDIO
        // =====================================================================
        public void WireScenesAndAudio()
        {
            string initialScenePath = SceneManager.GetActiveScene().path;
            try
            {
                WireGameplayScene();
                WireMainMenuScene();
            }
            finally
            {
                if (!string.IsNullOrEmpty(initialScenePath) && File.Exists(initialScenePath))
                {
                    EditorSceneManager.OpenScene(initialScenePath, OpenSceneMode.Single);
                }
            }
            AppendLog("[Step 7] Wired Scene_Gameplay & Scene_MainMenu (EditorBuildSettings untouched).");
        }

        private void WireGameplayScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneGameplayPath, OpenSceneMode.Single);
            ZeroDirectionalLights();
            EnsureSingleEventSystem();

            // Replace legacy player rig with PlayerRig_Prefab
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPlayerRigPath);
            if (playerPrefab == null)
            {
                throw new FileNotFoundException("PlayerRig_Prefab missing: " + PrefabPlayerRigPath);
            }

            // Remove ALL legacy player rigs & stray scene cameras/AudioListeners BEFORE spawning PlayerRig_Prefab
            PlayerRigController[] oldRigs = Object.FindObjectsByType<PlayerRigController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (PlayerRigController oldRig in oldRigs)
            {
                if (oldRig != null) DestroyImmediate(oldRig.gameObject);
            }

            string[] legacyRigNames = { "Player_Prefab", "NestedParentArmature_Unpack", "PlayerCapsule", "Main Camera", "MainCamera" };
            foreach (string legacyName in legacyRigNames)
            {
                GameObject legacyObj = GameObject.Find(legacyName);
                while (legacyObj != null)
                {
                    DestroyImmediate(legacyObj);
                    legacyObj = GameObject.Find(legacyName);
                }
            }

            foreach (Camera strayCam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (strayCam != null) DestroyImmediate(strayCam.gameObject);
            }
            foreach (AudioListener strayListener in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (strayListener != null) DestroyImmediate(strayListener);
            }

            GameObject playerRigGo = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
            if (playerRigGo != null)
            {
                playerRigGo.transform.position = new Vector3(6f, 0f, 3f);
                playerRigGo.transform.rotation = Quaternion.identity;
            }
            PlayerRigController playerRig = playerRigGo != null ? playerRigGo.GetComponent<PlayerRigController>() : null;

            // Wire UnityInputAdapter
            UnityInputAdapter inputAdapter = Object.FindFirstObjectByType<UnityInputAdapter>(FindObjectsInactive.Include);
            if (inputAdapter != null && playerRig != null)
            {
                Transform armatureTf = playerRig.transform.Find("PlayerArmature");
                SerializedObject inputSo = new SerializedObject(inputAdapter);
                SetRef(inputSo, "_playerCapsuleTransform", armatureTf != null ? armatureTf : playerRig.transform);
                inputSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Wire AudioManager + 21/26 clips
            AudioManager audioManager = EnsureAndWireAudioManager(isMainMenu: false);

            // Global Volume (Vol_Gameplay_Base)
            Volume globalVolume = EnsureGlobalVolume("Global Volume", VolGameplayPath);

            // Wire LevelSceneBuilder
            LevelSceneBuilder levelBuilder = Object.FindFirstObjectByType<LevelSceneBuilder>(FindObjectsInactive.Include);
            if (levelBuilder != null)
            {
                WireLevelSceneBuilder(levelBuilder);
            }

            // Ensure Feedback Mediator, GameFeelController, FacilityLightingPreset, RadioCommsView, ToastView
            GameplayController gameplayCtrl = Object.FindFirstObjectByType<GameplayController>(FindObjectsInactive.Include);
            Transform managersParent = gameplayCtrl != null ? gameplayCtrl.transform.parent : null;

            GameplayFeedbackMediator mediator = Object.FindFirstObjectByType<GameplayFeedbackMediator>(FindObjectsInactive.Include);
            if (mediator == null)
            {
                GameObject go = new GameObject("GameplayFeedbackMediator");
                if (managersParent != null) go.transform.SetParent(managersParent, false);
                mediator = go.AddComponent<GameplayFeedbackMediator>();
            }

            GameFeelController gameFeel = Object.FindFirstObjectByType<GameFeelController>(FindObjectsInactive.Include);
            if (gameFeel == null)
            {
                GameObject go = new GameObject("GameFeelController");
                if (managersParent != null) go.transform.SetParent(managersParent, false);
                gameFeel = go.AddComponent<GameFeelController>();
            }

            CinemachineImpulseSource impulseSource = gameFeel.GetComponent<CinemachineImpulseSource>();
            if (impulseSource == null)
            {
                impulseSource = gameFeel.gameObject.AddComponent<CinemachineImpulseSource>();
            }

            SerializedObject gfSo = new SerializedObject(gameFeel);
            SetRef(gfSo, "_mediator", mediator);
            SetRef(gfSo, "_postProcessVolume", globalVolume);
            SetRef(gfSo, "_impulseSource", impulseSource);
            gfSo.ApplyModifiedPropertiesWithoutUndo();

            FacilityLightingPreset lightingPreset = Object.FindFirstObjectByType<FacilityLightingPreset>(FindObjectsInactive.Include);
            if (lightingPreset == null)
            {
                GameObject go = new GameObject("FacilityLightingPreset");
                if (managersParent != null) go.transform.SetParent(managersParent, false);
                lightingPreset = go.AddComponent<FacilityLightingPreset>();
            }

            HudView hudView = Object.FindFirstObjectByType<HudView>(FindObjectsInactive.Include);
            RadioCommsView radioView = Object.FindFirstObjectByType<RadioCommsView>(FindObjectsInactive.Include);
            ToastView toastView = Object.FindFirstObjectByType<ToastView>(FindObjectsInactive.Include);

            TMP_FontAsset titleFont = LoadFontOrFallback(FontBoldSdfPath, FontRegularSdfPath);
            TMP_FontAsset bodyFont = LoadFontOrFallback(FontRegularSdfPath, FontSemiBoldSdfPath);
            TMP_FontAsset monoFont = LoadFontOrFallback(FontMonoSdfPath, FontRegularSdfPath);

            if (hudView != null)
            {
                SerializedObject hudSo = new SerializedObject(hudView);
                if (titleFont != null) SetRef(hudSo, "_titleFont", titleFont);
                if (bodyFont != null) SetRef(hudSo, "_bodyFont", bodyFont);
                if (monoFont != null) SetRef(hudSo, "_monoFont", monoFont);
                if (radioView != null) SetRef(hudSo, "_radioCommsView", radioView);
                if (toastView != null) SetRef(hudSo, "_toastView", toastView);
                hudSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (gameplayCtrl != null)
            {
                SerializedObject gcSo = new SerializedObject(gameplayCtrl);
                SetRef(gcSo, "_inputAdapter", inputAdapter);
                SetRef(gcSo, "_levelBuilder", levelBuilder);
                SetRef(gcSo, "_audioManager", audioManager);
                SetRef(gcSo, "_hudView", hudView);
                SetRef(gcSo, "_playerRig", playerRig);
                SetRef(gcSo, "_feedbackMediator", mediator);
                SetRef(gcSo, "_gameFeelController", gameFeel);
                SetRef(gcSo, "_lightingPreset", lightingPreset);
                SetRef(gcSo, "_radioCommsView", radioView);
                SetRef(gcSo, "_toastView", toastView);
                gcSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private void WireMainMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneMainMenuPath, OpenSceneMode.Single);
            ZeroDirectionalLights();

            GameObject backdropInst = null;
            GameObject backdropPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMenuBackdropPath);
            if (backdropPrefab != null)
            {
                GameObject existingBackdrop = GameObject.Find("MenuBackdrop_Prefab");
                if (existingBackdrop != null)
                {
                    DestroyImmediate(existingBackdrop);
                }
                backdropInst = PrefabUtility.InstantiatePrefab(backdropPrefab) as GameObject;
                if (backdropInst != null)
                {
                    backdropInst.transform.position = Vector3.zero;
                    backdropInst.transform.rotation = Quaternion.identity;
                }
            }

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                mainCam = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            }
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(3f, 1.85f, 1.2f);
                mainCam.transform.rotation = Quaternion.Euler(-2f, 0f, 0f);
                mainCam.fieldOfView = 60f;
                mainCam.nearClipPlane = 0.1f;
                mainCam.allowHDR = true;

                UniversalAdditionalCameraData camData = mainCam.GetUniversalAdditionalCameraData();
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                camData.dithering = true;

                MenuCameraSway cameraSway = GetOrAdd<MenuCameraSway>(mainCam.gameObject);
                SerializedObject swaySo = new SerializedObject(cameraSway);
                SetBoolIfFound(swaySo, "_isSwayEnabled", true);
                SetFloatIfFound(swaySo, "_amplitudeX", 0.14f);
                SetFloatIfFound(swaySo, "_amplitudeY", 0.05f);
                SetFloatIfFound(swaySo, "_yawAmplitudeDeg", 0.7f);
                SetFloatIfFound(swaySo, "_cycleDurationSeconds", 14f);
                swaySo.ApplyModifiedPropertiesWithoutUndo();
            }

            EnsureGlobalVolume("Global Volume", VolMainMenuPath);

            AudioManager audioManager = EnsureAndWireAudioManager(isMainMenu: true);
            MainMenuController menuCtrl = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (menuCtrl != null)
            {
                GameObject systemsHost = GameObject.Find("MenuSystems");
                if (systemsHost == null)
                {
                    systemsHost = menuCtrl.gameObject;
                }
                MenuPortalTransition portalTransition = GetOrAdd<MenuPortalTransition>(systemsHost);

                DoorView backdropDoor = null;
                Light portalBurstLight = null;
                if (backdropInst != null)
                {
                    backdropDoor = backdropInst.GetComponentInChildren<DoorView>(true);
                    foreach (Light l in backdropInst.GetComponentsInChildren<Light>(true))
                    {
                        if (l != null && l.name == "PortalBurstLight")
                        {
                            portalBurstLight = l;
                            break;
                        }
                    }
                }

                TMP_FontAsset titleFont = LoadFontOrFallback(FontBoldSdfPath, FontRegularSdfPath);
                TMP_FontAsset bodyFont = LoadFontOrFallback(FontRegularSdfPath, FontSemiBoldSdfPath);
                TMP_FontAsset monoFont = LoadFontOrFallback(FontMonoSdfPath, FontRegularSdfPath);

                SerializedObject menuSo = new SerializedObject(menuCtrl);
                SetRef(menuSo, "_audioManager", audioManager);
                if (titleFont != null) SetRef(menuSo, "_titleFont", titleFont);
                if (bodyFont != null) SetRef(menuSo, "_bodyFont", bodyFont);
                if (monoFont != null) SetRef(menuSo, "_monoFont", monoFont);
                SetRef(menuSo, "_backdropDoor", backdropDoor);
                SetRef(menuSo, "_portalBurstLight", portalBurstLight);
                SetRef(menuSo, "_portalTransition", portalTransition);
                menuSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private void WireLevelSceneBuilder(LevelSceneBuilder builder)
        {
            SerializedObject so = new SerializedObject(builder);
            SetRef(so, "_atmPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabCipherLockPath));
            SetRef(so, "_shapeHolderPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabShapeHolderPath));
            SetRef(so, "_doorPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDoorPath));
            SetRef(so, "_clueBoardPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabClueBoardPath));
            SetRef(so, "_keycardPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabKeycardPath));
            SetRef(so, "_laserBeamPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabLaserBeamPath));
            SetRef(so, "_dronePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDronePath));
            SetRef(so, "_emergencyBeaconPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabEmergencyBeaconPath));

            SetRef(so, "_matGreen", AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Green.mat"));
            SetRef(so, "_matRed", AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Red.mat"));
            SetRef(so, "_matPurple", AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Purple.mat"));
            SetRef(so, "_matYellow", AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Yellow.mat"));
            SetRef(so, "_matCyan", AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Cyan.mat"));
            SetRef(so, "_matMatchedEmerald", AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/Mat_Lock_Emerald.mat"));

            // Update ONLY Room_01 and Room_07 in _customRoomPrefabs; keep Room_02..06, 08..10 intact!
            SerializedProperty customRooms = so.FindProperty("_customRoomPrefabs");
            if (customRooms != null && customRooms.isArray)
            {
                UpsertRoomPrefabEntry(customRooms, "Room_01", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoom01Path));
                UpsertRoomPrefabEntry(customRooms, "Room_07", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoom07Path));
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpsertRoomPrefabEntry(SerializedProperty listProp, string roomName, GameObject prefab)
        {
            if (listProp == null || prefab == null)
            {
                return;
            }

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
            added.FindPropertyRelative("RoomName").stringValue = roomName;
            added.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
        }

        private AudioManager EnsureAndWireAudioManager(bool isMainMenu)
        {
            // Keep AudioManager on its OWN dedicated root GameObject so DontDestroyOnLoad NEVER
            // drags MenuSystems (MainMenuController/Canvas) or GameSystems into other scenes!
            AudioManager[] allAudio = Object.FindObjectsByType<AudioManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            AudioManager standalone = null;
            string[] sourceChildNames = { "BGM_SourceA", "BGM_SourceB", "Ambience_Source", "SFX_Source", "Heartbeat_Source" };

            foreach (AudioManager candidate in allAudio)
            {
                if (candidate == null) continue;
                bool sharesController = candidate.GetComponent<MainMenuController>() != null ||
                                        candidate.GetComponent<GameplayController>() != null ||
                                        candidate.GetComponent<HudView>() != null ||
                                        candidate.GetComponent<LevelSceneBuilder>() != null ||
                                        candidate.transform.parent != null;
                if (sharesController)
                {
                    foreach (string srcName in sourceChildNames)
                    {
                        Transform child = candidate.transform.Find(srcName);
                        if (child != null) DestroyImmediate(child.gameObject);
                    }
                    DestroyImmediate(candidate);
                }
                else if (standalone == null)
                {
                    standalone = candidate;
                }
                else
                {
                    DestroyImmediate(candidate.gameObject);
                }
            }

            AudioManager am = standalone;
            if (am == null)
            {
                GameObject existingGo = GameObject.Find("AudioManager");
                GameObject go = existingGo != null && existingGo.transform.parent == null
                    ? existingGo
                    : new GameObject("AudioManager");
                am = GetOrAdd<AudioManager>(go);
            }

            AudioSource srcA = EnsureChildAudioSource(am.transform, "BGM_SourceA", loop: true, playOnAwake: false, volume: 0.45f);
            AudioSource srcB = EnsureChildAudioSource(am.transform, "BGM_SourceB", loop: true, playOnAwake: false, volume: 0f);
            AudioSource srcAmb = EnsureChildAudioSource(am.transform, "Ambience_Source", loop: true, playOnAwake: false, volume: 0.35f);
            AudioSource srcSfx = EnsureChildAudioSource(am.transform, "SFX_Source", loop: false, playOnAwake: false, volume: 0.9f);
            AudioSource srcHeart = EnsureChildAudioSource(am.transform, "Heartbeat_Source", loop: true, playOnAwake: false, volume: 0.5f);

            SerializedObject so = new SerializedObject(am);
            SetRef(so, "_bgmSourceA", srcA);
            SetRef(so, "_bgmSourceB", srcB);
            SetRef(so, "_ambienceSource", srcAmb);
            SetRef(so, "_sfxSource", srcSfx);
            SetRef(so, "_heartbeatSource", srcHeart);

            SetRef(so, "_bgmClip", LoadAudioClip(AudioBlacksiteRoot + "/synthtrack.wav"));
            SetRef(so, "_bgmTensionClip", LoadAudioClip(AudioBlacksiteRoot + "/upbeatfuture.wav"));
            SetRef(so, "_ambienceClip", LoadAudioClip(AudioBlacksiteRoot + "/background_rumble.wav"));
            SetRef(so, "_uiClickClip", LoadAudioClip(AudioBlacksiteRoot + "/button-release-sfx.mp3"));

            if (!isMainMenu)
            {
                AudioClip hiss1 = LoadAudioClip(AudioBlacksiteRoot + "/pressure_release_01.wav");
                AudioClip hiss2 = LoadAudioClip(AudioBlacksiteRoot + "/pressure_release_02.wav");
                List<AudioClip> hisses = new List<AudioClip>();
                if (hiss1 != null) hisses.Add(hiss1);
                if (hiss2 != null) hisses.Add(hiss2);
                SetObjectArray(so, "_pipeHissClips", hisses.ToArray());

                SetRef(so, "_atmInteractClip", LoadAudioClip(AudioBlacksiteRoot + "/button-push-sfx.mp3"));
                SetRef(so, "_atmLockedClip", LoadAudioClip(AudioBlacksiteRoot + "/incorrect-sfx.mp3"));
                SetRef(so, "_atmUnlockedClip", LoadAudioClip(AudioBlacksiteRoot + "/correct-sfx.mp3"));
                SetRef(so, "_keycardPickupClip", LoadAudioClip(AudioRoot + "/mokhoa_nhatdo.mp3"));
                SetRef(so, "_laserHitClip", LoadAudioClip(AudioRoot + "/baodongloi.mp3"));
                SetRef(so, "_droneAlertClip", LoadAudioClip(AudioBlacksiteRoot + "/siren.wav"));
                SetRef(so, "_doorUnlockedClip", LoadAudioClip(AudioBlacksiteRoot + "/enginestart.wav"));
                SetRef(so, "_victoryClip", LoadAudioClip(AudioRoot + "/tiengwin.mp3"));
                SetRef(so, "_gameOverClip", LoadAudioClip(AudioBlacksiteRoot + "/wompwomp.wav"));
                SetRef(so, "_toastClip", LoadAudioClip(AudioRoot + "/tick.mp3"));
                SetRef(so, "_radioOpenClip", LoadAudioClip(AudioBlacksiteRoot + "/button-push-sfx.mp3"));
                SetRef(so, "_radioCloseClip", LoadAudioClip(AudioBlacksiteRoot + "/button-release-sfx.mp3"));
                SetRef(so, "_typewriterBlipClip", LoadAudioClip(AudioBlacksiteRoot + "/typewriter-click-hold-sfx.mp3"));
                SetRef(so, "_viewToggleClip", LoadAudioClip(AudioBlacksiteRoot + "/button-release-sfx.mp3"));
                SetRef(so, "_flashlightToggleClip", LoadAudioClip(AudioBlacksiteRoot + "/flashlight_toggle_sfx.mp3"));
                SetRef(so, "_heartbeatClip", LoadAudioClip(AudioRoot + "/tick.mp3"));
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return am;
        }

        private static AudioSource EnsureChildAudioSource(Transform parent, string name, bool loop, bool playOnAwake, float volume)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, false);

            AudioSource src = GetOrAdd<AudioSource>(go);
            src.loop = loop;
            src.playOnAwake = playOnAwake;
            src.spatialBlend = 0f;
            src.volume = volume;
            return src;
        }

        private static Volume EnsureGlobalVolume(string name, string profilePath)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            Volume existing = Object.FindFirstObjectByType<Volume>(FindObjectsInactive.Include);
            if (existing == null)
            {
                GameObject go = new GameObject(name);
                existing = go.AddComponent<Volume>();
            }
            existing.isGlobal = true;
            existing.priority = 0f;
            if (profile != null)
            {
                existing.sharedProfile = profile;
            }
            return existing;
        }

        private static void ZeroDirectionalLights()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Light l in lights)
            {
                if (l != null && l.type == LightType.Directional)
                {
                    l.intensity = 0f;
                }
            }
        }

        private static void EnsureSingleEventSystem()
        {
            EventSystem[] systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 1; i < systems.Length; i++)
            {
                if (systems[i] != null)
                {
                    DestroyImmediate(systems[i].gameObject);
                }
            }
        }

        // =====================================================================
        // STEP 8: DELETE LEGACY CGY_ATM & VALIDATE
        // =====================================================================
        public void DeleteLegacyAtmAndValidate()
        {
            if (AssetDatabase.IsValidFolder("Assets/CGY_ATM"))
            {
                bool deleted = AssetDatabase.DeleteAsset("Assets/CGY_ATM");
                AppendLog(deleted ? "[Step 8] Deleted legacy Assets/CGY_ATM (+ .meta)." : "[WARN] Failed to delete Assets/CGY_ATM.");
            }
            else
            {
                AppendLog("[Step 8] Legacy Assets/CGY_ATM already removed.");
            }

            int issues = 0;

            // Validate Layer 8 & PC_RPAsset
            Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (tagAssets != null && tagAssets.Length > 0)
            {
                SerializedObject tagSo = new SerializedObject(tagAssets[0]);
                string layer8 = tagSo.FindProperty("layers")?.GetArrayElementAtIndex(PlayerLayerIndex)?.stringValue;
                if (layer8 != PlayerLayerName)
                {
                    AppendLog($"[AUDIT FAIL] Layer {PlayerLayerIndex} expected '{PlayerLayerName}', got '{layer8}'.");
                    issues++;
                }
            }

            UniversalRenderPipelineAsset rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            if (rp != null)
            {
                SerializedObject rpSo = new SerializedObject(rp);
                if (rpSo.FindProperty("m_ColorGradingMode")?.intValue != 1)
                {
                    AppendLog("[AUDIT FAIL] PC_RPAsset m_ColorGradingMode is not HDR (1).");
                    issues++;
                }
            }

            // Validate Fonts & Volumes
            string[] requiredAssets =
            {
                VolGameplayPath, VolMainMenuPath,
                FontRegularSdfPath, FontSemiBoldSdfPath, FontBoldSdfPath, FontMonoSdfPath
            };
            foreach (string assetPath in requiredAssets)
            {
                if (AssetDatabase.LoadMainAssetAtPath(assetPath) == null)
                {
                    AppendLog("[AUDIT FAIL] Missing asset: " + assetPath);
                    issues++;
                }
            }

            // Validate all 13 built prefabs
            string[] prefabsToAudit =
            {
                PrefabCipherLockPath, PrefabDoorPath, PrefabKeycardPath, PrefabLaserBeamPath,
                PrefabDronePath, PrefabClueBoardPath, PrefabShapeHolderPath, PrefabEmergencyBeaconPath,
                PrefabWalkieTalkiePath, PrefabPlayerRigPath, PrefabMenuBackdropPath, PrefabRoom01Path, PrefabRoom07Path
            };

            foreach (string prefabPath in prefabsToAudit)
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (pf == null)
                {
                    AppendLog("[AUDIT FAIL] Missing prefab: " + prefabPath);
                    issues++;
                    continue;
                }

                int missingScripts = CountMissingScriptsInHierarchy(pf);
                if (missingScripts > 0)
                {
                    AppendLog($"[AUDIT FAIL] {prefabPath} has {missingScripts} missing script(s).");
                    issues += missingScripts;
                }
            }

            issues += AuditRoomAnchors(PrefabRoom01Path, expectBackDoor: false);
            issues += AuditRoomAnchors(PrefabRoom07Path, expectBackDoor: true);

            // Validate both scenes
            string activePath = SceneManager.GetActiveScene().path;
            try
            {
                issues += AuditScene(SceneGameplayPath, isGameplay: true);
                issues += AuditScene(SceneMainMenuPath, isGameplay: false);
            }
            finally
            {
                if (!string.IsNullOrEmpty(activePath) && File.Exists(activePath))
                {
                    EditorSceneManager.OpenScene(activePath, OpenSceneMode.Single);
                }
            }

            AppendLog(issues == 0
                ? "[AUDIT PASS] 0 missing scripts, 0 broken required references across all 12 prefabs & 2 scenes."
                : $"[AUDIT WARN] Completed with {issues} issue(s) — check log above.");
        }

        private int AuditRoomAnchors(string roomPath, bool expectBackDoor)
        {
            GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(roomPath);
            RoomAnchorPoint anchor = pf != null ? pf.GetComponent<RoomAnchorPoint>() : null;
            if (anchor == null)
            {
                AppendLog("[AUDIT FAIL] Missing RoomAnchorPoint on " + roomPath);
                return 1;
            }

            int errs = 0;
            if (anchor.EntryAnchor == null) { AppendLog("[AUDIT FAIL] EntryAnchor null on " + roomPath); errs++; }
            if (anchor.ExitAnchor == null) { AppendLog("[AUDIT FAIL] ExitAnchor null on " + roomPath); errs++; }
            if (anchor.ClueBoardAnchor == null) { AppendLog("[AUDIT FAIL] ClueBoardAnchor null on " + roomPath); errs++; }
            if (anchor.ShapeRailAnchor == null) { AppendLog("[AUDIT FAIL] ShapeRailAnchor null on " + roomPath); errs++; }
            if (anchor.EmergencyBeaconAnchor == null) { AppendLog("[AUDIT FAIL] EmergencyBeaconAnchor null on " + roomPath); errs++; }
            if (expectBackDoor && anchor.BackEntryDoor == null) { AppendLog("[AUDIT FAIL] BackEntryDoor null on " + roomPath); errs++; }
            return errs;
        }

        private int AuditScene(string scenePath, bool isGameplay)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int errs = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                int missing = CountMissingScriptsInHierarchy(root);
                if (missing > 0)
                {
                    AppendLog($"[AUDIT FAIL] Scene '{scenePath}' root '{root.name}' has {missing} missing script(s).");
                    errs += missing;
                }
            }

            if (Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include) == null)
            {
                AppendLog($"[AUDIT FAIL] Scene '{scenePath}' missing AudioManager.");
                errs++;
            }

            if (Object.FindFirstObjectByType<Volume>(FindObjectsInactive.Include) == null)
            {
                AppendLog($"[AUDIT FAIL] Scene '{scenePath}' missing Global Volume.");
                errs++;
            }

            if (isGameplay)
            {
                if (Object.FindFirstObjectByType<PlayerRigController>(FindObjectsInactive.Include) == null) { AppendLog("[AUDIT FAIL] Missing PlayerRigController in Scene_Gameplay."); errs++; }
                if (Object.FindFirstObjectByType<LevelSceneBuilder>(FindObjectsInactive.Include) == null) { AppendLog("[AUDIT FAIL] Missing LevelSceneBuilder in Scene_Gameplay."); errs++; }
                if (Object.FindFirstObjectByType<GameplayController>(FindObjectsInactive.Include) == null) { AppendLog("[AUDIT FAIL] Missing GameplayController in Scene_Gameplay."); errs++; }
                if (Object.FindFirstObjectByType<GameFeelController>(FindObjectsInactive.Include) == null) { AppendLog("[AUDIT FAIL] Missing GameFeelController in Scene_Gameplay."); errs++; }
                if (Object.FindFirstObjectByType<GameplayFeedbackMediator>(FindObjectsInactive.Include) == null) { AppendLog("[AUDIT FAIL] Missing GameplayFeedbackMediator in Scene_Gameplay."); errs++; }
                if (Object.FindFirstObjectByType<FacilityLightingPreset>(FindObjectsInactive.Include) == null) { AppendLog("[AUDIT FAIL] Missing FacilityLightingPreset in Scene_Gameplay."); errs++; }
            }
            else
            {
                if (Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include) == null) { AppendLog("[AUDIT FAIL] Missing MainMenuController in Scene_MainMenu."); errs++; }
            }

            return errs;
        }

        private static int CountMissingScriptsInHierarchy(GameObject root)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            foreach (Transform child in root.transform)
            {
                count += CountMissingScriptsInHierarchy(child.gameObject);
            }
            return count;
        }

        // =====================================================================
        // SHARED HELPERS (PREFAB, BOUNDS, SERIALIZEDOBJECT, LIGHTS, AUDIO)
        // =====================================================================
        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null)
            {
                comp = go.AddComponent<T>();
            }
            return comp;
        }

        private static SpatialAudioEmitter ConfigureSpatialAudioEmitter(GameObject go, float minDist, float maxDist, float volume)
        {
            AudioSource src = GetOrAdd<AudioSource>(go);
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.volume = volume;
            src.playOnAwake = false;

            SpatialAudioEmitter emitter = GetOrAdd<SpatialAudioEmitter>(go);
            SerializedObject emSo = new SerializedObject(emitter);
            SetRef(emSo, "_audioSource", src);
            SetFloatIfFound(emSo, "_minDistance", minDist);
            SetFloatIfFound(emSo, "_maxDistance", maxDist);
            SetFloatIfFound(emSo, "_baseVolume", volume);
            emSo.ApplyModifiedPropertiesWithoutUndo();
            return emitter;
        }

        private static GameObject InstantiateOrCreateFallback(
            GameObject sourcePrefab, Transform parent, string name,
            PrimitiveType fallbackType, Material fallbackMat, Vector3 fallbackScale)
        {
            GameObject go = null;
            if (sourcePrefab != null)
            {
                go = PrefabUtility.InstantiatePrefab(sourcePrefab, parent) as GameObject;
                if (go == null) go = Object.Instantiate(sourcePrefab, parent);
                go.name = name;
            }
            else
            {
                go = CreatePrimitiveChild(name, fallbackType, parent, Vector3.zero, Vector3.zero, fallbackScale, fallbackMat);
            }
            return go;
        }

        private static GameObject CreatePrimitiveChild(
            string name, PrimitiveType primitiveType, Transform parent,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            if (mat != null)
            {
                Renderer r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            }
            return go;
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
            Color color, float range, float spotAngle, float intensity, LightShadows shadows = LightShadows.None)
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
            l.shadows = shadows;
            return l;
        }

        private static GameObject LoadWarehousePrefab(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(WarehousePrefabsRoot + "/" + relativePath);
        }

        private static void SpawnAtExact(GameObject prefab, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            if (prefab == null) return;
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(localEuler);
            inst.transform.localScale = Vector3.one; // Mandatory 1:1:1 Warehouse tile scale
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

        private static void NormalizeAndGroundOnY(GameObject go, float targetHeight, bool centerXZ)
        {
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            if (!TryComputeRendererBounds(go, out Bounds b) || b.size.y < 0.001f) return;

            float scale = targetHeight / b.size.y;
            go.transform.localScale = Vector3.one * scale;
            if (!TryComputeRendererBounds(go, out Bounds scaled)) return;

            Vector3 p = go.transform.position;
            float offsetX = centerXZ ? (go.transform.position.x - scaled.center.x) : 0f;
            float offsetZ = centerXZ ? (go.transform.position.z - scaled.center.z) : 0f;
            float offsetY = p.y - scaled.min.y;
            go.transform.position = new Vector3(p.x + offsetX, p.y + offsetY, p.z + offsetZ);
        }

        private static void FitToMaxDimension(GameObject go, float targetMaxSize)
        {
            go.transform.localScale = Vector3.one;
            if (!TryComputeRendererBounds(go, out Bounds b)) return;
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.0001f)
            {
                go.transform.localScale = Vector3.one * (targetMaxSize / maxDim);
            }
        }

        private static bool TryComputeRendererBounds(GameObject go, out Bounds bounds)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            bounds = default;
            bool hasAny = false;
            foreach (Renderer r in renderers)
            {
                if (!hasAny)
                {
                    bounds = r.bounds;
                    hasAny = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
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

        private static void SavePrefab(GameObject root, string assetPath)
        {
            PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        }

        private static AudioClip LoadAudioClip(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }

        private static TMP_FontAsset LoadFontOrFallback(string primaryPath, string fallbackPath)
        {
            TMP_FontAsset primary = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(primaryPath);
            if (primary != null) return primary;
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fallbackPath);
        }

        private static void ForceApplyMaterial(GameObject go, Material mat)
        {
            if (go == null || mat == null) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Material[] existing = r.sharedMaterials;
                if (existing == null || existing.Length <= 1)
                {
                    r.sharedMaterial = mat;
                    continue;
                }

                Material[] replacement = new Material[existing.Length];
                for (int i = 0; i < replacement.Length; i++)
                {
                    replacement[i] = mat;
                }
                r.sharedMaterials = replacement;
            }
        }

        private static void EnforceOpaqueUrpSettings(Material mat)
        {
            if (mat == null) return;
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetFloat("_SrcBlend", 1f);
            mat.SetFloat("_DstBlend", 0f);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = -1;
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
        }

        private static void ApplyMaterialIfMissingOrNonUrp(GameObject go, Material mat)
        {
            if (go == null || mat == null) return;
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Material cur = r.sharedMaterial;
                if (cur == null || cur.shader != urpLit)
                {
                    r.sharedMaterial = mat;
                }
            }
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

        private static void SetFloatIfFound(SerializedObject so, string propName, float value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.floatValue = value;
        }

        private static void SetIntIfFound(SerializedObject so, string propName, int value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.intValue = value;
        }

        private static void SetBoolIfFound(SerializedObject so, string propName, bool value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.boolValue = value;
        }

        private static void SetStringIfFound(SerializedObject so, string propName, string value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.stringValue = value;
        }

        private static void SetVector3IfFound(SerializedObject so, string propName, Vector3 value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.vector3Value = value;
        }

        private static void SetObjectArray<T>(SerializedObject so, string propName, T[] items) where T : Object
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null || !prop.isArray) return;
            prop.arraySize = items != null ? items.Length : 0;
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static string BuildGlyphSet()
        {
            const string ascii = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~\n";
            const string punctuation = "\u201C\u201D\u2018\u2019\u2014\u2013\u2026\u2022\u00B0\u00D7\u00F7\u00B1\u2265\u2264\u2192\u2190\u2191\u2193\u2713\u2717\u2715\u25C6\u25B8\u25BE\u25CF\u203A\u00AB\u00BB";
            const string vietnamese =
                "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý" +
                "ĂăĐđĨĩŨũƠơƯư" +
                "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặ" +
                "ẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
                "ỈỉỊị" +
                "ỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợ" +
                "ỤụỦủỨứỪừỬửỮữỰự" +
                "ỲỳỴỵỶỷỸỹ";
            return ascii + punctuation + vietnamese;
        }
    }
}
#endif
