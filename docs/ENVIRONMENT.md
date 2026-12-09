# 开发环境（2026-12-07 实测）

| 组件 | 版本 / 路径 | 状态 |
|---|---|---|
| 硬件 / 系统 | Apple Silicon (arm64)，macOS 27.0.1 | ✅ |
| Unity Editor | 6000.6.12f1：`/Applications/Unity/Hub/Editor/6000.6.12f1` | ✅ 已安装 iOS、WebGL 模块；未安装 Android 模块 |
| Unity CLI | 1.3.0：`~/.unity/bin/unity` | ✅ 已登录，Unity Personal 许可证 |
| Unity Pipeline 包 | `com.unity.pipeline` 1.0.1 | ✅ 命令行可以驱动编辑器（编译、测试、Play、截图） |
| Xcode | 27.2：`/Applications/Xcode.app` | ✅ 注意 `xcode-select` 当前指向 CommandLineTools，命令行构建时要加 `DEVELOPER_DIR=/Applications/Xcode.app/Contents/Developer`，或执行一次 `sudo xcode-select -s /Applications/Xcode.app` |
| Blender | 5.3.0：`/Applications/Blender.app` | ✅ 后台模式可以运行 Python（`--background --python`） |
| .NET SDK | net11.0 | ✅ 用于在 Unity 外跑核心测试 |
| Homebrew | `/opt/homebrew` | ✅ |

## 主要 Unity 包（`Packages/manifest.json`）

URP 17.6.0 · Input System 1.20.1 · Test Framework 1.8.0 · uGUI 2.6.0 · Pipeline 1.0.1

## 外部资源

- UFE 2 Source v2.3.0（负责人已购买，放在本地 Downloads）。未使用，原因见 [DECISIONS.md](DECISIONS.md)。
