# 水浒群英 · Shuihu Fighter（工作名）

一款以《水浒传》人物为主角的 2.5D 格斗游戏，操作形式参考 KOF / SF6，优先上架 iOS，主要面向海外华人玩家。

**当前进度：第一阶段（灰盒原型）已在 Unity 6000.6.12f1 中跑通**：两个角色（武松、鲁智深），战斗核心完整可测，表现层是由程序化姿势驱动的关节人偶。Mac 版和 iOS Xcode 工程都已构建成功。详见 [`docs/STATUS.md`](docs/STATUS.md)。

---

## 目录结构

```
shuihu/
├── ShuihuFighter/                      Unity 工程
│   └── Assets/
│       ├── _Shuihu/
│       │   ├── Scripts/
│       │   │   ├── Core/                ★ 战斗核心：纯 C#，不依赖 Unity，确定性
│       │   │   │   ├── Common/          单位、几何、打击感参数 (CombatTuning)
│       │   │   │   ├── Input/           按键、输入历史、方向判断、指令匹配
│       │   │   │   ├── Data/            招式/角色数据结构 + 武松、鲁智深帧数据
│       │   │   │   ├── Sim/             状态、单帧模拟、物理、判定、回合流程
│       │   │   │   └── AI/              电脑对手 / 训练木人
│       │   │   ├── Anim/                ★ 程序化姿势：骨骼、两段 IK、按帧数据生成出招动作（纯 C#）
│       │   │   ├── Game/                Unity 表现层（只读取核心状态）
│       │   │   │   ├── Input/           键盘 / 手柄 / 触屏虚拟摇杆
│       │   │   │   ├── View/            角色模型、场地（水泊梁山、景阳冈）、2.5D 摄像机、判定框显示
│       │   │   │   ├── Feel/            打击感：火花水墨、震屏、音效、背景音乐、震动、KO 慢放
│       │   │   │   ├── Hud/             血条、怒气、连击、横幅、简/繁/英本地化
│       │   │   │   └── FightController  入口：固定 60Hz 主循环
│       │   │   └── Editor/              一键建场景、iOS / URP 设置、帧数据校验、构建菜单
│       │   ├── Settings/                URP 渲染管线资源
│       │   └── Tests/
│       │       ├── EditMode/            单元/集成测试（Unity 与 dotnet 共用）
│       │       └── PlayMode/            冒烟测试：真实启动游戏、CPU 对 CPU
│       └── Plugins/iOS/ShuihuHaptics.mm iOS 震动原生插件
├── tests/Shuihu.Core.Tests/             在 Unity 外跑核心测试的 .NET 工程
├── tools/MusicSynth/                    原创配乐合成器：简谱 + 锣鼓谱 → 唢呐/笛子/二胡/琵琶/锣鼓（render.sh 生成 OGG）
├── tools/tripo/                         Tripo 生成模型 / 背景图的命令行工具和提示词
├── tools/Trailer/                       宣传片和 App Store 预览视频剪辑工具：实机录像 + AI 插画运镜 + 字幕卡 + 音效重建（render.sh）
└── docs/                              STATUS / DECISIONS / ENVIRONMENT / 打击感与参考资料
```

## 架构要点

```
 输入(键盘/手柄/触屏) ──► PlayerInputReader ──┐
                                             ▼
 CPU / 木人 (CpuController) ─────────► FightSimulator.Step(state, p1, p2) ──► 新 MatchState（不可变）
                                             │                                   │
                                             │ Events（命中/防御/超杀/KO…）       │ 每帧读取
                                             ▼                                   ▼
                                    HitFeelDirector（打击感）         FighterView / HUD / Camera
```

- **逻辑与表现完全分离**：`Core` 没有任何 `UnityEngine` 引用（`noEngineReferences: true`）。之后换成正式 3D 模型和动画时，不需要改动战斗逻辑。
- **全整数运算**：1 cm = 100 单位，没有浮点数，所以所有设备上结果逐位一致。这是 **Rollback 联机**和录像回放的前提，已有测试验证"快照 → 错误预测 → 回滚重算"的结果与直接运行完全一致。
- **不可变状态**：每帧生成新的 `MatchState`，任意一帧都能保存为快照。
- **帧数据驱动**：招式的发生、持续、硬直、判定框、取消规则、无敌帧全部写成数据（`Data/Characters/*.cs`）。
- **打击感参数集中管理**：`CombatTuning.cs` 统一放硬直帧、推开衰减、伤害补正、反击加成。
- **动作由帧数据生成**：`Anim/PoseSampler` 是 `FighterState` 的纯函数。启动帧蓄力，第一个有效帧打出，短暂定格，然后在收招阶段缓回原位；出招的拳、脚、禅杖尖用 IK 送到判定框上（有测试保证"看到的就是打到的"）。顿帧时动作也会自动停住；换成正式模型后，同一套数据可以驱动 Animator。

## 运行测试（不需要 Unity）

```bash
brew install dotnet        # 已安装可跳过
cd tests/Shuihu.Core.Tests
dotnet test                                                        # 147 个测试
dotnet test --collect:"XPlat Code Coverage" --settings coverage.runsettings   # 覆盖率（当前：行 97.9% / 分支 88.4%）
```

测试工程的语言版本锁定为 C# 9，与 Unity 6 一致：这里能编译通过，Unity 里也能编译通过。

## 在 Unity 中打开

工程已经配置完成（Unity **6000.6.12f1**、URP、Input System、Test Framework），场景是 `Assets/_Shuihu/Scenes/Prototype.unity`。

1. Unity Hub → **Add → Add project from disk** → 选择 `ShuihuFighter/`
2. 打开 `Prototype` 场景，按 ▶ Play。F1 显示判定框，Tab 切换训练模式 / 对战电脑

菜单 **Shuihu** 下都是可以重复执行的配置项：

| 菜单 | 作用 |
|---|---|
| 1. 创建原型场景 | 重新生成 `Prototype.unity` 并加入 Build Settings |
| 2. 配置 iOS 设置 | 横屏、iOS 15+、IL2CPP。Bundle ID 目前是占位的 `com.example.shuihu`，上架前要改 |
| 3. 校验角色数据 | 帧数据合法性检查 |
| 4. 配置 URP 渲染管线 | 创建或复用 `Settings/Shuihu_URP.asset`，并设为当前管线 |
| Build → macOS / iOS Xcode 工程 | 输出到 `Artifacts/build/`（已被 git 忽略） |

命令行（需要先装 Unity CLI：`curl -fsSL https://unity.com/install.sh | bash`）：

```bash
unity test ShuihuFighter --mode EditMode          # 在 Unity 里跑 EditMode 测试（编辑器需关闭）
unity run ShuihuFighter -- -executeMethod Shuihu.EditorTools.BuildScripts.BuildMac
```

**真机**：先执行 Build → iOS Xcode 工程，然后打开 `Artifacts/build/ios-xcode/Unity-iPhone.xcodeproj`，在 Signing 里选你的 Team，运行到 iPhone。没有付费开发者账号也可以用免费的 Personal Team，但每 7 天要重新安装一次。

## 操作

| 动作 | 键盘 | 手柄 | 触屏 |
|---|---|---|---|
| 移动 / 跳 / 蹲 | WASD 或方向键 | 左摇杆 / 十字键 | 左半屏浮动摇杆 |
| 冲刺 / 后撤（后撤前几帧无敌） | →→ / ←← | 同左 | 摇杆连推两下 |
| 轻攻击 | J | □ / X | 轻 |
| 重攻击 | K | △ / Y | 重 |
| 绝（必杀技） | L | × / A | 绝 |
| 怒（一键超必杀） | I | R1 / RB | 怒 |
| 出招表 / 连段挑战（训练模式） | F5 / T | — | 暂停菜单 |
| 判定框 / 木人模式 / 切换模式 / 换人 / 重开 / 语言 | F1 / F2 / Tab / C / R / F4 | — | 暂停菜单 |
| 编辑器里显示触屏按钮（鼠标模拟） | F3 | | |

**简易出招**（所有好汉一样）：任何招式最多按一个方向，不用搓招。「绝」「→+绝」「←+绝」是三个必杀技，再加「重」就是重版；「↓+绝+重」是超必杀，「怒」一键放超必杀。绝和重不用同一帧按下：先按一个，3 帧内补上另一个也算。

**连段规则**（KOF / SF 式）：
- 轻攻击命中后可以接轻攻击或重攻击（不能接特殊技）。
- 普通技命中后可以取消成必杀技，必杀技命中后可以取消成超必杀。
- 追加技只能在指定招式命中后使用。
- 挑空后可以追打，最多追打 3 次。
- 连段伤害会逐段递减。

训练模式按 **T** 进入连段挑战：武松 5 个、鲁智深 4 个。每个挑战都有测试用真实按键打一遍，保证一定能打出来。

### 招式表

| | 武松（行者 · 速攻） | 鲁智深（花和尚 · 重型投技） |
|---|---|---|
| 特殊技（中段） | → + 重　虎尾脚 | → + 重　禅杖劈山 |
| 追加技 | 崩拳命中后再按 重　崩拳·追击（挑空，可接冲天拳） | 横扫禅杖命中后再按 重　回身扫杖（下段，击倒） |
| 必杀 1 | 绝（重版：绝+重）　醉步冲拳（突进） | 绝（重版：绝+重）　旋风禅杖（两段） |
| 必杀 2 | →+绝（重版：→+绝+重）　伏虎冲天拳（无敌对空） | →+绝（重版：→+绝+重）　倒拔垂杨柳（指令投，不可防） |
| 必杀 3 | ←+绝（重版：←+绝+重）　旋风腿 / 鸳鸯脚 | — |
| 超必杀（1 格怒气） | ↓+绝+重 或 怒　景阳冈打虎 | ↓+绝+重 或 怒　醉打山门 |

## 路线图

| 阶段 | 内容 | 状态 |
|---|---|---|
| 1 灰盒原型 | 战斗核心、两名角色帧数据、触屏操作、打击感基础、训练模式、CPU、关节人偶动作 | ✅ Unity 内运行、Mac 与 iOS 构建通过；等待真人手感测试 |
| 2 垂直切片 | AI 美术管线跑通：武松、鲁智深正式 3D 模型和动画，景阳冈场景，正式音效，UI | 下一步 |
| 3 量产 | 扩充到 8–10 名角色、剧情模式、Rollback 联机对战 | |
| 4 软启动 | 港台 / 东南亚小范围上线，验证留存，调整平衡 | |
| 5 运营 | 免费下载 + 付费角色 + 广告 | |
