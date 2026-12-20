# Mixamo animations

The fighters' motion-capture clips come from [Adobe Mixamo](https://www.mixamo.com/). Adobe lets you use them in your
own projects but not share the raw files, so **they are not in this repository**.

The game runs without them. Every fighter falls back to its procedural poses, with the same frame data and the same
hitboxes; only the look is simpler. To get the full look (the one in the GIF and on the App Store), download the 38 clips
below with a free Adobe account and save each one in

```
ShuihuFighter/Assets/_Shuihu/Resources/Animations/<file>.fbx
```

**Download settings:** Format *FBX Binary (.fbx)*, Skin *Without Skin*, Frames per Second *60*; leave the rest at the
defaults. The character you preview them on doesn't matter.

You don't need to change any import settings. `Scripts/Editor/MocapImport.cs` makes every clip in that folder
Humanoid, in place and looping where needed, and the game measures each clip at load time and pins its hit pose to the
move's active frames.

Several Mixamo animations share a name (there are three *Mma Kick*s, for example). The third column is the description
Mixamo shows for the right one.

| File | Mixamo animation | Description on Mixamo |
|---|---|---|
| `fight_idle` | Bouncing Fight Idle | |
| `fight_walk` | Walking | Boxing Advancing Forward Walk |
| `jump` | Standing Jump | |
| `block` | Block | |
| `block_low` | Center Block | Low Center Block |
| `jab` | Punching | |
| `cross_punch` | Cross Punch | |
| `hook_long` | Hook | Long Hook Punch |
| `uppercut` | Uppercut | |
| `combo_punch` | Combo Punch | |
| `kick_low` | Mma Kick | Mma Low Kick |
| `kick_high` | Mma Kick | Mma High Kick |
| `kick_spin` | Mma Kick | Mma Spinning Back Kick |
| `kick_flying` | Flying Kick | Flying Sidekick |
| `kick_bicycle` | Flying Bicycle Kick | |
| `sweep` | Leg Sweep | |
| `hit_head` | Big Hit To Head | |
| `flying_back` | Flying Back Death | |
| `getting_up` | Getting Up | Getting Up From Back |
| `lasso_throw` | Throw | |
| `axe_chop` | Standing Melee Attack Downward | |
| `axe_horizontal` | Standing Melee Attack Horizontal | |
| `axe_spin` | Standing Melee Attack 360 High | |
| `spear_idle` | Great Sword Idle | |
| `spear_walk` | Great Sword Walk | |
| `spear_jump` | Great Sword Jump | |
| `spear_jump_attack` | Great Sword Jump Attack | |
| `spear_crouch` | Great Sword Crouching | Great Sword Crouch Idle |
| `spear_block` | Great Sword Blocking | Great Sword Blocking Idle |
| `spear_block_low` | Great Sword Crouching | Great Sword Crouching Block Idle |
| `spear_chop` | Great Sword Slash | Great Sword Downward Slash |
| `spear_low` | Great Sword Slash | Great Sword Low Slash |
| `spear_crouch_slash` | Great Sword Slash | Great Sword Crouching Slash |
| `spear_combo` | Great Sword Slash | Great Sword Combo Slash |
| `staff_power` | Great Sword Slash | Great Sword Power Slash |
| `staff_spin` | Great Sword High Spin Attack | |
| `spear_thrust` | Bayonet Stab | |
| `spear_upward` | Upward Thrust | |

Which clip plays for each state and move, per hero, is in `Scripts/Game/View/MocapLibrary.cs`. A hero whose clips are
only partly there uses the clips it finds and procedural poses for the rest.

To list the clips you still need:

```bash
cd ShuihuFighter/Assets/_Shuihu
grep -oE '= "[a-z_]+"' Scripts/Game/View/MocapLibrary.cs | tr -d '= "' | sort -u |
  while read c; do [ -f "Resources/Animations/$c.fbx" ] || echo "missing: $c"; done
```

## 中文说明

角色的动捕动作来自 Adobe Mixamo。Adobe 允许在自己的项目里使用，但不允许分发原始文件，所以**仓库里不包含这些动作**。
没有它们游戏照样能玩：每个角色会退回程序化姿势，帧数据和判定框完全一样，只是动作朴素一些。想要完整效果，用免费的
Adobe 账号在 mixamo.com 下载上表里的 38 个动作（FBX Binary、Without Skin、60 fps，其他保持默认），按第一列的文件名
放进 `ShuihuFighter/Assets/_Shuihu/Resources/Animations/`。导入设置由 `MocapImport.cs` 自动完成，不用手动调。
