using System;
using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Anim
{
    /// <summary>Body mechanics of a strike: picks the wind-up and strike key poses.</summary>
    public enum StrikeStyle
    {
        Jab,
        Straight,
        Rush,
        Uppercut,
        LowKick,
        Sweep,
        AirKick,
        StaffPoke,
        StaffLow,
        StaffSwing,
        StaffSlam,
        Grab,
    }

    /// <summary>
    /// How one move is animated. <see cref="U"/>/<see cref="V"/> pick the point inside each hitbox the
    /// effector reaches for (0..1 across width/height, measured from the fighter's front-bottom).
    /// </summary>
    public sealed record MoveAnim(StrikeStyle Style, Effector Effector, float U = 0.8f, float V = 0.5f);

    public sealed record AnimProfile(string CharacterId, float Scale, SkeletonDims Dims, IReadOnlyDictionary<string, MoveAnim> Moves);

    /// <summary>Per-character presentation data. Every move in the registry must have an entry (tested).</summary>
    public static class AnimProfiles
    {
        private static readonly Dictionary<string, AnimProfile> ById = new Dictionary<string, AnimProfile>
        {
            [CharacterIds.WuSong] = new AnimProfile(CharacterIds.WuSong, 1f, new SkeletonDims(), new Dictionary<string, MoveAnim>
            {
                ["wusong.5L"] = new MoveAnim(StrikeStyle.Jab, Effector.LeadHand),
                ["wusong.2L"] = new MoveAnim(StrikeStyle.LowKick, Effector.LeadFoot),
                ["wusong.5H"] = new MoveAnim(StrikeStyle.Straight, Effector.RearHand),
                ["wusong.2H"] = new MoveAnim(StrikeStyle.Sweep, Effector.LeadFoot),
                ["wusong.jL"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["wusong.jH"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["wusong.236L"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["wusong.236H"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["wusong.623L"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["wusong.623H"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["wusong.super"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
            }),
            [CharacterIds.LuZhishen] = new AnimProfile(CharacterIds.LuZhishen, 1.08f,
                new SkeletonDims { WeaponLength = 1.9f, WeaponGrip = 0.58f }.Scaled(1.08f),
                new Dictionary<string, MoveAnim>
                {
                    ["luzhishen.5L"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.92f),
                    ["luzhishen.2L"] = new MoveAnim(StrikeStyle.StaffLow, Effector.WeaponTip, 0.92f),
                    ["luzhishen.5H"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.92f),
                    ["luzhishen.2H"] = new MoveAnim(StrikeStyle.StaffLow, Effector.WeaponTip, 0.92f),
                    ["luzhishen.jL"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                    ["luzhishen.jH"] = new MoveAnim(StrikeStyle.StaffSlam, Effector.WeaponTip, 0.9f, 0.4f),
                    ["luzhishen.214L"] = new MoveAnim(StrikeStyle.Grab, Effector.BothHands, 0.75f, 0.65f),
                    ["luzhishen.214H"] = new MoveAnim(StrikeStyle.Grab, Effector.BothHands, 0.75f, 0.65f),
                    ["luzhishen.236L"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.92f),
                    ["luzhishen.236H"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.92f),
                    ["luzhishen.super"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.92f),
                }),
        };

        public static AnimProfile For(string characterId)
        {
            if (characterId != null && ById.TryGetValue(characterId, out var profile)) return profile;
            throw new ArgumentException($"No animation profile for '{characterId}'", nameof(characterId));
        }
    }
}
