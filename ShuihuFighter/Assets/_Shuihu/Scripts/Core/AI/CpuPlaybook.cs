using System;
using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Core.AI
{
    /// <summary>Per-character scripted options, written in InputPlan notation.</summary>
    public sealed record CpuPlaybook(
        int PokeRangeCm,
        IReadOnlyList<string> CloseRange,
        string LongPoke,
        string AntiAir,
        string Super,
        string JumpIn,
        string CloseGrab = null,
        int GrabRangeCm = 0,
        string FarShot = null,
        int AntiAirReachCm = 0)
    {
        private static readonly CpuPlaybook WuSong = new CpuPlaybook(
            PokeRangeCm: 95,
            CloseRange: new[]
            {
                "5L 5*3 2 3 6L",            // 冲拳 → 醉步冲拳
                "2L 5*4 2L 5*4 2 3 6L",     // 低踢 ×2 → 醉步冲拳
                "5H 5*7 2 3 6H",            // 崩拳 → 醉步冲拳(重)
                "2H",                       // 扫堂腿
                "5L 5*4 5L",
            },
            LongPoke: "2 3 6L",             // 醉步冲拳 closes the gap; Wu's 5H is too short to poke
            AntiAir: "6 2 3L",
            Super: "2 3 6 2 3 6H",
            JumpIn: "9 5*24 5H");

        private static readonly CpuPlaybook LuZhishen = new CpuPlaybook(
            PokeRangeCm: 130,
            CloseRange: new[]
            {
                "5L 5*5 2 3 6L",            // 杖尖点 → 旋风禅杖
                "2L 5*6 2 3 6L",
                "5H 5*12 2 3 6H",
                "2H",
            },
            LongPoke: "5H",
            AntiAir: "5H",
            Super: "4 1 2 3 6H",
            JumpIn: "9 5*24 5H",
            CloseGrab: "2 1 4L",            // 倒拔垂杨柳
            GrabRangeCm: 75);

        private static readonly CpuPlaybook LinChong = new CpuPlaybook(
            PokeRangeCm: 150,
            CloseRange: new[]
            {
                "5L 5*4 2 3 6L",            // 点枪 → 蛇矛突
                "2L 5*5 2 3 6L",            // 扫臁枪 → 蛇矛突
                "5H 5*10 2 3 6H",           // 中平枪 → 蛇矛突(重)
                "2H",                       // 拨草寻蛇
                "2 1 4L",                   // 回马枪
            },
            LongPoke: "5H",                 // 中平枪: the longest normal in the game
            AntiAir: "6 2 3L",              // 蛇矛挑天
            Super: "2 1 4 2 1 4H",
            JumpIn: "9 5*24 5H");

        private static readonly CpuPlaybook LiKui = new CpuPlaybook(
            PokeRangeCm: 95,
            CloseRange: new[]
            {
                "5L 5*4 2 3 6L",            // 斧柄捣 → 黑旋风
                "2L 5*5 2 3 6L",            // 砍脚 → 黑旋风
                "5H 5*10 2 3 6H",           // 双斧劈 → 黑旋风(重)
                "2H",                       // 扫斧
                "2 1 4L",                   // 莽撞冲
            },
            LongPoke: "2 1 4L",             // the charging tackle closes the gap
            AntiAir: "6 2 3L",              // 劈天斧
            Super: "2 3 6 2 3 6H",
            JumpIn: "9 5*24 5H");

        private static readonly CpuPlaybook HuSanniang = new CpuPlaybook(
            PokeRangeCm: 90,
            CloseRange: new[]
            {
                "5L 5*3 2 3 6L",            // 快刀 → 日月连环
                "2L 5*4 2 3 6L",            // 削足刀 → 日月连环
                "5H 5*15 2 3 6H",           // 日月交剪 → 日月连环(重)
                "2H",                       // 扫堂刀
                "5H 5*12 5H",               // 日月交剪 → 回身斩
            },
            LongPoke: "2 1 4L",             // 红锦套索 from mid-screen
            AntiAir: "6 2 3L",              // 鹞子翻身
            Super: "2 1 4 2 1 4H",
            JumpIn: "9 5*20 5H");

        private static readonly CpuPlaybook YanQing = new CpuPlaybook(
            PokeRangeCm: 95,
            CloseRange: new[]
            {
                "5H 5*12 2 3 6H",           // 穿心拳 → 川弩 point blank
                "2L 5*5 5H 5*12 2 3 6H",    // 勾脚 → 穿心拳 → 川弩
                "5L 5*4 5H 5*12 5H",        // 快掌 → 穿心拳 → 托天掌
                "5L 5*4 5L 5*4 2H",         // 快掌 ×2 → 扫堂腿
                "2H",
            },
            LongPoke: "2 1 4H",             // 鹁鸽旋 darts in from mid-screen
            AntiAir: "6 2 3L",              // 倒栽葱
            Super: "6 3 2 1 4H",               // 智扑擎天柱
            JumpIn: "9 5*22 5H",
            CloseGrab: "2 1 4L",
            GrabRangeCm: 80,
            FarShot: "2 3 6L",              // 川弩 from across the screen
            AntiAirReachCm: 80);            // 倒栽葱 is a catch: wait until the jumper is close

        public static CpuPlaybook For(string characterId)
        {
            switch (characterId)
            {
                case CharacterIds.WuSong: return WuSong;
                case CharacterIds.LuZhishen: return LuZhishen;
                case CharacterIds.LinChong: return LinChong;
                case CharacterIds.LiKui: return LiKui;
                case CharacterIds.HuSanniang: return HuSanniang;
                case CharacterIds.YanQing: return YanQing;
                default: throw new ArgumentException($"No CPU playbook for '{characterId}'", nameof(characterId));
            }
        }
    }
}
