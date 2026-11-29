using System;
using System.Collections.Generic;
using EscapeRoom.App.Bridge;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;
using UnityEngine;

namespace EscapeRoom.App.Builder
{
    /// <summary>
    /// Tập hợp toàn bộ GameObject đã được sinh ra trên Scene_Gameplay cho màn chơi hiện tại.
    /// </summary>
    public class BuiltLevelContainer
    {
        public GameObject LevelRoot { get; set; }
        public GameObject RoomInstance { get; set; }
        public GameObject DoorInstance { get; set; }
        public GameObject ClueBoardInstance { get; set; }
        public List<GameObject> ShapeHolderInstances { get; } = new List<GameObject>();
        public Dictionary<string, GameObject> AtmInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> KeycardInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> LaserInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> DroneInstances { get; } = new Dictionary<string, GameObject>();
    }

    /// <summary>
    /// Tự động dựng toàn bộ 10 màn chơi Data-Driven từ LevelDataDto ngay trên Scene_Gameplay.
    /// Tái sử dụng 3 khung phòng mẫu và 7 Prefab vật thể đã dựng ở Pha 1.
    /// </summary>
    public class LevelSceneBuilder : MonoBehaviour
    {
        private const float ShapeHolderSpacing = 0.65f;
        private const float ShapeHolderHeightOffset = 1.45f;
        private const float ShapeHolderFrontOffset = -0.35f;
        private const float ClueBoardHeight = 1.65f;
        private const float ClueBoardSouthWallZ = 0.2f;

        [Header("3 Khung phong Prefab")]
        [SerializeField] private GameObject _roomSmallPrefab;
        [SerializeField] private GameObject _roomMediumPrefab;
        [SerializeField] private GameObject _roomPartitionedPrefab;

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

        private BuiltLevelContainer _currentContainer;

        public BuiltLevelContainer CurrentContainer => _currentContainer;

        /// <summary>
        /// Xóa màn chơi cũ (nếu có) và dựng toàn bộ không gian 3D của màn chơi mới theo JSON.
        /// </summary>
        public BuiltLevelContainer BuildLevel(LevelDataDto levelData, Transform playerCapsuleTransform)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData));
            }

            ClearCurrentLevel();

            GameObject root = new GameObject($"LevelRoot_{levelData.LevelId}");
            BuiltLevelContainer container = new BuiltLevelContainer
            {
                LevelRoot = root
            };

            container.RoomInstance = SpawnRoom(levelData.RoomPrefabName, root.transform);
            container.DoorInstance = SpawnDoor(levelData, root.transform);
            container.ClueBoardInstance = SpawnClueBoard(levelData, root.transform);

            SpawnShapeHolders(levelData, root.transform, container);
            SpawnAtms(levelData, root.transform, container);
            SpawnKeycards(levelData, root.transform, container);
            SpawnLasers(levelData, root.transform, container);
            SpawnDrones(levelData, root.transform, container);

            TeleportPlayerSafely(playerCapsuleTransform, levelData.PlayerSpawn.ToVec3().ToUnityVector3());

            _currentContainer = container;
            return container;
        }

        /// <summary>
        /// Dọn sạch toàn bộ đối tượng 3D của màn chơi hiện tại.
        /// </summary>
        public void ClearCurrentLevel()
        {
            if (_currentContainer != null && _currentContainer.LevelRoot != null)
            {
                Destroy(_currentContainer.LevelRoot);
            }

            _currentContainer = null;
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

        private GameObject SpawnRoom(string roomPrefabName, Transform parent)
        {
            GameObject prefab = ResolveRoomPrefab(roomPrefabName);
            if (prefab == null)
            {
                Debug.LogWarning($"[LevelSceneBuilder] Chưa gán Prefab cho phòng '{roomPrefabName}'.");
                return null;
            }

            GameObject room = Instantiate(prefab, Vector3.zero, Quaternion.identity, parent);
            room.name = roomPrefabName;
            return room;
        }

        private GameObject ResolveRoomPrefab(string roomPrefabName)
        {
            if (string.Equals(roomPrefabName, "Room_Medium", StringComparison.OrdinalIgnoreCase))
            {
                return _roomMediumPrefab;
            }

            if (string.Equals(roomPrefabName, "Room_Partitioned", StringComparison.OrdinalIgnoreCase))
            {
                return _roomPartitionedPrefab;
            }

            return _roomSmallPrefab;
        }

        private GameObject SpawnDoor(LevelDataDto levelData, Transform parent)
        {
            if (_doorPrefab == null)
            {
                return null;
            }

            Vector3 pos = levelData.DoorPosition.ToVec3().ToUnityVector3();
            pos.y = 0f;

            GameObject door = Instantiate(_doorPrefab, pos, Quaternion.identity, parent);
            door.name = $"DOOR_{levelData.LevelId}";
            return door;
        }

        private GameObject SpawnClueBoard(LevelDataDto levelData, Transform parent)
        {
            if (_clueBoardPrefab == null)
            {
                return null;
            }

            Vector3 spawn = levelData.PlayerSpawn.ToVec3().ToUnityVector3();
            Vector3 boardPos = new Vector3(spawn.x, ClueBoardHeight, ClueBoardSouthWallZ);

            GameObject board = Instantiate(_clueBoardPrefab, boardPos, Quaternion.Euler(0f, 180f, 0f), parent);
            board.name = $"ClueBoard_{levelData.LevelId}";
            return board;
        }

        private void SpawnShapeHolders(LevelDataDto levelData, Transform parent, BuiltLevelContainer container)
        {
            if (_shapeHolderPrefab == null || levelData.TargetShapes == null)
            {
                return;
            }

            int slotCount = levelData.TargetShapes.Count;
            Vector3 doorCenter = levelData.DoorPosition.ToVec3().ToUnityVector3();
            float startX = doorCenter.x - (slotCount - 1) * ShapeHolderSpacing * 0.5f;

            for (int i = 0; i < slotCount; i++)
            {
                Vector3 slotPos = new Vector3(
                    startX + i * ShapeHolderSpacing,
                    doorCenter.y + ShapeHolderHeightOffset,
                    doorCenter.z + ShapeHolderFrontOffset);

                GameObject holder = Instantiate(_shapeHolderPrefab, slotPos, Quaternion.identity, parent);
                holder.name = $"ShapeHolder_{i}";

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
                Vector3 pos = keyCfg.Position.ToVec3().ToUnityVector3();
                pos.y = 0f;

                GameObject cardObj = Instantiate(_keycardPrefab, pos, Quaternion.identity, parent);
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
                Vector3 pos = laserCfg.Position.ToVec3().ToUnityVector3();
                pos.y = 0f;

                Quaternion rot = laserCfg.Size != null && laserCfg.Size.Z > laserCfg.Size.X
                    ? Quaternion.Euler(0f, 90f, 0f)
                    : Quaternion.identity;

                GameObject laserObj = Instantiate(_laserBeamPrefab, pos, rot, parent);
                laserObj.name = laserCfg.Id;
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