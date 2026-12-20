<p align="right"><b>English</b> · <a href="README.zh-CN.md">简体中文</a></p>

<h1 align="center">Street Water Margin · 街头水浒</h1>

<p align="center">
  A 2.5D fighting game starring the heroes of the Chinese classic <i>Water Margin</i> (《水浒传》).<br>
  Six heroes, moves taken from the novel, arcade combos, and controls simple enough for a phone screen.
</p>

<p align="center">
  <a href="https://momoyu.ltd/play/shuihu/"><b>▶ Play in your browser (momoyu.ltd)</b></a>
  &nbsp;·&nbsp;
  <a href="https://apps.apple.com/app/%E8%A1%97%E5%A4%B4%E6%B0%B4%E6%B5%92/id6847090119"><b>Download on the App Store</b></a>
</p>

<p align="center">
  <img src="docs/media/gameplay.gif" alt="Gameplay: combos, supers, Hu Sanniang's lasso and the hero select screen" width="720">
</p>

<p align="center">
  <img alt="Unity 6000.6.12f1" src="https://img.shields.io/badge/Unity-6000.6.12f1-222?logo=unity">
  <img alt="Platforms" src="https://img.shields.io/badge/platforms-iOS%20%7C%20Web-blue">
  <img alt="Languages" src="https://img.shields.io/badge/UI-简体%20%7C%20繁體%20%7C%20English-brightgreen">
  <a href="LICENSE"><img alt="Code license: MIT" src="https://img.shields.io/badge/code-MIT-yellow"></a>
</p>

## About

Wu Song slays the tiger on Jingyang Ridge, Lu Zhishen uproots the willow, Lin Chong fights through the snow at the
mountain temple: *Street Water Margin* turns the best-known feats of *Water Margin* into special moves and supers.
It plays like a classic arcade fighter (light into heavy into special, cancel into a super) but every command needs
**one direction at most**, so it works on a touch screen as well as on a keyboard or gamepad.

The game is free, has no ads, no in-app purchases and no accounts, and runs fully offline.

## Features

- **Six heroes of Liangshan**: Wu Song, Lin Chong, Lu Zhishen, Li Kui, Hu Sanniang and Yan Qing, each with their own
  weapon, three specials (each with a heavy version) and a super named after a scene from the novel.
- **Real fighting-game systems**: chains and special cancels, super cancels, counters, blocking high and low,
  dashes, wall and ground bounces, juggles, projectiles, command grabs and throw supers.
- **Simple inputs**: no quarter circles. Special, → + Special and ← + Special give the three specials; add Heavy for
  the heavy version; ↓ + Special + Heavy (or the one-press Super button) throws the super.
- **Three modes**
  - *Quick Battle*: pick your hero, the opponent, the stage and one of four CPU difficulties.
  - *The Eighteen Bowls*: "three bowls and no one crosses the ridge", so Wu Song drinks eighteen and fights
    eighteen one-round bouts. Wounds carry over, each foe hits harder, and the last bowl is Wu Song's own shadow.
  - *Training*: move list, suggested combos, combo trials, hitboxes, frame advantage and a configurable dummy.
- **Two stages**: Liangshan Marsh at sunset and moonlit Jingyang Ridge, with an original soundtrack in the style of
  Peking-opera percussion, suona, dizi, erhu and pipa, synthesized by the project's own tool.
- **Three languages**: Simplified Chinese, Traditional Chinese and English.

## The heroes

`S` is the Special button (绝), `H` is Heavy (重). Add `H` to any special for its heavy version.

| Hero | Nickname | Style | S | → + S | ← + S | Super (↓ + S + H) |
|---|---|---|---|---|---|---|
| Wu Song 武松 | The Pilgrim 行者 | Hard-hitting fists, drunken steps | Drunken Lunge | Tiger-Taming Uppercut | Jade Ring Step: Mandarin Duck Kick | Slaying the Tiger at Jingyang Ridge |
| Lin Chong 林冲 | The Panther Head 豹子头 | Serpent spear, the longest reach | Serpent Spear Lunge | Serpent Rising | Turning-Horse Spear | Blizzard at the Mountain Temple |
| Lu Zhishen 鲁智深 | Tattooed Monk 花和尚 | Iron staff and a tree-uprooting grab | Whirlwind Staff | Willow Uprooting (command grab) | — | Drunken Gate Smash |
| Li Kui 李逵 | The Black Whirlwind 黑旋风 | Twin axes, raw power | Black Whirlwind | Sky-Splitting Axe | Reckless Charge | Slaying Four Tigers on Yi Ridge |
| Hu Sanniang 扈三娘 | Ten Feet of Blue 一丈青 | Twin sabers and a red silk lasso, the fastest | Sun-and-Moon Chain | Sparrowhawk Flip | Red Silk Lasso | Ten Feet of Blue: Twin Saber Dance |
| Yan Qing 燕青 | The Prodigal 浪子 | Wrestling throws and a hand crossbow | Sichuan Crossbow (projectile) | Headfirst Plant | Pigeon Spin | Felling the Sky Pillar (throw) |

## Controls

| Action | Touch | Keyboard | Gamepad |
|---|---|---|---|
| Move · jump · crouch · block (hold away) | Floating stick, left half of the screen | W A S D / arrow keys | Left stick / D-pad |
| Dash · back dash | Push the stick twice | → → / ← ← | → → / ← ← |
| Light · Heavy | 轻 · 重 | J · K | □ / X · △ / Y |
| Special | 绝 | L | × / A |
| Super (one press, needs one rage bar) | 怒 | I | R1 / RB |
| Pause | ⏸ at the top | Esc / P | — |

Two-button commands don't need to land on the same frame: press Special and Heavy within 3 frames of each other and
the move that the first press started becomes the heavy special (or the super). Training mode adds keyboard
shortcuts: F5 move list, T combo trials, F1 hitboxes, F2 dummy mode, C swap sides, R restart, F4 language.

## Screenshots

| | |
|---|---|
| ![Liangshan Marsh at sunset](docs/media/liangshan.jpg) | ![Hero select with each hero's moves and a combo into the super](docs/media/select.jpg) |
| ![Training mode: move list and suggested combos](docs/media/training.jpg) | ![The Eighteen Bowls: the first bowl's card](docs/media/eighteen-bowls.jpg) |

## How it's built

```
 Input (keyboard / gamepad / touch) ──► PlayerInputReader ──┐
                                                            ▼
 CPU or dummy (CpuController) ─────────► FightSimulator.Step(state, p1, p2) ──► new MatchState (immutable)
                                                            │                                │
                                                            │ events (hit, block, super, KO) │ read every frame
                                                            ▼                                ▼
                                                 HitFeelDirector (game feel)    Fighter views · HUD · camera
```

- **Logic and presentation are separate.** `Scripts/Core` is plain C# with no `UnityEngine` references
  (`noEngineReferences: true`); the Unity layer in `Scripts/Game` only reads its state.
- **Deterministic integer simulation.** 1 cm = 100 units and there is no floating point in the fight, so results are
  bit-identical on every device. That is what rollback netcode and replays need; tests already check that
  snapshot → misprediction → rollback gives exactly the same result as running straight through.
- **Immutable state.** Every frame produces a new `MatchState`, so any frame can be kept as a snapshot.
- **Frame data as data.** Startup, active and recovery frames, hitboxes, cancel rules and invulnerability for every
  move live in `Core/Data/Characters/*.cs`; the shared command table is `Core/Data/SimpleCommands.cs`.
- **One place for game feel.** Hitstun, pushback, damage scaling and counter bonuses are in `CombatTuning.cs`.
- **AI-assisted art pipeline.** Character models and stage art were generated with Tripo, animations come from
  Adobe Mixamo, impact sounds from Kenney, and the music is synthesized from notation by `tools/MusicSynth`. The game
  was developed with Claude Code.

## Repository layout

```
shuihu/
├── ShuihuFighter/                     Unity project (Unity 6000.6.12f1, URP)
│   └── Assets/
│       ├── _Shuihu/
│       │   ├── Scripts/
│       │   │   ├── Core/              fight core: plain C#, deterministic, no Unity references
│       │   │   │   ├── Input/         buttons, input history, command matching
│       │   │   │   ├── Data/          moves, characters, frame data, the simple command table
│       │   │   │   ├── Sim/           state, one-frame step, physics, hit resolution, rounds
│       │   │   │   ├── AI/            CPU opponents and training dummy
│       │   │   │   ├── Modes/         character select, the Eighteen Bowls
│       │   │   │   └── Training/      combo trials and the move guide
│       │   │   ├── Anim/              procedural poses and IK driven by frame data (plain C#)
│       │   │   ├── Game/              Unity layer: input, views, camera, game feel, HUD, menus, localization
│       │   │   └── Editor/            scene setup, iOS / URP / web settings, build menu
│       │   ├── Resources/             characters, props, music, fonts, branding (animations: see docs/ANIMATIONS.md)
│       │   ├── ThirdParty/            third-party license texts
│       │   └── Tests/                 EditMode (shared with dotnet) and PlayMode tests
│       └── Plugins/iOS/               native haptics plugin
├── tests/Shuihu.Core.Tests/           .NET project that runs the core tests without Unity
├── tools/
│   ├── MusicSynth/                    music synthesizer: numbered notation + gong-and-drum scores → suona, dizi, erhu, pipa, percussion
│   ├── Trailer/                       capture in the Unity editor, then cut trailers and App Store previews
│   └── tripo/                         command-line client and prompts for Tripo models and images
└── docs/                              status, decisions, environment, game-feel references
```

## Getting started

**Requirements:** Unity **6000.6.12f1** (with the iOS and/or Web build modules you need), and the .NET SDK for the
tests outside Unity.

1. Unity Hub → **Add → Add project from disk** → choose `ShuihuFighter/`.
2. Open `Assets/_Shuihu/Scenes/Prototype.unity` and press ▶ Play. In the editor, F3 shows the touch controls.
3. Optional: download the Mixamo animations listed in [`docs/ANIMATIONS.md`](docs/ANIMATIONS.md). They are not in the
   repository; without them the fighters use procedural poses (same frame data and hitboxes, simpler look).

The **Shuihu** menu holds repeatable setup steps:

| Menu | What it does |
|---|---|
| 1. Create Prototype Scene | Regenerates `Prototype.unity` and adds it to Build Settings |
| 2. Configure iOS Player Settings | Landscape, iOS 15+, IL2CPP |
| 3. Validate Frame Data | Checks every move's frame data |
| 4. Configure URP | Creates or reuses `Settings/Shuihu_URP.asset` and makes it the active pipeline |
| Bake Select Portraits | Renders the portraits for the hero select screen |
| Build → macOS / iOS Xcode project / Web (WebGL) | Writes to `Artifacts/build/` (git-ignored) |

### Tests

```bash
# Core tests without Unity (C# 9, the same language version Unity 6 uses)
cd tests/Shuihu.Core.Tests && dotnet test

# Everything, inside Unity (Window → General → Test Runner), or with the Unity CLI (editor closed):
unity test ShuihuFighter --mode EditMode
unity test ShuihuFighter --mode PlayMode
```

The Unity suites have 399 tests (370 EditMode, 29 PlayMode); the dotnet project runs the 356 that don't need the
editor. Every shipped combo trial is proven playable with real inputs by a test.

### Building for iPhone

Run **Shuihu → Build → iOS Xcode project**, open `Artifacts/build/ios-xcode/Unity-iPhone.xcodeproj`, pick your team
under Signing and run it on a device. Quit Xcode before exporting: the export stops with a message if Xcode is
running, because this Unity version crashes when it queries a running Xcode 27.

## Credits and third-party licenses

- Story and characters: *Water Margin* by Shi Nai'an, a public-domain classic.
- Character models and stage art: generated with [Tripo](https://www.tripo3d.ai/).
- Animations: [Adobe Mixamo](https://www.mixamo.com/). Adobe's terms don't allow sharing the raw files, so they are not in
  this repository; [`docs/ANIMATIONS.md`](docs/ANIMATIONS.md) lists the 38 clips and how to download them.
- Impact sounds: [Kenney](https://kenney.nl/) Impact Sounds, CC0 ([`ThirdParty/Kenney-ImpactSounds-License.txt`](ShuihuFighter/Assets/_Shuihu/ThirdParty/Kenney-ImpactSounds-License.txt)).
- Font: Source Han Sans by Adobe, SIL Open Font License 1.1 ([`ThirdParty/SourceHanSans-LICENSE.txt`](ShuihuFighter/Assets/_Shuihu/ThirdParty/SourceHanSans-LICENSE.txt)).
- Music: original, made for the game with `tools/MusicSynth`.

## License

- **Code:** [MIT](LICENSE). This covers the C# scripts, tests, editor and build scripts, shaders and tools.
- **Art and music:** all rights reserved; see [`ASSETS-LICENSE.md`](ASSETS-LICENSE.md). This covers the models,
  textures, portraits, names and logos, the music and its scores, and `docs/media`. You may use them to build, run and
  study this project for personal, non-commercial purposes.
- **Third-party assets** keep their own licenses (see the credits above).
