using System;

namespace EscapeRoom.Core.Entities
{
    /// <summary>
    /// Vector 3 chiều thuần C# dùng trong tầng Core (0% phụ thuộc UnityEngine).
    /// </summary>
    public struct Vec3 : IEquatable<Vec3>
    {
        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public static Vec3 Zero => new Vec3(0f, 0f, 0f);

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float Magnitude => (float)Math.Sqrt(X * X + Y * Y + Z * Z);

        public Vec3 Normalized
        {
            get
            {
                float mag = Magnitude;
                if (mag <= 1e-5f)
                {
                    return Zero;
                }

                return new Vec3(X / mag, Y / mag, Z / mag);
            }
        }

        public static float Distance(Vec3 a, Vec3 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            float dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public static float DistanceXZ(Vec3 a, Vec3 b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float scalar) => new Vec3(a.X * scalar, a.Y * scalar, a.Z * scalar);

        public bool Equals(Vec3 other)
        {
            return Math.Abs(X - other.X) < 1e-4f
                && Math.Abs(Y - other.Y) < 1e-4f
                && Math.Abs(Z - other.Z) < 1e-4f;
        }

        public override bool Equals(object obj) => obj is Vec3 other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + X.GetHashCode();
                hash = hash * 31 + Y.GetHashCode();
                hash = hash * 31 + Z.GetHashCode();
                return hash;
            }
        }

        public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
    }

    /// <summary>
    /// Tọa độ ô lưới nguyên 2D (X, Z) dùng chung cho RoomGrid và thuật toán A*.
    /// </summary>
    public struct GridCoord : IEquatable<GridCoord>
    {
        public int X { get; }
        public int Z { get; }

        public GridCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public bool Equals(GridCoord other) => X == other.X && Z == other.Z;

        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Z;
            }
        }

        public static bool operator ==(GridCoord a, GridCoord b) => a.Equals(b);
        public static bool operator !=(GridCoord a, GridCoord b) => !a.Equals(b);

        public override string ToString() => $"[{X}, {Z}]";
    }
}