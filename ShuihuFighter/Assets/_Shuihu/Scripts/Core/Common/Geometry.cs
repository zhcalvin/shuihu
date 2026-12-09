using System;

namespace Shuihu.Core
{
    /// <summary>
    /// A box authored relative to a fighter facing right: X is the offset of the box's
    /// near edge from the fighter origin (feet), Y is its bottom. Mirrored when facing left.
    /// </summary>
    public readonly struct BoxSpec
    {
        public readonly int X;
        public readonly int Y;
        public readonly int W;
        public readonly int H;

        public BoxSpec(int x, int y, int w, int h)
        {
            if (w < 0) throw new ArgumentOutOfRangeException(nameof(w), "Box width must be >= 0");
            if (h < 0) throw new ArgumentOutOfRangeException(nameof(h), "Box height must be >= 0");
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        /// <summary>Convenience constructor in centimeters.</summary>
        public static BoxSpec Cm(int x, int y, int w, int h) =>
            new BoxSpec(Units.Cm(x), Units.Cm(y), Units.Cm(w), Units.Cm(h));

        /// <summary>A box centered on the fighter origin.</summary>
        public static BoxSpec CenteredCm(int width, int bottom, int height) =>
            Cm(-width / 2, bottom, width, height);

        public BoxSpec WithWidth(int w) => new BoxSpec(X, Y, w, H);
    }

    /// <summary>An axis-aligned box in world units.</summary>
    public readonly struct Box
    {
        public readonly int Left;
        public readonly int Bottom;
        public readonly int Right;
        public readonly int Top;

        public Box(int left, int bottom, int right, int top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }

        public int CenterX => (Left + Right) / 2;
        public int CenterY => (Bottom + Top) / 2;

        public static Box Place(BoxSpec spec, int originX, int originY, int facing)
        {
            int bottom = originY + spec.Y;
            if (facing >= 0)
            {
                int left = originX + spec.X;
                return new Box(left, bottom, left + spec.W, bottom + spec.H);
            }
            int right = originX - spec.X;
            return new Box(right - spec.W, bottom, right, bottom + spec.H);
        }

        public bool Overlaps(Box other) =>
            Left < other.Right && other.Left < Right && Bottom < other.Top && other.Bottom < Top;

        public Box Intersect(Box other) => new Box(
            Math.Max(Left, other.Left), Math.Max(Bottom, other.Bottom),
            Math.Min(Right, other.Right), Math.Min(Top, other.Top));
    }

    /// <summary>Inclusive frame range.</summary>
    public sealed record FrameRange(int Start, int End)
    {
        public bool Contains(int frame) => frame >= Start && frame <= End;
    }
}
