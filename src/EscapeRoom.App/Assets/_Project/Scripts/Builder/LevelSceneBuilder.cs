using System;
using System.Collections.Generic;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Views;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;
using UnityEngine;

namespace EscapeRoom.App.Builder
{
    /// <summary>
    /// Tập hợp các đối tượng động (ATM, ShapeHolder, Keycard, Laser, Drone, ClueBoard) của 1 phòng đang hiển thị.
    /// </summary>
    public class BuiltLevelContainer
    {
        public string LevelId { get; set; }
        public GameObject LevelRoot { get; set; }
        public GameObject DoorInstance { get; set; }
        public GameObject ClueBoardInstance { get; set; }
        public List<GameObject> ShapeHolderInstances { get; } = new List<GameObject>();
        public Dictionary<string, GameObject> AtmInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> KeycardInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> LaserInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> DroneInstances { get; } = new Dictionary<string, GameObject>();
    }

    /// <summary>
    /// Dựng thiết bị động từ 10 file JSON trực tiếp lên khu nhà liên thông World_10Rooms_Map trên Scene_Gameplay.
    /// Quản lý chung 10 cánh cửa (khóa sẵn khi vào game) và hỗ trợ sinh sẵn phòng kế tiếp (preload) khi cửa vừa mở.
    /// </summary>
    public class LevelSceneBuilder : MonoBehaviour
    {
        private const string DefaultWorldMapName = "World_10Rooms_Map";
        private const float DefaultDoorCenterYOffset = 1.25f;
        private const float DefaultKeycardCenterYOffset = 0.8f;
        private const float DefaultLaserCenterYOffset = 1.2f;

        [Header("Ban do 10 phong lien thong (de trong se tu tim World_10Rooms_Map)")]
        [SerializeField] private Transform _worldMapRoot;

        [Header("7 Prefab vat the")]
        [SerializeField] private GameObject _atmPrefab;
        [SerializeField] private GameObject _shapeHolderPrefab;
        [SerializeField] private GameObject _doorPrefab;
        [SerializeField] private GameObject _clueBoardPrefab;
        [SerializeField] private GameObject _keycardPrefab;
        [SerializeField] private GameObject _laserBeamPrefab;
        [SerializeField] private GameObject _dronePrefab;

        [Header("5 Vat lieu Emission dong mau ATM")]
        [SerializeField] private Material _matGreen;
        [SerializeField] private Material _matRed;
        [SerializeField] private Material _matPurple;
        [SerializeField] private Material _matYellow;
        [SerializeField] private Material _matCyan;

        [Header("Can chinh ShapeHolder phia tren khung cua")]
        [SerializeField] private float _shapeHolderSpacing = 0.65f;
        [SerializeField] private float _shapeHolderHeight = 2.55f;
        [SerializeField] private float _shapeHolderInwardOffset = 0.45f;

        private readonly Dictionary<string, GameObject> _allDoorInstances = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, BuiltLevelContainer> _roomContainers = new Dictionary<string, BuiltLevelContainer>(StringComparer.OrdinalIgnoreCase);

        private Transform _doorsRoot;
        private Transform _dynamicRoomsRoot;
        private bool _isWorldInitialized;

        /// <summary>
        /// Khởi tạo World_10Rooms_Map: ẩn toàn bộ nhóm Markers và sinh sẵn 10 cánh cửa ở trạng thái đóng.
        /// </summary>
        public void InitializeWorldMap(IReadOnlyList<LevelDataDto> allLevels)
        {
            ResolveWorldMapRoot();
            HideAllEditorMarkers();

            if (_isWorldInitialized)
            {
                ResetAllDoorsToLocked();
                return;
            }

            GameObject doorsRootObj = new GameObject("Runtime_AllDoors");
            _doorsRoot = doorsRootObj.transform;

            GameObject dynamicRootObj = new GameObject("Runtime_RoomDevices");
            _dynamicRoomsRoot = dynamicRootObj.transform;

            if (allLevels != null)
            {
                foreach (LevelDataDto levelData in allLevels)
                {
                    SpawnPersistentDoor(levelData);
                }
            }

            _isWorldInitialized = true;
        }

        /// <summary>
        /// Sinh (hoặc lấy lại nếu đã preload trước đó) toàn bộ thiết bị động của 1 phòng từ JSON.
        /// Không xóa khung phòng cố định trong World_10Rooms_Map.
        /// </summary>
        public BuiltLevelContainer BuildOrGetRoomDevices(LevelDataDto levelData)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData));
            }

            if (_roomContainers.TryGetValue(levelData.LevelId, out BuiltLevelContainer existing) && existing.LevelRoot != null)
            {
                return existing;
            }

            ResolveWorldMapRoot();
            if (_dynamicRoomsRoot == null)
            {
                _dynamicRoomsRoot = new GameObject("Runtime_RoomDevices").transform;
            }

            GameObject roomDevicesRoot = new GameObject($"Devices_{levelData.LevelId}");
            roomDevicesRoot.transform.SetParent(_dynamicRoomsRoot, false);

            GameObject doorInstance = GetOrSpawnDoor(levelData);
            GameObject clueBoardInstance = FindFixedClueBoard(levelData.LevelId);

            BuiltLevelContainer container = new BuiltLevelContainer
            {
                LevelId = levelData.LevelId,
                LevelRoot = roomDevicesRoot,
                DoorInstance = doorInstance,
                ClueBoardInstance = clueBoardInstance
            };

            SpawnShapeHolders(levelData, doorInstance, roomDevicesRoot.transform, container);
            SpawnAtms(levelData, roomDevicesRoot.transform, container);
            SpawnKeycards(levelData, roomDevicesRoot.transform, container);
            SpawnLasers(levelData, roomDevicesRoot.transform, container);
            SpawnDrones(levelData, roomDevicesRoot.transform, container);

            _roomContainers[levelData.LevelId] = container;
            return container;
        }

        /// <summary>
        /// Dọn thiết bị động của đúng 1 phòng đã đi qua (không xóa cánh cửa và không xóa khung phòng).
        /// </summary>
        public void ClearRoomDevices(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return;
            }

            if (_roomContainers.TryGetValue(levelId, out BuiltLevelContainer container))
            {
                if (container.LevelRoot != null)
                {
                    Destroy(container.LevelRoot);
                }

                _roomContainers.Remove(levelId);
            }
        }

        /// <summary>
        /// Dọn sạch thiết bị động của tất cả phòng (dùng khi chơi lại hoặc Load Save).
        /// </summary>
        public void ClearAllRoomDevices()
        {
            foreach (KeyValuePair<string, BuiltLevelContainer> pair in _roomContainers)
            {
                if (pair.Value != null && pair.Value.LevelRoot != null)
                {
                    Destroy(pair.Value.LevelRoot);
                }
            }

            _roomContainers.Clear();
        }

        /// <summary>
        /// Đóng ngay lập tức toàn bộ 10 cánh cửa về vị trí khóa ban đầu.
        /// </summary>
        public void ResetAllDoorsToLocked()
        {
            foreach (KeyValuePair<string, GameObject> pair in _allDoorInstances)
            {
                if (pair.Value == null)
                {
                    continue;
                }

                DoorView doorView = pair.Value.GetComponent<DoorView>();
                doorView?.SetUnlocked(false, immediate: true);
            }
        }

        /// <summary>
        /// Lấy đối tượng DoorView của một phòng cụ thể theo LevelId.
        /// </summary>
        public DoorView GetDoorView(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return null;
            }

            if (_allDoorInstances.TryGetValue(levelId, out GameObject doorObj) && doorObj != null)
            {
                return doorObj.GetComponent<DoorView>();
            }

            return null;
        }

        /// <summary>
        /// Tra cứu Material phát sáng tương ứng với màu máy ATM.
        /// </summary>
        public Material GetMaterialForColor(AtmColor color)
        {
            switch (color)
            {
                case AtmColor.Green:
                    return _matGreen;
                case AtmColor.Red:
                    return _matRed;
                case AtmColor.Purple:
                    return _matPurple;
                case AtmColor.Yellow:
                    return _matYellow;
                case AtmColor.Cyan:
                    return _matCyan;
                default:
                    return _matGreen;
            }
        }

        /// <summary>
        /// Dịch chuyển Player an toàn khi dùng CharacterController của Starter Assets.
        /// </summary>
        public void TeleportPlayerSafely(Transform playerCapsuleTransform, Vector3 targetPosition)
        {
            if (playerCapsuleTransform == null)
            {
                return;
            }

            CharacterController controller = playerCapsuleTransform.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            playerCapsuleTransform.position = targetPosition;

            if (controller != null)
            {
                controller.enabled = true;
            }
        }

        private void ResolveWorldMapRoot()
        {
            if (_worldMapRoot != null)
            {
                return;
            }

            GameObject found = GameObject.Find(DefaultWorldMapName);
            if (found != null)
            {
                _worldMapRoot = found.transform;
            }
        }

        private void HideAllEditorMarkers()
        {
            if (_worldMapRoot == null)
            {
                return;
            }

            foreach (Transform roomChild in _worldMapRoot)
            {
                Transform markers = roomChild.Find("Markers");
                if (markers != null)
                {
                    markers.gameObject.SetActive(false);
                }
            }
        }

        private GameObject GetOrSpawnDoor(LevelDataDto levelData)
        {
            if (_allDoorInstances.TryGetValue(levelData.LevelId, out GameObject existing) && existing != null)
            {
                return existing;
            }

            return SpawnPersistentDoor(levelData);
        }

        private GameObject SpawnPersistentDoor(LevelDataDto levelData)
        {
            if (_doorPrefab == null || levelData == null)
            {
                return null;
            }

            Transform doorMarker = FindMarkerTransform(levelData.LevelId, "Door");
            Vector3 jsonCenter = levelData.DoorPosition.ToVec3().ToUnityVector3();

            float baseY = doorMarker != null
                ? doorMarker.position.y
                : Mathf.Max(0f, jsonCenter.y - DefaultDoorCenterYOffset);
            Vector3 spawnPos = new Vector3(jsonCenter.x, baseY, jsonCenter.z);

            Quaternion spawnRot = doorMarker != null
                ? doorMarker.rotation
                : InferDoorRotationFromTriggerSize(levelData.DoorTriggerSize);

            GameObject door = Instantiate(_doorPrefab, spawnPos, spawnRot, _doorsRoot);
            door.name = $"DOOR_{levelData.LevelId}";

            if (doorMarker != null)
            {
                door.transform.localScale = doorMarker.localScale;
            }

            _allDoorInstances[levelData.LevelId] = door;
            return door;
        }

       private GameObject FindFixedClueBoard(string levelId)
        {
            Transform roomTransform = FindRoomTransform(levelId);
            if (roomTransform == null)
            {
                return null;
            }

            Transform directBoard = roomTransform.Find("ClueBoard");
            if (directBoard != null)
            {
                return directBoard.gameObject;
            }

            Transform markersRoot = roomTransform.Find("Markers");
            ClueBoardView[] views = roomTransform.GetComponentsInChildren<ClueBoardView>(includeInactive: true);
            foreach (ClueBoardView view in views)
            {
                if (markersRoot != null && view.transform.IsChildOf(markersRoot))
                {
                    continue;
                }

                return view.gameObject;
            }

            foreach (Transform child in roomTransform.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                if (markersRoot != null && child.IsChildOf(markersRoot))
                {
                    continue;
                }

                if (child.name.IndexOf("ClueBoard", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return child.gameObject;
                }
            }

            Debug.LogWarning($"[LevelSceneBuilder] Khong tim thay ClueBoard trong 'Room_{levelId}'.");
            return null;
        }
        private void SpawnShapeHolders(
            LevelDataDto levelData,
            GameObject doorInstance,
            Transform parent,
            BuiltLevelContainer container)
        {
            if (_shapeHolderPrefab == null || levelData.TargetShapes == null || levelData.TargetShapes.Count == 0)
            {
                return;
            }

            int slotCount = levelData.TargetShapes.Count;
            Vector3 doorCenter = levelData.DoorPosition.ToVec3().ToUnityVector3();
            Vector3 spawnPos = levelData.PlayerSpawn.ToVec3().ToUnityVector3();

            Vector3 inwardDir = ComputeDoorInwardDirection(doorInstance, doorCenter, spawnPos);
            Vector3 spreadAxis = Vector3.Cross(Vector3.up, inwardDir).normalized;

            float doorBaseY = doorInstance != null
                ? doorInstance.transform.position.y
                : Mathf.Max(0f, doorCenter.y - DefaultDoorCenterYOffset);

            for (int i = 0; i < slotCount; i++)
            {
                float offsetAlongWall = (i - (slotCount - 1) * 0.5f) * _shapeHolderSpacing;
                Vector3 slotPos = new Vector3(doorCenter.x, doorBaseY + _shapeHolderHeight, doorCenter.z)
                    + spreadAxis * offsetAlongWall
                    + inwardDir * _shapeHolderInwardOffset;

                GameObject holder = Instantiate(_shapeHolderPrefab, slotPos, Quaternion.identity, parent);
                holder.name = $"ShapeHolder_{levelData.LevelId}_{i}";

                AtmColor color = FindSlotColor(levelData.Atms, i);
                ApplyMaterialToAllRenderers(holder, GetMaterialForColor(color));
                container.ShapeHolderInstances.Add(holder);
            }
        }

        private void SpawnAtms(LevelDataDto levelData, Transform parent, BuiltLevelContainer container)
        {
            if (_atmPrefab == null || levelData.Atms == null)
            {
                return;
            }

            foreach (AtmConfigDto atmCfg in levelData.Atms)
            {
                Vector3 pos = atmCfg.Position.ToVec3().ToUnityVector3();
                Quaternion rot = Quaternion.Euler(0f, atmCfg.RotationY, 0f);

                GameObject atmObj = Instantiate(_atmPrefab, pos, rot, parent);
                atmObj.name = atmCfg.Id;
                container.AtmInstances[atmCfg.Id] = atmObj;
            }
        }

        private void SpawnKeycards(LevelDataDto levelData, Transform parent, BuiltLevelContainer container)
        {
            if (_keycardPrefab == null || levelData.Keycards == null)
            {
                return;
            }

            foreach (KeycardConfigDto keyCfg in levelData.Keycards)
            {
                Transform keyMarker = FindMarkerTransform(levelData.LevelId, keyCfg.Id);
                Vector3 jsonPos = keyCfg.Position.ToVec3().ToUnityVector3();
                float baseY = keyMarker != null
                    ? keyMarker.position.y
                    : Mathf.Max(0f, jsonPos.y - DefaultKeycardCenterYOffset);

                Vector3 spawnPos = new Vector3(jsonPos.x, baseY, jsonPos.z);
                GameObject cardObj = Instantiate(_keycardPrefab, spawnPos, Quaternion.identity, parent);
                cardObj.name = keyCfg.Id;
                container.KeycardInstances[keyCfg.Id] = cardObj;
            }
        }

        private void SpawnLasers(LevelDataDto levelData, Transform parent, BuiltLevelContainer container)
        {
            if (_laserBeamPrefab == null || levelData.Lasers == null)
            {
                return;
            }

            foreach (LaserConfigDto laserCfg in levelData.Lasers)
            {
                Transform laserMarker = FindMarkerTransform(levelData.LevelId, laserCfg.Id);
                Vector3 jsonPos = laserCfg.Position.ToVec3().ToUnityVector3();
                float baseY = laserMarker != null
                    ? laserMarker.position.y
                    : Mathf.Max(0f, jsonPos.y - DefaultLaserCenterYOffset);

                Vector3 spawnPos = new Vector3(jsonPos.x, baseY, jsonPos.z);
                Quaternion spawnRot = laserMarker != null
                    ? laserMarker.rotation
                    : InferLaserRotationFromSize(laserCfg.Size);

                GameObject laserObj = Instantiate(_laserBeamPrefab, spawnPos, spawnRot, parent);
                laserObj.name = laserCfg.Id;

                if (laserMarker != null)
                {
                    laserObj.transform.localScale = laserMarker.localScale;
                }

                container.LaserInstances[laserCfg.Id] = laserObj;
            }
        }

        private void SpawnDrones(LevelDataDto levelData, Transform parent, BuiltLevelContainer container)
        {
            if (_dronePrefab == null || levelData.Drones == null)
            {
                return;
            }

            foreach (DroneConfigDto droneCfg in levelData.Drones)
            {
                Vector3 startPos = droneCfg.Waypoints != null && droneCfg.Waypoints.Count > 0
                    ? droneCfg.Waypoints[0].ToVec3().ToUnityVector3()
                    : Vector3.zero;
                startPos.y = 0f;

                GameObject droneObj = Instantiate(_dronePrefab, startPos, Quaternion.identity, parent);
                droneObj.name = droneCfg.Id;
                container.DroneInstances[droneCfg.Id] = droneObj;
            }
        }

        private Transform FindRoomTransform(string levelId)
        {
            if (_worldMapRoot == null || string.IsNullOrWhiteSpace(levelId))
            {
                return null;
            }

            return _worldMapRoot.Find($"Room_{levelId}");
        }

        private Transform FindMarkerTransform(string levelId, string markerName)
        {
            Transform room = FindRoomTransform(levelId);
            if (room == null)
            {
                return null;
            }

            Transform markers = room.Find("Markers");
            return markers != null ? markers.Find(markerName) : null;
        }

        private static Vector3 ComputeDoorInwardDirection(GameObject doorInstance, Vector3 doorCenter, Vector3 playerSpawn)
        {
            Vector3 toSpawn = new Vector3(playerSpawn.x - doorCenter.x, 0f, playerSpawn.z - doorCenter.z);
            if (doorInstance != null)
            {
                Vector3 doorForward = new Vector3(doorInstance.transform.forward.x, 0f, doorInstance.transform.forward.z);
                if (doorForward.sqrMagnitude > 0.01f)
                {
                    doorForward.Normalize();
                    return Vector3.Dot(doorForward, toSpawn) >= 0f ? doorForward : -doorForward;
                }
            }

            return toSpawn.sqrMagnitude > 0.01f ? toSpawn.normalized : Vector3.back;
        }

        private static Quaternion InferDoorRotationFromTriggerSize(Vec3Dto triggerSize)
        {
            if (triggerSize != null && triggerSize.Z > triggerSize.X)
            {
                return Quaternion.Euler(0f, 90f, 0f);
            }

            return Quaternion.identity;
        }

        private static Quaternion InferLaserRotationFromSize(Vec3Dto size)
        {
            if (size != null && size.Z > size.X)
            {
                return Quaternion.Euler(0f, 90f, 0f);
            }

            return Quaternion.identity;
        }

        private static AtmColor FindSlotColor(List<AtmConfigDto> atms, int slotIndex)
        {
            if (atms == null)
            {
                return AtmColor.Green;
            }

            foreach (AtmConfigDto atm in atms)
            {
                if (atm.TargetSlotIndex == slotIndex)
                {
                    return atm.Color;
                }
            }

            return AtmColor.Green;
        }

        private static void ApplyMaterialToAllRenderers(GameObject target, Material material)
        {
            if (target == null || material == null)
            {
                return;
            }

            MeshRenderer[] renderers = target.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
            foreach (MeshRenderer meshRenderer in renderers)
            {
                meshRenderer.sharedMaterial = material;
            }
        }
    }
}