---
title: "参数写入方式"
description: "运行时写入角色 Animator 参数的所有方式，包括 OSC、AAS 菜单、预设、参数流、Animator 驱动器、接触检测、传感器、Lua 和 WASM，以及哪些写入会同步。"
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

有多种方式可以写入角色参数，能否同步取决于写入方式。大多数方式最终调用 `AvatarAnimatorManager.SetParameter`。它会跳过核心参数和受动画曲线控制的参数，并在角色使用者的客户端上更新 AAS 同步载荷。对本地角色，`PlayerSetup.ChangeAnimatorParam` 封装了这一调用，也会更新菜单。接触检测、传感器和 WASM 等方式直接调用 Unity 的 `Animator`，只会改变执行写入的客户端上的 Animator。

## 写入机制

| 机制 | 游戏代码 | 写入路径 | 是否同步 |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | 调用 `ChangeAnimatorParam(..., OSC)`，支持整数、浮点数和布尔值。消息不带参数时写入 `1.0`。浮点值也会送到面部追踪模块，参见 [OSC 面部追踪](/avatars/osc-face-tracking/)。 | 是 |
| AAS 菜单 | `ABI_RC.Core.InteractionSystem.CVR_MenuManager`（Quick Menu）、`ABI_RC.Core.InteractionSystem.ViewManager`（Main Menu） | 调用 `ChangeAnimatorParam(..., QuickMenu)` 或 `ChangeAnimatorParam(..., MainMenu)`。 | 是 |
| 预设 | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` 对每个已保存的值调用 `SetParameter`。 | 是 |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | 目标为 `AvatarAnimator` 时，只对本地玩家自己的角色调用 `ChangeAnimatorParam`。其他目标写入 Unity 的 `Animator`、`CVRVariableBuffer` 或可生成道具的值。参见[参数流](/avatars/parameter-streams/)。 | 仅 `AvatarAnimator` 目标 |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | 对本地角色的 Animator 调用 `AvatarAnimatorManager.SetParameter`，对其他 Animator 直接调用 `Animator.SetFloat`／`SetInteger`／`SetBool`。 | 仅本地角色 |
| 接触检测（`ContactAnimator`） | `NAK.Contacts.ContactAnimator` | 用 `Animator.SetFloat`、`SetInteger` 或 `SetBool` 写入接触检测值。 | 否 |
| 传感器（`Sensor`） | `Koneko.Sensors.Sensor` | 将 `Distance`、`BoxDistance`、有符号距离、旋转分量和各目标的值通过 `Animator.Set*` 写入 Animator。 | 否 |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` 对本地角色调用 `ChangeAnimatorParam`，对远端副本调用 `AvatarAnimatorManager.SetParameter`（只在执行写入的客户端生效）。参见 [AvatarAPI](/lua/api/avatar-api#animator-parameters)。 | 仅本地角色 |
| WASM | 命名空间 `WasmScripting.Bindings.UnityEngine` | 脚本对自己能访问的 Animator 调用 Unity 的 `Animator.SetBool`／`SetFloat`／`SetInteger`／`SetTrigger`。 | 否 |

表中的「否」表示写入不会经过 AAS 同步载荷。对接触检测和传感器来说，这通常没问题，因为它们通常会在每个客户端上运行，由各客户端自行计算数值。

## 统一写入入口

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

`ParameterChangeSource` 可以是 `Default`、`QuickMenu`、`MainMenu` 或 `OSC`。它只决定哪些菜单会收到变更通知，避免把某个菜单发出的修改又通知给它自己。实际写入始终由 `AvatarAnimatorManager.SetParameter` 完成。

## 只读保护

Animator 管理器的 `SetParameter(name, value)` 只会写入存在、有效且可写的参数。

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

受动画曲线控制的参数以及这 25 个[核心参数](/avatars/animator-parameters/)都是只读的。核心参数现已包含 `Swimming`、`AFK` 和 `IsAnimatorEnabled`（在较早的游戏版本中可写）。游戏通过 `AvatarAnimatorManager` 上具有对应类型的属性写入核心参数（例如 `MovementX = 1f`），这些属性会跳过此检查。

## 写入如何影响同步

`AvatarAnimatorManager` 重写了浮点数、整数和布尔值的写入方法。写入 Animator 后，它会触发 `OnParameterChangedFloat`／`Int`／`Bool` 事件，OSC 借此发送参数值。在角色使用者的客户端上，它还会更新 AAS 同步载荷中对应的槽位，并将其标记为已更改。没有同步槽位的参数会跳过载荷更新，包括名称带本地前缀 `#` 的参数、触发器、超出预算的参数，以及未启用 Advanced Avatar Settings 的角色上的所有参数。触发器始终不参与载荷更新。同步布局详见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，游戏会记住上一次写入每个浮点、整数和布尔参数的值。再次写入相同的值时，游戏会直接跳过，无需读取 Animator 当前保存的值，直到游戏自行重置 Animator，例如在覆盖动画片段后。如果这期间有接触检测、传感器或 Lua 的 `Animator` 写入方法改动了 Animator，再通过 `SetParameter`、`ChangeAnimatorParam` 或 Animator 驱动器写回原值也不会生效。触发器不受此规则限制，每次写入都会触发。
:::

## OSC 分发

`OSCAvatarModule` 为每种值类型注册一个队列。各队列根据名称哈希查找参数，再调用 `ChangeAnimatorParam`，将写入来源设为 `ParameterChangeSource.OSC`。

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

布尔值以 `1` 或 `0` 发送。如果你的模组需要监听收到的 OSC 写入，可以使用静态回调 `OnIncomingAvatarFloatOSCParameter`、`OnIncomingAvatarIntOSCParameter`、`OnIncomingAvatarBoolOSCParameter` 和 `OnIncomingAvatarNullOSCParameter`。
