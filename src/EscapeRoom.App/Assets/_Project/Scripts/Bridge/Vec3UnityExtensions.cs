using EscapeRoom.Core.Entities;
using UnityEngine;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Hàm tiện ích chuyển đổi qua lại giữa Vec3 thuần C# (Core) và Vector3 (Unity).
    /// </summary>
    public static class Vec3UnityExtensions
    {
        public static Vector3 ToUnityVector3(this Vec3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        public static Vec3 ToCoreVec3(this Vector3 value)
        {
            return new Vec3(value.x, value.y, value.z);
        }
    }
}