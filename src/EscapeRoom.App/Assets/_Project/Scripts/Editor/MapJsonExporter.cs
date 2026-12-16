using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using EscapeRoom.Core.DTOs;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.App.Editor
{
    /// <summary>
    /// Công cụ Unity Editor đọc tọa độ thực tế từ World_10Rooms_Map và xuất ra level_01..10.json.
    /// Giữ nguyên toàn bộ luật chơi, đáp án, thẻ khóa, mạch liên kết; chỉ đồng bộ vị trí, hướng và lưới vật cản.
    /// </summary>
    public static class MapJsonExporter
    {
        private const string MapRootName = "World_10Rooms_Map";
        private const int TotalRoomCount = 10;
        private const float DefaultDoorCenterYOffset = 1.25f;
        private const float DefaultKeycardCenterYOffset = 0.8f;
        private const float DefaultLaserCenterYOffset = 1.2f;
        private const float DefaultDroneWaypointY = 1.6f;
        private const float MinLaserThickness = 0.5f;
        private const float MinLaserHeight = 2.4f;

        [MenuItem("Tools/EscapeRoom/Export 10 Rooms to JSON")]
        public static void ExportTenRoomsToJson()
        {
            Physics.SyncTransforms();

            GameObject mapRoot = GameObject.Find(MapRootName);
            if (mapRoot == null)
            {
                EditorUtility.DisplayDialog(
                    "Khong tim thay Map",
                    $"Khong tim thay doi tuong '{MapRootName}' trong Scene hien tai. Hay mo Scene_Gameplay truoc khi xuat.",
                    "Dong");
                return;
            }

            string levelsDir = ResolveDataLevelsDirectory();
            if (!Directory.Exists(levelsDir))
            {
                EditorUtility.DisplayDialog(
                    "Khong tim thay thu muc Levels",
                    $"Khong ton tai thu muc:\n{levelsDir}",
                    "Dong");
                return;
            }

            JsonSerializerSettings jsonSettings = CreateJsonSettings();
            UTF8Encoding utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            int exportedCount = 0;
            int warningCount = 0;

            for (int roomIndex = 1; roomIndex <= TotalRoomCount; roomIndex++)
            {
                string levelFileName = $"level_{roomIndex:00}.json";
                string roomObjectName = $"Room_LV{roomIndex:00}";
                string jsonPath = Path.Combine(levelsDir, levelFileName);

                Transform roomTransform = mapRoot.transform.Find(roomObjectName);
                if (roomTransform == null)
                {
                    Debug.LogError($"[MapJsonExporter] Thieu doi tuong '{roomObjectName}' ben trong '{MapRootName}'.");
                    warningCount++;
                    continue;
                }

                if (!File.Exists(jsonPath))
                {
                    Debug.LogError($"[MapJsonExporter] Thieu tep JSON goc '{jsonPath}'.");
                    warningCount++;
                    continue;
                }

                string rawJson = File.ReadAllText(jsonPath, utf8NoBom);
                LevelDataDto dto = JsonConvert.DeserializeObject<LevelDataDto>(rawJson, jsonSettings);
                if (dto == null)
                {
                    Debug.LogError($"[MapJsonExporter] Khong doc duoc '{levelFileName}'.");
                    warningCount++;
                    continue;
                }

                int roomWarnings = UpdateLevelDtoFromRoom(roomTransform, dto);
                warningCount += roomWarnings;

                string updatedJson = JsonConvert.SerializeObject(dto, jsonSettings);
                File.WriteAllText(jsonPath, updatedJson, utf8NoBom);
                exportedCount++;

                int blockedCount = dto.BlockedCells != null ? dto.BlockedCells.Count : 0;
                int atmCount = dto.Atms != null ? dto.Atms.Count : 0;
                float originX = dto.GridOrigin != null ? dto.GridOrigin.X : 0f;
                float originZ = dto.GridOrigin != null ? dto.GridOrigin.Z : 0f;

                Debug.Log(
                    $"[MapJsonExporter] Da xuat {levelFileName} ({dto.LevelId}) | " +
                    $"Origin=({originX}, {originZ}) | Grid={dto.GridWidth}x{dto.GridHeight} | " +
                    $"BlockedCells={blockedCount} | ATMs={atmCount} | Canh bao={roomWarnings}");
            }

            string summary =
                $"Da xuat thanh cong {exportedCount}/{TotalRoomCount} tep JSON vao:\n{levelsDir}\n\n" +
                $"Tong so canh bao: {warningCount}.\n" +
                "Buoc tiep theo: chay sync-to-unity.ps1 va dotnet test trong PowerShell.";

            EditorUtility.DisplayDialog("Hoan tat Export JSON", summary, "OK");
        }

        private static int UpdateLevelDtoFromRoom(Transform roomTransform, LevelDataDto dto)
        {
            int warnings = 0;
            Transform markersRoot = roomTransform.Find("Markers");
            if (markersRoot == null)
            {
                Debug.LogWarning($"[MapJsonExporter] '{roomTransform.name}' khong co thu muc con 'Markers'.");
                return 1;
            }

            warnings += SyncGridOrigin(markersRoot, roomTransform.name, dto);
            warnings += SyncPlayerSpawn(markersRoot, roomTransform.name, dto);
            warnings += SyncDoor(markersRoot, roomTransform.name, dto);
            warnings += SyncAtms(markersRoot, roomTransform.name, dto);
            warnings += SyncKeycards(markersRoot, roomTransform.name, dto);
            warnings += SyncLasers(markersRoot, roomTransform.name, dto);
            warnings += SyncDrones(markersRoot, roomTransform.name, dto);
            warnings += EnsureGridCoversMarkers(roomTransform.name, dto);

            SyncBlockedCellsFromPartitions(roomTransform, dto);
            warnings += ValidateDroneWaypointsAgainstBlockedCells(roomTransform.name, dto);

            return warnings;
        }

        private static int SyncGridOrigin(Transform markersRoot, string roomName, LevelDataDto dto)
        {
            Transform originMarker = markersRoot.Find("GridOrigin");
            if (originMarker == null)
            {
                Debug.LogWarning($"[MapJsonExporter] '{roomName}' thieu moc 'Markers/GridOrigin'.");
                return 1;
            }

            Vector3 pos = originMarker.position;
            dto.GridOrigin = CreateRoundedVec3(pos.x, 0f, pos.z);
            return 0;
        }

        private static int SyncPlayerSpawn(Transform markersRoot, string roomName, LevelDataDto dto)
        {
            Transform spawnMarker = markersRoot.Find("PlayerSpawn");
            if (spawnMarker == null)
            {
                Debug.LogWarning($"[MapJsonExporter] '{roomName}' thieu moc 'Markers/PlayerSpawn'.");
                return 1;
            }

            Vector3 pos = spawnMarker.position;
            float spawnY = pos.y < 0.05f ? 0.2f : pos.y;
            dto.PlayerSpawn = CreateRoundedVec3(pos.x, spawnY, pos.z);
            return 0;
        }

        private static int SyncDoor(Transform markersRoot, string roomName, LevelDataDto dto)
        {
            Transform doorMarker = markersRoot.Find("Door");
            if (doorMarker == null)
            {
                Debug.LogWarning($"[MapJsonExporter] '{roomName}' thieu moc 'Markers/Door'.");
                return 1;
            }

            Vector3 pos = doorMarker.position;
            dto.DoorPosition = CreateRoundedVec3(pos.x, pos.y + DefaultDoorCenterYOffset, pos.z);

            float rotY = NormalizeAngle(doorMarker.eulerAngles.y);
            bool isRotatedSideways = Mathf.Abs(Mathf.Sin(rotY * Mathf.Deg2Rad)) > 0.7f;
            dto.DoorTriggerSize = isRotatedSideways
                ? CreateRoundedVec3(1.5f, 2.5f, 2.0f)
                : CreateRoundedVec3(2.0f, 2.5f, 1.5f);

            return 0;
        }

        private static int SyncAtms(Transform markersRoot, string roomName, LevelDataDto dto)
        {
            if (dto.Atms == null)
            {
                return 0;
            }

            int warnings = 0;
            foreach (AtmConfigDto atm in dto.Atms)
            {
                Transform atmMarker = markersRoot.Find(atm.Id);
                if (atmMarker == null)
                {
                    Debug.LogWarning($"[MapJsonExporter] '{roomName}' thieu moc ATM 'Markers/{atm.Id}'.");
                    warnings++;
                    continue;
                }

                Vector3 pos = atmMarker.position;
                atm.Position = CreateRoundedVec3(pos.x, pos.y, pos.z);
                atm.RotationY = Round2(NormalizeAngle(atmMarker.eulerAngles.y));
            }

            return warnings;
        }

        private static int SyncKeycards(Transform markersRoot, string roomName, LevelDataDto dto)
        {
            if (dto.Keycards == null)
            {
                return 0;
            }

            int warnings = 0;
            foreach (KeycardConfigDto keycard in dto.Keycards)
            {
                Transform keyMarker = markersRoot.Find(keycard.Id);
                if (keyMarker == null)
                {
                    Debug.LogWarning($"[MapJsonExporter] '{roomName}' thieu moc the tu 'Markers/{keycard.Id}'.");
                    warnings++;
                    continue;
                }

                Vector3 pos = keyMarker.position;
                keycard.Position = CreateRoundedVec3(pos.x, pos.y + DefaultKeycardCenterYOffset, pos.z);
            }

            return warnings;
        }

        private static int SyncLasers(Transform markersRoot, string roomName, LevelDataDto dto)
        {
            if (dto.Lasers == null)
            {
                return 0;
            }

            int warnings = 0;
            foreach (LaserConfigDto laser in dto.Lasers)
            {
                Transform laserMarker = markersRoot.Find(laser.Id);
                if (laserMarker == null)
                {
                    Debug.LogWarning($"[MapJsonExporter] '{roomName}' thieu moc Laser 'Markers/{laser.Id}'.");
                    warnings++;
                    continue;
                }

                Vector3 pos = laserMarker.position;
                laser.Position = CreateRoundedVec3(pos.x, pos.y + DefaultLaserCenterYOffset, pos.z);
                laser.Size = ComputeLaserWorldSize(laserMarker);
            }

            return warnings;
        }

        private static Vec3Dto ComputeLaserWorldSize(Transform laserMarker)
        {
            MeshRenderer[] renderers = laserMarker.GetComponentsInChildren<MeshRenderer>(includeInactive: false);
            bool hasBounds = false;
            Bounds combined = default;

            if (renderers != null)
            {
                foreach (MeshRenderer renderer in renderers)
                {
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Bounds current = renderer.bounds;
                    if (current.size.sqrMagnitude <= 0.0001f)
                    {
                        continue;
                    }

                    if (!hasBounds)
                    {
                        combined = current;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(current);
                    }
                }
            }

            if (hasBounds)
            {
                float sizeX = Mathf.Max(MinLaserThickness, combined.size.x);
                float sizeY = Mathf.Max(MinLaserHeight, combined.size.y);
                float sizeZ = Mathf.Max(MinLaserThickness, combined.size.z);
                return CreateRoundedVec3(sizeX, sizeY, sizeZ);
            }

            float rotY = NormalizeAngle(laserMarker.eulerAngles.y);
            bool isAlongZ = Mathf.Abs(Mathf.Sin(rotY * Mathf.Deg2Rad)) > 0.7f;
            return isAlongZ
                ? CreateRoundedVec3(MinLaserThickness, MinLaserHeight, 2.8f)
                : CreateRoundedVec3(2.8f, MinLaserHeight, MinLaserThickness);
        }

        private static int SyncDrones(Transform markersRoot, string roomName, LevelDataDto dto)
        {
            if (dto.Drones == null)
            {
                return 0;
            }

            int warnings = 0;
            foreach (DroneConfigDto drone in dto.Drones)
            {
                Transform droneRoot = markersRoot.Find(drone.Id);
                if (droneRoot == null)
                {
                    Debug.LogWarning($"[MapJsonExporter] '{roomName}' thieu nhom Drone 'Markers/{drone.Id}'.");
                    warnings++;
                    continue;
                }

                List<Transform> waypoints = CollectOrderedWaypoints(droneRoot);
                if (waypoints.Count == 0)
                {
                    Debug.LogWarning($"[MapJsonExporter] '{roomName}/Markers/{drone.Id}' chua co diem tuan tra WP_0, WP_1...");
                    warnings++;
                    continue;
                }

                drone.Waypoints = new List<Vec3Dto>();
                foreach (Transform wp in waypoints)
                {
                    Vector3 pos = wp.position;
                    float wpY = pos.y < 0.2f ? DefaultDroneWaypointY : pos.y;
                    drone.Waypoints.Add(CreateRoundedVec3(pos.x, wpY, pos.z));
                }
            }

            return warnings;
        }

        private static List<Transform> CollectOrderedWaypoints(Transform droneRoot)
        {
            List<Transform> list = new List<Transform>();
            foreach (Transform child in droneRoot)
            {
                list.Add(child);
            }

            list.Sort((a, b) =>
            {
                int idxA = ExtractTrailingNumber(a.name);
                int idxB = ExtractTrailingNumber(b.name);
                if (idxA != idxB)
                {
                    return idxA.CompareTo(idxB);
                }

                return string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
            });

            return list;
        }

        private static int ExtractTrailingNumber(string text)
        {
            int underscore = text.LastIndexOf('_');
            if (underscore >= 0 && underscore < text.Length - 1)
            {
                if (int.TryParse(text.Substring(underscore + 1), out int parsed))
                {
                    return parsed;
                }
            }

            return int.MaxValue;
        }

        private static int EnsureGridCoversMarkers(string roomName, LevelDataDto dto)
        {
            int warnings = 0;
            float cellSize = dto.CellSize > 0f ? dto.CellSize : 1.0f;
            List<Vec3Dto> pointsToCheck = new List<Vec3Dto>();

            if (dto.PlayerSpawn != null)
            {
                pointsToCheck.Add(dto.PlayerSpawn);
            }

            if (dto.Drones != null)
            {
                foreach (DroneConfigDto drone in dto.Drones)
                {
                    if (drone.Waypoints != null)
                    {
                        pointsToCheck.AddRange(drone.Waypoints);
                    }
                }
            }

            foreach (Vec3Dto point in pointsToCheck)
            {
                int gx = Mathf.FloorToInt((point.X - dto.GridOrigin.X) / cellSize);
                int gz = Mathf.FloorToInt((point.Z - dto.GridOrigin.Z) / cellSize);

                if (gx < 0 || gz < 0)
                {
                    Debug.LogWarning(
                        $"[MapJsonExporter] '{roomName}': diem ({point.X}, {point.Z}) nam phia am so voi GridOrigin ({dto.GridOrigin.X}, {dto.GridOrigin.Z}). " +
                        "Hay keo GridOrigin ve goc X nho nhat, Z nho nhat cua mat san phong.");
                    warnings++;
                }
                else
                {
                    if (gx >= dto.GridWidth)
                    {
                        dto.GridWidth = gx + 1;
                    }

                    if (gz >= dto.GridHeight)
                    {
                        dto.GridHeight = gz + 1;
                    }
                }
            }

            return warnings;
        }

        private static void SyncBlockedCellsFromPartitions(Transform roomTransform, LevelDataDto dto)
        {
            dto.BlockedCells = new List<GridCoordDto>();

            Transform wallCollidersRoot = roomTransform.Find("WallColliders");
            if (wallCollidersRoot == null)
            {
                return;
            }

            List<Bounds> partitionBounds = new List<Bounds>();
            Collider[] colliders = wallCollidersRoot.GetComponentsInChildren<Collider>(includeInactive: false);
            foreach (Collider col in colliders)
            {
                if (col != null && col.enabled && col.gameObject.name.StartsWith("Partition", StringComparison.OrdinalIgnoreCase))
                {
                    partitionBounds.Add(col.bounds);
                }
            }

            if (partitionBounds.Count == 0)
            {
                return;
            }

            float cellSize = dto.CellSize > 0f ? dto.CellSize : 1.0f;
            Vector3 probeSize = new Vector3(cellSize * 0.75f, 2.0f, cellSize * 0.75f);

            for (int x = 0; x < dto.GridWidth; x++)
            {
                for (int z = 0; z < dto.GridHeight; z++)
                {
                    Vector3 cellCenter = new Vector3(
                        dto.GridOrigin.X + (x + 0.5f) * cellSize,
                        1.0f,
                        dto.GridOrigin.Z + (z + 0.5f) * cellSize);

                    Bounds cellBounds = new Bounds(cellCenter, probeSize);
                    if (IntersectsAnyPartition(cellBounds, partitionBounds))
                    {
                        dto.BlockedCells.Add(new GridCoordDto { X = x, Z = z });
                    }
                }
            }
        }

        private static bool IntersectsAnyPartition(Bounds cellBounds, List<Bounds> partitionBounds)
        {
            foreach (Bounds part in partitionBounds)
            {
                if (cellBounds.Intersects(part))
                {
                    return true;
                }
            }

            return false;
        }

        private static int ValidateDroneWaypointsAgainstBlockedCells(string roomName, LevelDataDto dto)
        {
            if (dto.Drones == null || dto.Drones.Count == 0)
            {
                return 0;
            }

            int warnings = 0;
            float cellSize = dto.CellSize > 0f ? dto.CellSize : 1.0f;
            HashSet<string> blockedSet = new HashSet<string>();

            foreach (GridCoordDto cell in dto.BlockedCells)
            {
                blockedSet.Add($"{cell.X},{cell.Z}");
            }

            foreach (DroneConfigDto drone in dto.Drones)
            {
                if (drone.Waypoints == null)
                {
                    continue;
                }

                for (int i = 0; i < drone.Waypoints.Count; i++)
                {
                    Vec3Dto wp = drone.Waypoints[i];
                    int gx = Mathf.FloorToInt((wp.X - dto.GridOrigin.X) / cellSize);
                    int gz = Mathf.FloorToInt((wp.Z - dto.GridOrigin.Z) / cellSize);

                    if (blockedSet.Contains($"{gx},{gz}"))
                    {
                        Debug.LogWarning(
                            $"[MapJsonExporter] '{roomName}': Waypoint WP_{i} cua '{drone.Id}' tai ({wp.X}, {wp.Z}) dang trung o bi chan [{gx}, {gz}] cua Partition! " +
                            "Hay dich WP ra giua hanh lang roi bam Export lai.");
                        warnings++;
                    }
                }
            }

            return warnings;
        }

        private static string ResolveDataLevelsDirectory()
        {
            return Path.GetFullPath(
                Path.Combine(Application.dataPath, "..", "..", "EscapeRoom.Data", "Levels"));
        }

        private static Vec3Dto CreateRoundedVec3(float x, float y, float z)
        {
            return new Vec3Dto(Round2(x), Round2(y), Round2(z));
        }

        private static float Round2(float value)
        {
            return (float)Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        private static float NormalizeAngle(float angle)
        {
            float normalized = angle % 360f;
            if (normalized > 180f)
            {
                normalized -= 360f;
            }
            else if (normalized < -180f)
            {
                normalized += 360f;
            }

            return normalized;
        }

        private static JsonSerializerSettings CreateJsonSettings()
        {
            return new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                Converters = new List<JsonConverter> { new StringEnumConverter() }
            };
        }
    }
}