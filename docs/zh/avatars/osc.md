---
title: "OSC 与 OSCQuery"
description: "当前游戏版本中 ChilloutVR 收发的所有 OSC 地址，涵盖 avatar 参数、avatar 和预设切换、双眼高度、输入、ChatBox 和面部追踪，以及端口、启动参数和 OSCQuery。"
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

ChilloutVR 内置轻量的 OSC 服务器。本机程序可通过 OSC 驱动 avatar 参数、切换 avatar、控制玩家移动或在 ChatBox 中输入文字，游戏也会向这些程序报告 avatar 参数值。制作搭配 OSC 工具使用的 avatar，或编写面部追踪、心率、音乐可视化和手柄控制等工具时，可查阅此处的接口说明。面部追踪参数名称和二进制数据块详见 [OSC 面部追踪](/avatars/osc-face-tracking/)。

## OSC 启用设置 [#turning-osc-on]

**Settings > Implementation > OSC > Enable OSC**（设置键 `ImplementationOSCServerEnabled`）默认开启。切换后服务器立即启动或停止，无需重启游戏。使用 `--safe-mode` 启动游戏会关闭并保存此设置，退出安全模式后需重新启用。

同一设置区下还有 **Enable Verbose Logging**（`ImplementationOSCVerboseLoggingEnabled`，默认关闭）。启用后，游戏日志会记录收到和发出的每条消息、未被任何模块接收的消息，以及拒绝数值的原因。工具没有响应时，可先启用此项排查。

## 端口、主机和启动参数 [#ports-host-and-launch-arguments]

游戏在所有网络接口上监听 UDP，并通过同一套接字发送消息，因此回复来自监听端口。

| 项目 | 默认值 | 启动参数 | 接受的值 |
| --- | --- | --- | --- |
| 监听端口（游戏接收） | `9000` | `--osc-listener-port=<port>` | `1` 到 `65535` |
| 发送地址（游戏发送） | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP 地址，或在启动时解析一次的主机名（取第一个地址） |
| 发送端口 | `9001` | `--osc-sender-port=<port>` | `1` 到 `65535` |
| OSCQuery 服务名称前缀 | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | 任意非空文本 |

无效或超出范围的值会记入日志并忽略，游戏仍采用默认值。如果端口 9000 已被其他程序占用，服务器将无法启动，日志会提示通过 `--osc-listener-port=` 选择其他端口。可在 Steam 中打开游戏的 **Properties > General > Launch Options** 添加启动参数，例如 `--osc-listener-port=9010 --osc-sender-port=9011`。

## OSCQuery [#oscquery]

OSC 服务器启动时，游戏也会启动 OSCQuery 服务，由 `OSCQuery.dll` 中的 `ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` 实现。服务名称由前缀、连字符和六位随机十六进制字符组成，例如 `ChilloutVR-GameClient-3FA91C`，每次启动服务器都会变化。`--osc-query-prefix=` 只会替换前缀，随机后缀始终会附加。若 OSC 应用查找特定的服务名称而无法识别 ChilloutVR，可调整前缀。

游戏通过 mDNS 发布 `_oscjson._tcp`（HTTP 服务器）和 `_osc._udp`（OSC 监听端口）两项服务，均位于 `127.0.0.1`，供同一台电脑上的应用发现。启动时，HTTP 服务器会选择一个空闲的 TCP 端口，并在以 `Starting OSCQuery Server on` 开头的日志行中记录。

| HTTP 请求 | 返回内容 |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`、`OSC_IP`（`127.0.0.1`）、`OSC_PORT`（监听端口）、`OSC_TRANSPORT`（`UDP`）及支持的扩展（`ACCESS`、`RANGE`、`TYPE`、`VALUE`） |
| `GET /` | 完整的地址树，包含 `avatar`、`input` 和 `chatbox` 节点 |
| `GET /avatar` 及其下的任意节点 | 对应节点，例如 `/avatar/parameters/<name>` 或 `/avatar/eyeheight` |
| `GET /input` 和 `/input/<name>` | 输入节点或单个输入项 |

每个节点都有 `FULL_PATH`、`ACCESS`（`0` 无权限、`1` 只读、`2` 只写、`3` 可读写）、`TYPE`（`f`、`i`、`T` 或 `s`）和 `VALUE`，部分节点还有 `DESCRIPTION` 和 `RANGE`。每次加载 avatar 时，游戏都会重建 avatar 节点。`VALUE` 提供参数的实时值，不允许写入的参数其 `ACCESS` 为 `1`。

游戏也会发现其他发布 `_oscjson._tcp` 服务的应用，读取各应用的 `?HOST_INFO` 和根地址树，并在向常规发送地址发送消息的同时，将每条出站消息发送到该应用的 `OSC_IP` 和 `OSC_PORT`。`/avatar` 下的消息只会发给地址树中有 `avatar` 节点的应用。应用退出 mDNS 后，游戏会停止向其发送。

## 数值类型 [#value-types]

| OSC 类型 | 标记 | 游戏中的用途 |
| --- | --- | --- |
| 32 位浮点数 | `f` | 浮点参数、输入轴、双眼高度 |
| 32 位整数 | `i` | 整数参数、表情动作和切换状态值 |
| 布尔值 | `T` 或 `F` | 布尔参数、按钮、ChatBox 标志 |
| 字符串 | `s` | avatar ID、预设名称、ChatBox 文本、avatar 名称 |
| 二进制数据块 | `b` | 面部追踪数据块 |
| 无参数 | | 向 `/avatar/parameters/<name>` 发送无参数消息会写入 `1` |

游戏接受 OSC 消息包，并将其拆为单条消息。`/avatar/parameters/` 和 `/input/` 等地址前缀匹配时不区分大小写。消息在网络线程上排队，主线程每帧应用一次。队列达到上限时（每种参数类型 8192 条、每种输入类型 1024 条），超出的消息会被丢弃。

## Avatar 地址 [#avatar-addresses]

这些地址由 `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` 处理，仅影响本地玩家自己的 avatar。

### 接收地址 [#received]

| 地址 | 参数 | 效果 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | 单个 `f`、`i` 或 `T`/`F`，也可无参数 | 写入参数 `<name>`，详见下文。 |
| `/avatar/change` | `s` 类型的 avatar ID（GUID） | 切换到指定 avatar。上次通过 OSC 切换后的 3 秒内，或字符串不是 GUID 时，忽略消息。 |
| `/avatar/profile/change` | `s` 类型的预设名称 | 加载相应的高级 Avatar 设置预设。`default` 加载默认值，未知名称会被记录并忽略。 |
| `/avatar/eyeheight` | `f` 类型的米数 | 设置双眼高度，见[缩放](#scaling)。 |

### 发送地址 [#sent]

| 地址 | 类型 | 发送时机 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | 与参数类型匹配的 `f`、`i` 或 `T`/`F` | 参数获得新值时，详见下文。 |
| `/avatar/change` | `s` | avatar 完成加载或当前使用的眼部、口部追踪模块发生变化时。 |
| `/avatar/avatarfullfacetracking` | `T`/`F` | 每次发送 `/avatar/change` 后立即发送。 |
| `/avatar/profile/change` | `s` | avatar 加载或预设切换时发送，无活动预设时为 `default`。 |
| `/avatar/eyeheight` | `f` | avatar 加载或双眼高度变化时。 |
| `/avatar/eyeheightmin`、`/avatar/eyeheightmax` | `f` | avatar 加载或世界缩放规则变化时。 |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | 与上一项相同。 |

### OSCQuery 专用地址 [#oscquery-only]

`/avatar/name` 是包含当前 avatar 名称的只读字符串。游戏不会主动发送对应消息，可通过 OSCQuery 读取，avatar 节点重建时会刷新该值。`/avatar/avatarfullfacetracking` 也可通过 OSCQuery 读取。

### 参数 [#parameters]

`/avatar/parameters/` 后的文本必须与 Animator 参数名称完全一致，包括大小写和斜杠。例如，`/avatar/parameters/v2/JawOpen` 指向名为 `v2/JawOpen` 的参数。游戏会在本地 avatar 的 Animator 中查找该名称。如果 avatar 未声明该参数，消息会被丢弃，即使开启详细日志也不会报错。浮点数仍会传给面部追踪模块，所以即使 avatar 没有声明所有表情，OSC 面部追踪也能工作，详见 [OSC 面部追踪](/avatars/osc-face-tracking/)。带有多个参数或字符串参数的消息会被拒绝。

游戏会按参数声明的类型转换数值。

| 参数类型 | OSC 写入值 |
| --- | --- |
| Float | 保留原数值，`T` 转为 `1`，`F` 转为 `0` |
| Int | 将数值舍入到最接近的整数 |
| Bool | 数值大于或等于 `0.5` 时为 `true` |
| Trigger | 数值大于或等于 `0.5` 时触发，否则重置 |

每次写入都以 `OSC` 为来源调用 `PlayerSetup.ChangeAnimatorParam`，与高级 Avatar 设置菜单的写入路径相同，因此也会更新菜单。详见[参数写入方式](/avatars/parameter-setters/)。变更是否同步到其他玩家取决于参数本身。

| 参数 | OSC 写入结果 | 其他玩家是否可见 |
| --- | --- | --- |
| 已启用高级 Avatar 设置的 avatar 上名称普通且在同步预算内的参数 | 应用 | 是 |
| 名称以 `#` 开头 | 应用 | 否，仅本地生效 |
| Trigger | 应用 | 否，触发器从不同步 |
| 超出同步预算，或 avatar 未启用高级 Avatar 设置 | 应用 | 否 |
| 核心参数（如 `GestureLeft`、`Grounded`）或由动画曲线控制的参数 | 忽略 | |

相关规则见 [Animator 参数](/avatars/animator-parameters/)和 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。通过 OSC 写入的值不会保存在预设中。

出站参数消息来自 Animator 管理器的变更事件。凡经由管理器获得新值的已声明参数，游戏都会报告，包括 `GestureLeft`、`MovementY` 等核心参数，以及由菜单、Animator 驱动器、参数流、Lua 和 OSC 更改的值。经 OSC 写入的值也会回传。接触检测、传感器和 WASM 直接写入 Unity `Animator` 的值不会报告。只有参数值与上次发送的值不同时才会发送。切换 avatar 时会清除发送记录，因此新 avatar 的参数写入后会重新报告。

## 缩放 [#scaling]

`/avatar/eyeheight` 通过 `ABI_RC.Systems.AvatarScaling.UniversalScaling` 请求以米为单位的双眼高度，来源为 `External`。当 `/avatar/eyeheightscalingallowed` 为假（世界已关闭手动缩放），或数值不是有限值时，游戏会忽略请求。若世界设置了上下限，游戏会将高度限制在该范围内，否则限制在 `0.01` 到 `10000` 米之间。此范围比游戏内滑动条允许的 `0.2` 到 `5` 米更宽。世界未设置限制时，`/avatar/eyeheightmin` 和 `/avatar/eyeheightmax` 报告的是滑动条的范围。

## 面部追踪 [#face-tracking]

`/tracking/face/v1` 接受单个恰好为 102 字节的二进制数据块作为参数，每个 Unified Expressions 表情占 1 字节。其他格式均忽略，每帧只使用最新的数据块。OSC 眼部和口部追踪模块会读取该数据。面部追踪浮点值也可通过 `/avatar/parameters/` 接收。

当前 avatar 支持面部追踪、没有名称以 `v2/` 开头或包含 `/v2/` 的同步参数，且 OSC 眼部或口部追踪模块正在运行时，游戏会将 `/avatar/avatarfullfacetracking` 作为 `true` 发送。发送端可根据此标志选择发送二进制数据块或逐项发送参数。表情顺序、参数名称和 OSCQuery 列出的额外 `v2/` 条目见 [OSC 面部追踪](/avatars/osc-face-tracking/)。

## 输入地址 [#input-addresses]

`/input/<name>` 向 `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC` 提供输入。该模块可与键盘和手柄同时使用，名称匹配不区分大小写。每个输入值会保持到收到新值为止，因此按钮会持续按下，直至收到 `F` 或 `0`。

### 输入轴 [#axes]

输入轴接受浮点数、整数或数字字符串，取值限制在 `-1` 到 `1`。

| 名称 | 效果 |
| --- | --- |
| `Horizontal` | 向左（负值）或向右（正值）移动。 |
| `Vertical` | 向后（负值）或向前（正值）移动，也作为加速和制动输入。 |
| `LookHorizontal` | 左右转向，仅限桌面模式。 |
| `LookVertical` | 向下或向上看，仅限桌面模式，按鼠标灵敏度缩放。 |
| `MoveHoldFB` | 滚动值，用于推拉手持物体。 |
| `GripLeftValue`、`GripRightValue` | 模拟握持值，进一步限制在 `0` 到 `1`。 |

### 按钮 [#buttons]

按钮接受 `T`/`F`、整数 `0` 或 `1`、浮点数 `0` 或 `1`，以及字符串 `0`、`1`、`true` 或 `false`。其他值均被拒绝。大多数按钮在按下时生效，即由关闭切换为开启时。

| 名称 | 效果 |
| --- | --- |
| `MoveForward`、`MoveBackward`、`MoveLeft`、`MoveRight` | 按住时移动，该输入与输入轴叠加。 |
| `LookLeft`、`LookRight`、`ComfortLeft`、`ComfortRight` | 按住时转向，仅限桌面模式。 |
| `Jump` | 按住时跳跃，在飞行模式下也可上升。 |
| `Run` | 按住时冲刺。 |
| `Crouch`、`Prone` | 按下时切换蹲伏或趴下状态。按住 `Crouch` 在飞行时还会下降。 |
| `UseLeft`、`UseRight` | 使用对应的手交互（扳机）。 |
| `GrabLeft`、`GrabRight` | 使用对应的手抓握，`GrabLeft` 仅在 VR 中有效。 |
| `DropLeft`、`DropRight` | 强制丢下手持拾取物。桌面模式下，两者都会丢下同一个当前手持物体。 |
| `QuickMenuToggleLeft` | 打开或关闭快捷菜单。 |
| `QuickMenuToggleRight` | 打开或关闭主菜单。 |
| `Voice` | 模拟语音键，同时传递按下事件和按住状态，因此支持按键说话和开关模式。 |
| `IndependentHeadTurn` | 按住时独立转头，快速按两次可切换开关。 |
| `Zoom` | 按住时缩放视野。 |
| `Reload` | 重新加载菜单和 HUD。 |
| `ToggleNameplates`、`ToggleHUD` | 切换名牌或 HUD 的显示。 |
| `SwitchMode` | 当前版本接受该输入，但没有对应行为。 |
| `ToggleFlightMode` | 切换飞行模式。 |
| `Respawn` | 重生。 |
| `ToggleCamera` | 切换便携摄像机。 |
| `ToggleSeated` | 切换坐姿游玩模式。 |
| `PanicButton` | 隐藏其他所有玩家的 avatar 并移除所有道具，可能需要重新加入实例才能恢复。 |
| `QuitGame` | 退出游戏。 |

### 数值输入 [#values]

数值输入接受浮点数、整数或数字字符串，仅当收到的值与上次不同才会应用。

| 名称 | OSCQuery 类型 | 效果 |
| --- | --- | --- |
| `Emote` | `i` | 播放对应编号的表情动作。初始值为 `-1`，因此首次收到 `0` 也算作变化。 |
| `Toggle` | `i` | 设置切换状态。 |
| `GestureLeft`、`GestureRight` | `f` | 设置对应手的手势值，取值见[手势](/avatars/hand-gestures/)。 |

OSCQuery 将全部 44 个输入名称列在 `/input` 下，均为只写节点。

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` 处理两个地址。两者均要求启用 ChatBox，同时开启 **Settings > Audio & Comms > ChatBox > Enable OSC Msgs**（`ChatBoxOSCMessagesEnabled`，默认开启）。关闭此项的玩家也不会看到他人发来的 OSC 消息，除非为特定用户单独设置例外。

| 地址 | 参数 | 效果 |
| --- | --- | --- |
| `/chatbox/input` | `s` 消息文本、`T`/`F` 是否立即发送，随后可选传入 `T`/`F` 是否播放提示音（默认关）、`T`/`F` 是否在 ChatBox 气泡中显示（默认开）、`T`/`F` 是否在历史记录中显示（默认关） | 不立即发送时，打开已填入文本的键盘。立即发送时，直接发送消息。 |
| `/chatbox/typing` | `T`/`F` 是否正在输入，随后可选传入 `T`/`F` 是否播放提示音（默认关） | 显示或隐藏玩家头顶的输入状态指示。 |

标志必须是布尔值，整数会被拒绝。通过这些地址发送的消息遵循 `ABI_RC.Systems.ChatBox.ChatBoxNetwork` 中的常规 ChatBox 限制：最多 256 个字符，编码后最多 1300 字节，任意 10 秒内最多 4 条消息，超出的消息会被直接丢弃。换行和制表符之外的控制字符会被移除。其他玩家看到的 OSC 消息会显示在蓝绿色气泡中。
