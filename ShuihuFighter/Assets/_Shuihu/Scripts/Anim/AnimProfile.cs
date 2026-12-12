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
        HighKick,
        StaffChop,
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
                ["wusong.6H"] = new MoveAnim(StrikeStyle.HighKick, Effector.LeadFoot, 0.8f, 0.4f),
                ["wusong.5HH"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.7f, 0.7f),
                ["wusong.214L"] = new MoveAnim(StrikeStyle.HighKick, Effector.LeadFoot),
                ["wusong.214H"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["wusong.2H"] = new MoveAnim(StrikeStyle.Sweep, Effector.LeadFoot),
                ["wusong.jL"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["wusong.jH"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["wusong.236L"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["wusong.236H"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["wusong.623L"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["wusong.623H"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["wusong.super"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
            }),
            // 林冲: 丈八蛇矛, held a little behind the middle so the blade reaches far.
            [CharacterIds.LinChong] = new AnimProfile(CharacterIds.LinChong, 1.04f,
                new SkeletonDims { WeaponLength = 2.2f, WeaponGrip = 0.5f }.Scaled(1.04f),
                new Dictionary<string, MoveAnim>
                {
                    ["linchong.5L"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.92f),
                    ["linchong.2L"] = new MoveAnim(StrikeStyle.StaffLow, Effector.WeaponTip, 0.92f),
                    ["linchong.5H"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.95f),
                    ["linchong.6H"] = new MoveAnim(StrikeStyle.StaffChop, Effector.WeaponTip, 0.9f, 0.45f),
                    ["linchong.5HH"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.9f, 0.7f),
                    ["linchong.2H"] = new MoveAnim(StrikeStyle.StaffLow, Effector.WeaponTip, 0.92f),
                    ["linchong.jL"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.9f, 0.4f),
                    ["linchong.jH"] = new MoveAnim(StrikeStyle.StaffSlam, Effector.WeaponTip, 0.9f, 0.4f),
                    ["linchong.236L"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.95f),
                    ["linchong.236H"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.95f),
                    ["linchong.623L"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.7f, 0.9f),
                    ["linchong.623H"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.7f, 0.9f),
                    ["linchong.214L"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.95f),
                    ["linchong.214H"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.95f),
                    ["linchong.super"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.95f),
                }),
            // 李逵: two short broad axes swung like heavy fists; the rigged view adds the axe props.
            [CharacterIds.LiKui] = new AnimProfile(CharacterIds.LiKui, 1.05f, new SkeletonDims().Scaled(1.05f), new Dictionary<string, MoveAnim>
            {
                ["likui.5L"] = new MoveAnim(StrikeStyle.Jab, Effector.LeadHand),
                ["likui.2L"] = new MoveAnim(StrikeStyle.LowKick, Effector.LeadFoot),
                ["likui.5H"] = new MoveAnim(StrikeStyle.Straight, Effector.RearHand),
                ["likui.6H"] = new MoveAnim(StrikeStyle.HighKick, Effector.LeadFoot, 0.8f, 0.4f),
                ["likui.5HH"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.7f, 0.7f),
                ["likui.2H"] = new MoveAnim(StrikeStyle.Sweep, Effector.LeadFoot),
                ["likui.jL"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["likui.jH"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["likui.236L"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["likui.236H"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["likui.623L"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["likui.623H"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["likui.214L"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["likui.214H"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["likui.super"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
            }),
            // 扈三娘: a saber in each fist, cut like fast strikes; the rigged view adds the saber props.
            [CharacterIds.HuSanniang] = new AnimProfile(CharacterIds.HuSanniang, 0.94f, new SkeletonDims().Scaled(0.94f), new Dictionary<string, MoveAnim>
            {
                ["husanniang.5L"] = new MoveAnim(StrikeStyle.Jab, Effector.LeadHand),
                ["husanniang.2L"] = new MoveAnim(StrikeStyle.LowKick, Effector.LeadFoot),
                ["husanniang.5H"] = new MoveAnim(StrikeStyle.Straight, Effector.RearHand),
                ["husanniang.6H"] = new MoveAnim(StrikeStyle.HighKick, Effector.LeadFoot, 0.8f, 0.4f),
                ["husanniang.5HH"] = new MoveAnim(StrikeStyle.Straight, Effector.RearHand),
                ["husanniang.2H"] = new MoveAnim(StrikeStyle.Sweep, Effector.LeadFoot),
                ["husanniang.jL"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["husanniang.jH"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["husanniang.236L"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["husanniang.236H"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
                ["husanniang.623L"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["husanniang.623H"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.85f),
                ["husanniang.214L"] = new MoveAnim(StrikeStyle.Grab, Effector.LeadHand),
                ["husanniang.214H"] = new MoveAnim(StrikeStyle.Grab, Effector.LeadHand),
                ["husanniang.super"] = new MoveAnim(StrikeStyle.Rush, Effector.LeadHand),
            }),
            // 燕青: bare-handed 相扑; the crossbow is aimed with the lead arm, the throws use both hands.
            [CharacterIds.YanQing] = new AnimProfile(CharacterIds.YanQing, 1.01f, new SkeletonDims().Scaled(1.01f), new Dictionary<string, MoveAnim>
            {
                ["yanqing.5L"] = new MoveAnim(StrikeStyle.Jab, Effector.LeadHand),
                ["yanqing.2L"] = new MoveAnim(StrikeStyle.LowKick, Effector.LeadFoot),
                ["yanqing.5H"] = new MoveAnim(StrikeStyle.Straight, Effector.RearHand),
                ["yanqing.6H"] = new MoveAnim(StrikeStyle.HighKick, Effector.LeadFoot, 0.8f, 0.4f),
                ["yanqing.5HH"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.7f, 0.7f),
                ["yanqing.2H"] = new MoveAnim(StrikeStyle.Sweep, Effector.LeadFoot),
                ["yanqing.jL"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["yanqing.jH"] = new MoveAnim(StrikeStyle.AirKick, Effector.LeadFoot),
                ["yanqing.236L"] = new MoveAnim(StrikeStyle.Jab, Effector.LeadHand),
                ["yanqing.236H"] = new MoveAnim(StrikeStyle.Jab, Effector.LeadHand),
                ["yanqing.214L"] = new MoveAnim(StrikeStyle.Grab, Effector.BothHands, 0.75f, 0.65f),
                ["yanqing.214H"] = new MoveAnim(StrikeStyle.Grab, Effector.BothHands, 0.75f, 0.65f),
                ["yanqing.623L"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.5f),
                ["yanqing.623H"] = new MoveAnim(StrikeStyle.Uppercut, Effector.LeadHand, 0.6f, 0.5f),
                ["yanqing.super"] = new MoveAnim(StrikeStyle.Grab, Effector.BothHands, 0.75f, 0.65f),
            }),
            [CharacterIds.LuZhishen] = new AnimProfile(CharacterIds.LuZhishen, 1.08f,
                new SkeletonDims { WeaponLength = 1.9f, WeaponGrip = 0.58f }.Scaled(1.08f),
                new Dictionary<string, MoveAnim>
                {
                    ["luzhishen.5L"] = new MoveAnim(StrikeStyle.StaffPoke, Effector.WeaponTip, 0.92f),
                    ["luzhishen.2L"] = new MoveAnim(StrikeStyle.StaffLow, Effector.WeaponTip, 0.92f),
                    ["luzhishen.5H"] = new MoveAnim(StrikeStyle.StaffSwing, Effector.WeaponTip, 0.92f),
                    ["luzhishen.6H"] = new MoveAnim(StrikeStyle.StaffChop, Effector.WeaponTip, 0.9f, 0.45f),
                    ["luzhishen.5HH"] = new MoveAnim(StrikeStyle.StaffLow, Effector.WeaponTip, 0.92f),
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
