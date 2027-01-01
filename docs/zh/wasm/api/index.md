---
title: API 参考
description: "ChilloutVR WASM 脚本可调用的接口、类型参考中世界、道具和 avatar 的可用性说明、可修改的对象及调用被拒绝的情况。"
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fabb4a393921"
---

除了普通 C# 代码，`WasmBehaviour` 脚本还可以调用 ChilloutVR API、`WasmScripting` 中的辅助工具，以及大部分 Unity API。本页介绍各部分的内容、类型参考中的可用性说明、脚本可修改的对象，以及接口在当前内容类型中不可用时的表现。

本节以 CCK 4.0.3-Preview.2-WASM（CCK WASM 模块 0.0.86）和游戏的 public-scripting 2027-01-01 版本（构建 ID 27823568）为准。

## 可调用的接口 [#what-you-can-call]

| 类别 | 命名空间 | 内容 | 参考页面 |
| --- | --- | --- | --- |
| ChilloutVR API | `CVR` | `Player`、`LocalPlayer`、`LocalPlayer.CharacterController`、`Avatar`、`AvatarPoint`、`Prop`、`Portal`、`World`、`WorldSettings`、`CVRInput`，以及 `Networking` 和 `SendType`（构建时位于 `CVR` 中，在 Unity 中则位于 `WasmScripting`，因此需要引入两个命名空间） | [CVR API](cvr-bindings.md) |
| 脚本辅助工具 | `WasmScripting` | `WasmBehaviour`、`FileStorage`、`WorldPermissions`、`WasmUtils`、`BufferWriter`、`BufferReader` 以及序列化和事件特性 | [CVR API](cvr-bindings.md)、[BufferReader 与 BufferWriter](buffer-reader-writer.md)、[可用特性](available-attributes.md) |
| Unity API | `UnityEngine`、`UnityEngine.UI`、`TMPro`、`UnityEngine.AI`、`Unity.AI.Navigation`、`UnityEngine.Animations`、`UnityEngine.Rendering`、`UnityEngine.Playables`、`UnityEngine.EventSystems` | 约 320 种类型，涉及变换、物理、渲染、音频、动画、UI、文本和导航 | [UnityEngine 绑定范围](unity-surface.md)、[类型参考](/wasm/api/types/)、[绑定列表](bindings-surface.mdx) |
| 普通 C# | `System` 及 .NET 的其余部分 | 数学运算、字符串、集合、LINQ，以及 `Vector3`、`Quaternion`、`Color` 等 Unity 值类型 | 直接在脚本中执行，无需调用游戏接口，因此适用于所有内容类型 |

其他接口和功能均未开放，例如 `Application`、`PlayerPrefs` 和协程。[未开放的 API](not-exposed.md)列出了常见的缺失接口及替代方案。

## Unity 与构建时的编译兼容性 [#write-code-that-compiles-in-unity-and-in-the-build]

脚本会编译两次。Unity 使用 CCK 提供的 API 副本进行编译，以便编辑脚本并在 Inspector 中填写字段。构建时，CCK 会根据游戏实际使用的 API（CCK WASM 模块 0.0.86）再次编译脚本。最终以第二次编译为准，两次编译所使用的 API 并不完全一致。

| 在 Unity 中 | 构建时 | 处理方式 |
| --- | --- | --- |
| 未绑定的 Unity 成员，例如 `StartCoroutine`、`Invoke`、`Application`、`PlayerPrefs`、`Resources`、`[TextArea]`、`[ContextMenu]` | 缺失。构建失败，通常出现 CS0103、CS0117、CS0246 或 CS1061 | 避免使用这些成员。仅供 Unity 编辑器使用的特性放在 `#if !CVR_SCRIPTING_ENVIRONMENT` 内 |
| `Networking` 和 `SendType` 位于 `WasmScripting` 中 | 位于 `CVR` 中 | 写入 `using CVR;` 和 `using WasmScripting;`，使用不带命名空间的名称 |
| 存在 `WasmAccessDeniedException` | 无此名称 | 捕获 `Exception`，见[可捕获的异常](#errors-you-can-catch) |
| `CVRFile.Bytes` 为 `byte[]` | 类型为 `Span<byte>` | 按跨度类型使用 |
| 存在 `CVR.CVRCamera` | 缺失 | 避免使用，见 [CVR 摄像机](cvr-camera.md) |
| 缺少 `CVR.CVRClone`、`CVR.CVRUtils`、`CVR.WasmVM` | 这些类型存在 | 使用这些类型的代码放在 `#if CVR_SCRIPTING_ENVIRONMENT` 内。只有 `CVRUtils.CrashVM()` 有实际效果，见[限制](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` 位于 `ABI_RC.Core` 中 | 名称为 `CVR.CVRLayers` | 使用[层](/cck/layers#the-layer-table)中列出的层编号 |

两种编译环境中都存在一处名称冲突。同时使用 `using CVR;` 和 `using UnityEngine;` 时，`Avatar` 既可能指 `CVR.Avatar`，也可能指 `UnityEngine.Avatar`，所以应写成 `CVR.Avatar`，否则编译会出现 CS0104 错误。

构建过程中还会根据内容类型定义 `CVR_SCRIPTING_CONTEXT_WORLD`、`CVR_SCRIPTING_CONTEXT_PROP` 或 `CVR_SCRIPTING_CONTEXT_AVATAR` 中的一个符号。因此，可以用 `#if CVR_SCRIPTING_CONTEXT_WORLD` 防止仅限世界的代码进入道具构建产物。Unity 中不会定义这三个符号，运行时可通过 `WasmUtils.GetObjectContext()` 获取同样的内容类型信息。

所有构建均会定义 `CVR_SCRIPTING_ENVIRONMENT`，Unity 中始终不定义。因此，`#if CVR_SCRIPTING_ENVIRONMENT` 可以使 Unity 跳过仅在构建时存在的名称，`#if !CVR_SCRIPTING_ENVIRONMENT` 则可以避免将仅供 Unity 编辑器使用的代码编入构建产物（见[条件编译符号](../authoring.md#compile-defines)）。

## 类型参考的阅读方式 [#reading-a-type-page]

每种已绑定的类型在[类型参考](/wasm/api/types/)中都有对应的页面。每个成员都有三个可用性标记，分别对应世界、道具和 avatar 脚本。

| 可用性标记 | 含义 |
| --- | --- |
| 可用 | 调用可以执行。访问范围列说明接受哪些对象 |
| 部分可用 | 只有部分重载可用，或者只支持读取或只支持写入 |
| 无效果 | 成员仅限世界。道具或 avatar 脚本可以通过编译，但调用无效果，只返回默认值 |
| 抛出异常 | 在此内容类型中调用会抛出异常。avatar 脚本中所有带访问检查的成员均属于此类 |

| 访问范围 | 含义 |
| --- | --- |
| 无 | 无需检查，因此 avatar 脚本也可使用 |
| 任意目标 | 接受任意对象。在世界和道具中调用此类成员不会引发访问异常，在 avatar 中总是抛出异常 |
| 自身内容或其他内容 | 接受脚本所在内容及场景中的其他内容。预制件资源会引发异常 |
| 仅限自身内容 | 除脚本所在内容中的对象外，其他对象均会引发异常 |
| 仅限生成者的副本 | 道具只能由生成者客户端上的脚本副本调用此成员。世界脚本始终通过检查 |

同一属性的读写权限往往不同。例如读取 `Transform.position` 时可以访问其他内容，写入时则要求对象属于脚本所在的内容。[绑定列表](bindings-surface.mdx)提供了可统一搜索的成员访问说明，还标明游戏会在哪些内容类型（avatar、道具、世界）中保留各类组件。

## 脚本所在的内容 [#your-own-content]

大多数涉及对象的调用都会先检查对象属于哪项内容。

| 脚本所在的内容类型 | 视为自身内容的对象 |
| --- | --- |
| 世界 | 世界自身场景中的所有对象，包括脚本在该场景中创建的对象 |
| 道具 | 道具的根对象及其下的所有对象 |
| avatar | 当前游戏版本中没有可用的自身内容，详见下文 |

其余对象均属于其他内容，包括玩家及其 avatar、其他道具、传送门和游戏自身的对象。通常可以读取其他内容，但修改会抛出异常。不属于任何场景的预制件资源不允许用于任何调用，包括读取和 `Instantiate`。因此，如需在世界中生成对象副本，先在场景中放置一个已停用的模板对象，再以它为模板实例化。静态成员（如 `Physics.Raycast`、`Time.time`）没有目标对象，因此只取决于脚本所在的内容类型。

每个加载了道具且 Scripts 内容过滤设置允许道具脚本运行的客户端都会运行脚本（默认是生成者及其好友的客户端）。生成者电脑上的脚本副本具有所有者身份，其他副本则没有。少数调用，例如 `Prop.Destroy()`，只能由所有者的副本执行。`WasmUtils.GetOwnerContext()` 可以判断当前脚本副本的所有者上下文。世界脚本也在每个客户端上运行，并且始终通过所有者检查。

avatar 脚本可以加载并运行，但当前游戏版本不会为其赋予所有者身份，因此调用任何带访问检查的成员都会抛出异常。这包括除 `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`、`Object.ToString`、`Object.GetHashCode` 以外的所有 Unity 成员，以及所有会修改状态的 CVR 调用。普通 C#、大部分 CVR 读取方法（`Player.GetUserId()` 和 `GetUsername()` 除外）、`Networking`、`CVRInput` 和 `== null` 检查仍然可用。类型参考对每个成员都有标记。

修改对象前，可调用 `WasmUtils.GetScopeContext(obj)` 检查对象的作用域。若对象属于脚本所在的内容，则返回 `Self`，其他内容返回 `ExternalContent`，预制件资源返回 `None`。以下世界或道具脚本可以旋转任意指定的对象，前提是对象属于同一个世界或道具。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Unity 的 Play Mode 无法测试上述访问限制。CCK 在编辑器中会将所有对象视为脚本所在的内容，所有脚本都具有所有者身份，因此游戏中会抛出异常的调用在编辑器中可能正常执行。测试世界脚本时，使用 Build & Test 在游戏中运行。当前游戏版本的 Build & Test 不会生成道具，因此需要上传道具并生成它，再通过另一个未生成该道具的客户端进行测试。只有该客户端的玩家是生成者的好友，或已将道具的 Scripts 过滤选项设为 Show，才会运行该道具的脚本。

## 调用在当前内容类型中不可用时的表现 [#when-a-call-does-not-work-where-you-are]

共有四种不同的情况，只有第一种会在构建时表现出来。

| 表现 | 出现条件 | 可观察到的结果 |
| --- | --- | --- |
| 构建失败 | 构建使用的 API 中没有该成员 | 即使 Unity 已成功编译脚本，CCK 构建输出中仍会出现 C# 错误，通常为 CS0103、CS0117、CS0246 或 CS1061 |
| 调用无效果 | 道具或 avatar 脚本调用仅限世界的成员 | 无错误。数值返回 0，`bool` 为 false，结构体各字段清零。Unity 成员返回的字符串和数组为 `null`，而 `FileStorage` 等 CVR 成员会返回空字符串和空数组。应返回对象的调用可能返回 `null`，也可能返回一个不等于 `null` 但并非实际目标的对象，使用它时会抛出异常 `Handle resolves to ..., expected ...` 或作用于脚本所在内容中的另一个对象 |
| 调用抛出异常 | 访问检查失败、达到限制，或成员尚未实现 | 异常中包含游戏返回的消息，详见下文 |
| 脚本执行被中断 | 单次调用超出执行时间预算 | 见[限制](../limits.md) |

可能被道具脚本使用的共享代码，应在调用仅限世界的成员前通过 `WasmUtils.GetObjectContext()` 检查内容类型，因为调用无效果时不会有后续提示。

### 可捕获的异常 [#errors-you-can-catch]

下表列出了最常见的异常消息。

| 消息 | 原因 |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | 脚本试图修改其他内容中的对象 |
| `... requires Self or ExternalContent scope, the target object is None.` | 对象是预制件资源 |
| `... requires Any owner context, this script runs as None.` | avatar 脚本调用了带访问检查的成员 |
| `... requires Self owner context, this script runs as Other.` | 道具在非生成者客户端上的脚本副本调用了仅限所有者的成员 |
| `The method or operation is not implemented.` | 成员存在，但尚未实现功能（`World`、`Player.SetOriginPosition`） |
| `Texture dimensions are out of range ...`、`Physics.gravity magnitude is capped at 1000.` 等 | 触及安全限制，见[限制与安全规则](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | 玩家尚未授予文件存储权限 |

访问异常消息的第一个单词采用游戏内部的成员命名方式，例如 `Transform_set_position_1` 表示 `Transform.position` 的写入方法。

`catch` 收到的异常取决于构建方式。在普通构建（Build & Test 或上传）中，游戏报告的所有错误都会以 `WasmScripting.WasmRemoteException` 的形式传给脚本，其中包含上表中的消息。该类型只存在于构建使用的 API 中，因此 Unity 中捕获该类型的 `catch` 无法通过编译。在调试构建（Unity 的 Play Mode，或在 `CCKWasmProjectDescriptor` 中启用调试）中，CCK 会在异常进入 `catch` 前包装 `try` 内抛出的每个异常，包括脚本自身的代码引发的异常。此时 `e.Message` 并非实际错误消息（包装异常本身没有消息，未启用反射时会显示类似 `Exception_WasThrown, ...` 的内容），实际异常位于 `e.InnerException` 中。因此，如前面的示例所示，应统一捕获 `Exception`，并读取 `e.GetBaseException().Message`。指定具体类型的 `catch`（例如 `catch (IndexOutOfRangeException)`）在普通构建中可以匹配相应异常，在调试构建中则无法匹配。

无论脚本是否捕获异常，游戏都会在日志中写入类似 `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` 的内容及完整异常信息。未捕获的异常也会被记录（在 `OnWorldPermissionsChanged` 中抛出的异常会显示为 `TrapException`，见[世界权限](../world-permissions.md#when-your-script-learns-the-answer)）。如果异常发生在同时分发给多份脚本的事件中（例如 `Update`），还会终止该事件的后续分发。同一世界或道具中尚未收到 `Update` 的脚本行为会错过这一帧的事件。

### 对象引用 [#objects-you-hold]

API 返回的对象是指向游戏内对象的引用，保存在当前客户端为脚本维护的表中。用 `== null` 检查引用，游戏会判断对象是否仍然存在。`is null`、`?.` 和 `??` 仅检查 C# 变量本身。已销毁的对象与 `null` 比较时结果为相等，对其执行调用会抛出异常。

引用只对当前客户端上的脚本有意义，因此不要将引用保存到文件存储或通过网络消息发送。可以改为发送稳定的标识，例如 `Player.GetNetworkId()` 的返回值，或者脚本自身对象数组中的索引。返回的数组（例如 `Player.GetAllPlayers()` 或 `GetComponents<T>()` 的结果）是调用时生成的副本，需要最新数据时应再次调用。将已获取的数据保存在字段中，避免每帧重复获取（见[性能](../performance.md)）。

脚本的所有代码均在游戏主线程上执行，执行范围限于触发代码的事件。反射默认关闭，可在 `CCKWasmProjectDescriptor` 中启用，但模块体积会大幅增加。

## 各项功能的参考页面 [#where-to-find-each-area]

| 用途 | 页面 |
| --- | --- |
| 查找玩家、道具、avatar 和传送门 | [CVR API](cvr-bindings.md) |
| 移动本地玩家，修改移动速度、跳跃或重力 | [LocalPlayer.CharacterController](character-controller.md) |
| 读取或覆盖玩家的操作输入 | [CVR 输入](cvr-input.md) |
| 隐藏道具或其他玩家 | [世界设置](world-settings.md) |
| 使用玩家的摄像机或自行设置的摄像机 | [CVR 摄像机](cvr-camera.md) |
| 向其他玩家发送数据 | [网络通信](../networking.md)与 [BufferReader 与 BufferWriter](buffer-reader-writer.md) |
| 保存数据以供再次进入世界时使用 | [文件存储](../file-storage.md)与[世界权限](../world-permissions.md) |
| 在 Inspector 中设置字段，通过按钮调用方法 | [可用特性](available-attributes.md)与[序列化](../serialization.md) |
| 响应玩家加入、触发器和输入 | [事件](../events.md) |
| 使用 Unity 类型并了解相关限制 | [UnityEngine 绑定范围](unity-surface.md) |
| 查明接口缺失的原因 | [未开放的 API](not-exposed.md) |
| 查询单个成员 | [类型参考](/wasm/api/types/)或[绑定列表](bindings-surface.mdx) |
