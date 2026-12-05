---
title: "AAS 参数同步与保存"
description: "哪些角色 Animator 参数会通过 Advanced Avatar Settings 同步，如何分配 3200 位同步预算，如何排列同步数据，AAS 菜单如何匹配参数名，以及哪些值会保存到预设。"
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings（AAS，高级角色设置）负责把自定义 Animator 参数同步给其他玩家，下面说明这些参数如何分配空间以及何时保存。角色必须启用 Advanced Avatar Settings，自定义参数才能参与同步。所有同步参数共用 3200 位预算，每个浮点数或整数占 32 位，每组最多 8 个布尔值占 8 位。超出预算的参数只在本地生效。颜色和摇杆菜单项需要带后缀的参数名（`-r`／`-g`／`-b`、`-x`／`-y`／`-z`）。只有关联到菜单项的参数才会保存到预设。

## 哪些参数会同步

加载角色时，游戏会对每个 Animator 参数调用一次 `AvatarAnimatorManager.CreateParameterDefinition`。参数要进入同步布局，必须同时满足以下条件。角色的 `CVRAvatar` 已启用 Advanced Avatar Settings（`avatarUsesAdvancedSettings`），参数名有效且不以 `#` 开头，参数类型不是 `Trigger`，参数既不是[核心参数](/avatars/animator-parameters/)，也不受动画曲线控制，而且剩余预算足够容纳它。

即使参数没有出现在 AAS 菜单中，只要它在控制器上且符合条件，就会占用预算。已经不用的参数如果还留在控制器上，也一样占空间。角色关闭 Advanced Avatar Settings 后，所有自定义参数都只在本地生效。

## 位预算

`AvatarDefinitions` 声明了这些限制：

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| 参数类型 | 占用 |
| --- | --- |
| `Float` | 32 位 |
| `Int` | 32 位 |
| `Bool` | 每组 8 个布尔值中的第一个占 8 位，后面 7 个各占 `0` 位 |
| `Trigger` | 0 位（始终只在本地生效） |

游戏按控制器中的顺序逐个检查参数。如果加入某个参数会使总量超过 3200 位，就跳过它，让它只在本地生效。后面占用较少的参数仍有机会加入，例如能放进已经分配的字节里的布尔值。游戏跳过参数时不会提示，配置时记得留出余量。

## 同步布局

初始化完成后，游戏先放浮点数，再放整数，最后放布尔值，为每个同步参数分配一个同步索引，再把默认值打包成同步载荷。游戏还根据参数的名称和类型计算布局哈希，让接收端确认自己为同一个角色生成了相同的布局。

在使用该角色的玩家客户端上，每次写入同步参数都会更新同步载荷，并把对应条目标记为已更改。发送时，游戏要么发送带布局哈希的完整载荷，要么按索引只发送发生变化的条目。接收端仅在布局哈希和大小都与本地一致时接受完整载荷，收到增量时则逐条应用。远端角色副本不会把更改传回去。

:::note[Coming in public-nightly]
从构建版本 27128313（2026-12-03）起，如果远端角色需要等待玩家发来第一份姿态和设置，接收端会让角色保持未激活、未初始化的状态，省去先激活再隐藏的过程。等待期间收到的完整载荷会暂存起来，在初始化时、游戏发出远端角色加载完成通知前检查。只有布局哈希和大小都匹配时，才会应用载荷。角色会在初始化前激活，所以组件和脚本的 `Awake` 与 `OnEnable` 仍会先于这些值的应用运行。即使载荷被拒绝，游戏也会发出加载完成通知。
:::

## AAS 菜单项与参数名

初始化时，游戏会读取每个 `CVRAdvancedSettingsEntry`，根据其 `machineName` 记录它控制的 Animator 参数名。

| 菜单项类型 | Animator 参数 |
| --- | --- |
| `MaterialColor` | `<machineName>-r`、`<machineName>-g`、`<machineName>-b` |
| `Joystick3D`、`InputVector3` | `<machineName>-x`、`<machineName>-y`、`<machineName>-z` |
| `Joystick2D`、`InputVector2` | `<machineName>-x`、`<machineName>-y` |
| 其他所有类型（`Slider`、`Dropdown`、`Toggle` 等） | `<machineName>` |

例如，名为 `HairColor` 的颜色选择器需要你在控制器上添加 `HairColor-r`、`HairColor-g` 和 `HairColor-b` 三个浮点参数。只建一个叫 `HairColor` 的参数，颜色选择器就不会向它写入任何值。

菜单项引用的参数会被标记为 `IsAAS`，从而满足保存到预设的这一项条件。

## 预设

`GetAdditionalSettingsCurrent()` 会收集所有 `CanSaveToProfile` 为真的参数。

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

只有有效、属于 AAS 菜单项、又不属于核心参数且不受动画曲线控制的参数才会保存。如果参数只由脚本、驱动器或 OSC 控制，只要预算够用，它仍可以同步，但不会保存到预设。

加载预设时，`ApplyAdvancedSettingsFileProfile(values)` 会对每个已保存的值调用 `SetParameter`，再通过 `SendAdvancedAvatarUpdate(name, value, markChange: false)` 通知菜单。`ApplyDefaultAASProfile()` 用相同的方式应用角色的默认值。

## 检查角色

如果你在写工具或模组，`AvatarAnimatorManager` 提供两个只读值。

| 属性 | 含义 |
| --- | --- |
| `SyncedParameterCount` | 同步布局中的参数数量。 |
| `AasLayoutHash` | 同步布局的哈希。两个客户端加载同一个角色时，应当得到相同的值。 |

早期游戏版本提供按类型统计的计数器（如 `AASBitUsage`、`AASSyncedFloatCount`）和一个统一的变更标记。这些值现已移除。
