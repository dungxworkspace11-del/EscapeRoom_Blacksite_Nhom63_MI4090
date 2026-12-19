#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.App.Builder;
using EscapeRoom.Core.DTOs;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeRoom.App.EditorTools
{
    /// <summary>
    /// Công cụ tự động dựng khung 10 Prefab phòng (Room_01..Room_10) từ bộ asset Modular_SciFi:
    /// - Tự phát hiện pháp tuyến (normal) của mesh FBX để quay mặt tường 100% vào TRONG phòng (chống tàng hình / lọt skybox).
    /// - Có lõi tường/trần/vách kín bằng vật liệu URP/Lit + BoxCollider kín 4 mặt.
    /// - Gom các ô BlockedCells thành vách ngăn 2 mặt dày 0.36m (chừa lối đi rộng >1.15m ở LV07..10).
    /// - Thu gọn bán kính PlayerCapsule (0.5m -> 0.28m) trong Scene_Gameplay để đi qua mọi hành lang mượt mà.
    /// </summary>
    public class RoomShellGeneratorWindow : EditorWindow
    {
        private const string ModularFbxRoot = "Assets/_Project/Art/Models/Modular_SciFi/FBX";
        private const string RoomsOutputDir = "Assets/_Project/Prefabs/Rooms";
        private const string MaterialsOutputDir = "Assets/_Project/Materials";
        private const string GameplayScenePath = "Assets/_Project/Scenes/Scene_Gameplay.unity";

        private const float RoomHeight = 3.6f;
        private const float WallThickness = 0.28f;
        private const float PartitionThickness = 0.36f;
        private const float PartitionEndTrim = 0.14f;
        private const float FloorThickness = 0.24f;
        private const float DoorwayWidth = 2.2f;
        private const float DoorwayHeight = 2.8f;
        private const float TargetPlayerRadius = 0.28f;

        private bool _updateLevelJsonPrefabNames = true;
        private bool _registerInGameplayScene = true;
        private bool _includeCornerColumns = true;
        private bool _includeCeilingLights = true;
        private string _statusLog = "San sang dung lai 10 khung phong Room_01..Room_10 (tuong kin 2 mat, hanh lang rong, chong lot skybox).";

        private sealed class RoomTheme
        {
            public string LevelId;
            public string PrefabName;
            public string FloorFbx;
            public string WallFbx;
            public string RoofFbx;
            public string ColumnFbx;
            public string PartitionFbx;
            public string DoorFrameFbx;
            public string BackDoorFbx;
            public Color CoreWallTint;
            public Color LightColor;
            public float LightIntensity;
        }

        private static readonly RoomTheme[] RoomThemes =
        {
            new RoomTheme
            {
                LevelId = "LV01", PrefabName = "Room_01",
                FloorFbx = "Platforms/Platform_Simple.fbx",
                WallFbx = "Walls/WallAstra_Straight_Flat.fbx",
                RoofFbx = "Platforms/Platform_Simple2.fbx",
                ColumnFbx = "Columns/Column_Simple.fbx",
                PartitionFbx = "Walls/WallAstra_Straight.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_Square.fbx",
                BackDoorFbx = "Platforms/Door_Simple.fbx",
                CoreWallTint = new Color(0.24f, 0.27f, 0.31f),
                LightColor = new Color(0.94f, 0.97f, 1.0f), LightIntensity = 2.6f
            },
            new RoomTheme
            {
                LevelId = "LV02", PrefabName = "Room_02",
                FloorFbx = "Platforms/Platform_CenterPlate.fbx",
                WallFbx = "Walls/WallBand_Straight.fbx",
                RoofFbx = "Platforms/Platform_Simple2.fbx",
                ColumnFbx = "Columns/Column_Round.fbx",
                PartitionFbx = "Walls/WallBand_Straight.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_Square.fbx",
                BackDoorFbx = "Platforms/Door_Simple.fbx",
                CoreWallTint = new Color(0.18f, 0.27f, 0.29f),
                LightColor = new Color(0.78f, 0.98f, 0.96f), LightIntensity = 2.6f
            },
            new RoomTheme
            {
                LevelId = "LV03", PrefabName = "Room_03",
                FloorFbx = "Platforms/Platform_DarkPlates.fbx",
                WallFbx = "Walls/WallAstra_Straight_Divided.fbx",
                RoofFbx = "Platforms/Platform_Metal.fbx",
                ColumnFbx = "Columns/Column_Pipes.fbx",
                PartitionFbx = "Walls/WallAstra_Straight_Divided.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_A.fbx",
                BackDoorFbx = "Platforms/Door_DarkMetal.fbx",
                CoreWallTint = new Color(0.14f, 0.19f, 0.26f),
                LightColor = new Color(0.72f, 0.86f, 1.0f), LightIntensity = 2.7f
            },
            new RoomTheme
            {
                LevelId = "LV04", PrefabName = "Room_04",
                FloorFbx = "Platforms/Platform_Squares.fbx",
                WallFbx = "Walls/WallAstra_Straight.fbx",
                RoofFbx = "Platforms/Platform_Simple.fbx",
                ColumnFbx = "Columns/Column_MetalSupport.fbx",
                PartitionFbx = "Walls/WallAstra_Straight.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_Square.fbx",
                BackDoorFbx = "Platforms/Door_Simple.fbx",
                CoreWallTint = new Color(0.22f, 0.26f, 0.25f),
                LightColor = new Color(0.94f, 0.98f, 0.92f), LightIntensity = 2.6f
            },
            new RoomTheme
            {
                LevelId = "LV05", PrefabName = "Room_05",
                FloorFbx = "Platforms/Platform_Metal.fbx",
                WallFbx = "Walls/WallBand_Straight.fbx",
                RoofFbx = "Platforms/Platform_DarkPlates.fbx",
                ColumnFbx = "Columns/Column_Pipes.fbx",
                PartitionFbx = "Walls/WallBand_Straight.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_A.fbx",
                BackDoorFbx = "Platforms/Door_DarkMetal.fbx",
                CoreWallTint = new Color(0.24f, 0.21f, 0.17f),
                LightColor = new Color(1.0f, 0.90f, 0.72f), LightIntensity = 2.7f
            },
            new RoomTheme
            {
                LevelId = "LV06", PrefabName = "Room_06",
                FloorFbx = "Platforms/Platform_3Plates.fbx",
                WallFbx = "Walls/WallAstra_Straight_Flat.fbx",
                RoofFbx = "Platforms/Platform_Simple2.fbx",
                ColumnFbx = "Columns/Column_Astra.fbx",
                PartitionFbx = "Walls/WallAstra_Straight_Flat.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_Square.fbx",
                BackDoorFbx = "Platforms/Door_Simple.fbx",
                CoreWallTint = new Color(0.20f, 0.19f, 0.27f),
                LightColor = new Color(0.86f, 0.84f, 1.0f), LightIntensity = 2.6f
            },
            new RoomTheme
            {
                LevelId = "LV07", PrefabName = "Room_07",
                FloorFbx = "Platforms/Platform_DarkPlates.fbx",
                WallFbx = "Walls/WallBand_Straight.fbx",
                RoofFbx = "Platforms/Platform_Metal.fbx",
                ColumnFbx = "Columns/Column_MetalSupport.fbx",
                PartitionFbx = "Walls/WallBand_Straight.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_A.fbx",
                BackDoorFbx = "Platforms/Door_DarkMetal.fbx",
                CoreWallTint = new Color(0.25f, 0.19f, 0.16f),
                LightColor = new Color(1.0f, 0.84f, 0.68f), LightIntensity = 2.8f
            },
            new RoomTheme
            {
                LevelId = "LV08", PrefabName = "Room_08",
                FloorFbx = "Platforms/Platform_Metal2.fbx",
                WallFbx = "Walls/WallAstra_Straight_Divided.fbx",
                RoofFbx = "Platforms/Platform_DarkPlates.fbx",
                ColumnFbx = "Columns/Column_Large_Straight.fbx",
                PartitionFbx = "Walls/WallAstra_Straight_Divided.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_Square.fbx",
                BackDoorFbx = "Platforms/Door_DarkMetal.fbx",
                CoreWallTint = new Color(0.16f, 0.21f, 0.27f),
                LightColor = new Color(0.76f, 0.89f, 1.0f), LightIntensity = 2.8f
            },
            new RoomTheme
            {
                LevelId = "LV09", PrefabName = "Room_09",
                FloorFbx = "Platforms/Platform_3Plates.fbx",
                WallFbx = "Walls/WallAstra_Straight.fbx",
                RoofFbx = "Platforms/Platform_Metal.fbx",
                ColumnFbx = "Columns/Column_Hollow.fbx",
                PartitionFbx = "Walls/WallAstra_Straight.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_A.fbx",
                BackDoorFbx = "Platforms/Door_DarkMetal.fbx",
                CoreWallTint = new Color(0.15f, 0.24f, 0.23f),
                LightColor = new Color(0.76f, 0.96f, 0.90f), LightIntensity = 2.8f
            },
            new RoomTheme
            {
                LevelId = "LV10", PrefabName = "Room_10",
                FloorFbx = "Platforms/Platform_DarkPlates.fbx",
                WallFbx = "Walls/WallBand_Straight.fbx",
                RoofFbx = "Platforms/Platform_DarkPlates.fbx",
                ColumnFbx = "Columns/Column_Astra.fbx",
                PartitionFbx = "Walls/WallBand_Straight.fbx",
                DoorFrameFbx = "Platforms/Door_Frame_A.fbx",
                BackDoorFbx = "Platforms/Door_DarkMetal.fbx",
                CoreWallTint = new Color(0.24f, 0.15f, 0.19f),
                LightColor = new Color(1.0f, 0.76f, 0.82f), LightIntensity = 3.0f
            }
        };

        [MenuItem("Tools/EscapeRoom/Build 10 Room Shells")]
        public static void ShowWindow()
        {
            RoomShellGeneratorWindow win = GetWindow<RoomShellGeneratorWindow>("Room Shell Builder");
            win.minSize = new Vector2(460f, 340f);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("EscapeRoom — Dung Khung 10 Phong (v2: Tuong Kin + Hanh Lang Rong)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Phien ban v2 da sua dut diem:\n" +
                "- Tu phat hien mat truoc cua FBX (normal) de quay tuong vao TRONG phong + loi tuong dac chong lot skybox.\n" +
                "- Vach ngan LV07..10 gom thanh tuong 2 mat mong 0.36m, chua loi di >1.15m & hanh lang giua 2.64m.\n" +
                "- Thu gon ban kinh PlayerCapsule ve 0.28m (duong kinh 0.56m) de di qua moi khe cua & ATM muot ma.\n" +
                "- Giu nguyen nhanh 'Decorations' trong moi Prefab de ban tu do trang tri.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            _includeCornerColumns = EditorGUILayout.Toggle("Dat cot goc kien truc", _includeCornerColumns);
            _includeCeilingLights = EditorGUILayout.Toggle("Dat den tran & anh sang theo chu de", _includeCeilingLights);
            _registerInGameplayScene = EditorGUILayout.Toggle("Gan 10 phong & chinh PlayerCapsule trong Scene_Gameplay", _registerInGameplayScene);
            _updateLevelJsonPrefabNames = EditorGUILayout.Toggle("Cap nhat RoomPrefabName trong 10 JSON", _updateLevelJsonPrefabNames);

            EditorGUILayout.Space(10);
            if (GUILayout.Button("1. Build Lai 10 Khung Phong (Room_01..Room_10)", GUILayout.Height(38)))
            {
                BuildAllRoomShells();
            }

            EditorGUILayout.Space(4);
            if (GUILayout.Button("2. Chuyen Material Standard -> URP Lit (Art/Models)", GUILayout.Height(28)))
            {
                int upgraded = UpgradeMaterialsToUrp("Assets/_Project/Art/Models");
                _statusLog = $"Da kiem tra xong. So Material chuyen sang URP/Lit: {upgraded}.";
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Ket qua:", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(_statusLog, MessageType.None);
        }

        private void BuildAllRoomShells()
        {
            if (Application.isPlaying)
            {
                _statusLog = "Hay tat che do Play truoc khi dung khung phong!";
                return;
            }

            EnsureFolderExists(RoomsOutputDir);
            EnsureFolderExists(MaterialsOutputDir);

            string streamingLevelsDir = Path.Combine(Application.streamingAssetsPath, "Levels");
            string dataLevelsDir = ResolveDataLevelsDirectory();

            JsonSerializerSettings jsonSettings = new JsonSerializerSettings
            {
                Converters = new List<JsonConverter> { new StringEnumConverter() }
            };

            Dictionary<string, GameObject> generatedPrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            int builtCount = 0;

            try
            {
                for (int i = 0; i < RoomThemes.Length; i++)
                {
                    RoomTheme theme = RoomThemes[i];
                    EditorUtility.DisplayProgressBar(
                        "Building 10 Room Shells (v2)",
                        $"Dang dung {theme.PrefabName} ({theme.LevelId})...",
                        (float)i / RoomThemes.Length);

                    string levelFileName = $"level_{(i + 1):00}.json";
                    string streamingPath = Path.Combine(streamingLevelsDir, levelFileName);
                    if (!File.Exists(streamingPath))
                    {
                        Debug.LogWarning($"[RoomShellGenerator] Khong tim thay '{streamingPath}', bo qua.");
                        continue;
                    }

                    LevelDataDto dto = JsonConvert.DeserializeObject<LevelDataDto>(File.ReadAllText(streamingPath), jsonSettings);
                    if (dto == null)
                    {
                        continue;
                    }

                    GameObject prefabAsset = BuildSingleRoomPrefab(theme, dto, isFirstRoom: i == 0);
                    if (prefabAsset != null)
                    {
                        generatedPrefabs[theme.PrefabName] = prefabAsset;
                        builtCount++;

                        if (_updateLevelJsonPrefabNames)
                        {
                            UpdateJsonRoomPrefabName(streamingPath, theme.PrefabName);
                            if (!string.IsNullOrEmpty(dataLevelsDir))
                            {
                                string dataPath = Path.Combine(dataLevelsDir, levelFileName);
                                if (File.Exists(dataPath))
                                {
                                    UpdateJsonRoomPrefabName(dataPath, theme.PrefabName);
                                }
                            }
                        }
                    }
                }

                int upgraded = UpgradeMaterialsToUrp("Assets/_Project/Art/Models");

                if (_registerInGameplayScene && generatedPrefabs.Count > 0)
                {
                    RegisterPrefabsAndPlayerInGameplayScene(generatedPrefabs);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                _statusLog =
                    $"HOAN TAT (v2)! Da dung lai {builtCount}/10 Prefab tai '{RoomsOutputDir}' (URP upgraded: {upgraded}).\n" +
                    "Tuong & tran da quay dung mat vao trong + co loi kin, vach ngan LV07..10 mong 0.36m 2 mat, PlayerCapsule radius = 0.28m.\n" +
                    "Hay mo Scene_MainMenu va bam Play de test ngay!";
                Debug.Log($"[RoomShellGenerator] {_statusLog}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private GameObject BuildSingleRoomPrefab(RoomTheme theme, LevelDataDto dto, bool isFirstRoom)
        {
            float width = Mathf.Max(4f, dto.GridWidth * dto.CellSize);
            float depth = Mathf.Max(4f, dto.GridHeight * dto.CellSize);
            float entryX = Mathf.Clamp(dto.PlayerSpawn != null ? dto.PlayerSpawn.X : width * 0.5f, 1.3f, width - 1.3f);
            float exitX = Mathf.Clamp(dto.DoorPosition != null ? dto.DoorPosition.X : width * 0.5f, 1.3f, width - 1.3f);

            Material shellCoreMat = GetOrCreateShellMaterial($"Mat_Shell_{theme.PrefabName}", theme.CoreWallTint);
            Material ceilingCoreMat = GetOrCreateShellMaterial($"Mat_Ceiling_{theme.PrefabName}", theme.CoreWallTint * 0.72f);

            GameObject root = new GameObject(theme.PrefabName);

            try
            {
                Transform structure = CreateGroup(root.transform, "Structure");
                Transform floorGroup = CreateGroup(structure, "Floor");
                Transform wallsGroup = CreateGroup(structure, "Walls");
                Transform ceilingGroup = CreateGroup(structure, "Ceiling");
                Transform partitionsGroup = CreateGroup(structure, "Partitions");
                Transform columnsGroup = CreateGroup(structure, "Columns");
                Transform lightingGroup = CreateGroup(root.transform, "Lighting");
                Transform anchorsGroup = CreateGroup(root.transform, "Anchors");
                CreateGroup(root.transform, "Decorations");

                GameObject floorFbx = LoadModularFbx(theme.FloorFbx);
                GameObject wallFbx = LoadModularFbx(theme.WallFbx);
                GameObject roofFbx = LoadModularFbx(theme.RoofFbx);
                GameObject columnFbx = LoadModularFbx(theme.ColumnFbx);
                GameObject partitionFbx = LoadModularFbx(theme.PartitionFbx);
                GameObject doorFrameFbx = LoadModularFbx(theme.DoorFrameFbx);
                GameObject backDoorFbx = LoadModularFbx(theme.BackDoorFbx);
                GameObject lightFbx = LoadModularFbx("Props/Prop_Light_Wide.fbx");

                // Tự động đo hướng mặt hiển thị của tường FBX để luôn quay vào trong phòng!
                GameObject effectivePartitionFbx = partitionFbx != null ? partitionFbx : wallFbx;
                GameObject effectiveBackDoorFbx = backDoorFbx != null ? backDoorFbx : wallFbx;
                GameObject effectiveRoofFbx = roofFbx != null ? roofFbx : floorFbx;

                float wallFrontOffset = DetectMeshFrontYawOffset(wallFbx);
                float partFrontOffset = DetectMeshFrontYawOffset(effectivePartitionFbx);
                float backDoorFrontOffset = DetectMeshFrontYawOffset(effectiveBackDoorFbx);

                // 1. Sàn kín + gạch Modular (mặt trên Y = 0)
                CreateSolidBlock(
                    floorGroup,
                    "Floor_CoreSlab",
                    new Vector3(width * 0.5f, -FloorThickness * 0.5f - 0.01f, depth * 0.5f),
                    new Vector3(width + 0.6f, FloorThickness, depth + 0.6f),
                    ceilingCoreMat,
                    addCollider: true);
                BuildTiledHorizontalSurface(floorFbx, floorGroup, "FloorTile", width, depth, yCenter: -FloorThickness * 0.5f, thickness: FloorThickness, flipUpsideDown: false);

                // 2. Trần kín + tấm trần Modular (mặt dưới quay vào trong tại Y = RoomHeight)
                CreateSolidBlock(
                    ceilingGroup,
                    "Ceiling_CoreSlab",
                    new Vector3(width * 0.5f, RoomHeight + FloorThickness * 0.5f + 0.02f, depth * 0.5f),
                    new Vector3(width + 0.6f, FloorThickness, depth + 0.6f),
                    ceilingCoreMat,
                    addCollider: true);
                BuildTiledHorizontalSurface(effectiveRoofFbx, ceilingGroup, "CeilingTile", width, depth, yCenter: RoomHeight + FloorThickness * 0.5f, thickness: FloorThickness, flipUpsideDown: true);

                // 3. Tường Tây (X = 0, mặt hướng +X: yaw = 90 + offset) & Tường Đông (X = width, mặt hướng -X: yaw = -90 + offset)
                BuildSolidWallSpanZ(wallFbx, wallsGroup, "Wall_West", shellCoreMat, xCenter: -WallThickness * 0.5f, zStart: 0f, zEnd: depth, yBottom: 0f, height: RoomHeight, yRot: 90f + wallFrontOffset);
                BuildSolidWallSpanZ(wallFbx, wallsGroup, "Wall_East", shellCoreMat, xCenter: width + WallThickness * 0.5f, zStart: 0f, zEnd: depth, yBottom: 0f, height: RoomHeight, yRot: -90f + wallFrontOffset);

                // 4. Tường Nam (Z = 0, mặt hướng +Z: yaw = 0 + offset): LV01 bịt kín, LV02..10 chừa cửa vào tại entryX
                if (isFirstRoom)
                {
                    BuildSolidWallSpanX(wallFbx, wallsGroup, "Wall_South_Solid", shellCoreMat, zCenter: -WallThickness * 0.5f, xStart: 0f, xEnd: width, yBottom: 0f, height: RoomHeight, yRot: 0f + wallFrontOffset);
                }
                else
                {
                    BuildWallWithDoorwayX(wallFbx, doorFrameFbx, wallsGroup, "Wall_South", shellCoreMat, zCenter: -WallThickness * 0.5f, width: width, doorCenterX: entryX, yRot: 0f + wallFrontOffset);
                }

                // 5. Tường Bắc (Z = depth, mặt hướng -Z: yaw = 180 + offset): chừa khung cửa thoát tại exitX
                BuildWallWithDoorwayX(wallFbx, doorFrameFbx, wallsGroup, "Wall_North", shellCoreMat, zCenter: depth + WallThickness * 0.5f, width: width, doorCenterX: exitX, yRot: 180f + wallFrontOffset);

                // 6. Vách ngăn bên trong (LV07..10): gom các BlockedCells liền nhau thành tường 2 mặt dày 0.36m!
                BuildGroupedPartitions(dto, effectivePartitionFbx, partFrontOffset, shellCoreMat, partitionsGroup);

                // 7. Cột góc kiến trúc
                if (_includeCornerColumns && columnFbx != null)
                {
                    Vector3 colSize = new Vector3(0.42f, RoomHeight, 0.42f);
                    InstantiateFittedTile(columnFbx, columnsGroup, "Col_SW", new Vector3(0.21f, RoomHeight * 0.5f, 0.21f), colSize, 0f);
                    InstantiateFittedTile(columnFbx, columnsGroup, "Col_SE", new Vector3(width - 0.21f, RoomHeight * 0.5f, 0.21f), colSize, 0f);
                    InstantiateFittedTile(columnFbx, columnsGroup, "Col_NW", new Vector3(0.21f, RoomHeight * 0.5f, depth - 0.21f), colSize, 0f);
                    InstantiateFittedTile(columnFbx, columnsGroup, "Col_NE", new Vector3(width - 0.21f, RoomHeight * 0.5f, depth - 0.21f), colSize, 0f);
                }

                // 8. Đèn trần & PointLight theo chủ đề phòng
                if (_includeCeilingLights)
                {
                    BuildRoomLighting(lightFbx, lightingGroup, width, depth, theme.LightColor, theme.LightIntensity);
                }

                // 9. Anchors & BackEntryDoor (bắt buộc cho LV02..10, có lõi kín + BoxCollider)
                GameObject entryAnchor = new GameObject("EntryAnchor");
                entryAnchor.transform.SetParent(anchorsGroup, false);
                entryAnchor.transform.localPosition = new Vector3(entryX, 0f, 0f);
                entryAnchor.transform.localRotation = Quaternion.identity;

                GameObject exitAnchor = new GameObject("ExitAnchor");
                exitAnchor.transform.SetParent(anchorsGroup, false);
                exitAnchor.transform.localPosition = new Vector3(exitX, 0f, depth);
                exitAnchor.transform.localRotation = Quaternion.identity;

                GameObject backEntryDoor = null;
                if (!isFirstRoom)
                {
                    Vector3 backDoorCenter = new Vector3(entryX, DoorwayHeight * 0.5f, -WallThickness * 0.5f);
                    Vector3 backDoorSize = new Vector3(DoorwayWidth, DoorwayHeight, WallThickness);
                    backEntryDoor = new GameObject("BackEntryDoor");
                    backEntryDoor.transform.SetParent(anchorsGroup, false);
                    backEntryDoor.transform.localPosition = backDoorCenter;

                    CreateSolidBlock(backEntryDoor.transform, "DoorCore", Vector3.zero, backDoorSize, shellCoreMat, addCollider: true);
                    InstantiateFittedTile(
                        effectiveBackDoorFbx,
                        backEntryDoor.transform,
                        "DoorVisual",
                        Vector3.zero,
                        new Vector3(DoorwayWidth, DoorwayHeight, WallThickness + 0.04f),
                        0f + backDoorFrontOffset);
                }

                RoomAnchorPoint anchorPoint = root.AddComponent<RoomAnchorPoint>();
                SerializedObject so = new SerializedObject(anchorPoint);
                so.FindProperty("_entryAnchor").objectReferenceValue = entryAnchor.transform;
                so.FindProperty("_exitAnchor").objectReferenceValue = exitAnchor.transform;
                so.FindProperty("_backEntryDoor").objectReferenceValue = backEntryDoor;
                so.ApplyModifiedPropertiesWithoutUndo();

                string prefabPath = $"{RoomsOutputDir}/{theme.PrefabName}.prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Gom các ô BlockedCells liền kề theo cột X thành vách ngăn 2 mặt mỏng 0.36m
        /// giúp lối đi giữa 2 đầu tường và quanh ATM rộng thoáng (>1.15m) mà vẫn khớp 100% lưới A*.
        /// </summary>
        private static void BuildGroupedPartitions(
            LevelDataDto dto,
            GameObject wallFbx,
            float frontYawOffset,
            Material coreMat,
            Transform parent)
        {
            if (dto.BlockedCells == null || dto.BlockedCells.Count == 0)
            {
                return;
            }

            float cellSize = Mathf.Max(0.5f, dto.CellSize);
            Dictionary<int, List<int>> byColumnX = new Dictionary<int, List<int>>();
            foreach (GridCoordDto cell in dto.BlockedCells)
            {
                if (!byColumnX.TryGetValue(cell.X, out List<int> zList))
                {
                    zList = new List<int>();
                    byColumnX[cell.X] = zList;
                }

                if (!zList.Contains(cell.Z))
                {
                    zList.Add(cell.Z);
                }
            }

            foreach (KeyValuePair<int, List<int>> kvp in byColumnX)
            {
                int colX = kvp.Key;
                List<int> zs = kvp.Value;
                zs.Sort();

                int runStart = zs[0];
                int runPrev = zs[0];

                for (int i = 1; i <= zs.Count; i++)
                {
                    bool contiguous = i < zs.Count && zs[i] == runPrev + 1;
                    if (contiguous)
                    {
                        runPrev = zs[i];
                        continue;
                    }

                    // Dựng 1 dải vách ngăn liên tục cho cột colX từ runStart..runPrev
                    float xCenter = (colX + 0.5f) * cellSize;
                    float zStart = runStart * cellSize + PartitionEndTrim;
                    float zEnd = (runPrev + 1) * cellSize - PartitionEndTrim;
                    float length = Mathf.Max(0.4f, zEnd - zStart);
                    float zCenter = (zStart + zEnd) * 0.5f;

                    Transform wallRun = CreateGroup(parent, $"Partition_X{colX}_Z{runStart}to{runPrev}");

                    // Lõi đặc + BoxCollider gọn 0.36m
                    CreateSolidBlock(
                        wallRun,
                        "Partition_Core",
                        new Vector3(xCenter, RoomHeight * 0.5f, zCenter),
                        new Vector3(PartitionThickness, RoomHeight, length),
                        coreMat,
                        addCollider: true);

                    // Ốp mặt modular cả 2 bên (-X và +X) để nhìn đẹp từ cả 2 hành lang!
                    int segments = Mathf.Max(1, Mathf.RoundToInt(length / 2.2f));
                    float segLen = length / segments;
                    float skinThickness = 0.09f;
                    for (int s = 0; s < segments; s++)
                    {
                        float cz = zStart + (s + 0.5f) * segLen;
                        // Mặt quay sang trái (-X)
                        InstantiateFittedTile(
                            wallFbx,
                            wallRun,
                            $"SkinLeft_{s}",
                            new Vector3(xCenter - PartitionThickness * 0.5f - skinThickness * 0.3f, RoomHeight * 0.5f, cz),
                            new Vector3(skinThickness, RoomHeight, segLen),
                            -90f + frontYawOffset);

                        // Mặt quay sang phải (+X)
                        InstantiateFittedTile(
                            wallFbx,
                            wallRun,
                            $"SkinRight_{s}",
                            new Vector3(xCenter + PartitionThickness * 0.5f + skinThickness * 0.3f, RoomHeight * 0.5f, cz),
                            new Vector3(skinThickness, RoomHeight, segLen),
                            90f + frontYawOffset);
                    }

                    if (i < zs.Count)
                    {
                        runStart = zs[i];
                        runPrev = zs[i];
                    }
                }
            }
        }

        private static void BuildTiledHorizontalSurface(
            GameObject tileFbx,
            Transform parent,
            string prefix,
            float width,
            float depth,
            float yCenter,
            float thickness,
            bool flipUpsideDown)
        {
            int tilesX = Mathf.Max(2, Mathf.RoundToInt(width / 3f));
            int tilesZ = Mathf.Max(2, Mathf.RoundToInt(depth / 3f));
            float tileW = width / tilesX;
            float tileD = depth / tilesZ;

            for (int ix = 0; ix < tilesX; ix++)
            {
                for (int iz = 0; iz < tilesZ; iz++)
                {
                    Vector3 center = new Vector3((ix + 0.5f) * tileW, yCenter, (iz + 0.5f) * tileD);
                    Vector3 size = new Vector3(tileW, thickness, tileD);
                    GameObject tile = InstantiateFittedTile(tileFbx, parent, $"{prefix}_{ix}_{iz}", center, size, 0f);
                    if (flipUpsideDown && tile != null)
                    {
                        tile.transform.RotateAround(center, Vector3.right, 180f);
                    }
                }
            }
        }

        private static void BuildSolidWallSpanX(
            GameObject wallFbx,
            Transform parent,
            string prefix,
            Material coreMat,
            float zCenter,
            float xStart,
            float xEnd,
            float yBottom,
            float height,
            float yRot)
        {
            float span = xEnd - xStart;
            if (span <= 0.05f || height <= 0.05f)
            {
                return;
            }

            // Lõi tường đặc + BoxCollider ngăn tuyệt đối lọt skybox & xuyên tường
            CreateSolidBlock(
                parent,
                $"{prefix}_Core",
                new Vector3((xStart + xEnd) * 0.5f, yBottom + height * 0.5f, zCenter),
                new Vector3(span + 0.04f, height, WallThickness),
                coreMat,
                addCollider: true);

            // Ốp mặt tường Modular quay vào trong phòng
            int segments = Mathf.Max(1, Mathf.RoundToInt(span / 3f));
            float segW = span / segments;
            for (int i = 0; i < segments; i++)
            {
                float cx = xStart + (i + 0.5f) * segW;
                Vector3 center = new Vector3(cx, yBottom + height * 0.5f, zCenter);
                Vector3 size = new Vector3(segW, height, WallThickness + 0.04f);
                InstantiateFittedTile(wallFbx, parent, $"{prefix}_{i}", center, size, yRot);
            }
        }

        private static void BuildSolidWallSpanZ(
            GameObject wallFbx,
            Transform parent,
            string prefix,
            Material coreMat,
            float xCenter,
            float zStart,
            float zEnd,
            float yBottom,
            float height,
            float yRot)
        {
            float span = zEnd - zStart;
            if (span <= 0.05f || height <= 0.05f)
            {
                return;
            }

            CreateSolidBlock(
                parent,
                $"{prefix}_Core",
                new Vector3(xCenter, yBottom + height * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(WallThickness, height, span + 0.04f),
                coreMat,
                addCollider: true);

            int segments = Mathf.Max(1, Mathf.RoundToInt(span / 3f));
            float segD = span / segments;
            for (int i = 0; i < segments; i++)
            {
                float cz = zStart + (i + 0.5f) * segD;
                Vector3 center = new Vector3(xCenter, yBottom + height * 0.5f, cz);
                Vector3 size = new Vector3(WallThickness + 0.04f, height, segD);
                InstantiateFittedTile(wallFbx, parent, $"{prefix}_{i}", center, size, yRot);
            }
        }

        private static void BuildWallWithDoorwayX(
            GameObject wallFbx,
            GameObject doorFrameFbx,
            Transform parent,
            string prefix,
            Material coreMat,
            float zCenter,
            float width,
            float doorCenterX,
            float yRot)
        {
            float doorLeft = Mathf.Max(0f, doorCenterX - DoorwayWidth * 0.5f);
            float doorRight = Mathf.Min(width, doorCenterX + DoorwayWidth * 0.5f);

            BuildSolidWallSpanX(wallFbx, parent, $"{prefix}_Left", coreMat, zCenter, 0f, doorLeft, 0f, RoomHeight, yRot);
            BuildSolidWallSpanX(wallFbx, parent, $"{prefix}_Right", coreMat, zCenter, doorRight, width, 0f, RoomHeight, yRot);
            BuildSolidWallSpanX(wallFbx, parent, $"{prefix}_TopLintel", coreMat, zCenter, doorLeft, doorRight, DoorwayHeight, RoomHeight - DoorwayHeight, yRot);

            if (doorFrameFbx != null)
            {
                Vector3 frameCenter = new Vector3(doorCenterX, DoorwayHeight * 0.5f, zCenter);
                Vector3 frameSize = new Vector3(DoorwayWidth + 0.35f, DoorwayHeight + 0.15f, WallThickness + 0.14f);
                GameObject frameObj = InstantiateFittedTile(doorFrameFbx, parent, $"{prefix}_DoorFrame", frameCenter, frameSize, yRot);
                StripColliders(frameObj);
            }
        }

        private static void BuildRoomLighting(
            GameObject lightFbx,
            Transform parent,
            float width,
            float depth,
            Color tint,
            float intensity)
        {
            int countX = width >= 8f ? 2 : 1;
            int countZ = depth >= 8f ? 2 : 1;

            for (int ix = 0; ix < countX; ix++)
            {
                for (int iz = 0; iz < countZ; iz++)
                {
                    float lx = width * (ix + 0.5f) / countX;
                    float lz = depth * (iz + 0.5f) / countZ;

                    if (lightFbx != null)
                    {
                        GameObject fixture = InstantiateFittedTile(
                            lightFbx,
                            parent,
                            $"LightFixture_{ix}_{iz}",
                            new Vector3(lx, RoomHeight - 0.1f, lz),
                            new Vector3(1.2f, 0.16f, 0.45f),
                            0f);
                        StripColliders(fixture);
                    }

                    GameObject lightObj = new GameObject($"RoomLight_{ix}_{iz}");
                    lightObj.transform.SetParent(parent, false);
                    lightObj.transform.localPosition = new Vector3(lx, RoomHeight - 0.45f, lz);
                    Light pt = lightObj.AddComponent<Light>();
                    pt.type = LightType.Point;
                    pt.color = tint;
                    pt.intensity = intensity;
                    pt.range = Mathf.Max(width, depth) * 1.45f;
                    pt.shadows = LightShadows.None;
                }
            }
        }

        /// <summary>
        /// Đọc tổng vector pháp tuyến của mesh FBX để biết mặt hiển thị quay về +Z hay -Z.
        /// Trả về góc bù Y (0° hoặc 180°) sao cho sau khi cộng, mặt hiển thị luôn quay về +Z.
        /// </summary>
        private static float DetectMeshFrontYawOffset(GameObject fbxPrefab)
        {
            if (fbxPrefab == null)
            {
                return 0f;
            }

            MeshFilter[] filters = fbxPrefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            Vector3 sumNormal = Vector3.zero;
            foreach (MeshFilter mf in filters)
            {
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }

                Vector3[] normals = mf.sharedMesh.normals;
                Quaternion rot = mf.transform.rotation;
                for (int i = 0; i < normals.Length; i++)
                {
                    sumNormal += rot * normals[i];
                }
            }

            if (Mathf.Abs(sumNormal.z) >= Mathf.Abs(sumNormal.x))
            {
                return sumNormal.z < 0f ? 180f : 0f;
            }

            return sumNormal.x > 0f ? -90f : 90f;
        }

        private static GameObject CreateSolidBlock(
            Transform parent,
            string name,
            Vector3 localCenter,
            Vector3 size,
            Material material,
            bool addCollider)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localCenter;
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = size;

            Renderer rend = cube.GetComponent<Renderer>();
            if (rend != null && material != null)
            {
                rend.sharedMaterial = material;
            }

            if (!addCollider)
            {
                StripColliders(cube);
            }

            return cube;
        }

        private static Material GetOrCreateShellMaterial(string matName, Color tint)
        {
            string assetPath = $"{MaterialsOutputDir}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                urpLit = Shader.Find("Standard");
            }

            if (existing == null)
            {
                existing = new Material(urpLit);
                AssetDatabase.CreateAsset(existing, assetPath);
            }
            else if (urpLit != null && existing.shader != urpLit)
            {
                existing.shader = urpLit;
            }

            if (existing.HasProperty("_BaseColor"))
            {
                existing.SetColor("_BaseColor", tint);
            }
            else
            {
                existing.color = tint;
            }

            if (existing.HasProperty("_Smoothness"))
            {
                existing.SetFloat("_Smoothness", 0.25f);
            }

            if (existing.HasProperty("_Metallic"))
            {
                existing.SetFloat("_Metallic", 0.35f);
            }

            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static GameObject InstantiateFittedTile(
            GameObject fbxPrefab,
            Transform parent,
            string name,
            Vector3 targetCenter,
            Vector3 targetSize,
            float yRotationDeg)
        {
            GameObject wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = targetCenter;
            wrapper.transform.localRotation = Quaternion.identity;

            if (fbxPrefab == null)
            {
                return wrapper;
            }

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, wrapper.transform);
            model.name = fbxPrefab.name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, yRotationDeg, 0f);
            model.transform.localScale = Vector3.one;
            StripColliders(model);

            if (TryComputeWorldBounds(model, out Bounds b))
            {
                float sx = b.size.x > 0.001f ? targetSize.x / b.size.x : 1f;
                float sy = b.size.y > 0.001f ? targetSize.y / b.size.y : 1f;
                float sz = b.size.z > 0.001f ? targetSize.z / b.size.z : 1f;

                GameObject scaler = new GameObject("Fit");
                scaler.transform.SetParent(wrapper.transform, false);
                scaler.transform.localPosition = Vector3.zero;
                scaler.transform.localRotation = Quaternion.identity;
                model.transform.SetParent(scaler.transform, true);
                scaler.transform.localScale = new Vector3(sx, sy, sz);

                if (TryComputeWorldBounds(scaler, out Bounds scaledBounds))
                {
                    Vector3 worldDelta = wrapper.transform.position - scaledBounds.center;
                    scaler.transform.position += worldDelta;
                }
            }

            return wrapper;
        }

        private static bool TryComputeWorldBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
            bool hasAny = false;
            bounds = new Bounds(root.transform.position, Vector3.zero);

            foreach (Renderer r in renderers)
            {
                if (r == null)
                {
                    continue;
                }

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

        private static void StripColliders(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            Collider[] cols = target.GetComponentsInChildren<Collider>(includeInactive: true);
            foreach (Collider c in cols)
            {
                if (c != null)
                {
                    DestroyImmediate(c);
                }
            }
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void EnsureFolderExists(string assetFolder)
        {
            if (!AssetDatabase.IsValidFolder(assetFolder))
            {
                Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), assetFolder));
                AssetDatabase.Refresh();
            }
        }

        private static GameObject LoadModularFbx(string relativePath)
        {
            string fullAssetPath = $"{ModularFbxRoot}/{relativePath}";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fullAssetPath);
            if (asset == null)
            {
                Debug.LogWarning($"[RoomShellGenerator] Khong tim thay FBX: '{fullAssetPath}'.");
            }

            return asset;
        }

        private static int UpgradeMaterialsToUrp(string searchFolder)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                return 0;
            }

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { searchFolder });
            int count = 0;

            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null)
                {
                    continue;
                }

                string shaderName = mat.shader.name;
                if (shaderName.Equals("Standard", StringComparison.OrdinalIgnoreCase)
                    || shaderName.Equals("Hidden/InternalErrorShader", StringComparison.OrdinalIgnoreCase))
                {
                    Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                    Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;

                    mat.shader = urpLit;
                    if (mainTex != null && mat.HasProperty("_BaseMap"))
                    {
                        mat.SetTexture("_BaseMap", mainTex);
                    }

                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", color);
                    }

                    if (bumpMap != null && mat.HasProperty("_BumpMap"))
                    {
                        mat.SetTexture("_BumpMap", bumpMap);
                    }

                    EditorUtility.SetDirty(mat);
                    count++;
                }
            }

            return count;
        }

        private static void RegisterPrefabsAndPlayerInGameplayScene(Dictionary<string, GameObject> prefabs)
        {
            Scene previousActive = SceneManager.GetActiveScene();
            bool gameplayAlreadyOpen = string.Equals(previousActive.path, GameplayScenePath, StringComparison.OrdinalIgnoreCase);

            Scene gameplayScene = gameplayAlreadyOpen
                ? previousActive
                : EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);

            LevelSceneBuilder builder = null;
            CharacterController playerController = null;
            foreach (GameObject rootObj in gameplayScene.GetRootGameObjects())
            {
                if (builder == null)
                {
                    builder = rootObj.GetComponentInChildren<LevelSceneBuilder>(includeInactive: true);
                }

                if (playerController == null)
                {
                    playerController = rootObj.GetComponentInChildren<CharacterController>(includeInactive: true);
                }
            }

            if (builder != null)
            {
                SerializedObject so = new SerializedObject(builder);
                SerializedProperty listProp = so.FindProperty("_customRoomPrefabs");
                listProp.ClearArray();

                int idx = 0;
                foreach (RoomTheme theme in RoomThemes)
                {
                    if (!prefabs.TryGetValue(theme.PrefabName, out GameObject prefabAsset) || prefabAsset == null)
                    {
                        continue;
                    }

                    listProp.InsertArrayElementAtIndex(idx);
                    SerializedProperty elem = listProp.GetArrayElementAtIndex(idx);
                    elem.FindPropertyRelative("RoomName").stringValue = theme.PrefabName;
                    elem.FindPropertyRelative("Prefab").objectReferenceValue = prefabAsset;
                    idx++;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(builder);
            }

            if (playerController != null)
            {
                playerController.radius = TargetPlayerRadius;
                playerController.skinWidth = 0.03f;
                EditorUtility.SetDirty(playerController);

                CapsuleCollider cap = playerController.GetComponent<CapsuleCollider>();
                if (cap != null)
                {
                    cap.radius = TargetPlayerRadius;
                    EditorUtility.SetDirty(cap);
                }
            }

            EditorSceneManager.MarkSceneDirty(gameplayScene);
            EditorSceneManager.SaveScene(gameplayScene);

            if (!gameplayAlreadyOpen && gameplayScene.IsValid())
            {
                EditorSceneManager.CloseScene(gameplayScene, true);
            }
        }

        private static void UpdateJsonRoomPrefabName(string filePath, string prefabName)
        {
            JObject obj = JObject.Parse(File.ReadAllText(filePath));
            obj["RoomPrefabName"] = prefabName;
            File.WriteAllText(filePath, obj.ToString(Formatting.Indented));
        }

        private static string ResolveDataLevelsDirectory()
        {
            DirectoryInfo assetsDir = new DirectoryInfo(Application.dataPath);
            DirectoryInfo appDir = assetsDir.Parent;
            DirectoryInfo srcDir = appDir?.Parent;
            if (srcDir == null)
            {
                return string.Empty;
            }

            string candidate = Path.Combine(srcDir.FullName, "EscapeRoom.Data", "Levels");
            return Directory.Exists(candidate) ? candidate : string.Empty;
        }
    }
}
#endif
