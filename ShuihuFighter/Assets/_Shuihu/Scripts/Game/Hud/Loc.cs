using System.Collections.Generic;
using UnityEngine;

namespace Shuihu.Game.Hud
{
    public enum Lang { Hans, Hant, En }

    /// <summary>
    /// Simplified / Traditional Chinese / English strings. Overseas Chinese players split between
    /// 简体 (SEA, mainland diaspora) and 繁體 (HK/TW/older diaspora), so both are first-class.
    /// Phase 1 uses this table; later move to Unity Localization or CSV without changing callers.
    /// </summary>
    public static class Loc
    {
        private const string PrefKey = "shuihu.lang";

        public static Lang Current { get; private set; } = Lang.Hans;

        // key → { 简体, 繁體, English }
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            ["char.wusong"] = new[] { "武松", "武松", "Wu Song" },
            ["char.linchong"] = new[] { "林冲", "林沖", "Lin Chong" },
            ["char.luzhishen"] = new[] { "鲁智深", "魯智深", "Lu Zhishen" },
            ["title.wusong"] = new[] { "行者", "行者", "The Pilgrim" },
            ["title.linchong"] = new[] { "豹子头", "豹子頭", "The Panther Head" },
            ["title.luzhishen"] = new[] { "花和尚", "花和尚", "Tattooed Monk" },

            ["wusong.5L"] = new[] { "冲拳", "衝拳", "Straight Punch" },
            ["wusong.2L"] = new[] { "低踢", "低踢", "Low Kick" },
            ["wusong.5H"] = new[] { "崩拳", "崩拳", "Crushing Fist" },
            ["wusong.6H"] = new[] { "踢虎眼", "踢虎眼", "Tiger-Eye Kick" },
            ["wusong.5HH"] = new[] { "崩拳·追击", "崩拳·追擊", "Crushing Fist: Follow-up" },
            ["wusong.214L"] = new[] { "玉环步·鸳鸯脚", "玉環步·鴛鴦腳", "Jade Ring Step: Mandarin Duck Kick" },
            ["wusong.214H"] = new[] { "玉环步·鸳鸯脚·重", "玉環步·鴛鴦腳·重", "Jade Ring Step: Mandarin Duck Kick (H)" },
            ["wusong.2H"] = new[] { "扫堂腿", "掃堂腿", "Sweep" },
            ["wusong.jL"] = new[] { "飞脚", "飛腳", "Flying Kick" },
            ["wusong.jH"] = new[] { "鹰击", "鷹擊", "Eagle Strike" },
            ["wusong.236L"] = new[] { "醉步冲拳", "醉步衝拳", "Drunken Lunge" },
            ["wusong.236H"] = new[] { "醉步冲拳·重", "醉步衝拳·重", "Drunken Lunge (H)" },
            ["wusong.623L"] = new[] { "伏虎冲天拳", "伏虎衝天拳", "Tiger-Taming Uppercut" },
            ["wusong.623H"] = new[] { "伏虎冲天拳·重", "伏虎衝天拳·重", "Tiger-Taming Uppercut (H)" },
            ["wusong.super"] = new[] { "景阳冈打虎", "景陽岡打虎", "Slaying the Tiger at Jingyang Ridge" },

            ["linchong.5L"] = new[] { "点枪", "點槍", "Spear Jab" },
            ["linchong.2L"] = new[] { "扫臁枪", "掃臁槍", "Shin Sweep" },
            ["linchong.5H"] = new[] { "中平枪", "中平槍", "Level Thrust" },
            ["linchong.6H"] = new[] { "劈山枪", "劈山槍", "Mountain-Splitting Spear" },
            ["linchong.5HH"] = new[] { "挑枪", "挑槍", "Rising Flick" },
            ["linchong.2H"] = new[] { "拨草寻蛇", "撥草尋蛇", "Parting Grass to Find the Snake" },
            ["linchong.jL"] = new[] { "飞枪点", "飛槍點", "Flying Jab" },
            ["linchong.jH"] = new[] { "雪夜劈枪", "雪夜劈槍", "Snowy Night Chop" },
            ["linchong.236L"] = new[] { "丈八蛇矛·突", "丈八蛇矛·突", "Serpent Spear Lunge" },
            ["linchong.236H"] = new[] { "丈八蛇矛·突·重", "丈八蛇矛·突·重", "Serpent Spear Lunge (H)" },
            ["linchong.623L"] = new[] { "蛇矛挑天", "蛇矛挑天", "Serpent Rising" },
            ["linchong.623H"] = new[] { "蛇矛挑天·重", "蛇矛挑天·重", "Serpent Rising (H)" },
            ["linchong.214L"] = new[] { "回马枪", "回馬槍", "Turning-Horse Spear" },
            ["linchong.214H"] = new[] { "回马枪·重", "回馬槍·重", "Turning-Horse Spear (H)" },
            ["linchong.super"] = new[] { "风雪山神庙", "風雪山神廟", "Blizzard at the Mountain Temple" },

            ["luzhishen.5L"] = new[] { "杖尖点", "杖尖點", "Staff Jab" },
            ["luzhishen.2L"] = new[] { "铲地杖", "鏟地杖", "Low Staff" },
            ["luzhishen.5H"] = new[] { "横扫禅杖", "橫掃禪杖", "Sweeping Staff" },
            ["luzhishen.6H"] = new[] { "禅杖劈山", "禪杖劈山", "Mountain-Splitting Staff" },
            ["luzhishen.5HH"] = new[] { "回身扫杖", "回身掃杖", "Turning Sweep" },
            ["luzhishen.2H"] = new[] { "倒地扫", "倒地掃", "Ground Sweep" },
            ["luzhishen.jL"] = new[] { "飞踹", "飛踹", "Flying Stomp" },
            ["luzhishen.jH"] = new[] { "泰山压顶", "泰山壓頂", "Mountain Crush" },
            ["luzhishen.214L"] = new[] { "倒拔垂杨柳", "倒拔垂楊柳", "Willow Uprooting" },
            ["luzhishen.214H"] = new[] { "倒拔垂杨柳·重", "倒拔垂楊柳·重", "Willow Uprooting (H)" },
            ["luzhishen.236L"] = new[] { "旋风禅杖", "旋風禪杖", "Whirlwind Staff" },
            ["luzhishen.236H"] = new[] { "旋风禅杖·重", "旋風禪杖·重", "Whirlwind Staff (H)" },
            ["luzhishen.super"] = new[] { "醉打山门", "醉打山門", "Drunken Gate Smash" },

            ["hud.round"] = new[] { "第 {0} 回合", "第 {0} 回合", "ROUND {0}" },
            ["hud.final"] = new[] { "决胜回合", "決勝回合", "FINAL ROUND" },
            ["hud.fight"] = new[] { "开打！", "開打！", "FIGHT!" },
            ["hud.ko"] = new[] { "K.O.", "K.O.", "K.O." },
            ["hud.timeover"] = new[] { "时间到", "時間到", "TIME" },
            ["hud.wins"] = new[] { "{0} 胜", "{0} 勝", "{0} WINS" },
            ["hud.draw"] = new[] { "平局", "平局", "DRAW" },
            ["hud.combo"] = new[] { "{0} 连击", "{0} 連擊", "{0} HITS" },
            ["hud.counter"] = new[] { "反击！", "反擊！", "COUNTER!" },
            ["hud.damage"] = new[] { "伤害 {0}", "傷害 {0}", "{0} DMG" },
            ["hud.meter"] = new[] { "怒", "怒", "RAGE" },
            ["hud.training"] = new[] { "训练模式", "訓練模式", "TRAINING" },
            ["hud.versus"] = new[] { "对战电脑", "對戰電腦", "VS CPU" },
            ["hud.frameadv"] = new[] { "帧差 {0}", "幀差 {0}", "Frame adv {0}" },
            ["hud.onhit"] = new[] { "命中", "命中", "on hit" },
            ["hud.onblock"] = new[] { "被防", "被防", "on block" },
            ["hud.dummy"] = new[] { "木人：{0}", "木人：{0}", "Dummy: {0}" },
            ["dummy.Idle"] = new[] { "站立", "站立", "Stand" },
            ["dummy.Crouch"] = new[] { "蹲下", "蹲下", "Crouch" },
            ["dummy.BlockAll"] = new[] { "全防", "全防", "Block all" },
            ["dummy.Jump"] = new[] { "跳跃", "跳躍", "Jump" },
            ["dummy.Fighter"] = new[] { "电脑", "電腦", "CPU" },
            ["hud.paused"] = new[] { "暂停", "暫停", "PAUSED" },
            ["hud.resume"] = new[] { "继续", "繼續", "Resume" },
            ["hud.restart"] = new[] { "重开", "重開", "Restart" },
            ["hud.switchmode"] = new[] { "切换模式", "切換模式", "Switch mode" },
            ["hud.swap"] = new[] { "交换角色", "交換角色", "Swap fighters" },
            ["hud.hitboxes"] = new[] { "判定框", "判定框", "Hitboxes" },
            ["hud.cycledummy"] = new[] { "木人模式", "木人模式", "Dummy mode" },
            ["hud.language"] = new[] { "语言：简", "語言：繁", "Language: EN" },
            ["hud.help"] = new[]
            {
                "WASD 移动  J 轻  K 重  L 绝  I 怒(超必杀)  |  F5 出招表  T 连段挑战  F1 判定框  F2 木人  Tab 模式  C 换人  R 重开  F4 语言",
                "WASD 移動  J 輕  K 重  L 絕  I 怒(超必殺)  |  F5 出招表  T 連段挑戰  F1 判定框  F2 木人  Tab 模式  C 換人  R 重開  F4 語言",
                "WASD move  J light  K heavy  L special  I super  |  F5 moves  T trials  F1 boxes  F2 dummy  Tab mode  C swap  R restart  F4 lang",
            },
            ["hud.movelist"] = new[] { "出招表", "出招表", "Command list" },
            ["hud.movelist.close"] = new[] { "F5 关闭", "F5 關閉", "F5 to close" },
            ["hud.trials"] = new[] { "连段挑战", "連段挑戰", "Combo trials" },
            ["hud.trial"] = new[] { "连段挑战 {0}", "連段挑戰 {0}", "Combo trial {0}" },
            ["hud.trial.done"] = new[] { "完成！按 T 下一个", "完成！按 T 下一個", "Clear! Press T for the next" },
            ["hud.trial.hint"] = new[] { "T 下一个 / 关闭", "T 下一個 / 關閉", "T next / close" },
            ["hud.movegroup.0"] = new[] { "普通技", "普通技", "Normals" },
            ["hud.movegroup.1"] = new[] { "特殊技", "特殊技", "Command normals" },
            ["hud.movegroup.2"] = new[] { "追加技", "追加技", "Follow-ups" },
            ["hud.movegroup.3"] = new[] { "必杀技", "必殺技", "Specials" },
            ["hud.movegroup.4"] = new[] { "超必杀技", "超必殺技", "Supers" },
            ["hud.system"] = new[] { "冲刺 →→　后撤 ←←", "衝刺 →→　後撤 ←←", "Dash →→   Back dash ←←" },
            ["notation.after"] = new[] { "{0}命中后", "{0}命中後", "after {0}:" },
            ["notation.air"] = new[] { "空中", "空中", "Air" },
            ["touch.light"] = new[] { "轻", "輕", "L" },
            ["touch.heavy"] = new[] { "重", "重", "H" },
            ["touch.special"] = new[] { "绝", "絕", "S" },
            ["touch.super"] = new[] { "怒", "怒", "SP" },
        };

        public static void Init()
        {
            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            Current = saved >= 0 && saved <= (int)Lang.En ? (Lang)saved : Detect(Application.systemLanguage);
        }

        public static Lang Detect(SystemLanguage system)
        {
            switch (system)
            {
                case SystemLanguage.ChineseTraditional: return Lang.Hant;
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.Chinese: return Lang.Hans;
                default: return Lang.En;
            }
        }

        public static void Cycle()
        {
            Current = (Lang)(((int)Current + 1) % 3);
            PlayerPrefs.SetInt(PrefKey, (int)Current);
            PlayerPrefs.Save();
        }

        public static string T(string key)
        {
            if (key != null && Table.TryGetValue(key, out var entry)) return entry[(int)Current];
            Debug.LogWarning($"[Loc] Missing key '{key}'");
            return key ?? string.Empty;
        }

        public static string T(string key, object arg) => string.Format(T(key), arg);

        public static bool Has(string key) => key != null && Table.ContainsKey(key);

        public static string CharacterName(string characterId) => T("char." + characterId);
    }
}
