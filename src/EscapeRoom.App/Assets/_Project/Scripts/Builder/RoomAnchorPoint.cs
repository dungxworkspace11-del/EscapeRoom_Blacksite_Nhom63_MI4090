using System;
using System.Collections.Generic;
using EscapeRoom.Core.DTOs;
using UnityEngine;

namespace EscapeRoom.App.Builder
{
    [Serializable]
    public class NamedPropSocket
    {
        public string SocketId;
        public Transform Anchor;
    }

    /// <summary>
    /// Điểm neo gắn trên Prefab phòng (Room_01..10) để ghép nối khít hai phòng liền kề trong Airlock Streaming,
    /// đồng thời cung cấp các Socket neo tùy chọn cho ClueBoard, ShapeRail, EmergencyBeacon và Stage 3 Props (Seam #3).
    /// </summary>
    public class RoomAnchorPoint : MonoBehaviour
    {
        [Header("Diem neo noi phong (dat o giua nguong cua)")]
        [SerializeField] private Transform _entryAnchor;
        [SerializeField] private Transform _exitAnchor;

        [Header("Canh cua chan sau lung khi buoc vao phong (BAT BUOC cho LV02..LV10)")]
        [SerializeField] private GameObject _backEntryDoor;

        [Header("Optional Blacksite / Stage 3 Prop Anchors (Null-safe fallback)")]
        [SerializeField] private Transform _clueBoardAnchor;
        [SerializeField] private Transform _shapeRailAnchor;
        [SerializeField] private Transform _emergencyBeaconAnchor;
        [SerializeField] private List<NamedPropSocket> _extraPropSockets = new List<NamedPropSocket>();

        private Vector3 _backDoorClosedLocalPos;
        private bool _hasCachedBackDoorLocalPos;
        private GameObject _instantSealBlocker;

        public Transform EntryAnchor => _entryAnchor;
        public Transform ExitAnchor => _exitAnchor;
        public GameObject BackEntryDoor => _backEntryDoor;
        public Transform ClueBoardAnchor => _clueBoardAnchor;
        public Transform ShapeRailAnchor => _shapeRailAnchor;
        public Transform EmergencyBeaconAnchor => _emergencyBeaconAnchor;
        public IReadOnlyList<NamedPropSocket> ExtraPropSockets => _extraPropSockets;

        private void Awake()
        {
            CacheBackDoorClosedPosition();
        }

        public Transform FindPropSocket(string socketId)
        {
            if (string.IsNullOrWhiteSpace(socketId) || _extraPropSockets == null)
            {
                return null;
            }

            for (int i = 0; i < _extraPropSockets.Count; i++)
            {
                NamedPropSocket socket = _extraPropSockets[i];
                if (socket != null && string.Equals(socket.SocketId, socketId, StringComparison.OrdinalIgnoreCase))
                {
                    return socket.Anchor;
                }
            }

            return null;
        }

        public static Vector3 ComputeNextRoomOrigin(
            BuiltLevelContainer currentContainer,
            LevelDataDto currentDto,
            GameObject nextRoomPrefab,
            LevelDataDto nextDto)
        {
            Vector3 exitWorldPos = currentContainer?.RoomAnchors != null && currentContainer.RoomAnchors.ExitAnchor != null
                ? currentContainer.RoomAnchors.ExitAnchor.position
                : (currentContainer != null ? currentContainer.WorldOrigin : Vector3.zero)
                  + new Vector3(currentDto.DoorPosition.X, 0f, currentDto.GridHeight);

            Vector3 nextEntryLocal = Vector3.zero;
            RoomAnchorPoint nextPrefabAnchor = nextRoomPrefab != null
                ? nextRoomPrefab.GetComponent<RoomAnchorPoint>()
                : null;

            if (nextPrefabAnchor != null && nextPrefabAnchor.EntryAnchor != null)
            {
                nextEntryLocal = nextPrefabAnchor.EntryAnchor.localPosition;
            }
            else if (nextDto != null)
            {
                nextEntryLocal = new Vector3(nextDto.PlayerSpawn.X, 0f, 0f);
            }

            return exitWorldPos - nextEntryLocal;
        }

        public void SetBackEntryDoorActive(bool isActive, bool animate = false)
        {
            if (_backEntryDoor == null)
            {
                return;
            }

            CacheBackDoorClosedPosition();

            if (_backEntryDoor.activeSelf != isActive)
            {
                _backEntryDoor.SetActive(isActive);
            }

            if (isActive)
            {
                Collider[] colliders = _backEntryDoor.GetComponentsInChildren<Collider>(includeInactive: true);
                if (colliders == null || colliders.Length == 0)
                {
                    BoxCollider autoCol = _backEntryDoor.AddComponent<BoxCollider>();
                    autoCol.center = new Vector3(0f, 1.5f, 0f);
                    autoCol.size = new Vector3(2.4f, 3.0f, 0.35f);
                }
                else
                {
                    foreach (Collider col in colliders)
                    {
                        if (col != null)
                        {
                            col.enabled = true;
                        }
                    }
                }

                // Instant blocking collider at closed threshold prevents backward fall into void during 0.35s animation.
                EnsureInstantSealBlockerActive(true);

                LeanTween.cancel(_backEntryDoor);
                if (animate)
                {
                    _backEntryDoor.transform.localPosition = _backDoorClosedLocalPos + new Vector3(0f, 2.6f, 0f);
                    LeanTween.moveLocal(_backEntryDoor, _backDoorClosedLocalPos, 0.35f).setEaseOutCubic();
                }
                else
                {
                    _backEntryDoor.transform.localPosition = _backDoorClosedLocalPos;
                }
            }
            else
            {
                EnsureInstantSealBlockerActive(false);
            }
        }

        private void EnsureInstantSealBlockerActive(bool isActive)
        {
            if (_instantSealBlocker == null)
            {
                if (!isActive)
                {
                    return;
                }

                Transform parent = _backEntryDoor != null && _backEntryDoor.transform.parent != null
                    ? _backEntryDoor.transform.parent
                    : transform;

                GameObject blocker = new GameObject("__BackEntrySealCollider");
                blocker.layer = 0;
                blocker.transform.SetParent(parent, false);
                blocker.transform.localPosition = _backDoorClosedLocalPos;
                blocker.transform.localRotation = _backEntryDoor != null ? _backEntryDoor.transform.localRotation : Quaternion.identity;

                BoxCollider box = blocker.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.5f, 0f);
                box.size = new Vector3(2.4f, 3.2f, 0.35f);
                _instantSealBlocker = blocker;
            }

            if (_instantSealBlocker.activeSelf != isActive)
            {
                _instantSealBlocker.SetActive(isActive);
            }
        }

        private void CacheBackDoorClosedPosition()
        {
            if (!_hasCachedBackDoorLocalPos && _backEntryDoor != null)
            {
                _backDoorClosedLocalPos = _backEntryDoor.transform.localPosition;
                _hasCachedBackDoorLocalPos = true;
            }
        }
    }
}
