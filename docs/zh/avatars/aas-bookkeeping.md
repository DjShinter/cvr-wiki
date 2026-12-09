---
title: "AAS 参数同步与保存"
description: "Advanced Avatar Settings 的 Animator 参数同步条件、3200 位同步预算和同步布局，以及 AAS 菜单的参数命名与预设保存规则。"
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

在 avatar 上启用 Advanced Avatar Settings（AAS）后，游戏便可将自定义 Animator 参数同步到其他玩家的客户端。同步参数共用 3200 位预算，每个浮点或整数参数占 32 位，每组最多 8 个布尔值占 8 位，预算容纳不下的参数只在本地生效。颜色和摇杆菜单项按带后缀的名称查找参数（`-r`、`-g`、`-b` 或 `-x`、`-y`、`-z`），只有关联到菜单项的参数才有资格保存到预设。

## 参数同步条件 [#which-parameters-sync]

加载 avatar 时，游戏会为每个 Animator 参数调用一次 `AvatarAnimatorManager.CreateParameterDefinition`。要将参数纳入同步布局，须在 avatar 的 `CVRAvatar` 上启用 Advanced Avatar Settings（`avatarUsesAdvancedSettings`）。参数名必须有效且不能以 `#` 开头，参数不能是 `Trigger` 或[核心参数](/avatars/animator-parameters/)，也不能由动画曲线控制，剩余预算还须足以容纳该参数。

是否列在 AAS 菜单中与同步无关。只要控制器上还留有符合条件的参数，即使已不再使用，也会计入预算。如果 avatar 未启用 Advanced Avatar Settings，所有自定义参数都只在本地生效。

## 位预算 [#bit-budget]

同步预算上限和各类型的位数由 `AvatarDefinitions` 定义。

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| 参数类型 | 占用位数 |
| --- | --- |
| `Float` | 32 位 |
| `Int` | 32 位 |
| `Bool` | 每组第一个布尔值占 8 位，随后 7 个各占 `0` 位 |
| `Trigger` | 0 位（仅在本地生效） |

游戏按参数在 Animator 控制器中的顺序逐个检查。加入某个参数会超出 3200 位时，游戏会跳过该参数，使其只在本地生效，后续占用较少的参数仍可纳入同步布局，例如能放入已分配字节的布尔值。游戏跳过参数时不会发出提示，配置时应留出余量。

## 同步布局 [#sync-layout]

初始化后，游戏按浮点数、整数、布尔值的顺序排列同步参数，为每个参数分配同步索引，并将默认值打包为同步载荷。游戏还会根据参数名和类型计算布局哈希，供接收端确认两端从同一个 avatar 生成的布局是否一致。

佩戴者的客户端每次写入同步参数时，都会更新同步载荷并标记发生变化的条目。游戏可以发送附带布局哈希的完整载荷，也可以发送仅按索引列出变更条目的增量。接收端只有在布局哈希和载荷大小均与本地一致时才接受完整载荷，收到增量时则逐条应用。远端 avatar 副本上的改动不会回传给佩戴者。

远端 avatar 需要等待佩戴者发来首份位姿和设置时，接收端会让 avatar 保持非活动状态，暂不初始化。等待期间收到的完整载荷会暂存至初始化阶段，在游戏发出远端 avatar 加载完成通知前检查，只有布局哈希和载荷大小均匹配时才应用。由于激活发生在初始化之前，组件和脚本的 `Awake` 与 `OnEnable` 仍会先于这些值的应用执行。即使接收端拒绝载荷，游戏也会发出加载完成通知。2026.4.0 之前，接收端会在等待期间先激活 avatar，再将其隐藏。

## AAS 菜单项与参数名 [#aas-menu-entries-and-parameter-names]

初始化时，游戏会读取各个 `CVRAdvancedSettingsEntry`，按 `machineName` 确定并记录对应菜单项驱动的 Animator 参数名。

| 菜单项类型 | Animator 参数 |
| --- | --- |
| `MaterialColor` | `<machineName>-r`、`<machineName>-g`、`<machineName>-b` |
| `Joystick3D`、`InputVector3` | `<machineName>-x`、`<machineName>-y`、`<machineName>-z` |
| `Joystick2D`、`InputVector2` | `<machineName>-x`、`<machineName>-y` |
| 其余类型（`Slider`、`Dropdown`、`Toggle` 等） | `<machineName>` |

例如，名为 `HairColor` 的颜色选择器需要 Animator 控制器声明 `HairColor-r`、`HairColor-g` 和 `HairColor-b` 三个浮点参数。如果只声明 `HairColor`，颜色选择器就不会向该参数写入任何值。

游戏会将菜单项引用的参数标记为 `IsAAS`，这是参数能够保存到预设的必要条件。

## 预设 [#profiles]

`GetAdditionalSettingsCurrent()` 会收集所有通过 `CanSaveToProfile` 检查的参数。

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

只有关联了 AAS 菜单项的有效参数才有资格保存，核心参数和由动画曲线控制的参数除外。仅由脚本、驱动器或 OSC 控制的参数只要能纳入同步预算，仍可同步，但不会存入预设。

加载预设时，`ApplyAdvancedSettingsFileProfile(values)` 会逐项调用 `SetParameter` 写入保存的值，并通过 `SendAdvancedAvatarUpdate(name, value, markChange: false)` 通知菜单。`ApplyDefaultAASProfile()` 则以同样的方式应用 avatar 的默认值，游戏只在初始化本地玩家自己的 avatar 时调用此方法。

## avatar 同步信息 [#inspecting-an-avatar]

`AvatarAnimatorManager` 提供两个只读属性，供工具或模组查询。

| 属性 | 含义 |
| --- | --- |
| `SyncedParameterCount` | 已纳入同步布局的参数数量。 |
| `AasLayoutHash` | 布局哈希，两个客户端加载同一个 avatar 时应得到相同的值。 |

早期游戏版本曾公开按类型统计的计数器（如 `AASBitUsage`、`AASSyncedFloatCount`），以及单个全局变更标记，现均已移除。
