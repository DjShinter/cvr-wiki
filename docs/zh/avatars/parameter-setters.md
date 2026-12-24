---
title: "参数写入方式"
description: "avatar Animator 参数的全部运行时写入路径与同步条件，涵盖 OSC、AAS 菜单、预设、参数流、Animator 驱动器、接触检测、传感器、Lua 和 WASM。"
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

用不同途径写入 avatar 的 Animator 参数，改动的同步范围也不同。大多数写入最终由 `AvatarAnimatorManager.SetParameter` 处理。该方法会跳过核心参数和受动画曲线控制的参数，并在佩戴者的客户端上将可同步的改动写入 AAS 同步载荷。对本地 avatar，`PlayerSetup.ChangeAnimatorParam` 会调用该方法并同时更新菜单。接触检测、传感器和 WASM 直接调用 Unity 的 `Animator`，因此改动只在执行写入的客户端生效。

## 写入机制 [#mechanisms]

| 写入机制 | 游戏代码 | 写入路径 | 同步情况 |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | 通过 `ChangeAnimatorParam(..., OSC)` 写入整数、浮点数或布尔值。消息没有参数时写入 `1.0`，浮点值还会送入面部追踪模块，参见 [OSC 面部追踪](/avatars/osc-face-tracking/)。 | 是 |
| AAS 菜单 | `ABI_RC.Core.InteractionSystem.CVR_MenuManager`（Quick Menu）、`ABI_RC.Core.InteractionSystem.ViewManager`（Main Menu） | 由菜单调用 `ChangeAnimatorParam(..., QuickMenu)` 或 `ChangeAnimatorParam(..., MainMenu)`。 | 是 |
| 预设 | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` 逐项调用 `SetParameter` 写入预设中的值。 | 是 |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | 目标为 `AvatarAnimator` 时，仅对本地玩家的 avatar 调用 `ChangeAnimatorParam`。其余目标可将值写入 Unity 的 `Animator`、`CVRVariableBuffer` 或可生成道具，参见[参数流](/avatars/parameter-streams/)。 | 仅 `AvatarAnimator` 目标 |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | 写入本地 avatar 的 Animator 时调用 `AvatarAnimatorManager.SetParameter`，写入其他 Animator 时则直接调用 `Animator.SetFloat`、`SetInteger` 或 `SetBool`。 | 仅写入本地 avatar 时 |
| [Animator Driver 状态行为](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | 在本地玩家自己的 avatar 主 Animator 上，进入和退出任务均调用 `PlayerSetup.ChangeAnimatorParam`，与菜单使用相同的写入路径。对于远端副本、道具和世界的 Animator，则直接写入 Animator。 | 写入本地玩家自己的 avatar 主 Animator 时同步，其他情况仅在各自客户端生效 |
| 接触检测（`ContactAnimator`） | `NAK.Contacts.ContactAnimator` | 通过 `Animator.SetFloat`、`SetInteger` 或 `SetBool` 写入接触检测结果。 | 否 |
| 传感器（`Sensor`） | `Koneko.Sensors.Sensor` | 将 `Distance`、`BoxDistance`、有符号距离、旋转分量和各目标的值通过 `Animator.Set*` 方法写入 Animator。 | 否 |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` 写入本地 avatar 时调用 `ChangeAnimatorParam`，写入远端副本时调用 `AvatarAnimatorManager.SetParameter`，后一种改动只在执行写入的客户端生效。参见 [AvatarAPI](/lua/api/avatar-api#animator-parameters)。 | 仅写入本地 avatar 时 |
| WASM | 命名空间 `WasmScripting.Bindings.UnityEngine` | 脚本可对有权访问的 Animator 调用 Unity 的 `Animator.SetBool`、`SetFloat`、`SetInteger` 或 `SetTrigger`。 | 否 |

表中的「否」表示写入不经过 AAS 同步载荷。接触检测和传感器通常会在每个客户端上分别运行并计算各自的值，因此这些写入通常无需同步。

## 统一写入入口 [#the-central-dispatcher]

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

`ParameterChangeSource` 取值为 `Default`、`QuickMenu`、`MainMenu` 或 `OSC`，只用于决定通知哪些菜单，以免发起修改的菜单收到自身的变更通知。写入始终由 `AvatarAnimatorManager.SetParameter` 完成。

## 只读保护 [#read-only-protection]

Animator 管理器调用 `SetParameter(name, value)` 时，只有找到有效且可写的参数才会执行写入。

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

凡由动画曲线控制或属于 25 个[核心参数](/avatars/animator-parameters/)之一的参数均为只读。核心参数现已包含 `Swimming`、`AFK` 和 `IsAnimatorEnabled`，而早期游戏版本允许写入这些参数。游戏本身通过 `AvatarAnimatorManager` 中与参数类型对应的属性写入核心参数（例如 `MovementX = 1f`），这些属性不经过此处的只读检查。

## 参数写入与同步 [#sync-side-effects]

`AvatarAnimatorManager` 重写了浮点数、整数和布尔值的写入方法，写入 Animator 后会触发 `OnParameterChangedFloat`、`Int` 或 `Bool` 事件，供 OSC 向外发送参数值。在佩戴者的客户端上，游戏还会更新 AAS 同步载荷中的对应槽位，并标记该槽位已修改。带本地前缀 `#` 的参数、触发器、超出预算的参数，以及未启用 Advanced Avatar Settings 的 avatar 上的所有参数都没有同步槽位，因而不会更新载荷。写入触发器始终不会修改同步载荷。同步布局详见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。

## 重复值的写入规则 [#repeated-values-are-skipped]

游戏会记录每个浮点、整数和布尔参数上次写入的值。在游戏重置 Animator 之前（例如应用动画片段覆盖后），只要请求写入的值与记录值相同，就会跳过写入，无需读取 Animator 当时的实际值。跳过写入时不会触发变更事件，也不会更新 AAS 载荷。如果期间接触检测、传感器或 Lua 的 `Animator` 写入方法改动了参数，再通过 `SetParameter`、`ChangeAnimatorParam` 或 Animator 驱动器写回原值也不会生效。触发器每次写入都会触发。2026.4.0 之前，每次写入都会传递给 Animator。

## OSC 参数分发 [#osc-dispatch]

`OSCAvatarModule` 为每种值类型分别注册一个队列，各队列根据参数名的哈希查找参数，再调用 `ChangeAnimatorParam`，并将来源设为 `ParameterChangeSource.OSC`。

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

发送布尔值时使用 `1` 或 `0`。模组可通过静态回调 `OnIncomingAvatarFloatOSCParameter`、`OnIncomingAvatarIntOSCParameter`、`OnIncomingAvatarBoolOSCParameter` 和 `OnIncomingAvatarNullOSCParameter` 监听传入的 OSC 写入请求。
