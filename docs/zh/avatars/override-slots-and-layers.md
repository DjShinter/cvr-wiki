---
title: "覆盖槽位与动画层"
description: "表情动作、切换状态、座位和战斗死亡时替换的动画片段名（Emote1 到 Emote8、ToggleDefault、LocSitting）及所用动画层。"
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

表情动作、八种切换状态、坐姿动画和战斗死亡动画都通过替换 [CVR Avatar](/cck/components/cvr-avatar) 的 Animation Overrides 控制器中的动画片段来实现。游戏根据覆盖控制器所用的基础控制器中的动画片段名查找各个槽位，因此只有基础控制器包含完全同名的片段，对应槽位才会生效。CCK 默认的 `AvatarAnimator` 控制器包含所有这些槽位。

## 游戏的控制器配置 [#how-the-game-sets-up-your-controller]

加载 avatar 时，游戏会将 CVR Avatar 的 Animation Overrides 控制器赋给 avatar 根对象上的 `Animator`。如果某个槽位留空，且游戏自带同名片段，则会填入游戏自带的片段。如果 avatar 没有覆盖控制器，且其 `Animator` 使用普通的 Animator Controller，游戏会将其替换为默认 avatar 控制器，自定义动画层也就随之丢失。

无论保存时如何配置，游戏都会设置根对象上的几个 `Animator` 选项。

| 选项 | 值 |
|--------|-------|
| Apply Root Motion | 关闭，因此动画片段中的根运动不会移动玩家 |
| Update Mode | Normal（CCK 不允许使用其他模式构建） |
| Keep Animator State On Disable | 开启，使 avatar 隐藏后仍能保留状态和参数 |
| Culling Mode | Always Animate，本地 avatar 和其他玩家客户端上的副本均如此 |

动画不能移动或旋转根对象本身（挂有 CVR Avatar 和 `Animator` 的 GameObject）。在佩戴者的客户端上，游戏会在 `Animator` 运行前保存根对象的局部位置和旋转，运行结束后立即恢复。游戏强制更新 `Animator` 时也会这样处理。在其他玩家的客户端上，该 avatar 的根对象每帧都会重置为玩家的位置和旋转。因此，为根对象的位置或旋转制作动画不会产生可见效果，可以改为对子对象（例如骨架）制作动画。根对象的缩放不会被重置，旧版缩放动画仍能被识别（见[缩放与剔除](/avatars/scaling-and-culling#legacy-scaling-animations)）。2026.6.0 之前，游戏不会恢复根对象的位置和旋转。

## 表情动作槽位 [#emote-slots]

| 槽位 | 默认动画片段 |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`，战斗死亡动画也会临时占用此槽位（见下文） |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

快捷菜单的 avatar 动作页面上有 Emotes 分类，内含八个按钮。每个按钮显示对应槽位中指定的动画片段名，槽位留空则显示上表中的默认名称。因此，玩家在菜单中看到的就是动画片段名。按钮名称与某个默认名称相同时，保留对应表情动作的图标，其他名称则使用自定义表情动作图标。按下按钮会将核心参数 `Emote` 设为对应槽位的编号，持续 0.1 秒，控制器需要根据该值进行状态转换（见 [Animator 参数](/avatars/animator-parameters/)）。播放表情动作时移动会设置 `CancelEmote`，默认控制器据此退出表情动作。在桌面模式下，数字键 1 到 8 也能播放这八个表情动作。

## 切换槽位 [#toggle-slots]

| 槽位 | 默认按钮名称 | `Toggle` 值 |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

快捷菜单的同一页面上还有 Toggles 分类，内含八个按钮。已覆盖的切换槽位使用对应的动画片段名作为按钮名称，其余槽位使用默认名称。按下按钮会将核心参数 `Toggle` 设为对应值，并通过玩家的移动数据同步给其他玩家。切换状态独立于 Advanced Avatar Settings，不占用其同步预算。在桌面模式下，按住 Ctrl 再按数字键 1 到 8，可以选择切换状态 `0` 到 `7`。

## 坐姿动画：`LocSitting` [#seat-animations-locsitting]

如果世界或道具上的 [CVR Interactable](/cck/components/cvr-interactable) 的 Sit At Position 动作设有 Overwrite Sit Animation，玩家在该位置就座期间，游戏会将指定片段替换到 avatar 的 `LocSitting` 槽位中，起身时恢复原有的 `LocSitting` 片段。所有客户端上的该 avatar 副本都会应用这一动画，其他客户端根据玩家的就座状态和所附着的座位识别该动画。保持就座期间，如果 avatar 完成加载或被更换，游戏也会重新应用座位动画。2026.4.0 之前，只有就座玩家自己客户端上的副本会应用座位动画。

## 战斗死亡动画：`Emote3` [#combat-death-animation-emote3]

在包含 [Combat System](/cck/components/combat-system) 的世界中，玩家被击倒时，其他玩家会看到该 avatar 播放死亡动画。其他玩家的客户端会将游戏自带的死亡动画片段替换到该 avatar 的 `Emote3` 槽位中，播放第 3 个槽位的动画，并在 Combat System 的 Respawn Time 结束后恢复原有的 `Emote3` 片段。该片段由游戏决定，世界和 avatar 均无法选择，佩戴者自己客户端上的 avatar 副本也不会播放该动画。播放期间，其他客户端上的副本会忽略佩戴者移动数据中的 `Grounded` 和 `Emote` 值。

## 游戏使用的动画层 [#layers-the-game-uses]

| 动画层名称 | 游戏对该层的处理 |
|------------|----------------------------|
| `Locomotion/Emotes` | 读取当前播放的动画片段，判断是否正在播放表情动作 |
| `LeftHand` | 表情动作播放期间将权重设为 `0`，结束时设为 `1` |
| `RightHand` | 与 `LeftHand` 相同 |
| `Toggles` | 不作处理，该名称仅用于默认控制器 |

如果 `Locomotion/Emotes` 层上播放的片段名包含 `Emote`，或与八个表情动作名称中的任一个相同（包括自定义覆盖片段名和留空槽位的默认名称，如 `Wave`、`Bow` 等），游戏就会将其视为表情动作。所有符合此条件的片段，包括自定义片段，在播放期间都会关闭两个手部动画层，以免手势干扰表情动作。第一个表情动作播放结束后，即使控制器原先设置了其他权重，游戏也会将两个手部动画层的权重保持在 `1`。

其他玩家客户端上的副本不检查当前播放的片段。佩戴者的客户端会通过移动数据告知其他客户端正在播放表情动作，接收端的 avatar 副本随即以相同方式调整手部动画层，停止跟随佩戴者的追踪姿势，由自身的 `Animator` 播放表情动作直至结束。

如需在 `Locomotion/Emotes` 层播放某个片段，同时保留手部动画层的效果，片段名应避开 `Emote`，也不能与任何表情动作同名。重命名片段时很容易破坏这一条件，将该片段放在单独的动画层上更稳妥。
