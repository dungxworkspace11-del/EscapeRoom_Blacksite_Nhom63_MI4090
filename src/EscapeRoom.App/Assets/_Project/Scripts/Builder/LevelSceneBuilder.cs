using System;
using System.Collections.Generic;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Views;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.World;
using UnityEngine;

namespace EscapeRoom.App.Builder
{
    [Serializable]
    public class CustomRoomPrefabEntry
    {
        public string RoomName;
        public GameObject Prefab;
    }

    public class BuiltLevelContainer
    {
        public GameObject LevelRoot { get; set; }
        public GameObject RoomInstance { get; set; }
        public RoomAnchorPoint RoomAnchors { get; set; }
        public Vector3 WorldOrigin { get; set; }
        public GameObject DoorInstance { get; set; }
        public GameObject ClueBoardInstance { get; set; }
        public HackableComputerView HackableComputer { get; set; }
        public List<GameObject> ShapeHolderInstances { get; } = new List<GameObject>();
        public List<EmergencyBeaconLight> EmergencyBeacons { get; } = new List<EmergencyBeaconLight>();
        public Dictionary<string, GameObject> AtmInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> KeycardInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> LaserInstances { get; } = new Dictionary<string, GameObject>();
        public Dictionary<string, GameObject> DroneInstances { get; } = new Dictionary<string, GameObject>();
        public List<Material> RuntimeMaterials { get; } = new List<Material>();

        public void DisposeRuntimeMaterials()
        {
            for (int i = 0; i < RuntimeMaterials.Count; i++)
            {
                if (RuntimeMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(RuntimeMaterials[i]);
                }
            }

            RuntimeMaterials.Clear();
        }
    }

    /// <summary>
    /// Dựng không gian 3D theo JSON tại bất kỳ WorldOrigin nào và hỗ trợ Airlock Streaming (giữ tối đa 2 phòng).
    /// Tôn trọng các Anchor mở rộng trên RoomAnchorPoint (ExitAnchor, ClueBoardAnchor, ShapeRailAnchor, EmergencyBeaconAnchor)
    /// đồng thời giữ fallback hoàn toàn tương thích với 8 phòng legacy.
    /// </summary>
    public class LevelSceneBuilder : MonoBehaviour
    {
        private const float ShapeHolderSpacing = 0.62f;
        private const float ShapeHolderHeightOffset = 1.45f;
        private const float ShapeHolderFrontOffset = -0.35f;
        private const float ClueBoardHeight = 1.55f;

        [Header("Phong tuy chinh cua ban (Room_01..10)")]
        [SerializeField] private List<CustomRoomPrefabEntry> _customRoomPrefabs = new List<CustomRoomPrefabEntry>();

        [Header("3 Khung phong Prefab mac dinh")]
        [SerializeField] private GameObject _roomSmallPrefab;
        [SerializeField] private GameObject _roomMediumPrefab;
        [SerializeField] private GameObject _roomPartitionedPrefab;

        [Header("Prefab vat the")]
        [SerializeField] private GameObject _atmPrefab;
        [SerializeField] private GameObject _shapeHolderPrefab;
        [SerializeField] private GameObject _doorPrefab;
        [SerializeField] private GameObject _clueBoardPrefab;
        [SerializeField] private GameObject _keycardPrefab;
        [SerializeField] private GameObject _laserBeamPrefab;
        [SerializeField] private GameObject _dronePrefab;
        [SerializeField] private GameObject _emergencyBeaconPrefab;

        [Header("5 Vat lieu Emission dong mau khoa an ninh")]
        [SerializeField] private Material _matGreen;
        [SerializeField] private Material _matRed;
        [SerializeField] private Material _matPurple;
        [SerializeField] private Material _matYellow;
        [SerializeField] private Material _matCyan;
        [SerializeField] private Material _matMatchedEmerald;

        private BuiltLevelContainer _currentContainer;
        private BuiltLevelContainer _nextContainer;
        private Material _runtimeEmeraldFallback;

        public BuiltLevelContainer CurrentContainer => _currentContainer;
        public BuiltLevelContainer NextContainer => _nextContainer;

        private void OnDestroy()
        {
            if (_currentContainer != null)
            {
                _currentContainer.DisposeRuntimeMaterials();
            }

            if (_nextContainer != null)
            {
                _nextContainer.DisposeRuntimeMaterials();
            }

            if (_runtimeEmeraldFallback != null)
            {
                Destroy(_runtimeEmeraldFallback);
            }
        }

        public Material GetMatchedEmeraldMaterial(Material overrideMat = null)
        {
            if (overrideMat != null)
            {
                return overrideMat;
            }

            if (_matMatchedEmerald != null)
            {
                return _matMatchedEmerald;
            }

            if (_runtimeEmeraldFallback == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader != null)
                {
                    _runtimeEmeraldFallback = new Material(shader);
                    Color emerald = new Color(0.063f, 0.725f, 0.506f, 1f);
                    if (_runtimeEmeraldFallback.HasProperty("_BaseColor"))
                    {
                        _runtimeEmeraldFallback.SetColor("_BaseColor", emerald);
                    }
                    else
                    {
                        _runtimeEmeraldFallback.color = emerald;
                    }

                    if (_runtimeEmeraldFallback.HasProperty("_EmissionColor"))
                    {
                        _runtimeEmeraldFallback.EnableKeyword("_EMISSION");
                        _runtimeEmeraldFallback.SetColor("_EmissionColor", emerald * 2.8f);
                    }
                }
            }

            return _runtimeEmeraldFallback;
        }

        public void RefreshLockMatchVisuals(RoomLevel level, Material matchedMat = null)
        {
            if (level == null || _currentContainer == null)
            {
                return;
            }

            Material emerald = GetMatchedEmeraldMaterial(matchedMat);
            IReadOnlyList<IAtmDevice> atms = level.Atms;
            for (int i = 0; i < atms.Count; i++)
            {
                IAtmDevice atm = atms[i];
                if (atm == null)
                {
                    continue;
                }

                bool allMatched = true;
                IReadOnlyList<int> slots = atm.AffectedSlotIndices;
                if (slots == null || slots.Count == 0)
                {
                    int idx = atm.PrimarySlotIndex;
                    allMatched = idx >= 0 && idx < level.ShapeSlots.Count && level.ShapeSlots[idx].IsMatched;
                }
                else
                {
                    for (int s = 0; s < slots.Count; s++)
                    {
                        int idx = slots[s];
                        if (idx < 0 || idx >= level.ShapeSlots.Count || !level.ShapeSlots[idx].IsMatched)
                        {
                            allMatched = false;
                            break;
                        }
                    }
                }

                if (_currentContainer.AtmInstances.TryGetValue(atm.Id, out GameObject atmObj) && atmObj != null)
                {
                    AtmView view = atmObj.GetComponent<AtmView>();
                    if (view != null)
                    {
                        view.SetMatchState(allMatched, emerald, GetMaterialForColor(atm.Color));
                    }
                }
            }
        }

        public BuiltLevelContainer BuildLevel(LevelDataDto levelData, Transform playerCapsuleTransform)
        {
            ClearCurrentLevel();
            _currentContainer = BuildLevelAt(levelData, playerCapsuleTransform, Vector3.zero, teleportPlayer: true);

            if (levelData != null && !string.Equals(levelData.LevelId, "LV01", StringComparison.OrdinalIgnoreCase))
            {
                EnsureBackEntrySealed(_currentContainer, levelData, animate: false);
                Physics.SyncTransforms();
            }

            return _currentContainer;
        }

        public BuiltLevelContainer BuildLevelAt(
            LevelDataDto levelData,
            Transform playerCapsuleTransform,
            Vector3 worldOrigin,
            bool teleportPlayer = false)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData));
            }

            GameObject root = new GameObject($"LevelRoot_{levelData.LevelId}");
            root.transform.position = worldOrigin;

            BuiltLevelContainer container = new BuiltLevelContainer
            {
                LevelRoot = root,
                WorldOrigin = worldOrigin
            };

            container.RoomInstance = SpawnRoom(levelData.RoomPrefabName, root.transform, worldOrigin);
            if (container.RoomInstance != null)
            {
                container.RoomAnchors = container.RoomInstance.GetComponent<RoomAnchorPoint>();
                EmergencyBeaconLight[] bakedBeacons = container.RoomInstance.GetComponentsInChildren<EmergencyBeaconLight>(includeInactive: true);
                if (bakedBeacons != null && bakedBeacons.Length > 0)
                {
                    container.EmergencyBeacons.AddRange(bakedBeacons);
                }

                container.HackableComputer = container.RoomInstance.GetComponentInChildren<HackableComputerView>(includeInactive: true);
                if (container.HackableComputer != null)
                {
                    container.HackableComputer.Initialize(levelData.LevelId, alreadyHacked: false);
                }
            }

            container.DoorInstance = SpawnDoor(levelData, root.transform, worldOrigin, container);
            container.ClueBoardInstance = SpawnClueBoard(levelData, root.transform, worldOrigin, container);

            SpawnShapeHolders(levelData, root.transform, worldOrigin, container);
            SpawnEmergencyBeacon(root.transform, container);
            SpawnAtms(levelData, root.transform, worldOrigin, container);
            SpawnKeycards(levelData, root.transform, worldOrigin, container);
            SpawnLasers(levelData, root.transform, worldOrigin, container);
            SpawnDrones(levelData, root.transform, worldOrigin, container);

            if (teleportPlayer && playerCapsuleTransform != null)
            {
                Vector3 spawnWorld = worldOrigin + levelData.PlayerSpawn.ToVec3().ToUnityVector3();
                TeleportPlayerSafely(playerCapsuleTransform, spawnWorld);
            }

            return container;
        }

        public BuiltLevelContainer PreloadNextRoom(LevelDataDto currentDto, LevelDataDto nextDto)
        {
            ClearNextRoom();
            if (currentDto == null || nextDto == null || _currentContainer == null)
            {
                return null;
            }

            GameObject nextPrefab = ResolveRoomPrefab(nextDto.RoomPrefabName);
            Vector3 nextOrigin = RoomAnchorPoint.ComputeNextRoomOrigin(
                _currentContainer,
                currentDto,
                nextPrefab,
                nextDto);

            _nextContainer = BuildLevelAt(nextDto, null, nextOrigin, teleportPlayer: false);
            if (_nextContainer.RoomAnchors != null)
            {
                _nextContainer.RoomAnchors.SetBackEntryDoorActive(false, animate: false);
            }

            InitializePreloadedVisuals(_nextContainer, nextDto);
            return _nextContainer;
        }

        private void InitializePreloadedVisuals(BuiltLevelContainer container, LevelDataDto dto)
        {
            if (container == null || dto == null)
            {
                return;
            }

            // Initialize ShapeHolderViews to each slot's initial shape so preloaded room doesn't show 4 overlapping shapes.
            if (dto.TargetShapes != null)
            {
                for (int i = 0; i < container.ShapeHolderInstances.Count && i < dto.TargetShapes.Count; i++)
                {
                    GameObject holderObj = container.ShapeHolderInstances[i];
                    if (holderObj == null) continue;
                    ShapeHolderView holderView = holderObj.GetComponent<ShapeHolderView>();
                    if (holderView == null) continue;

                    ShapeType initialShape = ShapeType.Cube;
                    if (dto.Atms != null)
                    {
                        for (int a = 0; a < dto.Atms.Count; a++)
                        {
                            if (dto.Atms[a] != null && dto.Atms[a].TargetSlotIndex == i)
                            {
                                initialShape = dto.Atms[a].InitialShape;
                                break;
                            }
                        }
                    }

                    holderView.SetShape(initialShape);
                }
            }

            // Initialize AtmView beacon colors so preloaded locks match their real colors immediately.
            if (dto.Atms != null)
            {
                for (int i = 0; i < dto.Atms.Count; i++)
                {
                    AtmConfigDto atmCfg = dto.Atms[i];
                    if (atmCfg != null && container.AtmInstances.TryGetValue(atmCfg.Id, out GameObject atmObj) && atmObj != null)
                    {
                        AtmView atmView = atmObj.GetComponent<AtmView>();
                        if (atmView != null)
                        {
                            atmView.Initialize(atmCfg.Id, atmCfg.Color, GetMaterialForColor(atmCfg.Color));
                        }
                    }
                }
            }

            // Silence preloaded Drone 3D fan loops until the room is actually promoted.
            foreach (KeyValuePair<string, GameObject> pair in container.DroneInstances)
            {
                if (pair.Value == null) continue;
                DroneView droneView = pair.Value.GetComponent<DroneView>();
                if (droneView != null)
                {
                    droneView.SetAudioSilenced(true);
                }
            }
        }

        public BuiltLevelContainer PromoteNextRoom(LevelDataDto nextDto = null)
        {
            if (_nextContainer == null)
            {
                return _currentContainer;
            }

            BuiltLevelContainer previousContainer = _currentContainer;
            BuiltLevelContainer promoted = _nextContainer;

            EnsureBackEntrySealed(promoted, nextDto, animate: true);
            Physics.SyncTransforms();

            foreach (KeyValuePair<string, GameObject> pair in promoted.DroneInstances)
            {
                if (pair.Value == null) continue;
                DroneView droneView = pair.Value.GetComponent<DroneView>();
                if (droneView != null)
                {
                    droneView.SetAudioSilenced(false);
                }
            }

            _currentContainer = promoted;
            _nextContainer = null;

            if (previousContainer != null)
            {
                previousContainer.DisposeRuntimeMaterials();
                if (previousContainer.LevelRoot != null)
                {
                    // Delay destruction by 0.45s so no void window exists while BackEntryDoor finishes sliding down.
                    Destroy(previousContainer.LevelRoot, 0.45f);
                }
            }

            return _currentContainer;
        }

        public void EnsureBackEntrySealed(BuiltLevelContainer container, LevelDataDto dto, bool animate = false)
        {
            if (container == null || container.LevelRoot == null)
            {
                return;
            }

            if (container.RoomAnchors != null && container.RoomAnchors.BackEntryDoor != null)
            {
                container.RoomAnchors.SetBackEntryDoorActive(true, animate);
                return;
            }

            Transform existingBarrier = container.LevelRoot.transform.Find("__AutoBackEntryBarrier");
            if (existingBarrier != null)
            {
                existingBarrier.gameObject.SetActive(true);
                return;
            }

            Vector3 barrierWorldPos;
            if (container.RoomAnchors != null && container.RoomAnchors.EntryAnchor != null)
            {
                barrierWorldPos = container.RoomAnchors.EntryAnchor.position + new Vector3(0f, 1.6f, -0.15f);
            }
            else
            {
                float entryX = dto?.PlayerSpawn != null ? dto.PlayerSpawn.X : 3.0f;
                barrierWorldPos = container.WorldOrigin + new Vector3(entryX, 1.6f, -0.15f);
            }

            GameObject barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrier.name = "__AutoBackEntryBarrier";
            barrier.transform.SetParent(container.LevelRoot.transform, true);
            barrier.transform.position = barrierWorldPos;
            barrier.transform.localScale = new Vector3(2.8f, 3.2f, 0.3f);

            Renderer rend = barrier.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit == null)
                {
                    urpLit = Shader.Find("Standard");
                }

                if (urpLit != null)
                {
                    Material mat = new Material(urpLit);
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", new Color(0.16f, 0.19f, 0.24f, 1f));
                    }
                    else
                    {
                        mat.color = new Color(0.16f, 0.19f, 0.24f, 1f);
                    }

                    rend.sharedMaterial = mat;
                    container.RuntimeMaterials.Add(mat);
                }
            }
        }

        public void EnsureFinalExitChamber(LevelDataDto currentDto)
        {
            if (_currentContainer == null || _currentContainer.LevelRoot == null || currentDto == null)
            {
                return;
            }

            if (_currentContainer.LevelRoot.transform.Find("__FinalExitChamber") != null)
            {
                return;
            }

            Vector3 exitPos = _currentContainer.RoomAnchors != null && _currentContainer.RoomAnchors.ExitAnchor != null
                ? _currentContainer.RoomAnchors.ExitAnchor.position
                : _currentContainer.WorldOrigin + new Vector3(currentDto.DoorPosition.X, 0f, currentDto.GridHeight);

            GameObject chamber = new GameObject("__FinalExitChamber");
            chamber.transform.SetParent(_currentContainer.LevelRoot.transform, true);
            chamber.transform.position = exitPos;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material brightMat = shader != null ? new Material(shader) : null;
            if (brightMat != null)
            {
                Color daylight = new Color(0.96f, 0.98f, 1.0f, 1f);
                if (brightMat.HasProperty("_BaseColor"))
                {
                    brightMat.SetColor("_BaseColor", daylight);
                }
                else
                {
                    brightMat.color = daylight;
                }

                if (brightMat.HasProperty("_EmissionColor"))
                {
                    brightMat.EnableKeyword("_EMISSION");
                    brightMat.SetColor("_EmissionColor", daylight * 2.2f);
                }

                _currentContainer.RuntimeMaterials.Add(brightMat);
            }

            const float w = 4.6f;
            const float h = 4.0f;
            const float d = 4.6f;
            const float t = 0.25f;

            CreateChamberWall(chamber.transform, "Floor", new Vector3(0f, -t * 0.5f, d * 0.5f), new Vector3(w, t, d), brightMat);
            CreateChamberWall(chamber.transform, "Ceiling", new Vector3(0f, h + t * 0.5f, d * 0.5f), new Vector3(w, t, d), brightMat);
            CreateChamberWall(chamber.transform, "Wall_Back", new Vector3(0f, h * 0.5f, d + t * 0.5f), new Vector3(w, h, t), brightMat);
            CreateChamberWall(chamber.transform, "Wall_Left", new Vector3(-w * 0.5f - t * 0.5f, h * 0.5f, d * 0.5f), new Vector3(t, h, d), brightMat);
            CreateChamberWall(chamber.transform, "Wall_Right", new Vector3(w * 0.5f + t * 0.5f, h * 0.5f, d * 0.5f), new Vector3(t, h, d), brightMat);

            GameObject lightObj = new GameObject("Daylight");
            lightObj.transform.SetParent(chamber.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, h - 0.8f, d * 0.5f);
            Light pt = lightObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.98f, 0.92f);
            pt.intensity = 32f;
            pt.range = 14f;

            Physics.SyncTransforms();
        }

        private static void CreateChamberWall(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            if (mat != null)
            {
                Renderer r = part.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = mat;
                }
            }
        }

        public void ClearCurrentLevel()
        {
            if (_currentContainer != null)
            {
                _currentContainer.DisposeRuntimeMaterials();
                if (_currentContainer.LevelRoot != null)
                {
                    Destroy(_currentContainer.LevelRoot);
                }
            }

            _currentContainer = null;
            ClearNextRoom();
        }

        public void ClearNextRoom()
        {
            if (_nextContainer != null)
            {
                _nextContainer.DisposeRuntimeMaterials();
                if (_nextContainer.LevelRoot != null)
                {
                    Destroy(_nextContainer.LevelRoot);
                }
            }

            _nextContainer = null;
        }

        public GameObject ResolveRoomPrefab(string roomPrefabName)
        {
            if (!string.IsNullOrWhiteSpace(roomPrefabName))
            {
                foreach (CustomRoomPrefabEntry entry in _customRoomPrefabs)
                {
                    if (entry != null && entry.Prefab != null)
                    {
                        bool matchAlias = !string.IsNullOrWhiteSpace(entry.RoomName) &&
                                          string.Equals(entry.RoomName.Trim(), roomPrefabName.Trim(), StringComparison.OrdinalIgnoreCase);
                        bool matchPrefabName = string.Equals(entry.Prefab.name, roomPrefabName.Trim(), StringComparison.OrdinalIgnoreCase);
                        if (matchAlias || matchPrefabName)
                        {
                            return entry.Prefab;
                        }
                    }
                }
            }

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
            Physics.SyncTransforms();

            if (controller != null)
            {
                controller.enabled = true;
            }
        }

        private GameObject SpawnRoom(string roomPrefabName, Transform parent, Vector3 worldOrigin)
        {
            GameObject prefab = ResolveRoomPrefab(roomPrefabName);
            if (prefab == null)
            {
                Debug.LogWarning($"[LevelSceneBuilder] Chua gan Prefab cho phong '{roomPrefabName}'.");
                return null;
            }

            GameObject room = Instantiate(prefab, worldOrigin, Quaternion.identity, parent);
            room.name = roomPrefabName;
            return room;
        }

        private GameObject SpawnDoor(LevelDataDto levelData, Transform parent, Vector3 worldOrigin, BuiltLevelContainer container)
        {
            if (_doorPrefab == null)
            {
                return null;
            }

            Vector3 pos;
            Quaternion rot;
            if (container?.RoomAnchors != null && container.RoomAnchors.ExitAnchor != null)
            {
                Transform exit = container.RoomAnchors.ExitAnchor;
                pos = exit.position;
                rot = exit.rotation;
            }
            else
            {
                pos = worldOrigin + levelData.DoorPosition.ToVec3().ToUnityVector3();
                pos.y = worldOrigin.y;
                rot = Quaternion.identity;
            }

            GameObject door = Instantiate(_doorPrefab, pos, rot, parent);
            door.name = $"DOOR_{levelData.LevelId}";
            return door;
        }

        private GameObject SpawnClueBoard(LevelDataDto levelData, Transform parent, Vector3 worldOrigin, BuiltLevelContainer container)
        {
            // Stage 3A: Rooms with a HackableComputerView replace wall text ClueBoards with interactive Hologram terminals.
            if (container != null && container.HackableComputer != null)
            {
                return null;
            }

            if (_clueBoardPrefab == null)
            {
                return null;
            }

            Vector3 boardPos;
            Quaternion boardRot;
            if (container?.RoomAnchors != null && container.RoomAnchors.ClueBoardAnchor != null)
            {
                Transform anchor = container.RoomAnchors.ClueBoardAnchor;
                boardPos = anchor.position;
                boardRot = anchor.rotation;
            }
            else
            {
                Vector3 doorPos = levelData.DoorPosition.ToVec3().ToUnityVector3();
                float boardX = Mathf.Max(1.0f, doorPos.x - 1.8f);
                float boardZ = Mathf.Max(1.2f, doorPos.z - 0.35f);
                boardPos = worldOrigin + new Vector3(boardX, ClueBoardHeight, boardZ);
                boardRot = Quaternion.identity;
            }

            GameObject board = Instantiate(_clueBoardPrefab, boardPos, boardRot, parent);
            board.name = $"ClueBoard_{levelData.LevelId}";
            return board;
        }

        private void SpawnShapeHolders(LevelDataDto levelData, Transform parent, Vector3 worldOrigin, BuiltLevelContainer container)
        {
            if (_shapeHolderPrefab == null || levelData.TargetShapes == null)
            {
                return;
            }

            int slotCount = levelData.TargetShapes.Count;
            Transform railAnchor = container?.RoomAnchors != null ? container.RoomAnchors.ShapeRailAnchor : null;

            Vector3 centerPos;
            Vector3 rightAxis;
            Quaternion slotRot;

            if (railAnchor != null)
            {
                centerPos = railAnchor.position;
                rightAxis = railAnchor.right;
                slotRot = railAnchor.rotation;
            }
            else
            {
                Vector3 doorCenter = worldOrigin + levelData.DoorPosition.ToVec3().ToUnityVector3();
                centerPos = new Vector3(
                    doorCenter.x,
                    doorCenter.y + ShapeHolderHeightOffset,
                    doorCenter.z + ShapeHolderFrontOffset);
                rightAxis = Vector3.right;
                slotRot = Quaternion.identity;
            }

            float halfSpan = (slotCount - 1) * ShapeHolderSpacing * 0.5f;
            for (int i = 0; i < slotCount; i++)
            {
                float offset = -halfSpan + i * ShapeHolderSpacing;
                Vector3 slotPos = centerPos + rightAxis * offset;

                GameObject holder = Instantiate(_shapeHolderPrefab, slotPos, slotRot, parent);
                holder.name = $"ShapeHolder_{i}";

                AtmColor color = FindSlotColor(levelData.Atms, i);
                ApplyMaterialToAllRenderers(holder, GetMaterialForColor(color));
                container.ShapeHolderInstances.Add(holder);
            }
        }

        private void SpawnEmergencyBeacon(Transform parent, BuiltLevelContainer container)
        {
            if (_emergencyBeaconPrefab == null || container?.RoomAnchors == null || container.RoomAnchors.EmergencyBeaconAnchor == null)
            {
                return;
            }

            Transform anchor = container.RoomAnchors.EmergencyBeaconAnchor;
            GameObject beaconObj = Instantiate(_emergencyBeaconPrefab, anchor.position, anchor.rotation, parent);
            beaconObj.name = "EmergencyBeacon";
            EmergencyBeaconLight beacon = beaconObj.GetComponent<EmergencyBeaconLight>();
            if (beacon != null)
            {
                container.EmergencyBeacons.Add(beacon);
            }
        }

        private void SpawnAtms(LevelDataDto levelData, Transform parent, Vector3 worldOrigin, BuiltLevelContainer container)
        {
            if (_atmPrefab == null || levelData.Atms == null)
            {
                return;
            }

            foreach (AtmConfigDto atmCfg in levelData.Atms)
            {
                Vector3 pos = worldOrigin + atmCfg.Position.ToVec3().ToUnityVector3();
                Quaternion rot = Quaternion.Euler(0f, atmCfg.RotationY, 0f);

                GameObject atmObj = Instantiate(_atmPrefab, pos, rot, parent);
                atmObj.name = atmCfg.Id;
                container.AtmInstances[atmCfg.Id] = atmObj;
            }
        }

        private void SpawnKeycards(LevelDataDto levelData, Transform parent, Vector3 worldOrigin, BuiltLevelContainer container)
        {
            if (_keycardPrefab == null || levelData.Keycards == null)
            {
                return;
            }

            foreach (KeycardConfigDto keyCfg in levelData.Keycards)
            {
                Vector3 pos = worldOrigin + keyCfg.Position.ToVec3().ToUnityVector3();
                pos.y = worldOrigin.y;

                GameObject cardObj = Instantiate(_keycardPrefab, pos, Quaternion.identity, parent);
                cardObj.name = keyCfg.Id;
                container.KeycardInstances[keyCfg.Id] = cardObj;
            }
        }

        private void SpawnLasers(LevelDataDto levelData, Transform parent, Vector3 worldOrigin, BuiltLevelContainer container)
        {
            if (_laserBeamPrefab == null || levelData.Lasers == null)
            {
                return;
            }

            foreach (LaserConfigDto laserCfg in levelData.Lasers)
            {
                Vector3 pos = worldOrigin + laserCfg.Position.ToVec3().ToUnityVector3();
                pos.y = worldOrigin.y;

                Quaternion rot = laserCfg.Size != null && laserCfg.Size.Z > laserCfg.Size.X
                    ? Quaternion.Euler(0f, 90f, 0f)
                    : Quaternion.identity;

                GameObject laserObj = Instantiate(_laserBeamPrefab, pos, rot, parent);
                laserObj.name = laserCfg.Id;
                FitLaserVisualSpan(laserObj, laserCfg);
                container.LaserInstances[laserCfg.Id] = laserObj;
            }
        }

        private static void FitLaserVisualSpan(GameObject laserObj, LaserConfigDto laserCfg)
        {
            if (laserObj == null || laserCfg == null || laserCfg.Size == null)
            {
                return;
            }

            float desiredSpan = Mathf.Max(laserCfg.Size.X, laserCfg.Size.Z);
            if (desiredSpan <= 0.4f || Mathf.Abs(desiredSpan - 5.4f) < 0.25f)
            {
                return;
            }

            float beamWidth = Mathf.Max(0.4f, desiredSpan - 0.04f);
            float halfPylon = beamWidth * 0.5f;

            Transform pylonL = laserObj.transform.Find("Pylon_L");
            if (pylonL != null)
            {
                Vector3 p = pylonL.localPosition;
                p.x = -halfPylon;
                pylonL.localPosition = p;
            }

            Transform pylonR = laserObj.transform.Find("Pylon_R");
            if (pylonR != null)
            {
                Vector3 p = pylonR.localPosition;
                p.x = halfPylon;
                pylonR.localPosition = p;
            }

            Transform beamVisual = laserObj.transform.Find("BeamVisual");
            if (beamVisual != null)
            {
                foreach (Transform beam in beamVisual)
                {
                    if (beam != null && beam.name.StartsWith("Beam_", StringComparison.OrdinalIgnoreCase))
                    {
                        Vector3 s = beam.localScale;
                        s.x = beamWidth;
                        beam.localScale = s;
                    }
                }
            }
        }

        private void SpawnDrones(LevelDataDto levelData, Transform parent, Vector3 worldOrigin, BuiltLevelContainer container)
        {
            if (_dronePrefab == null || levelData.Drones == null)
            {
                return;
            }

            foreach (DroneConfigDto droneCfg in levelData.Drones)
            {
                Vector3 startLocal = droneCfg.Waypoints != null && droneCfg.Waypoints.Count > 0
                    ? droneCfg.Waypoints[0].ToVec3().ToUnityVector3()
                    : Vector3.zero;
                Vector3 startPos = worldOrigin + startLocal;
                startPos.y = worldOrigin.y;

                GameObject droneObj = Instantiate(_dronePrefab, startPos, Quaternion.identity, parent);
                droneObj.name = droneCfg.Id;
                DroneView droneView = droneObj.GetComponent<DroneView>();
                if (droneView != null)
                {
                    droneView.ConfigureRadar(droneCfg.AlertRadius, droneCfg.CatchRadius, droneCfg.Difficulty);
                }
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
