using System;

namespace Shuihu.Anim
{
    /// <summary>Analytic two-bone IK in the fighting plane (arms and legs).</summary>
    public static class TwoBoneIk
    {
        /// <summary>
        /// Returns the upper bone's absolute angle and the lower bone's angle relative to it (both
        /// from-down degrees, see <see cref="Vec2.FromDown"/>). <paramref name="bend"/> = +1 puts the
        /// middle joint on the forward side (knees), -1 on the lower/back side (elbows). Out-of-reach
        /// targets get a straight limb pointing at them.
        /// </summary>
        public static (float Upper, float LowerRelative) Solve(Vec2 root, Vec2 target, float upperLength, float lowerLength, int bend)
        {
            if (upperLength <= 0f) throw new ArgumentOutOfRangeException(nameof(upperLength), "Bone length must be > 0");
            if (lowerLength <= 0f) throw new ArgumentOutOfRangeException(nameof(lowerLength), "Bone length must be > 0");

            var toTarget = target - root;
            float baseAngle = toTarget.AngleFromDown;
            float reach = upperLength + lowerLength;
            float minReach = MathF.Abs(upperLength - lowerLength) + 1e-4f;
            float d = Math.Clamp(toTarget.Length, minReach, reach);
            if (d >= reach - 1e-5f) return (baseAngle, 0f);

            float cosRoot = (upperLength * upperLength + d * d - lowerLength * lowerLength) / (2f * upperLength * d);
            float cosMid = (upperLength * upperLength + lowerLength * lowerLength - d * d) / (2f * upperLength * lowerLength);
            float rootAngle = MathF.Acos(Math.Clamp(cosRoot, -1f, 1f)) * Vec2.Rad2Deg;
            float midInterior = MathF.Acos(Math.Clamp(cosMid, -1f, 1f)) * Vec2.Rad2Deg;
            int sign = bend >= 0 ? 1 : -1;
            return (baseAngle + sign * rootAngle, -sign * (180f - midInterior));
        }
    }
}
