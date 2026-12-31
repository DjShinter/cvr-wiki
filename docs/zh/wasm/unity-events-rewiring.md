---
title: 从 Unity 事件调用脚本
description: "从 UI Button、Toggle、Slider、CVR Interactable 等 UnityEvent 调用 WASM 脚本方法：实参类型和调试方法。"
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

在世界或道具中，可在 Inspector 中将 UI 的 `Button`、`Toggle`、`Slider`、`Dropdown` 或输入框、CVR Interactable 以及其他带有 UnityEvent 的组件绑定到脚本方法，操作与普通 Unity 脚本相同。方法须声明为 `public`，带有 `[ExternallyVisible]` 特性，并且不接收实参，或仅接收一个 `int`、`float`、`string`、`bool` 或 `UnityEngine.Object` 实参。动画事件无法直接调用此方法（见[调用来源](#where-the-call-can-come-from)）。

## 设置步骤 [#setting-it-up]

1. 编写一个不带参数或仅带一个受支持类型参数的 `public` 方法，并加上 `[ExternallyVisible]` 特性。
2. 选择带有事件的组件，例如 `Button`，点击其事件（On Click）下的 + 按钮。
3. 将挂载脚本的 GameObject 拖入对象字段，再从函数列表中选择脚本和对应方法。如果方法带有参数，选择 Dynamic 下的条目即可接收组件的值（滑动条的值、开关状态或文本），也可以选择 Static 下的条目并填写固定值。
4. 执行构建。CCK 会在构建时将各项调用重新接到脚本上，并在 Unity 的 Console 窗口中为每项调用记录一行 `[RewireUnityEvents]` 日志。

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## `[ExternallyVisible]` 使用要求 [#externallyvisible-is-required]

游戏按名称调用脚本方法，只有标记了 `[ExternallyVisible]` 的方法才能通过这种方式找到。缺少此特性时，Inspector 中仍会显示方法，构建也会成功，但运行时调用没有效果，也不会报错。此特性同样适用于私有方法，但 Unity 的函数列表只提供公共方法，因此须将方法声明为 `public`。

为每个以这种方式调用的方法分别命名。模块对同一个方法名只识别类中最先声明的方法，其余重载均不会被调用。如果绑定了重载方法名并使用动态实参，还可能导致构建失败。

游戏自动调用的 Unity 和游戏事件（例如 `Update` 或 `OnPlayerJoined`）、订阅 `Networking.OnReceiveMessage` 时使用的方法，以及自编脚本之间的调用均无需此特性。

## 实参类型 [#argument-types]

| 参数类型 | Inspector 中设置的静态实参 | 事件传入的动态实参 |
| --- | --- | --- |
| 无参数 | 支持 | 不适用 |
| `int` | 支持 | 支持，例如来自 `Dropdown.onValueChanged` |
| `float` | 支持 | 支持，例如来自 `Slider.onValueChanged` |
| `string` | 支持，但不能是空字符串 | 支持，但不能是空字符串 |
| `bool` | 支持 | 支持，例如来自 `Toggle.onValueChanged` |
| `UnityEngine.Object` 或其任意子类，例如 `GameObject`、`Transform` 或 `Material` | 支持，但不能为 None | 支持，但不能为 None |
| 其他类型，例如 `Vector2`（来自 `ScrollRect.onValueChanged`） | Unity 不提供此选项 | 不支持 |

有三种情况会在运行时调用失败，游戏日志中会记录错误，目标方法也不会执行。如果静态实参填入的是空字符串，或清空输入框后传入空字符串，就会出现 `ArgumentNullException`。对象实参为 None 时会出现 `NullReferenceException`。不受支持的动态实参会在构建时被丢弃，导致游戏尝试在没有实参的情况下调用方法，并在方法运行前因 `IndexOutOfRangeException` 而失败。对于这类事件，改用无参数的方法，并在方法中自行读取组件的值。

除了调用自定义方法，UnityEvent 还可以通过脚本的 `enabled` 复选框启用或停用脚本。继承而来的 `SendMessage`、`SendMessageUpwards`、`BroadcastMessage`、`CancelInvoke`、`StopCoroutine` 和 `StopAllCoroutines` 在游戏中没有实际用途，构建时会禁用对这些方法的调用。

## 调用来源 [#where-the-call-can-come-from]

| 来源 | 绑定方式 |
| --- | --- |
| 世界和道具中的 UI 组件（`Button`、`Toggle`、`Slider`、`Scrollbar`、`Dropdown`、输入框） | 按上述步骤在 Inspector 中绑定组件的事件。avatar 无法使用这些组件，游戏加载 avatar 时会删除其所有 UI 对象。 |
| 世界和道具中的 CVR Interactable | 添加使用 Method Call 操作的动作，并在其事件中绑定方法。 |
| 世界和道具中的动画事件 | 无法直接调用。游戏加载内容时会移除函数名不在少量 CVR 组件函数名单中的所有动画事件，因此以脚本方法为目标的动画事件无法传到脚本。唯一可用的途径是 CVR Interactable 的自定义触发器：将动画事件的函数名设为 `CustomTrigger`，在 `Animator` 所在的 GameObject 上添加 CVR Interactable，再为该组件添加 On Custom Trigger 动作，通过 Method Call 调用脚本方法。 |
| 内容中的其他组件 | 游戏会为相应内容类型保留的组件上的任何 UnityEvent。[允许使用的组件](/cck/allowed-components)列出了各内容类型会保留的组件及事件调用。 |

## 方法的执行端 [#which-client-runs-the-method]

UnityEvent 在触发事件的客户端上执行，不会向其他客户端发送任何信息。点击 UI 时，只有点击操作所在的客户端会运行脚本方法。如果需要让所有玩家看到结果，就发送网络消息，并在每个客户端上响应该消息：

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true` 使消息也能传到发送端自己的脚本副本，因此点击按钮的玩家也会通过同一段代码听到铃声。[网络通信](networking.md)介绍了消息大小和发送速率的限制。

反向调用，也就是在脚本中声明 `UnityEvent` 字段并通过代码触发事件的方式，见 [UnityEvent 字段](serialization.md#unityevent-fields)。当前 CCK 中，这些字段的监听器不会执行。

## 调用无效果时的排查 [#when-the-call-does-nothing]

构建完成后查看 Unity 的 Console，点击后再查看游戏日志。每项重定向的调用都会在构建时生成一行日志，例如 `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` 或 `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`。

| 现象 | 原因与解决方法 |
| --- | --- |
| 对应调用没有 `[RewireUnityEvents]` 日志 | 事件未指向当前内容中的脚本，或目标已丢失。检查事件的对象字段。 |
| 有此日志，但游戏日志没有相应记录 | 方法缺少 `[ExternallyVisible]`，或绑定后修改了方法名（此时 Unity 会显示目标缺失）。添加特性或重新选择方法。 |
| `-> no-op (disabled)` | 事件调用了已禁用的继承方法，例如 `SendMessage`。 |
| 带参数的方法出现 `(event-defined, fallback) -> TriggerScriptEvent` | 事件传入的值类型不受支持。游戏日志中会出现 `IndexOutOfRangeException`。 |
| `Unhandled argument mode` 警告 | 调用使用了 CCK 不会重定向的实参模式。改用受支持的类型重新绑定。 |
| 游戏日志中出现 `ArgumentNullException` 或 `NullReferenceException` | 传入了空字符串或值为 None 的对象。 |
| `... threw ..., dispatching to the wasm module to handle.` | 脚本方法已执行，但方法内部的某次调用被拒绝（见[脚本的访问范围](permissions.md)）。 |
| 本地有效，其他玩家看不到效果 | 这是 UI 事件的正常行为。按前述示例发送网络消息。 |

在方法首行添加一条带标签的 `Debug.Log`，即可通过游戏日志确认该方法是否执行。

## 相关页面 [#related]

[事件](events.md)列出了游戏按名称调用的事件，[编写 WASM 脚本](authoring.md)介绍脚本类的规则，[编译错误排查与运行时调试](errors-and-debugging.md)说明游戏日志的位置。
