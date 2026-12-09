using System;

namespace Shuihu.Anim
{
    /// <summary>
    /// 2D vector in the fighter's local frame: meters, X forward (toward the facing direction), Y up,
    /// origin at the fighter's feet. Engine-free so the pose math is testable outside Unity.
    /// </summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public static readonly Vec2 Zero = new Vec2(0f, 0f);

        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length => MathF.Sqrt(X * X + Y * Y);
        public bool IsFinite => float.IsFinite(X) && float.IsFinite(Y);

        public Vec2 Normalized
        {
            get
            {
                float len = Length;
                return len > 1e-6f ? new Vec2(X / len, Y / len) : new Vec2(0f, -1f);
            }
        }

        /// <summary>
        /// Unit direction for an angle measured from straight down, in degrees, counter-clockwise
        /// (0 = down, 90 = forward, 180 = up, -90 = backward). Limbs use this convention.
        /// </summary>
        public static Vec2 FromDown(float degrees)
        {
            float r = degrees * Deg2Rad;
            return new Vec2(MathF.Sin(r), -MathF.Cos(r));
        }

        /// <summary>Inverse of <see cref="FromDown"/>.</summary>
        public float AngleFromDown => MathF.Atan2(X, -Y) * Rad2Deg;

        /// <summary>Rotates counter-clockwise around <paramref name="pivot"/>.</summary>
        public Vec2 RotateAround(Vec2 pivot, float degrees)
        {
            float r = degrees * Deg2Rad;
            float c = MathF.Cos(r), s = MathF.Sin(r);
            float dx = X - pivot.X, dy = Y - pivot.Y;
            return new Vec2(pivot.X + dx * c - dy * s, pivot.Y + dx * s + dy * c);
        }

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) => new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);

        public const float Deg2Rad = MathF.PI / 180f;
        public const float Rad2Deg = 180f / MathF.PI;

        public bool Equals(Vec2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is Vec2 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X:F2}, {Y:F2})";
    }
}
