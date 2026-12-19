#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.App.Builder;
using EscapeRoom.App.Views;
using EscapeRoom.Core.DTOs;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.App.EditorTools
{
    /// <summary>
    /// Công cụ trực quan trong Unity Editor (Tools -> EscapeRoom -> Visual Level Editor):
    /// Cho phép load phòng + vật thể của bất kỳ màn LV01..LV10 nào ra Scene để kéo thả bằng chuột,
    /// rồi Export tọa độ sạch vào cả EscapeRoom.Data/Levels và StreamingAssets/Levels mà giữ nguyên Lore/Logic.
    /// </summary>
    public class EscapeRoomLevelEditorWindow : EditorWindow
    {
        private const string PreviewRootName = "__EscapeRoom_EditorPreview";

        private int _selectedIndex;
        private string[] _levelFiles = Array.Empty<string>();
        private string[] _levelLabels = Array.Empty<string>();
        private string _statusMessage = "Chon man choi va bam 'Load Man Vao Scene'.";
        private readonly List<string> _validationWarnings = new List<string>();
        private readonly List<Vector2Int> _missingBlockedCells = new List<Vector2Int>();
        private Vector2 _warningsScroll;

        [MenuItem("Tools/EscapeRoom/Visual Level Editor")]
        public static void ShowWindow()
        {
            EscapeRoomLevelEditorWindow win = GetWindow<EscapeRoomLevelEditorWindow>("EscapeRoom Map Editor");
            win.minSize = new Vector2(380f, 260f);
            win.RefreshLevelList();
        }

        private void OnEnable()
        {
            RefreshLevelList();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("EscapeRoom — Visual Level Editor", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "1. Load man choi ra Scene (Edit Mode).\n" +
                "2. Dung chuot keo tha PlayerSpawn, Door, ATM, Keycard, Laser, Drone Waypoints, BlockedCells.\n" +
                "3. Bam Export de ghi toa do vao ca Data/Levels va StreamingAssets/Levels.\n" +
                "4. Bam Don Scene Sach truoc khi luu Scene hoac bam Play.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            if (_levelLabels.Length == 0)
            {
                EditorGUILayout.HelpBox("Khong tim thay file level_*.json trong StreamingAssets/Levels.", MessageType.Warning);
                if (GUILayout.Button("Thu quet lai"))
                {
                    RefreshLevelList();
                }

                return;
            }

            _selectedIndex = EditorGUILayout.Popup("Chon man choi", Mathf.Clamp(_selectedIndex, 0, _levelLabels.Length - 1), _levelLabels);

            EditorGUILayout.Space(8);
            if (GUILayout.Button("1. Load Man Vao Scene (Edit Mode)", GUILayout.Height(34)))
            {
                LoadSelectedLevelIntoScene();
            }

            if (GUILayout.Button("2. Validate Map (Tuong <-> BlockedCells & Cua)", GUILayout.Height(30)))
            {
                ValidateCurrentPreview();
            }

            if (_missingBlockedCells.Count > 0)
            {
                if (GUILayout.Button($"   -> Tu sinh {_missingBlockedCells.Count} BlockedCells con thieu", GUILayout.Height(26)))
                {
                    AutoAddMissingBlockedCells();
                }
            }

            if (GUILayout.Button("3. Export Toa Do Ra JSON", GUILayout.Height(34)))
            {
                ValidateCurrentPreview();
                ExportSceneBackToJson();
            }

            if (GUILayout.Button("4. Don Scene Sach", GUILayout.Height(28)))
            {
                ClearPreview();
                _validationWarnings.Clear();
                _missingBlockedCells.Clear();
                _statusMessage = "Da don sach ban mau trong Scene.";
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Trang thai:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(_statusMessage, EditorStyles.wordWrappedLabel);

            if (_validationWarnings.Count > 0)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField($"Canh bao Map ({_validationWarnings.Count}):", EditorStyles.boldLabel);
                _warningsScroll = EditorGUILayout.BeginScrollView(_warningsScroll, GUILayout.Height(130));
                foreach (string w in _validationWarnings)
                {
                    EditorGUILayout.HelpBox(w, MessageType.Warning);
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void RefreshLevelList()
        {
            string streamingDir = Path.Combine(Application.streamingAssetsPath, "Levels");
            if (!Directory.Exists(streamingDir))
            {
                _levelFiles = Array.Empty<string>();
                _levelLabels = Array.Empty<string>();
                return;
            }

            _levelFiles = Directory.GetFiles(streamingDir, "level_*.json");
            Array.Sort(_levelFiles, StringComparer.OrdinalIgnoreCase);

            List<string> labels = new List<string>();
            foreach (string path in _levelFiles)
            {
                labels.Add(Path.GetFileNameWithoutExtension(path));
            }

            _levelLabels = labels.ToArray();
        }

        private void LoadSelectedLevelIntoScene()
        {
            if (Application.isPlaying)
            {
                _statusMessage = "Hay tat che do Play truoc khi dung Level Editor!";
                return;
            }

            ClearPreview();

            string filePath = _levelFiles[_selectedIndex];
            string json = File.ReadAllText(filePath);
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                Converters = new List<JsonConverter> { new StringEnumConverter() }
            };
            LevelDataDto dto = JsonConvert.DeserializeObject<LevelDataDto>(json, settings);
            if (dto == null)
            {
                _statusMessage = "Loi doc file JSON.";
                return;
            }

            LevelSceneBuilder builder = FindFirstObjectByType<LevelSceneBuilder>();
            GameObject previewRoot = new GameObject(PreviewRootName);
            previewRoot.tag = "EditorOnly";

            // 1. Phòng mẫu (khóa chọn nhẹ bằng tên rõ ràng)
            if (builder != null)
            {
                GameObject roomPrefab = builder.ResolveRoomPrefab(dto.RoomPrefabName);
                if (roomPrefab != null)
                {
                    GameObject roomObj = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab, previewRoot.transform);
                    roomObj.name = $"__RoomPreview_{dto.RoomPrefabName}";
                    roomObj.transform.localPosition = Vector3.zero;
                }
            }

            // 2. PlayerSpawn
            CreateMarker(previewRoot.transform, "PlayerSpawn", dto.PlayerSpawn, Color.green, PrimitiveType.Capsule, new Vector3(0.6f, 0.9f, 0.6f));

            // 3. Door
            CreateMarker(previewRoot.transform, $"DOOR_{dto.LevelId}", dto.DoorPosition, new Color(0.2f, 0.8f, 1f), PrimitiveType.Cube, new Vector3(2.0f, 2.5f, 0.3f));

            // 4. ATMs
            GameObject atmGroup = new GameObject("Atms");
            atmGroup.transform.SetParent(previewRoot.transform, false);
            if (dto.Atms != null)
            {
                foreach (AtmConfigDto atm in dto.Atms)
                {
                    GameObject marker = CreateMarker(atmGroup.transform, atm.Id, atm.Position, Color.yellow, PrimitiveType.Cube, new Vector3(0.9f, 1.8f, 0.9f));
                    marker.transform.localRotation = Quaternion.Euler(0f, atm.RotationY, 0f);
                }
            }

            // 5. Keycards
            GameObject keyGroup = new GameObject("Keycards");
            keyGroup.transform.SetParent(previewRoot.transform, false);
            if (dto.Keycards != null)
            {
                foreach (KeycardConfigDto key in dto.Keycards)
                {
                    CreateMarker(keyGroup.transform, key.Id, key.Position, new Color(1f, 0.75f, 0.1f), PrimitiveType.Cube, new Vector3(0.5f, 0.5f, 0.5f));
                }
            }

            // 6. Lasers
            GameObject laserGroup = new GameObject("Lasers");
            laserGroup.transform.SetParent(previewRoot.transform, false);
            if (dto.Lasers != null)
            {
                foreach (LaserConfigDto laser in dto.Lasers)
                {
                    Vector3 scale = laser.Size != null
                        ? new Vector3(Mathf.Max(0.2f, laser.Size.X), Mathf.Max(0.5f, laser.Size.Y), Mathf.Max(0.2f, laser.Size.Z))
                        : new Vector3(0.5f, 2.4f, 2.5f);
                    CreateMarker(laserGroup.transform, laser.Id, laser.Position, Color.red, PrimitiveType.Cube, scale);
                }
            }

            // 7. Drones & Waypoints
            GameObject droneGroup = new GameObject("Drones");
            droneGroup.transform.SetParent(previewRoot.transform, false);
            if (dto.Drones != null)
            {
                foreach (DroneConfigDto drone in dto.Drones)
                {
                    GameObject dObj = new GameObject(drone.Id);
                    dObj.transform.SetParent(droneGroup.transform, false);
                    if (drone.Waypoints != null)
                    {
                        for (int i = 0; i < drone.Waypoints.Count; i++)
                        {
                            CreateMarker(dObj.transform, $"WP_{i}", drone.Waypoints[i], new Color(1f, 0.35f, 0.8f), PrimitiveType.Sphere, new Vector3(0.6f, 0.6f, 0.6f));
                        }
                    }
                }
            }

            // 8. BlockedCells (ô vách ngăn cho A*)
            GameObject blockedGroup = new GameObject("BlockedCells");
            blockedGroup.transform.SetParent(previewRoot.transform, false);
            if (dto.BlockedCells != null)
            {
                foreach (GridCoordDto cell in dto.BlockedCells)
                {
                    Vec3Dto centerPos = new Vec3Dto(cell.X + 0.5f, 1.25f, cell.Z + 0.5f);
                    CreateMarker(blockedGroup.transform, $"Blocked_{cell.X}_{cell.Z}", centerPos, new Color(0.45f, 0.45f, 0.45f), PrimitiveType.Cube, new Vector3(0.95f, 2.5f, 0.95f));
                }
            }

            Selection.activeGameObject = previewRoot;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
            }

            _statusMessage = $"Da load '{dto.LevelId}' ({Path.GetFileName(filePath)}) vao Scene.";
        }

        private void ExportSceneBackToJson()
        {
            GameObject previewRoot = GameObject.Find(PreviewRootName);
            if (previewRoot == null)
            {
                _statusMessage = "Chua thay ban preview trong Scene. Hay bam Load truoc!";
                return;
            }

            string streamingPath = _levelFiles[_selectedIndex];
            JObject rootJson = JObject.Parse(File.ReadAllText(streamingPath));

            Transform spawnTr = previewRoot.transform.Find("PlayerSpawn");
            if (spawnTr != null)
            {
                rootJson["PlayerSpawn"] = ToJObject(spawnTr.position);
            }

            string levelId = rootJson["LevelId"]?.ToString() ?? string.Empty;
            Transform doorTr = previewRoot.transform.Find($"DOOR_{levelId}");
            if (doorTr != null)
            {
                rootJson["DoorPosition"] = ToJObject(doorTr.position);
            }

            // ATMs
            Transform atmGroup = previewRoot.transform.Find("Atms");
            if (atmGroup != null && rootJson["Atms"] is JArray atmArray)
            {
                foreach (JObject atmObj in atmArray)
                {
                    string id = atmObj["Id"]?.ToString();
                    Transform tr = !string.IsNullOrEmpty(id) ? atmGroup.Find(id) : null;
                    if (tr != null)
                    {
                        atmObj["Position"] = ToJObject(tr.position);
                        atmObj["RotationY"] = Math.Round(tr.eulerAngles.y, 1);
                    }
                }
            }

            // Keycards
            Transform keyGroup = previewRoot.transform.Find("Keycards");
            if (keyGroup != null && rootJson["Keycards"] is JArray keyArray)
            {
                foreach (JObject keyObj in keyArray)
                {
                    string id = keyObj["Id"]?.ToString();
                    Transform tr = !string.IsNullOrEmpty(id) ? keyGroup.Find(id) : null;
                    if (tr != null)
                    {
                        keyObj["Position"] = ToJObject(tr.position);
                    }
                }
            }

            // Lasers
            Transform laserGroup = previewRoot.transform.Find("Lasers");
            if (laserGroup != null && rootJson["Lasers"] is JArray laserArray)
            {
                foreach (JObject laserObj in laserArray)
                {
                    string id = laserObj["Id"]?.ToString();
                    Transform tr = !string.IsNullOrEmpty(id) ? laserGroup.Find(id) : null;
                    if (tr != null)
                    {
                        laserObj["Position"] = ToJObject(tr.position);
                    }
                }
            }

            // Drones
            Transform droneGroup = previewRoot.transform.Find("Drones");
            if (droneGroup != null && rootJson["Drones"] is JArray droneArray)
            {
                foreach (JObject droneObj in droneArray)
                {
                    string id = droneObj["Id"]?.ToString();
                    Transform dTr = !string.IsNullOrEmpty(id) ? droneGroup.Find(id) : null;
                    if (dTr != null)
                    {
                        JArray wps = new JArray();
                        foreach (Transform wp in dTr)
                        {
                            wps.Add(ToJObject(wp.position));
                        }

                        droneObj["Waypoints"] = wps;
                    }
                }
            }

            // BlockedCells
            Transform blockedGroup = previewRoot.transform.Find("BlockedCells");
            if (blockedGroup != null)
            {
                JArray blockedArr = new JArray();
                foreach (Transform cellTr in blockedGroup)
                {
                    JObject c = new JObject
                    {
                        ["X"] = Mathf.FloorToInt(cellTr.position.x),
                        ["Z"] = Mathf.FloorToInt(cellTr.position.z)
                    };
                    blockedArr.Add(c);
                }

                rootJson["BlockedCells"] = blockedArr;
            }

            string formatted = rootJson.ToString(Formatting.Indented);
            File.WriteAllText(streamingPath, formatted);

            // Đồng bộ sang src/EscapeRoom.Data/Levels/<file>.json nếu tồn tại
            string fileName = Path.GetFileName(streamingPath);
            string dataLevelPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "EscapeRoom.Data", "Levels", fileName));
            if (File.Exists(dataLevelPath))
            {
                File.WriteAllText(dataLevelPath, formatted);
            }

            AssetDatabase.Refresh();
            _statusMessage = $"Da Export '{fileName}' thanh cong sang StreamingAssets va EscapeRoom.Data!";
        }

        private void ValidateCurrentPreview()
        {
            _validationWarnings.Clear();
            _missingBlockedCells.Clear();

            GameObject previewRoot = GameObject.Find(PreviewRootName);
            if (previewRoot == null)
            {
                _statusMessage = "Chua co ban preview trong Scene de Validate. Hay bam Load truoc!";
                return;
            }

            string streamingPath = _levelFiles[_selectedIndex];
            JObject rootJson = JObject.Parse(File.ReadAllText(streamingPath));
            int gridW = rootJson["GridWidth"]?.Value<int>() ?? 6;
            int gridH = rootJson["GridHeight"]?.Value<int>() ?? 6;
            float cellSize = rootJson["CellSize"]?.Value<float>() ?? 1.0f;
            float worldW = gridW * cellSize;
            float worldH = gridH * cellSize;

            // 1. Thu thập BlockedCells hiện có trên Preview
            HashSet<Vector2Int> markedBlocked = new HashSet<Vector2Int>();
            Transform blockedGroup = previewRoot.transform.Find("BlockedCells");
            if (blockedGroup != null)
            {
                foreach (Transform cellTr in blockedGroup)
                {
                    int cx = Mathf.FloorToInt(cellTr.position.x / cellSize);
                    int cz = Mathf.FloorToInt(cellTr.position.z / cellSize);
                    markedBlocked.Add(new Vector2Int(cx, cz));
                }
            }

            // 2. Quét Collider vách ngăn bên trong phòng preview
            Transform roomPreview = null;
            foreach (Transform child in previewRoot.transform)
            {
                if (child.name.StartsWith("__RoomPreview_", StringComparison.Ordinal))
                {
                    roomPreview = child;
                    break;
                }
            }

            if (roomPreview != null)
            {
                List<Collider> interiorWalls = new List<Collider>();
                Collider[] allCols = roomPreview.GetComponentsInChildren<Collider>(includeInactive: false);
                foreach (Collider col in allCols)
                {
                    if (col == null)
                    {
                        continue;
                    }

                    Bounds b = col.bounds;
                    // Loại trừ sàn (max.y <= 0.25), trần (min.y >= 2.5) và tường bao ngoài (nằm ngoài hoặc sát viền)
                    if (b.max.y <= 0.25f || b.min.y >= 2.5f)
                    {
                        continue;
                    }

                    bool isInsideRoom = b.center.x > 0.35f && b.center.x < worldW - 0.35f
                                     && b.center.z > 0.35f && b.center.z < worldH - 0.35f;
                    if (isInsideRoom)
                    {
                        interiorWalls.Add(col);
                    }
                }

                for (int x = 0; x < gridW; x++)
                {
                    for (int z = 0; z < gridH; z++)
                    {
                        Bounds cellBox = new Bounds(
                            new Vector3((x + 0.5f) * cellSize, 1.1f, (z + 0.5f) * cellSize),
                            new Vector3(cellSize * 0.55f, 1.2f, cellSize * 0.55f));

                        bool hasWall = false;
                        foreach (Collider wallCol in interiorWalls)
                        {
                            if (wallCol.bounds.Intersects(cellBox))
                            {
                                hasWall = true;
                                break;
                            }
                        }

                        Vector2Int coord = new Vector2Int(x, z);
                        bool isMarked = markedBlocked.Contains(coord);
                        if (hasWall && !isMarked)
                        {
                            _missingBlockedCells.Add(coord);
                            _validationWarnings.Add($"[Thieu BlockedCell] Co vach ngan vat ly tai o ({x},{z}) nhung chua co trong BlockedCells -> Drone A* co the di xuyen tuong!");
                        }
                        else if (!hasWall && isMarked)
                        {
                            _validationWarnings.Add($"[Thua BlockedCell] O ({x},{z}) nam trong BlockedCells nhung khong thay Collider tuong -> Drone se ne khoang trong!");
                        }
                    }
                }
            }

            // 3. Kiểm tra PlayerSpawn, ATM, Keycard, Drone Waypoint có nằm ngoài sàn hoặc đè BlockedCell không
            CheckPointPlacement(previewRoot.transform.Find("PlayerSpawn"), "PlayerSpawn", worldW, worldH, cellSize, markedBlocked);
            CheckGroupPlacements(previewRoot.transform.Find("Atms"), "ATM", worldW, worldH, cellSize, markedBlocked);
            CheckGroupPlacements(previewRoot.transform.Find("Keycards"), "Keycard", worldW, worldH, cellSize, markedBlocked);

            Transform droneGroup = previewRoot.transform.Find("Drones");
            if (droneGroup != null)
            {
                foreach (Transform d in droneGroup)
                {
                    CheckGroupPlacements(d, $"Drone({d.name})", worldW, worldH, cellSize, markedBlocked);
                }
            }

            // 4. Kiểm tra Door_Prefab slide height (P1 #10)
            GameObject doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Door_Prefab.prefab");
            if (doorPrefab != null)
            {
                DoorView dv = doorPrefab.GetComponent<DoorView>();
                if (dv != null && !dv.AutoSlideFromBounds)
                {
                    Renderer[] rends = doorPrefab.GetComponentsInChildren<Renderer>(includeInactive: true);
                    if (rends.Length > 0)
                    {
                        Bounds combined = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++)
                        {
                            combined.Encapsulate(rends[i].bounds);
                        }

                        if (combined.size.y > dv.ConfiguredSlideHeight)
                        {
                            _validationWarnings.Add($"[DoorView] Model cua cao {combined.size.y:F2}m > _openSlideHeight ({dv.ConfiguredSlideHeight:F2}m) va dang tat AutoSlideFromBounds!");
                        }
                    }
                }
            }

            _statusMessage = _validationWarnings.Count == 0
                ? "VALIDATE DAT 100%! Tuong, BlockedCells, vat the va Cua deu khop chuan."
                : $"Validate phat hien {_validationWarnings.Count} canh bao (xem danh sach ben duoi).";
        }

        private void CheckGroupPlacements(
            Transform group,
            string category,
            float worldW,
            float worldH,
            float cellSize,
            HashSet<Vector2Int> markedBlocked)
        {
            if (group == null)
            {
                return;
            }

            foreach (Transform item in group)
            {
                CheckPointPlacement(item, $"{category} '{item.name}'", worldW, worldH, cellSize, markedBlocked);
            }
        }

        private void CheckPointPlacement(
            Transform tr,
            string label,
            float worldW,
            float worldH,
            float cellSize,
            HashSet<Vector2Int> markedBlocked)
        {
            if (tr == null)
            {
                return;
            }

            Vector3 p = tr.position;
            if (p.x < 0f || p.x > worldW || p.z < 0f || p.z > worldH)
            {
                _validationWarnings.Add($"[Ngoai san] {label} tai ({p.x:F1}, {p.z:F1}) nam ngoai dien tich phong [0..{worldW}]x[0..{worldH}].");
                return;
            }

            Vector2Int cell = new Vector2Int(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));
            if (markedBlocked.Contains(cell))
            {
                _validationWarnings.Add($"[De vach ngan] {label} dang nam tren o bi chan BlockedCell ({cell.x},{cell.y}).");
            }
        }

        private void AutoAddMissingBlockedCells()
        {
            GameObject previewRoot = GameObject.Find(PreviewRootName);
            if (previewRoot == null || _missingBlockedCells.Count == 0)
            {
                return;
            }

            Transform blockedGroup = previewRoot.transform.Find("BlockedCells");
            if (blockedGroup == null)
            {
                GameObject bg = new GameObject("BlockedCells");
                bg.transform.SetParent(previewRoot.transform, false);
                blockedGroup = bg.transform;
            }

            foreach (Vector2Int cell in _missingBlockedCells)
            {
                Vec3Dto centerPos = new Vec3Dto(cell.x + 0.5f, 1.25f, cell.y + 0.5f);
                CreateMarker(blockedGroup, $"Blocked_{cell.x}_{cell.y}", centerPos, new Color(0.45f, 0.45f, 0.45f), PrimitiveType.Cube, new Vector3(0.95f, 2.5f, 0.95f));
            }

            ValidateCurrentPreview();
        }

        private static void ClearPreview()
        {
            GameObject existing = GameObject.Find(PreviewRootName);
            if (existing != null)
            {
                DestroyImmediate(existing);
            }
        }

        private static GameObject CreateMarker(
            Transform parent,
            string markerName,
            Vec3Dto pos,
            Color color,
            PrimitiveType primitiveType,
            Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = markerName;
            go.transform.SetParent(parent, false);
            go.transform.position = pos != null ? new Vector3(pos.X, pos.Y, pos.Z) : Vector3.zero;
            go.transform.localScale = scale;

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                Material mat = new Material(shader);
                mat.color = color;
                renderer.sharedMaterial = mat;
            }

            return go;
        }

        private static JObject ToJObject(Vector3 v)
        {
            return new JObject
            {
                ["X"] = Math.Round(v.x, 2),
                ["Y"] = Math.Round(v.y, 2),
                ["Z"] = Math.Round(v.z, 2)
            };
        }
    }
}
#endif
