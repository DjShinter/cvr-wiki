---
title: "AAS 参数同步与保存"
description: "Advanced Avatar Settings 的 Animator 参数同步条件、3200 位预算的占用方式、发送频率、菜单参数命名规则、预设保存规则及同步失败的日志。"
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Advanced Avatar Settings（AAS）负责将自定义 Animator 参数同步到其他玩家的客户端。只有勾选 [CVR Avatar](/cck/components/cvr-avatar) 的 Advanced Settings 复选框（Advanced Settings 折叠栏标题处的复选框）才会同步自定义参数。这些参数共用 3200 位预算，每个同步的 Float 或 Int 参数占 32 位，每组最多 8 个 Bool 参数占 8 位，超出预算的参数只在本地生效。颜色和摇杆菜单项需要带后缀的参数名（`-r`、`-g`、`-b` 和 `-x`、`-y`、`-z`），且只有关联到菜单项的参数才会保存到预设中。

## 参数同步条件 [#which-parameters-sync]

加载 avatar 时，游戏按控制器中的顺序遍历一遍 avatar 的 `Animator` 参数。参数必须同时满足以下条件才会纳入同步范围：CVR Avatar 的 Advanced Settings 复选框已勾选，参数名不以 `#` 开头，类型不是 Trigger，既不是[核心参数](/avatars/animator-parameters/)，也不受动画曲线控制，且剩余预算足以容纳该参数。

参数是否出现在 Advanced Settings 菜单中与同步无关。控制器上所有符合条件的参数都会占用预算，包括已不再使用的残留参数。如果未勾选 avatar 的 Advanced Settings 复选框，所有自定义参数都不会同步。

## 位预算 [#bit-budget]

| 参数类型 | 占用位数 |
| --- | --- |
| Float | 32 位 |
| Int | 32 位（整个整数取值范围均可同步） |
| Bool | 每组 8 个 Bool 中的第一个占 8 位，后 7 个各占 `0` 位 |
| Trigger | 0 位（始终只在本地生效） |

游戏按照控制器中的顺序逐一检查参数。如果加入某个参数会使总占用量超过 3200 位，游戏就会跳过该参数，使其只在本地生效，但后面占用位数较少的参数仍可能纳入同步范围，例如能放入已分配的 Bool 分组的参数。游戏跳过参数时不会发出提示，配置时应留出余量。

CCK 在 CVR Avatar 的 Advanced Settings 折叠栏中以 `(current, generated) of 3200 Synced Bits used` 显示占用量。第一个数值是当前 Animation Overrides 控制器的占用量，第二个是 CCK 根据菜单项生成的控制器将占用的位数。CCK 也会统计受动画曲线控制的参数，而游戏会排除这些参数，因此 CCK 显示的数值可能略高于游戏实际使用的位数。

## 参数值的远端同步 [#how-values-reach-other-players]

只有其他玩家加载的 avatar 副本与佩戴者使用的 avatar 具有完全相同的同步参数，且名称、类型和排列顺序均一致，接收端才会应用收到的值。双方加载同一个上传版本时就符合这一条件。若副本不同（通常是某个客户端仍在使用旧版本），接收端会忽略收到的值、保留默认值，并记录[同步失败](#when-sync-fails)一节中的第二条日志。

佩戴者的客户端大约每四个服务器更新周期发送一次发生变化的同步参数值（默认更新频率为 40 Hz 时，每秒发送十次，服务器可调整该频率）。因此，在两次发送之间发生变化又恢复原值的参数可能不会同步到任何其他客户端。刚开始接收该玩家的数据或遗漏了一次更新的客户端，需要先收到一组完整的参数值，在此之前会忽略变更值。

如果其他玩家的客户端先于佩戴者的客户端完成该 avatar 的加载，接收端会继续隐藏副本，直到佩戴者的客户端完成加载，或收到佩戴者的第一份位姿及参数值。应用同步值前，avatar 上的组件和脚本仍会执行 `Awake` 和 `OnEnable`，因此此时读取到的是控制器的默认值。2026.4.0 之前，接收端会在等待期间先激活 avatar，再将其隐藏。

等待期间，其他玩家看到的是佩戴者的 [Lookalike](/avatars/lookalikes) 或备用形象，其名牌下方显示 Waiting for wearer。等待中的副本也不会再阻碍接收端加载其他 avatar。如果佩戴者的客户端报告 avatar 加载失败（例如其中的脚本未能完成初始化，或佩戴者自己的内容过滤器屏蔽了该 avatar），其他客户端会停止加载副本，将其显示为加载失败的状态，即红色全息备用形象，名牌下方显示 Failed to load。如果佩戴者的客户端随后报告加载成功，其他客户端会重新加载该 avatar。下载 avatar 时，只要下载进度持续增加，佩戴者的客户端就会至少每 20 秒报告一次进度，因此下载较慢也不会再被其他玩家视为加载失败。

## Advanced Settings 菜单项与参数名 [#advanced-settings-entries-and-parameter-names]

游戏读取 Advanced Settings 中的每个菜单项，根据其参数名记录该菜单项驱动的 Animator 参数名。

| 菜单项类型 | Animator 参数 |
| --- | --- |
| Color | `<name>-r`、`<name>-g`、`<name>-b` |
| Joystick 3D、Input Vector 3 | `<name>-x`、`<name>-y`、`<name>-z` |
| Joystick 2D、Input Vector 2 | `<name>-x`、`<name>-y` |
| 其余类型（Toggle、Dropdown、Slider、Input Single） | `<name>` |

例如，名为 `HairColor` 的颜色选择器需要在控制器上声明 `HairColor-r`、`HairColor-g` 和 `HairColor-b` 三个 Float 参数。如果只声明名为 `HairColor` 的参数，颜色选择器就不会向它写入任何值。只有菜单项所引用的参数才有资格保存到预设中。

## 预设 [#profiles]

预设会保存玩家执行保存操作时，所有关联到菜单项且不属于核心参数、不受动画曲线控制的参数的当前值。仅通过触发器、驱动器、参数流或 OSC 控制的参数，只要符合预算限制仍可同步，但永远不会保存到预设。

加载 avatar 时，游戏先应用菜单项的默认值，再加载玩家上次为该 avatar 选择的预设（如果存在）。通过菜单或 OSC `/avatar/profile/change` 加载预设时，游戏使用与菜单相同的写入方式逐一应用保存的值，因此同步行为也与修改菜单项时相同。游戏只在本地玩家的 avatar 上以这种方式应用默认值和预设，其他玩家的副本通过同步接收参数值。

每个 avatar 的预设保存在一个名为 `<avatar id>.advavtr` 的文件中，位于游戏数据目录（存放 `Player.log` 的文件夹，参见[游戏日志](/logs/)）下的 `AvatarsAdvancedSettingsProfiles` 文件夹内。删除该文件即可清除 avatar 的所有预设并恢复默认值。预设只记住参数名称，因此重命名参数后，旧预设就无法再为该参数设置值。

## 同步失败 [#when-sync-fails]

游戏日志中的下列条目表示同步出现了问题。

| 日志内容 | 含义 |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | 佩戴者的客户端无法建立同步布局。该 avatar 的自定义参数全都不会同步。 |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | 接收端的 avatar 副本具有不同的同步参数，通常是因为两个客户端加载了不同版本的 avatar。该副本会保留默认值。 |

测试同步时，在一个客户端修改菜单项，并在同一个实例中的另一个客户端观察该 avatar。如果参数只在佩戴者的客户端发生变化，而另一个客户端没有变化，说明该参数只在本地生效。检查 `#` 前缀、参数类型、位预算及 CVR Avatar 上的 Advanced Settings 复选框。测试时应使用已上传的 avatar，因为使用 Build & Test avatar 时，其他玩家看到的状态是 Incompatible（显示备用形象），而且游戏不会发送任何参数值（参见[本地构建测试](/cck/testing-and-performance#testing-local-builds)）。
