---
title: "参数写入方式"
description: "avatar Animator 参数在运行时的所有修改途径，包括 Advanced Settings 菜单、预设、OSC、触发器、参数流、Animator 驱动器、Lua 和 WASM，以及各途径的同步范围和共同规则。"
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "7685783d392e"
---

Advanced Settings 菜单、OSC 应用、avatar 上的 CCK 组件和脚本都可以修改 avatar 的 Animator 参数。其他玩家能否看到变化，取决于参数本身及其写入方式。如果某个值只在佩戴者的客户端上发生变化，或者写入没有效果，可以参照本页排查。

## 参数修改途径 [#who-can-change-a-parameter]

| 写入途径 | 所需配置 | 其他玩家能否看到变化 |
| --- | --- | --- |
| Quick Menu 或 Main Menu 中的 Advanced Settings 菜单 | 在 [CVR Avatar](/cck/components/cvr-avatar) 的 Advanced Settings 列表中添加条目 | 是 |
| 预设和菜单默认值 | 无需额外配置，玩家自行保存预设，默认值来自菜单条目 | 是 |
| OSC `/avatar/parameters/<name>` | 佩戴者电脑上的 OSC 应用，参见 [OSC](/avatars/osc/) | 是 |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | avatar 上供指针进入的触发区域 | 是 |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream)，Output 设为 Avatar Animator | avatar 上的参数流条目，参见[参数流](/avatars/parameter-streams/) | 是 |
| CVR Parameter Stream，Output 设为 Sub Animator | 指向 avatar 内另一个 `Animator` 的参数流条目 | 否 |
| 指向 avatar 自身 `Animator` 的 [CVR Animator Driver](/cck/components/cvr-animator-driver) | 由动画修改槽位值的驱动器 | 是 |
| avatar 控制器上的 [Animator Driver](/cck/state-behaviours/animator-driver) 状态行为 | 状态的进入和退出任务 | 是，在佩戴者自己的客户端上运行时 |
| Lua `SetParameter` | Lua 脚本，参见 [AvatarAPI](/lua/api/avatar-api#animator-parameters) | 写入本地玩家自己的 avatar 时可以，写入其他玩家的 avatar 时不可以 |
| WASM | 当前脚本构建版本无法实现，参见 [WASM 脚本](#wasm-scripts) | |

表中的「是」表示值写入佩戴者自己的客户端后，通过 Advanced Avatar Settings（AAS）同步传给其他玩家。只有具有同步槽位的参数才能同步：CVR Avatar 上的 Advanced Settings 复选框已勾选，参数名不以 `#` 开头，参数不是触发器，并且未超出 3200 位预算（参见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)）。无论通过哪种途径写入，没有同步槽位的参数都只会在佩戴者的客户端上发生变化。

CVR Parameter Stream 和 CVR Advanced Avatar Settings Trigger 仅在佩戴者本地的 avatar 副本上运行。游戏加载其他玩家的 avatar 副本时会移除这两个组件。因此，Sub Animator 类型的参数流条目只会改变佩戴者客户端上的对应 `Animator`。

除非勾选 Local Only，否则 Animator Driver 状态行为也会在其他玩家的客户端上运行，在那里只会修改各自加载的 avatar 副本。其文档中的[同步规则](/cck/state-behaviours/animator-driver#sync-rules)表涵盖了各种 Animator。同样，指向 avatar 自身 `Animator` 的 CVR Animator Driver 会在每个观看者的客户端上，根据该端播放的动画对槽位值的修改，写入对应副本的参数。

## 通用写入规则 [#rules-every-path-shares]

菜单、预设、OSC、触发器、参数流的 Avatar Animator 输出、Animator Driver 状态行为和 Lua 都使用游戏中的同一套参数写入机制。指向 avatar 自身 `Animator` 的 CVR Animator Driver 也使用这套机制，但仅限佩戴者自己的客户端。写入时遵循以下规则：

1. 参数名必须与 avatar 的 `Animator` 中定义的名称完全一致，包括大小写。向控制器中未定义的参数名写入时，游戏会直接忽略该请求，不输出消息。
2. `GestureLeft` 或 `Grounded` 等 25 个[核心参数](/avatars/animator-parameters/)，以及所有受动画曲线控制的参数均为只读。游戏会忽略对这些参数的写入。
3. 游戏将值转换为参数声明的类型。Float 保留原值，Int 四舍五入到最接近的整数，Bool 为 `true` 的条件是值大于或等于 `0.5`，Trigger 在值大于或等于 `0.5` 时设置，低于该值时重置。
4. 对于浮点数、整数和布尔值，如果要写入的值与游戏上次写入的值相同，则跳过本次写入，参见[重复值的写入规则](#repeated-values-are-skipped)。
5. 只有在佩戴者自己的客户端上向具有同步槽位的参数写入时，才能将变化传给其他玩家。触发器始终不同步。

有两个组件会绕过其中部分规则。CVR Animator Driver 的 Bool 槽位为 `true` 的条件是值大于 `0.5`，Trigger 槽位会直接在 `Animator` 上触发，每次变为一个大于 `0.5` 的新值时都会触发一次，绕过上述检查。参数流的 Sub Animator 输出直接写入对应的 `Animator`。Int 值直接舍去小数部分，Bool 为 `true` 的条件是值大于或等于 `0.5`，Trigger 参数始终不会被写入，受动画曲线控制的参数也会被跳过。在其他玩家客户端加载的副本上，CVR Animator Driver 直接写入对应的 `Animator`。Float 和 Int 槽位仅跳过受动画曲线控制的参数，Bool 和 Trigger 槽位则不做任何跳过检查。因此，在这些副本上，驱动器槽位也可以修改 `Grounded` 等核心参数或受动画曲线控制的布尔参数。

## 重复值的写入规则 [#repeated-values-are-skipped]

游戏会记录每个参数上次写入的浮点数、整数或布尔值。如果再次写入相同的值，游戏会跳过本次写入，无需读取 `Animator` 中的当前值。被跳过的写入既不会同步给其他玩家，也不会通过 OSC 报告。触发器不受此规则限制，每次写入都会触发。

只有在绕过游戏的写入机制直接修改 `Animator` 时才会遇到这个问题，例如 Lua 脚本直接调用 Unity 的 `Animator` 参数写入方法。之后通过本页所述的途径再次写入原值时不会生效，直到写入不同的值。同一个参数应避免混用这两种写入方式。每次游戏重新组合控制器时，都会清除记录的值，包括在[覆盖槽位](/avatars/override-slots-and-layers/)中换入座位动画或死亡动画、重新显示已隐藏的远端 avatar，以及观看者的客户端移除或恢复远端 avatar 的人形骨架（Dehumanize Remote Avatars）时。在 2026.4.0 之前，每次写入都会传递给 `Animator`。

## 菜单中的参数显示 [#what-the-menus-show]

Quick Menu 和 Main Menu 中的 Advanced Settings 控件会随菜单自身、OSC、触发器、参数流的 Avatar Animator 输出、Animator Driver 状态行为和 Lua 所做的修改而更新。CVR Animator Driver 在修改参数时不会通知菜单，因此驱动器也会写入的参数，其菜单条目可能仍显示旧值。

Main Menu 的 avatar 设置页面在 Apply Changes 按钮旁有一个 Auto Apply Changes 开关（设置项 `AvatarSettingsAutoApply`，默认开启）。关闭后，在该页面修改的值只会显示在页面的预览 avatar 上，直到玩家按下 Apply Changes，才会应用到实际 avatar 并传给其他玩家。

## WASM 脚本 [#wasm-scripts]

在当前脚本构建版本（public-scripting，构建 ID 27800895）中，WASM 脚本无法写入 avatar 参数。avatar 脚本调用任何 `Animator` 参数写入方法（`SetFloat`、`SetInteger`、`SetBool`、`SetTrigger`、`ResetTrigger`）都会抛出异常，因为游戏没有为 avatar 脚本提供所有者上下文或归属于该脚本的内容。游戏日志中的错误名为 `WasmAccessDeniedException`，而脚本收到的是携带游戏错误消息的 `WasmScripting.WasmRemoteException`，例如 `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`，因此应按 `Exception` 捕获异常（参见[脚本中的异常](/wasm/errors-and-debugging#exceptions-in-your-script)）。世界或道具脚本只能对自身世界或道具中的 Animator 调用这些写入方法，因此也无法修改任何玩家的 avatar。可以改用 Advanced Settings 条目或 Lua，后者同样仅在脚本构建版本中运行。世界和道具脚本可以读取参数，参见 [Animator 参数](/avatars/animator-parameters/#scripting-view)。

## 测试 [#testing]

要查看哪些写入已生效，开启 Settings > Implementation > OSC > Enable Verbose Logging。游戏随后会记录每个通过 OSC 发送的 avatar 参数。只有写入实际改变了参数值才会发送，因此被跳过或忽略的写入不会留下对应的日志行（参见 [OSC](/avatars/osc/)）。要检查其他玩家看到的效果，可以用第二个客户端加入同一实例，或请朋友协助测试（佩戴已上传的 avatar，因为 Build & Test 的 avatar 不会发送参数值，在其他玩家端会显示为 Incompatible）。对方客户端上的 avatar 副本只会显示已同步的值，留在佩戴者本地的值不会传过去。
