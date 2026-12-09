# 项目状态

更新：2026-12-07 · 当前阶段：**第一阶段（灰盒原型）收尾，等待真人手感测试** · 尚未提交 git

## 验证结果

| 项目 | 结果 | 证据 / 命令 |
|---|---|---|
| Unity 编译 | PASS：0 错误、0 警告（`--strict`） | `unity recompile --strict` |
| EditMode 测试（Unity 内） | PASS 87/87 | `unity command test run --mode all` |
| PlayMode 冒烟测试（Unity 内） | PASS 2/2：训练模式启动并推进帧；CPU 对 CPU 打出伤害 | `Tests/PlayMode/FightSmokeTests.cs` |
| 核心测试（Unity 外，dotnet） | PASS 87/87，行覆盖 97.1%，分支 86.9% | `cd tests/Shuihu.Core.Tests && dotnet test` |
| Play 模式手动检查 | PASS：画面、简体中文 HUD、关节人偶各招式姿势已截图检查 | 截图在 `Artifacts/screens/`（不进 git） |
| macOS 开发版构建 | PASS：168 MB；启动后日志无错误 | 菜单 Shuihu → Build → macOS |
| iOS Xcode 工程（IL2CPP） | PASS：0 错误 | 菜单 Shuihu → Build → iOS Xcode 工程 |
| iOS 原生编译（无签名） | PASS：`** BUILD SUCCEEDED **`，包含 `ShuihuHaptics.mm` | `xcodebuild ... -sdk iphoneos CODE_SIGNING_ALLOWED=NO` |
| iPhone 真机运行 | NOT_RUN：需要你在 Xcode 里选签名 Team 并连接手机 | — |
| Android | NOT_RUN：未安装 Android 模块，目前不在范围内 | — |
| 人工手感 / 平衡 | NOT_RUN：需要真人试玩 | — |

## 本阶段完成

- 确定性的战斗核心（整数运算、不可变状态，支持 Rollback）；武松、鲁智深各 11 个招式；电脑对手；训练模式。
- **关节人偶与程序化动作**（`Scripts/Anim`）：按帧数据生成"蓄力 → 出击 → 定格 → 收招"；拳、脚、杖尖用 IK 送到判定框；受击、防御、浮空、倒地、起身、走路、跳跃都有姿势。
- 渲染换成 URP，输入换成 Input System；可以重复执行的配置菜单和构建脚本。
- 打击感：顿帧、受击抖动、闪白、火花水墨、分级震屏、分层音效、iOS 震动、超杀演出、KO 慢放、出招残影。

## 已知问题 / 风险

- **平衡**：40 场 CPU 对战中鲁智深赢了 33 场。这主要反映的是 CPU 的出招套路，需要真人测试后再调数值。
- **中文字体**：现在用的是系统字体回退，iOS 和 macOS 上能正常显示。正式版要打包思源字体（OFL 许可）。
- **HUD** 现在用 OnGUI 绘制，后面再换成 uGUI 或 UI Toolkit，加上主菜单和选人界面。
- **Bundle ID** 还是占位的 `com.example.shuihu`。

## 下一步（建议顺序）

1. **你**：在 Mac 上打开工程试玩，并装到 iPhone 上测一下触屏手感（参考 README 的"真机"一节）。
2. 菜单、选人、结算画面；桌面本地双人对战。
3. 第二阶段的美术管线：先试做一个武松模型，流程是 AI 原画 → 3D 生成 → Blender 修模、绑骨 → 导入，然后用现有的姿势数据驱动它。
