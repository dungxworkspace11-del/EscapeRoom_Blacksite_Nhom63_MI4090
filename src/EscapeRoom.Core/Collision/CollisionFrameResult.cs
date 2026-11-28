using System;
using System.Collections.Generic;

namespace EscapeRoom.Core.Collision
{
    /// <summary>
    /// Kết quả phát hiện va chạm thuần C# trong một bước FixedUpdate(dt).
    /// </summary>
    public class CollisionFrameResult
    {
        public string ActiveAtmId { get; }
        public IReadOnlyList<string> TouchedKeycardIds { get; }
        public IReadOnlyList<string> HitLaserIds { get; }
        public bool EnteredUnlockedDoor { get; }

        public bool HasActiveAtm => !string.IsNullOrEmpty(ActiveAtmId);

        public CollisionFrameResult(
            string activeAtmId,
            IReadOnlyList<string> touchedKeycardIds,
            IReadOnlyList<string> hitLaserIds,
            bool enteredUnlockedDoor)
        {
            ActiveAtmId = activeAtmId ?? string.Empty;
            TouchedKeycardIds = touchedKeycardIds ?? Array.Empty<string>();
            HitLaserIds = hitLaserIds ?? Array.Empty<string>();
            EnteredUnlockedDoor = enteredUnlockedDoor;
        }
    }
}