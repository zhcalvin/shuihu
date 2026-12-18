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

            ["char.likui"] = new[] { "李逵", "李逵", "Li Kui" },
            ["title.likui"] = new[] { "黑旋风", "黑旋風", "The Black Whirlwind" },
            ["likui.5L"] = new[] { "斧柄捣", "斧柄搗", "Axe-Handle Jab" },
            ["likui.2L"] = new[] { "砍脚", "砍腳", "Shin Chop" },
            ["likui.5H"] = new[] { "双斧劈", "雙斧劈", "Twin-Axe Chop" },
            ["likui.6H"] = new[] { "开山斧", "開山斧", "Mountain-Splitting Axe" },
            ["likui.5HH"] = new[] { "斧背撩", "斧背撩", "Axe Upswing" },
            ["likui.2H"] = new[] { "扫斧", "掃斧", "Sweeping Axe" },
            ["likui.jL"] = new[] { "飞斧", "飛斧", "Flying Axe" },
            ["likui.jH"] = new[] { "劈天落", "劈天落", "Sky-Splitting Drop" },
            ["likui.236L"] = new[] { "黑旋风", "黑旋風", "Black Whirlwind" },
            ["likui.236H"] = new[] { "黑旋风·重", "黑旋風·重", "Black Whirlwind (H)" },
            ["likui.623L"] = new[] { "劈天斧", "劈天斧", "Sky-Splitting Axe" },
            ["likui.623H"] = new[] { "劈天斧·重", "劈天斧·重", "Sky-Splitting Axe (H)" },
            ["likui.214L"] = new[] { "莽撞冲", "莽撞衝", "Reckless Charge" },
            ["likui.214H"] = new[] { "莽撞冲·重", "莽撞衝·重", "Reckless Charge (H)" },
            ["likui.super"] = new[] { "沂岭杀四虎", "沂嶺殺四虎", "Slaying Four Tigers on Yi Ridge" },
            ["char.husanniang"] = new[] { "扈三娘", "扈三娘", "Hu Sanniang" },
            ["title.husanniang"] = new[] { "一丈青", "一丈青", "Ten Feet of Blue" },
            ["husanniang.5L"] = new[] { "快刀", "快刀", "Swift Cut" },
            ["husanniang.2L"] = new[] { "削足刀", "削足刀", "Ankle Cut" },
            ["husanniang.5H"] = new[] { "日月交剪", "日月交剪", "Sun-and-Moon Scissors" },
            ["husanniang.6H"] = new[] { "燕子穿林", "燕子穿林", "Swallow Through the Woods" },
            ["husanniang.5HH"] = new[] { "回身斩", "回身斬", "Turning Cut" },
            ["husanniang.2H"] = new[] { "扫堂刀", "掃堂刀", "Sweeping Blade" },
            ["husanniang.jL"] = new[] { "飞燕刀", "飛燕刀", "Flying Swallow Blade" },
            ["husanniang.jH"] = new[] { "双刀落", "雙刀落", "Twin Blades Fall" },
            ["husanniang.236L"] = new[] { "日月连环", "日月連環", "Sun-and-Moon Chain" },
            ["husanniang.236H"] = new[] { "日月连环·重", "日月連環·重", "Sun-and-Moon Chain (H)" },
            ["husanniang.623L"] = new[] { "鹞子翻身", "鷂子翻身", "Sparrowhawk Flip" },
            ["husanniang.623H"] = new[] { "鹞子翻身·重", "鷂子翻身·重", "Sparrowhawk Flip (H)" },
            ["husanniang.214L"] = new[] { "红锦套索", "紅錦套索", "Red Silk Lasso" },
            ["husanniang.214H"] = new[] { "红锦套索·远", "紅錦套索·遠", "Red Silk Lasso (Far)" },
            ["husanniang.super"] = new[] { "一丈青·日月双刀舞", "一丈青·日月雙刀舞", "Ten Feet of Blue: Twin Saber Dance" },
            ["char.yanqing"] = new[] { "燕青", "燕青", "Yan Qing" },
            ["title.yanqing"] = new[] { "浪子", "浪子", "The Prodigal" },
            ["yanqing.5L"] = new[] { "快掌", "快掌", "Quick Palm" },
            ["yanqing.2L"] = new[] { "勾脚", "勾腳", "Hooking Kick" },
            ["yanqing.5H"] = new[] { "穿心拳", "穿心拳", "Heart-Piercing Fist" },
            ["yanqing.6H"] = new[] { "飞燕踢", "飛燕踢", "Flying Swallow Kick" },
            ["yanqing.5HH"] = new[] { "托天掌", "托天掌", "Sky-Lifting Palm" },
            ["yanqing.2H"] = new[] { "扫堂腿", "掃堂腿", "Sweeping Leg" },
            ["yanqing.jL"] = new[] { "飞脚", "飛腳", "Flying Kick" },
            ["yanqing.jH"] = new[] { "踏雪腿", "踏雪腿", "Snow-Treading Kick" },
            ["yanqing.236L"] = new[] { "川弩", "川弩", "Sichuan Crossbow" },
            ["yanqing.236H"] = new[] { "川弩·疾", "川弩·疾", "Sichuan Crossbow (Fast)" },
            ["yanqing.623L"] = new[] { "倒栽葱", "倒栽蔥", "Headfirst Plant" },
            ["yanqing.623H"] = new[] { "倒栽葱·重", "倒栽蔥·重", "Headfirst Plant (H)" },
            ["yanqing.214L"] = new[] { "鹁鸽旋", "鵓鴿旋", "Pigeon Spin" },
            ["yanqing.214H"] = new[] { "鹁鸽旋·远", "鵓鴿旋·遠", "Pigeon Spin (Far)" },
            ["yanqing.super"] = new[] { "智扑擎天柱", "智撲擎天柱", "Felling the Sky Pillar" },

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
            ["guide.moves"] = new[] { "出招", "出招", "Moves" },
            ["guide.super"] = new[] { "超必杀", "超必殺", "Super" },
            ["guide.combo"] = new[] { "连段", "連段", "Combo" },
            ["guide.throwsuper"] = new[] { "超必杀是投技：贴身使出，无法防御", "超必殺是投技：貼身使出，無法防禦", "The super is a throw: use it up close, it can't be blocked" },
            ["guide.rules"] = new[] { "怒气满一格可放超必杀\n必杀技命中的瞬间输入超必杀，就能取消接上", "怒氣滿一格可放超必殺\n必殺技命中的瞬間輸入超必殺，就能取消接上", "A super costs one rage bar\nInput it as a special hits to cancel into it" },
            ["hud.superready"] = new[] { "超必杀 {0}（一键：{1}）", "超必殺 {0}（一鍵：{1}）", "SUPER {0}  (one press: {1})" },
            ["hud.combos"] = new[] { "推荐连段", "推薦連段", "Combos" },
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
            ["hud.help.fight"] = new[]
            {
                "WASD 移动  J 轻  K 重  L 绝  I 怒(超必杀)  |  F5 出招表  F1 判定框  Esc 暂停",
                "WASD 移動  J 輕  K 重  L 絕  I 怒(超必殺)  |  F5 出招表  F1 判定框  Esc 暫停",
                "WASD move  J light  K heavy  L special  I super  |  F5 moves  F1 boxes  Esc pause",
            },
            ["hud.shadow"] = new[] { "·影", "·影", " (Shadow)" },
            ["game.title"] = new[] { GameName.App, "街頭水滸", "STREET WATER MARGIN" },
            ["game.title.wechat"] = new[] { GameName.WeChat, "街頭水滸鬥", "STREET WATER MARGIN" },
            ["game.subtitle"] = new[] { "替天行道　以武会友", "替天行道　以武會友", "Heroes of the Marsh" },
            ["menu.versus"] = new[] { "快速对战", "快速對戰", "Quick Battle" },
            ["menu.challenge"] = new[] { "十八碗闯关", "十八碗闖關", "The Eighteen Bowls" },
            ["menu.training"] = new[] { "训练模式", "訓練模式", "Training" },
            ["menu.music.on"] = new[] { "音乐：开", "音樂：開", "Music: On" },
            ["menu.music.off"] = new[] { "音乐：关", "音樂：關", "Music: Off" },
            ["menu.language"] = new[] { "语言：简体中文", "語言：繁體中文", "Language: English" },
            ["menu.quit"] = new[] { "退出游戏", "退出遊戲", "Quit" },
            ["menu.backtomenu"] = new[] { "返回主菜单", "返回主選單", "Main menu" },
            ["menu.hint"] = new[] { "↑↓ 选择　←→ 调整　J / 回车 确定　K / Esc 返回", "↑↓ 選擇　←→ 調整　J / Enter 確定　K / Esc 返回", "↑↓ select   ←→ change   J / Enter confirm   K / Esc back" },
            ["setup.title"] = new[] { "对战设定", "對戰設定", "VERSUS SETUP" },
            ["setup.player"] = new[] { "我方", "我方", "You" },
            ["setup.cpu"] = new[] { "对手", "對手", "Opponent" },
            ["setup.difficulty"] = new[] { "难度", "難度", "Difficulty" },
            ["setup.stage"] = new[] { "场地", "場地", "Stage" },
            ["stage.liangshan"] = new[] { "水泊梁山", "水泊梁山", "Liangshan Marsh" },
            ["stage.jingyang"] = new[] { "景阳冈", "景陽岡", "Jingyang Ridge" },
            ["setup.start"] = new[] { "开战！", "開戰！", "FIGHT!" },
            ["setup.back"] = new[] { "返回", "返回", "Back" },
            ["select.title"] = new[] { "选择好汉", "選擇好漢", "CHOOSE YOUR HERO" },
            ["select.you"] = new[] { "选择我方", "選擇我方", "Choose your fighter" },
            ["select.cpu"] = new[] { "选择对手", "選擇對手", "Choose your opponent" },
            ["select.dummy"] = new[] { "陪练", "陪練", "DUMMY" },
            ["select.dummy.pick"] = new[] { "选择陪练", "選擇陪練", "Choose the training dummy" },
            ["select.ready"] = new[] { "准备开战", "準備開戰", "Ready" },
            ["select.training"] = new[] { "开始训练", "開始訓練", "START TRAINING" },
            ["select.hint"] = new[] { "↑↓←→ 选择　J / 回车 确定　K / Esc 返回", "↑↓←→ 選擇　J / Enter 確定　K / Esc 返回", "Arrows choose   J / Enter confirm   K / Esc back" },
            ["style.wusong"] = new[] { "拳脚刚猛 · 醉步连环", "拳腳剛猛 · 醉步連環", "Hard-hitting fists, drunken steps" },
            ["style.linchong"] = new[] { "丈八蛇矛 · 攻击最远", "丈八蛇矛 · 攻擊最遠", "Serpent spear, the longest reach" },
            ["style.luzhishen"] = new[] { "水磨禅杖 · 倒拔垂杨柳", "水磨禪杖 · 倒拔垂楊柳", "Iron staff and a tree-uprooting grab" },
            ["style.likui"] = new[] { "双板斧 · 力大势沉", "雙板斧 · 力大勢沉", "Twin axes, raw power" },
            ["style.husanniang"] = new[] { "日月双刀 · 红锦套索", "日月雙刀 · 紅錦套索", "Twin sabers and a red silk lasso" },
            ["style.yanqing"] = new[] { "相扑摔投 · 川弩飞箭", "相撲摔投 · 川弩飛箭", "Wrestling throws and a hand crossbow" },
            ["diff.Easy"] = new[] { "简单", "簡單", "Easy" },
            ["diff.Normal"] = new[] { "普通", "普通", "Normal" },
            ["diff.Hard"] = new[] { "困难", "困難", "Hard" },
            ["diff.Master"] = new[] { "宗师", "宗師", "Master" },
            ["diff.desc.Easy"] = new[] { "反应慢，很少防御，只出单招", "反應慢，很少防禦，只出單招", "Slow, rarely blocks, single hits only" },
            ["diff.desc.Normal"] = new[] { "会防御，偶尔连段", "會防禦，偶爾連段", "Blocks sometimes, some combos" },
            ["diff.desc.Hard"] = new[] { "稳定防御和对空，惩罚破绽，会用超必杀", "穩定防禦和對空，懲罰破綻，會用超必殺", "Blocks and anti-airs, punishes mistakes, uses supers" },
            ["diff.desc.Master"] = new[] { "反应极快，几乎不放过任何破绽", "反應極快，幾乎不放過任何破綻", "Lightning reactions, punishes nearly everything" },
            ["result.win"] = new[] { "胜利！", "勝利！", "YOU WIN!" },
            ["result.lose"] = new[] { "败北", "敗北", "DEFEAT" },
            ["result.draw"] = new[] { "平局", "平局", "DRAW" },
            ["result.rematch"] = new[] { "再战一场", "再戰一場", "Rematch" },
            ["result.rounds"] = new[] { "回合 {0} : {1}", "回合 {0} : {1}", "Rounds {0} : {1}" },
            ["ch.lore"] = new[] { "三碗不过冈？武松连饮十八碗，连闯十八关！", "三碗不過岡？武松連飲十八碗，連闖十八關！", "Three bowls and none may cross the ridge? Wu Song drinks eighteen, and fights eighteen." },
            ["ch.rules"] = new[] { "每关一回合　对手越来越强、伤害越来越高　体力带入下一关，休整只能恢复一部分", "每關一回合　對手越來越強、傷害越來越高　體力帶入下一關，休整只能恢復一部分", "One round per bowl. Each foe is smarter and hits harder. Wounds carry over; rest heals only part." },
            ["ch.stage"] = new[] { "第 {0} 碗", "第 {0} 碗", "BOWL {0}" },
            ["ch.opponent"] = new[] { "对手：{0}", "對手：{0}", "Opponent: {0}" },
            ["ch.level"] = new[] { "电脑等级 {0} / 8", "電腦等級 {0} / 8", "CPU level {0} / 8" },
            ["ch.damage"] = new[] { "对手伤害 +{0}%", "對手傷害 +{0}%", "Enemy damage +{0}%" },
            ["ch.health"] = new[] { "武松体力", "武松體力", "Wu Song's health" },
            ["ch.total"] = new[] { "总分 {0}", "總分 {0}", "Total {0}" },
            ["ch.go"] = new[] { "开战", "開戰", "Fight" },
            ["ch.clear"] = new[] { "第 {0} 碗 · 过关！", "第 {0} 碗 · 過關！", "BOWL {0} CLEARED!" },
            ["ch.score.win"] = new[] { "胜利", "勝利", "Victory" },
            ["ch.score.health"] = new[] { "剩余体力", "剩餘體力", "Health left" },
            ["ch.score.time"] = new[] { "剩余时间", "剩餘時間", "Time left" },
            ["ch.score.combo"] = new[] { "最大连击", "最大連擊", "Best combo" },
            ["ch.score.perfect"] = new[] { "无伤", "無傷", "Perfect" },
            ["ch.score.mult"] = new[] { "关卡倍率 ×{0}", "關卡倍率 ×{0}", "Stage bonus ×{0}" },
            ["ch.score.stage"] = new[] { "本关得分", "本關得分", "Stage score" },
            ["ch.recover"] = new[] { "休整恢复：体力 +{0}%", "休整恢復：體力 +{0}%", "Rest: health +{0}%" },
            ["ch.recover.wounded"] = new[] { "伤势过重，只恢复 +{0}% 体力", "傷勢過重，只恢復 +{0}% 體力", "Badly wounded: only +{0}% health" },
            ["ch.recover.full"] = new[] { "无伤过关，体力全满！", "無傷過關，體力全滿！", "Flawless: full health!" },
            ["ch.next"] = new[] { "下一碗", "下一碗", "Next bowl" },
            ["ch.over"] = new[] { "闯关结束", "闖關結束", "CHALLENGE OVER" },
            ["ch.cleared"] = new[] { "十八碗全部饮尽！打虎英雄！", "十八碗全部飲盡！打虎英雄！", "All eighteen bowls! A tiger-slaying hero!" },
            ["ch.reached"] = new[] { "闯过 {0} / {1} 关", "闖過 {0} / {1} 關", "Cleared {0} / {1}" },
            ["ch.best"] = new[] { "最佳纪录：{0} 关 · {1} 分", "最佳紀錄：{0} 關 · {1} 分", "Best: {0} bowls · {1} pts" },
            ["ch.newbest"] = new[] { "新纪录！", "新紀錄！", "NEW RECORD!" },
            ["ch.retry"] = new[] { "再次挑战", "再次挑戰", "Try again" },
            ["ch.lost"] = new[] { "败于 {0}", "敗於 {0}", "lost to {0}" },
        };

        public static void Init()
        {
            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            if (saved >= 0 && saved <= (int)Lang.En) Current = (Lang)saved;
            else if (Application.platform == RuntimePlatform.WebGLPlayer) Current = FromUrl(Application.absoluteURL);
            else Current = Detect(Application.systemLanguage);
        }

        /// <summary>
        /// Web build (momoyu.ltd): Chinese by default like the site itself, whatever the browser language;
        /// an explicit <c>lang=en</c> / <c>lang=zh-TW</c> in the page address overrides it.
        /// </summary>
        public static Lang FromUrl(string url)
        {
            string u = (url ?? string.Empty).ToLowerInvariant();
            if (u.Contains("lang=en")) return Lang.En;
            if (u.Contains("lang=zh-tw") || u.Contains("lang=zh-hk") || u.Contains("lang=zh-hant")) return Lang.Hant;
            return Lang.Hans;
        }

        public static Lang Detect(SystemLanguage system)
        {
            switch (system)
            {
                case SystemLanguage.ChineseTraditional: return Lang.Hant;
                case SystemLanguage.English: return Lang.En;
                // Chinese, and any language we don't translate yet, default to Simplified Chinese.
                default: return Lang.Hans;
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

        /// <summary>The text for <paramref name="key"/> in a given language, whatever the current one.</summary>
        public static string T(string key, Lang lang) =>
            key != null && Table.TryGetValue(key, out var entry) ? entry[(int)lang] : key ?? string.Empty;

        public static string T(string key, object arg) => string.Format(T(key), arg);

        public static string T(string key, object a, object b) => string.Format(T(key), a, b);

        public static bool Has(string key) => key != null && Table.ContainsKey(key);

        public static string CharacterName(string characterId) => T("char." + characterId);

        /// <summary>Name for a fighter; the second copy in a mirror match is the shadow (武松·影).</summary>
        public static string CharacterName(string characterId, bool mirrorCopy) =>
            mirrorCopy ? CharacterName(characterId) + T("hud.shadow") : CharacterName(characterId);
    }
}
