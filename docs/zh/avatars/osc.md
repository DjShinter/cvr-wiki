---
title: "OSC 与 OSCQuery"
description: "ChilloutVR 监听和发送的全部 OSC 地址：avatar 参数与切换、输入、ChatBox 和面部追踪，以及端口和 OSCQuery。"
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

ChilloutVR 运行一个小型 OSC 服务器，使电脑上的程序可以驱动 avatar 参数、切换 avatar、控制玩家移动和在 ChatBox 中输入文字，游戏也会向这些程序回传 avatar 的参数值。为 OSC 工具（如面部追踪、心率监测、音乐可视化和控制器应用）制作 avatar，或开发这类工具时，可以参考本页。面部追踪参数名及面部追踪数据块详见 [OSC 面部追踪](/avatars/osc-face-tracking/)。

## 启用 OSC [#turning-osc-on]

开关位于 Settings > Implementation > OSC > Enable OSC（设置项 `ImplementationOSCServerEnabled`），默认开启。切换开关后，服务器立即启动或停止，无需重启游戏。使用 `--safe-mode` 启动游戏时，游戏会关闭此设置并保存，因此退出安全模式后需要重新开启。此时日志会显示 `OSC has been disabled in the settings, this happens when starting the game in safe mode.`。

同一设置页面上还有 Enable Verbose Logging（`ImplementationOSCVerboseLoggingEnabled`，默认关闭）。开启后，游戏日志会记录所有收到和发出的消息、服务器未能处理的消息，以及拒绝某个值的原因。如果工具似乎没有生效，首先开启此项，[配置测试](#testing-your-setup)中列出了需要查找的日志。

## 端口、主机与启动参数 [#ports-host-and-launch-arguments]

游戏在所有网络接口上监听 UDP，并通过同一个套接字发送消息，因此回复来自监听端口。

| 项目 | 默认值 | 启动参数 | 可接受的值 |
| --- | --- | --- | --- |
| 监听端口（游戏接收消息） | `9000` | `--osc-listener-port=<port>` | `1` 到 `65535` |
| 发送地址（游戏发送消息） | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP 地址或主机名，主机名在启动时解析一次（采用第一个地址） |
| 发送端口 | `9001` | `--osc-sender-port=<port>` | `1` 到 `65535` |
| OSCQuery 服务名称前缀 | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | 任意非空文本 |

无效或超出范围的值会被记录到日志并忽略，游戏仍使用默认值。如果 9000 端口已被其他程序占用，服务器将无法启动，日志会提示使用 `--osc-listener-port=` 选择其他端口。在 Steam 中打开游戏的属性 > 通用 > 启动选项，添加启动参数，例如 `--osc-listener-port=9010 --osc-sender-port=9011`。

## OSCQuery [#oscquery]

OSC 服务器启动时，游戏也会启动 OSCQuery 服务。服务名称由前缀、连字符和六位随机十六进制数字组成，例如 `ChilloutVR-GameClient-3FA91C`，每次启动服务器时都会变化。`--osc-query-prefix=` 只替换前缀，随机后缀始终会添加。如果某个 OSC 应用按特定服务名称查找且无法识别 ChilloutVR，可以尝试修改前缀。

游戏通过 mDNS 广播两项服务：`_oscjson._tcp`（HTTP 服务器）和 `_osc._udp`（OSC 监听端口），两者地址均为 `127.0.0.1`，因此服务发现适用于同一台电脑上的应用。游戏在启动时选择一个空闲 TCP 端口作为 HTTP 端口，并写入以 `Starting OSCQuery Server on` 开头的日志行。

| HTTP 请求 | 返回内容 |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`、`OSC_IP`（`127.0.0.1`）、`OSC_PORT`（监听端口）、`OSC_TRANSPORT`（`UDP`）和支持的扩展项（`ACCESS`、`RANGE`、`TYPE`、`VALUE`） |
| `GET /` | 完整地址树，包含 `avatar`、`input` 和 `chatbox` 节点 |
| `GET /avatar` 及其下的任意节点 | 对应节点，例如 `/avatar/parameters/<name>` 或 `/avatar/eyeheight` |
| `GET /input` 和 `/input/<name>` | 输入节点或单个输入项 |

每个节点都有 `FULL_PATH`、`ACCESS`（`0` 无访问权限、`1` 只读、`2` 只写、`3` 可读写）、`TYPE`（`f`、`i`、`T` 或 `s`）、`VALUE`，部分节点还有 `DESCRIPTION` 和 `RANGE`。每次加载 avatar 时都会重建 avatar 节点，因此 `VALUE` 包含实时参数值，游戏不允许写入的参数，其 `ACCESS` 为 `1`。`/avatar/profile/change` 在 `RANGE` 中列出当前 avatar 的预设名称。

游戏也会查找其他通过 mDNS 广播 `_oscjson._tcp` 的应用。对于每个应用，游戏读取 `?HOST_INFO` 和根地址树，之后除了正常发送地址外，还会将所有发出的消息发送到该应用的 `OSC_IP` 和 `OSC_PORT`。`/avatar` 下的消息只会发给地址树中包含 `avatar` 节点的应用。当应用退出 mDNS 服务发现时，游戏会停止向其发送消息。

游戏会跳过名称以 `ChilloutVR-GameClient` 开头的服务（不区分大小写），因为这些服务属于其他 ChilloutVR 客户端，例如同一台电脑上的第二个客户端。游戏不会向其发送消息，并记录 `Ignoring the service <name> because it's another ChilloutVR client`。使用不同的 `--osc-query-prefix=` 启动的客户端不符合此判断条件，游戏会将其当作普通应用处理。

## 值类型 [#value-types]

| OSC 类型 | 类型标签 | 游戏中的用途 |
| --- | --- | --- |
| 32 位浮点数 | `f` | 浮点参数、输入轴、眼睛高度 |
| 32 位整数 | `i` | 整数参数、表情动作和切换状态值 |
| 布尔值 | `T` 或 `F` | 布尔参数、按钮、ChatBox 标志 |
| 字符串 | `s` | avatar ID、预设名称、ChatBox 文本、avatar 名称 |
| 二进制数据块 | `b` | 面部追踪数据块 |
| 无参数 | | 不带参数的 `/avatar/parameters/<name>` 消息会写入 `1` |

游戏支持 OSC 消息包（Bundle），会将其拆分为各条消息。`/avatar/parameters/` 和 `/input/` 等地址前缀的匹配不区分大小写。游戏每帧按类别处理一次收到的消息。同一类别中的消息（例如浮点参数写入）按接收顺序生效，但不同类别分批处理，因此不要依赖同一帧内整数和浮点数写入之间的顺序。如果一帧内收到同一类型的参数消息超过 8192 条（同一类别的输入消息超过 1024 条），超出部分将被丢弃，每帧中只有前 128 个浮点值还会发送给面部追踪模块。

## Avatar 地址 [#avatar-addresses]

这些地址只会影响本地 avatar。

### 接收 [#received]

| 地址 | 参数 | 效果 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | 一个 `f`、`i` 或 `T`/`F`，也可不带参数 | 写入参数 `<name>`，见下文。 |
| `/avatar/change` | `s` avatar ID（GUID） | 切换为指定的 avatar，并记录 `Received OSC command to change avatar to <id>. Changing...`。上一次通过 OSC 切换 avatar 后的 3 秒内，游戏会忽略该消息（日志会提示仍处于冷却时间），文本不是 GUID 时也会忽略。 |
| `/avatar/profile/change` | `s` 预设名称 | 加载相应的 Advanced Avatar Settings 预设。`default` 加载默认值。未知名称会被忽略，日志会列出当前 avatar 的预设名称。 |
| `/avatar/eyeheight` | `f`，单位为米 | 设置眼睛高度，见[缩放](#scaling)。 |

### 发送 [#sent]

| 地址 | 类型 | 发送时机 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`、`i` 或 `T`/`F`，与参数类型一致 | 每当参数值变化时，见下文。 |
| `/avatar/change` | `s` | avatar 加载完成时，以及当前使用的眼动或口部追踪模块发生变化时。 |
| `/avatar/avatarfullfacetracking` | `T`/`F` | 每次发送 `/avatar/change` 后立即发送。 |
| `/avatar/profile/change` | `s` | avatar 加载时和每次切换预设时发送，无活动预设时为 `default`。 |
| `/avatar/eyeheight` | `f` | avatar 加载时和眼睛高度变化时。 |
| `/avatar/eyeheightmin`、`/avatar/eyeheightmax` | `f` | avatar 加载时和离开世界时。始终报告 `0.2` 和 `5`，即游戏内滑动条的范围，因为当前游戏版本不允许世界自定义范围。 |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | 同上。当前游戏版本始终为 `true`。 |

### 仅 OSCQuery 可用 [#oscquery-only]

`/avatar/name` 是包含当前 avatar 名称的只读字符串。游戏不会主动将其作为消息发送，需通过 OSCQuery 读取，avatar 节点重建时会刷新此值。`/avatar/avatarfullfacetracking` 也可通过 OSCQuery 读取。

### 参数 [#parameters]

`/avatar/parameters/` 后的文本必须与 Animator 参数名完全一致，包括斜杠（`/avatar/parameters/v2/JawOpen` 对应名称为 `v2/JawOpen` 的参数）和大小写。游戏会在本地 avatar 的 Animator 中查找该名称。如果 avatar 未声明该参数，即使开启详细日志，消息也会被直接丢弃而不会报错。但浮点值仍会交给面部追踪模块，因此即使 avatar 没有为每个表情声明参数，OSC 面部追踪也能正常工作（见 [OSC 面部追踪](/avatars/osc-face-tracking/)）。含有多个参数或字符串参数的消息会被拒绝。

游戏会将收到的值转换为 Animator 中声明的参数类型。

| 参数类型 | OSC 写入的值 |
| --- | --- |
| Float | 原始数值，`T` 为 `1`，`F` 为 `0` |
| Int | 舍入到最接近的整数 |
| Bool | `true`（数值大于或等于 `0.5` 时） |
| Trigger | 数值大于或等于 `0.5` 时触发，否则重置 |

OSC 和 Advanced Avatar Settings 菜单使用相同的参数写入方式，因此菜单也会随之更新（详见[参数写入方式](/avatars/parameter-setters/)）。参数变化是否同步给其他玩家取决于参数本身。

| 参数 | OSC 写入 | 其他玩家是否可见 |
| --- | --- | --- |
| avatar 已启用 Advanced Avatar Settings，使用普通参数名且未超出同步预算 | 生效 | 是 |
| 名称以 `#` 开头 | 生效 | 否，仅本地 |
| Trigger | 生效 | 否，Trigger 从不同步 |
| 超出同步预算，或 avatar 未启用 Advanced Avatar Settings | 生效 | 否 |
| 核心参数（如 `GestureLeft`、`Grounded` 等）或由动画曲线控制的参数 | 忽略 | |

表中的规则见 [Animator 参数](/avatars/animator-parameters/)和 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。通过 OSC 写入的值不会自动保存到预设中，保存预设时，游戏会存储各菜单项当时的数值。

每当已声明的参数通过游戏自身的参数写入方式发生实际变化，游戏都会报告该值。这包括 `GestureLeft` 或 `MovementY` 等核心参数、菜单操作、Animator Driver、参数流、触发器、Lua，以及通过 OSC 写入后回传的值。重复写入上次的值或直接设置 Unity 的 `Animator` 均不会触发报告。只有参数值与上次发送的值不同时，游戏才会发送该参数。更换 avatar 时会清除这一记录，因此新加载的 avatar 会在各参数被写入时重新报告数值。

## 缩放 [#scaling]

`/avatar/eyeheight` 用于设定以米为单位的眼睛高度。非有限数值会被忽略，其余数值限制在 `0.01` 到 `10000` 米之间。这比游戏内滑动条允许的 `0.2` 到 `5` 米范围更宽，`/avatar/eyeheightmin` 与 `/avatar/eyeheightmax` 报告的是滑动条的范围。当前游戏版本不允许世界缩小任一范围（见[范围](/avatars/scaling-and-culling/#range)）。[缩放与剔除](/avatars/scaling-and-culling/)说明了游戏如何根据高度确定 avatar 的缩放比例。

## 面部追踪 [#face-tracking]

`/tracking/face/v1` 接收一个长度恰好为 102 字节的二进制数据块参数，每个 Unified Expressions 表情占 1 字节。其他格式均会被忽略，每帧只使用最新的数据块。OSC 眼动和口部追踪模块会读取该数据。面部追踪浮点值也可通过 `/avatar/parameters/` 接收。

游戏发送的 `/avatar/avatarfullfacetracking` 在以下条件同时满足时为 `true`：当前 avatar 有 [CVR Face Tracking](/cck/components/cvr-face-tracking) 组件，没有名称以 `v2/` 开头或包含 `/v2/` 的同步参数，且 OSC 眼动或口部追踪模块正在运行。发送端可读取此标志，选择发送数据块或逐项发送参数。数据块的字节顺序、参数名和 OSCQuery 额外列出的 `v2/` 条目见 [OSC 面部追踪](/avatars/osc-face-tracking/)。

## 输入地址 [#input-addresses]

`/input/<name>` 提供一种可与键盘和手柄同时使用的输入方式。名称匹配不区分大小写。每个输入值都会保持到收到新值为止，因此按钮会持续按下，直到收到 `F` 或 `0`。

### 输入轴 [#axes]

输入轴接受浮点数、整数或数字字符串，取值限制在 `-1` 到 `1`。

| 名称 | 效果 |
| --- | --- |
| `Horizontal` | 向左（负值）或向右（正值）移动。 |
| `Vertical` | 向后（负值）或向前（正值）移动，同时提供加速和制动输入。 |
| `LookHorizontal` | 左右转向，仅限桌面模式。 |
| `LookVertical` | 向下或向上看，仅限桌面模式，按鼠标灵敏度调整幅度。 |
| `MoveHoldFB` | 滚动值，用于推拉手持物体。 |
| `GripLeftValue`、`GripRightValue` | 模拟握持值，进一步限制在 `0` 到 `1`。 |

### 按钮 [#buttons]

按钮接受 `T`/`F`、整数 `0` 或 `1`、浮点数 `0` 或 `1`，以及字符串 `0`、`1`、`true` 或 `false`。其他值均会被拒绝。大多数按钮在按下时生效，即状态从关闭变为开启时。

| 名称 | 效果 |
| --- | --- |
| `MoveForward`、`MoveBackward`、`MoveLeft`、`MoveRight` | 按住时移动，与输入轴的值叠加。 |
| `LookLeft`、`LookRight`、`ComfortLeft`、`ComfortRight` | 按住时转向，仅限桌面模式。 |
| `Jump` | 按住时跳跃，飞行模式下也可上升。 |
| `Run` | 按住时冲刺。 |
| `Crouch`、`Prone` | 按下时切换蹲伏或趴下状态。飞行时按住 `Crouch` 还可下降。 |
| `UseLeft`、`UseRight` | 用对应的手交互（扳机）。 |
| `GrabLeft`、`GrabRight` | 用对应的手抓握。`GrabLeft` 仅在 VR 中有效。 |
| `DropLeft`、`DropRight` | 强制放下手持拾取物。桌面模式下，两者都会放下当前手持的同一个物体。 |
| `QuickMenuToggleLeft` | 打开或关闭快捷菜单。 |
| `QuickMenuToggleRight` | 打开或关闭主菜单。 |
| `Voice` | 模拟语音键，同时传递按下事件和持续按住的状态，因此支持按键说话和开关模式。 |
| `IndependentHeadTurn` | 按住时独立转头，快速按两次可切换其开关状态。 |
| `Zoom` | 按住时缩放视野。 |
| `Reload` | 重新加载菜单和 HUD。 |
| `ToggleNameplates`、`ToggleHUD` | 切换名牌或 HUD 的显示。 |
| `SwitchMode` | 当前游戏版本接受该输入，但没有对应行为。 |
| `ToggleFlightMode` | 切换飞行模式。 |
| `Respawn` | 重生。 |
| `ToggleCamera` | 切换便携摄像机。 |
| `ToggleSeated` | 切换坐姿游玩模式。 |
| `PanicButton` | 隐藏其他所有玩家的 avatar 并移除所有道具，可能需要重新加入实例才能恢复。 |
| `QuitGame` | 退出游戏。 |

### 数值输入 [#values]

数值输入接受浮点数、整数或数字字符串，只有收到的值与上次发送的值不同时才会生效。

| 名称 | OSCQuery 类型 | 效果 |
| --- | --- | --- |
| `Emote` | `i` | 播放对应编号的表情动作（初始值为 `-1`，因此首次收到 `0` 也算作变化）。 |
| `Toggle` | `i` | 设置切换状态。 |
| `GestureLeft`、`GestureRight` | `f` | 设置对应手的手势值，取值见[手势](/avatars/hand-gestures/)。 |

OSCQuery 将全部 44 个输入名称列在 `/input` 下，均为只写节点。

## ChatBox [#chatbox]

ChatBox 提供两个地址，两者均要求启用 ChatBox，同时开启 Settings > Audio & Comms > ChatBox > Enable OSC Msgs（`ChatBoxOSCMessagesEnabled`，默认开启）。关闭此设置的玩家也看不到他人发出的 OSC 消息，除非针对特定用户单独设置例外。

| 地址 | 参数 | 效果 |
| --- | --- | --- |
| `/chatbox/input` | `s` 消息文本、`T`/`F` 是否立即发送，随后可选传入 `T`/`F` 是否播放提示音（默认关）、`T`/`F` 是否在 ChatBox 气泡中显示（默认开）、`T`/`F` 是否在历史记录窗口中显示（默认关） | 不立即发送时，打开已填入文本的键盘。立即发送时，直接发送消息。 |
| `/chatbox/typing` | `T`/`F` 是否正在输入，随后可选传入 `T`/`F` 是否播放提示音（默认关） | 显示或隐藏玩家头顶的输入状态指示。 |

标志必须使用布尔值，整数会被拒绝。ChatBox 消息的参数数量或类型不正确时，即使关闭详细日志，游戏也会记录以 `Attempted to send a ChatBox Msg`、`Attempted to set the ChatBox isTyping` 或 `Attempted to set ChatBox typing notify value` 开头的警告，指出有误的参数。通过这些地址发送的消息遵循常规 ChatBox 限制：最多 256 个字符，编码后最多 1300 字节（每个非 ASCII 字符最多占 4 字节），任意 10 秒内最多 4 条消息，超出的消息会直接丢弃。换行和制表符之外的控制字符会被移除，其他玩家看到的 OSC 消息会显示在蓝绿色气泡中。

## 最简工具示例 [#a-minimal-tool]

此 Python 示例使用 `python-osc` 包，将浮点值和布尔值分别写入 avatar 的两个参数，并发送一条 ChatBox 消息。`HairColor-r` 和 `HatOn` 代表 avatar 声明的参数。

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

如需读取游戏回传的值，在发送端口上监听即可。

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## 配置测试 [#testing-your-setup]

打开游戏日志（位置见[游戏日志](/logs/)），查找以下内容。

| 日志行 | 含义 |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...`（原文如此） | 服务器正在使用这些端口和服务名称启动。 |
| `OSC Server started successfully` | 服务器正在监听。 |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | 端口已被其他程序占用，关闭该程序或使用 `--osc-listener-port=`。 |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery 已找到一个应用，该应用现在可以接收游戏发出的消息。 |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery 找到了另一个 ChilloutVR 客户端，游戏不会向其发送消息。 |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | 仅在详细日志中显示。消息已被接受。 |
| `[Receiving] Failed to find a valid handler for <address> ...` | 仅在详细日志中显示。地址错误，或参数数量或类型不正确。 |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | 仅在详细日志中显示。游戏已报告一个值。 |

游戏接受了写入消息，但 avatar 未声明该参数时，日志仍会显示 `[Receiving] Found handler`，随后便不会有任何变化。如果写入已声明的参数时消息被接受，却没有对应参数的 `[Sending]` 日志行，则该参数为只读（核心参数或受动画曲线控制的参数），或参数值没有变化。如需检查其他玩家看到的效果，从第二个客户端观察该 avatar 即可。同一台电脑上的第二个客户端需要单独指定 `--osc-listener-port=`，因为第一个客户端占用了 9000 端口。使用默认服务名称前缀时，第二个客户端也不会通过 OSCQuery 收到第一个客户端发出的 OSC 消息。
