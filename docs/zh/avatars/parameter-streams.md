---
title: "参数流"
description: "CVR Parameter Stream 的所有流类型、CCK 保存的对应数字编号、各类型读取的数据及取值范围、应用模式，以及参数流在 avatar 上的行为。"
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "b1f0f46ba12b"
---

无需编写脚本，即可通过 [CVR Parameter Stream](/cck/components/cvr-parameter-stream) 将时间、静音状态、网络延迟或刚体速率等实时游戏数据写入 Animator 参数。本页列出了全部流类型及其在 CCK 中保存的数字编号、读取的数据和取值范围，随后介绍各应用模式。组件文档介绍了字段、更新条件，以及每类数据所需的其他组件。

## avatar 上的参数流 [#streams-on-an-avatar]

avatar 上的 CVR Parameter Stream 仅在佩戴者本地的副本上运行。游戏加载其他玩家的 avatar 副本时会移除该组件。对于 avatar，Inspector 窗口提供两种输出选项：

| Output | 写入目标 | 其他玩家能否看到变化 |
| --- | --- | --- |
| Avatar Animator | 通过与 Advanced Settings 菜单相同的写入机制修改 avatar 自身 `Animator` 的参数 | 是，前提是该参数具有同步槽位 |
| Sub Animator | 直接修改 avatar 内另一个 `Animator` 的参数 | 否 |

Avatar Animator 输出遵循[参数写入规则](/avatars/parameter-setters/)：跳过核心参数，将数值转换为参数的类型，并且仅在参数具有同步槽位时才将变化传给其他玩家（参见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)）。如果某个值只应在佩戴者的客户端上生效，例如仅供佩戴者查看的静音图标，可将参数名设为以 `#` 开头。

由于参数流只在佩戴者的客户端上运行，所有读取「本地玩家」的流类型读取的都是佩戴者的数据。在道具或世界中，只要组件的更新条件允许，每个客户端上的参数流都会读取各自的数据。因此，道具上的 Local Ping 会向每位观看者显示各自的网络延迟。

大多数类型每帧更新一次。写入 CVR Variable Buffer 的条目仅在低频更新时运行，每秒约两次。

## 时间 [#time]

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `0` | Time Seconds | 按本地时间计算，从当天零点起经过的秒数，小数部分精确到毫秒。 |
| `10` | Time Seconds Utc | 同上，按 UTC 计算。 |

## 头显状态、窗口焦点与缩放 [#headset-focus-and-zoom]

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `20` | Device Mode | VR 模式下为 `1`，桌面模式下为 `0`。 |
| `30` | Headset On Head | 头显的接近传感器检测到头显处于佩戴状态时为 `1`。 |
| `31` | Game Focused | 游戏窗口处于焦点状态时为 `1`。 |
| `40` | Zoom Factor | 当前桌面模式的视角缩放程度，未缩放时为 `0`，默认缩放时通过缓动达到 `0.5`。缩放时滚动鼠标滚轮可在 `0` 到 `0.9` 之间调节。 |
| `50` | Zoom Factor Curve | 与 Zoom Factor 的值相同。 |
| `130` | Time Since Headset Removed | 摘下头显后经过的秒数，佩戴时为 `0`。 |
| `131` | Time Since Game Unfocused | 游戏失去焦点后经过的秒数，处于焦点状态时为 `0`。 |
| `132` | Time Since AFK | 进入暂离状态后经过的秒数，未处于暂离状态时为 `0`。 |

## 眼球转动与口型同步 [#eyes-and-lip-sync]

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | avatar 左眼的注视方向，向内或向外（X）、向下或向上（Y），按眼球转动角度的限制归一化至 `-1` 到 `1`。 |
| `80`, `90` | Eye Movement Right X, Right Y | 右眼的对应数值。 |
| `100`, `110` | Eye Blinking Left, Right | 对应眼睛的闭合程度，范围为 `0` 到 `1`。 |
| `120` | Viseme Level | 口型同步的音量值，与核心参数 `VisemeLoudness` 相同。 |

## avatar 与本地玩家 [#avatar-and-local-player]

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | 游戏上次为本地玩家换上形象后经过的秒数。avatar 完成加载时会重新计时，每次开始切换 avatar 时换上的备用形象，以及作为预览佩戴的 Lookalike 也会使计时重新开始。在本地 avatar 上，计时从该 avatar 加载时开始。在道具或世界中，一开始切换 avatar 就会重新计时，因此较小的值无法证明新 avatar 已准备就绪。 |
| `150` | Local World Download Percentage | 正在下载即将加入的世界时为 `0` 到 `1`，其余时间为 `0`。 |
| `160` | Local FPS | 本地帧率，根据上一帧的耗时计算。 |
| `170` | Local Ping | 当前与该实例游戏服务器之间的网络延迟，未连接时为 `0`。 |
| `180` | Local Player Count | 实例内的玩家人数，包括本地玩家。 |
| `190` | Local Time Since First World Join | 本次会话首次加入世界后经过的秒数。 |
| `200` | Local Time Since World Join | 加入当前世界后经过的秒数。 |
| `210` | Local Player Muted | 麦克风静音或文字转语音正在准备或播放本地玩家的消息时为 `1`。 |
| `220` | Local Player Hud Enabled | 显示 HUD 时为 `1`。 |
| `230` | Local Player Nameplates Enabled | 显示其他玩家的头顶名牌时为 `1`。 |
| `240` | Local Player Height | Player Height 设置的值（以米为单位）除以 `1.084`。 |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | 对应手部使用的手柄类型编号，具体编号见组件文档。 |
| `260` | Local Player Full Body Enabled | 全身追踪处于启用状态时为 `1`。 |
| `265` | Local Player Eye Tracking | 游戏拥有本地玩家的眼动追踪数据时为 `1`。 |
| `266` | Local Player Mouth Tracking | 游戏拥有本地玩家的口部追踪数据时为 `1`。 |
| `400` | Avatar Height | 本地 avatar 的视点（眼睛）高度，单位为米，包含缩放的影响。 |
| `401` | Avatar Upright | 当前视点高度除以站立时的高度，范围为 `0` 到 `1`，因此蹲下、俯卧或倾身时数值会降低。 |

## 手部状态与输入 [#hands-and-input]

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | 扳机按压程度，范围为 `0` 到 `1`。桌面模式下左手的值始终为 `0`。 |
| `290`, `300` | Grip Left Value, Grip Right Value | 握持键的按压程度，范围为 `0` 到 `1`。桌面模式下左手的值始终为 `0`。 |
| `310`, `320` | Gripped Object Left, Gripped Object Right | 对应手部持有对象时为 `1`。桌面模式下，右手的值反映唯一可持有的对象的抓取状态，左手的值始终为 `0`。 |
| `1000` 到 `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | 本地玩家的载具操控输入。 |
| `1100`, `1101` | Input Movement X, Y | 本地玩家的移动输入，分别对应横向（X）和前后（Y）。 |
| `1110`, `1111` | Input Look X, Y | 本地玩家控制视角的原始输入。 |
| `1120` | Input Jump | 持续按下跳跃键时为 `1`。 |
| `1150`, `1151` | Input Gesture Left, Right | 对应手部的手势值，与 `GestureLeft` 和 `GestureRight` 相同（参见[手势](/avatars/hand-gestures/)）。 |

## Transform [#transform]

以下类型均读取 CVR Parameter Stream 组件所在对象的 Transform。

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `500` 到 `502` | Transform Global Position X, Y, Z | 世界空间位置。 |
| `510` 到 `512` | Transform Global Rotation X, Y, Z | 世界空间欧拉角，范围为 `0` 到 `360`。 |
| `513` 到 `515` | Transform Global Scale X, Y, Z | 世界空间缩放（近似值）。 |
| `520` 到 `522` | Transform Local Position X, Y, Z | 局部空间位置。 |
| `530` 到 `532` | Transform Local Rotation X, Y, Z | 局部空间欧拉角，范围为 `0` 到 `360`。 |
| `533` 到 `535` | Transform Local Scale X, Y, Z | 局部空间缩放。 |

## 流体区域 [#fluid-volumes]

在 avatar 上，这些类型读取佩戴者自身的状态。在道具上，则读取参数流所在 GameObject 或其父对象上的 [Physics Influencer](/cck/components/physics-influencer)。

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | 玩家浸没至肩部时（avatar）或道具处于流体中时为 `1`。 |
| `601` | Fluid Volume Depth | 玩家或道具在流体中的浸没深度。 |
| `602` | Fluid Volume Time Since Entered | 进入流体后经过的秒数。 |
| `603` | Fluid Volume Time Since Exit | 离开流体后经过的秒数。 |

## 实例与菜单 [#instance-and-menus]

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `1400` | Current Instance Type | 实例的隐私类型编号，具体编号见组件文档。 |
| `1401` | Is Private Instance | 处于私有实例时为 `1`。 |
| `1402` | Is Public Instance | 实例为非私有类型时为 `1`。 |
| `1403` | Is Group Instance | 处于群组实例时为 `1`。 |
| `3000` | Is Any Menu Open | 任一游戏菜单打开时为 `1`。 |
| `3001` | Is Main Menu Open | Main Menu 打开时为 `1`。 |
| `3002` | Is Quick Menu Open | Quick Menu 打开时为 `1`。 |
| `10000` | ChatBox Is Typing | 本地玩家的输入状态指示显示时为 `1`。 |

## 物理、载具、战斗与导航 [#physics-vehicles-combat-and-navigation]

以下每种类型均读取参数流所在 GameObject 或其父对象上的对应组件。如果缺少该组件，则始终为 `0`。

| ID | Inspector 中的名称 | 读取来源 | 取值 |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | 速率，单位为米每秒。 |
| `1601` 到 `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | 世界空间速度。 |
| `1604` 到 `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | 刚体局部空间中的速度。 |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | 每秒速度变化量的大小。 |
| `1611` 到 `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | 世界空间加速度。 |
| `1614` 到 `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | 局部空间加速度。 |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | 前向速度。 |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | 速度系数。 |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | 任一车轮接地时为 `1`。 |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | 对应车轮接地时为 `1`。 |
| `1721` | WheelController/RPM | CVR Wheel Controller | 对应车轮的转速（每分钟转数）。 |
| `1800` 到 `1802` | Current Health, Current Armor, Current Shield | avatar 读取世界的 [Combat System](/cck/components/combat-system)，道具读取 [Object Health](/cck/components/object-health) | 当前对应数值。 |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | 速率。 |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | 路径上的剩余距离。 |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | 导航代理具有路径时为 `1`。 |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | 处于网格外连接上时为 `1`。 |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | 存在有效连接时，读取当前连接的类型。 |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | 对应脚部接地时为 `1`。 |

## 所有者、种子与玩家颜色 [#owner-seeds-and-player-colours]

这些类型适用于 avatar 和道具，在世界中始终为 `0`。所有者指 avatar 的佩戴者或道具的生成者。

| ID | Inspector 中的名称 | 取值 |
|----|----------------|-------|
| `90000` | Seed Owner | 所有者用户 ID 的 CRC32 值，在每个客户端上均相同。 |
| `90001` | Seed Instance | 道具实例 ID 的 CRC32 值，仅适用于道具。 |
| `90010` | Is Owner | 本地玩家生成的道具为 `1`，其他玩家生成的道具为 `0`。在 avatar 上始终为 `1`，因为参数流只在佩戴者本地的副本上运行。 |
| `90100` 到 `90102` | Owner Primary Color R, G, B | 所有者的玩家主色，每个通道的取值范围为 `0` 到 `1`。 |
| `90103` 到 `90105` | Owner Secondary Color R, G, B | 所有者的辅色。 |
| `90106` 到 `90108` | Owner Emission Color R, G, B | 所有者的自发光颜色。如果所有者选择以主色作为自发光颜色，则读取主色，否则读取辅色。 |

CRC32 是最大约为 43 亿的整数。浮点数只能精确表示约 1670 万以内的所有整数，而半数 CRC32 值完全超出了 Int 参数的范围。因此应配合下文的 `Mod` 模式使用种子，该模式直接对整数运算。例如，对 Seed Owner 使用 `Mod`，将静态值设为 `4`，即可为每位玩家得到一个稳定的 `0` 到 `3` 的值。如果所有者不在实例内，则读取 ChilloutVR 的默认颜色。

## 应用模式 [#application-modes]

每个条目在写入前，会根据所选模式将参数流读到的值与常量（Static Value）或目标的当前值进行运算。

| ID | 模式 | 结果 |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | 结果为 `1` 的条件分别是 `value` 小于、小于或等于、等于、大于或等于、大于 `static`，否则为 `0` |
| `141` | Mod | `value % static`，取 `static` 的绝对值，最小按 `0.0001` 计算。对于 Seed Owner 和 Seed Instance，以 `static` 的绝对值舍去小数部分后作为除数进行整数取余，除数最小按 `1` 计算。 |
| `151` | Pow | `value` 的 `static` 次幂 |

CCK 仅在模式 ID 以 `1` 结尾时显示 Static Value 字段。四种 `Current` 模式在每次更新时均读取目标的当前值。Avatar Animator 读取本地 avatar 的参数值（布尔值按 `1` 或 `0` 读取），`Animator` 读取指定参数的浮点值，Variable Buffer 读取缓冲区的值，自定义浮点值则读取对应的同步值。在构建版本 27541677（2026-12-20）之前，`Animator` 目标在此处始终读到 `0`，SubtractWithCurrent 对所有目标均读到 `0`。
