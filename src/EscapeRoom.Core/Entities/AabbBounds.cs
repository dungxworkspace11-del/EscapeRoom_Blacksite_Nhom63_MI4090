using System;

namespace EscapeRoom.Core.Entities
{
    /// <summary>
    /// Hộp giới hạn căn trục (Axis-Aligned Bounding Box) thuần C# cho thuật toán va chạm AABB.
    /// </summary>
    public struct AabbBounds
    {
        public Vec3 Center { get; }
        public Vec3 Size { get; }

        public Vec3 HalfExtents => new Vec3(Size.X * 0.5f, Size.Y * 0.5f, Size.Z * 0.5f);
        public Vec3 Min => new Vec3(Center.X - Size.X * 0.5f, Center.Y - Size.Y * 0.5f, Center.Z - Size.Z * 0.5f);
        public Vec3 Max => new Vec3(Center.X + Size.X * 0.5f, Center.Y + Size.Y * 0.5f, Center.Z + Size.Z * 0.5f);

        public AabbBounds(Vec3 center, Vec3 size)
        {
            if (size.X < 0f || size.Y < 0f || size.Z < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "Kích thước AABB không được âm.");
            }

            Center = center;
            Size = size;
        }

        /// <summary>
        /// Kiểm tra một điểm có nằm trong hộp AABB hay không.
        /// </summary>
        public bool Contains(Vec3 point)
        {
            Vec3 min = Min;
            Vec3 max = Max;
            return point.X >= min.X && point.X <= max.X
                && point.Y >= min.Y && point.Y <= max.Y
                && point.Z >= min.Z && point.Z <= max.Z;
        }

        /// <summary>
        /// Kiểm tra hai hộp AABB có giao nhau hay không.
        /// </summary>
        public bool Intersects(AabbBounds other)
        {
            Vec3 minA = Min;
            Vec3 maxA = Max;
            Vec3 minB = other.Min;
            Vec3 maxB = other.Max;

            return minA.X <= maxB.X && maxA.X >= minB.X
                && minA.Y <= maxB.Y && maxA.Y >= minB.Y
                && minA.Z <= maxB.Z && maxA.Z >= minB.Z;
        }
    }
}