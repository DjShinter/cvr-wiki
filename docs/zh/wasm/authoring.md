---
title: 编写 WASM 脚本
description: "ChilloutVR WASM 脚本编写方法：所有脚本类遵循的规则、脚本间调用、运行时添加脚本及不可用的 C# 功能。"
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

WASM 脚本是继承自 `WasmBehaviour` 的 C# 类，以组件的形式添加到世界、道具或 avatar 中的对象上。编写方式与 Unity 的 `MonoBehaviour` 类似，但脚本需要编译为在沙箱中运行的模块，因此有几项额外规则。本页介绍这些规则以及多个脚本协作的方式。

## 脚本组件的创建 [#create-a-behaviour]

在 Project 窗口选择 Create > CVR Wasm Behavior (C#)。Unity 会按以下模板创建 `NewWasmBehavior.cs`，类名与文件名一致：

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

将脚本作为组件添加到内容中的任意对象，然后执行构建。CCK 会自动查找内容中的所有脚本组件，包括非激活对象上的组件，无需其他设置。CCK Wasm Project Descriptor 是可选组件，仅用于保存构建设置（见[构建流程](build-pipeline.md#project-descriptor)）。

## 脚本类的规则 [#rules-for-script-classes]

| 规则 | 不遵守规则的后果 |
| --- | --- |
| 直接继承 `WasmBehaviour`，或通过自定义基类间接继承。 | 继承 `MonoBehaviour` 的类无法编译进模块，会报错 `CS7036`，也无法在游戏中运行。 |
| 将类声明为 `partial`。 | 构建时会生成该类的另一部分，缺少此声明会报错 `CS0260`。 |
| 保留无参数的公有构造函数，或不编写构造函数。 | 带参数的构造函数会使构建在生成的文件中报错 `CS7036`，而用 `private` 或 `protected` 声明的无参数构造函数会报错 `WASM0001`。初始化操作应放在 `Awake` 或 `Start` 中。 |
| 每个文件只定义一个脚本类，类名与文件名一致。 | Unity 要求组件的类名和文件名匹配。同一文件中多余的脚本类也可能导致游戏创建错误的脚本，因为构建时会按类名为脚本类编号。 |
| 每个脚本类都使用唯一的类名，即使分属不同的命名空间。 | 构建时仅按类名区分脚本类，因此即使两个同名类位于不同的命名空间也会导致构建失败：先出现 `CS8785` 警告，指出生成的文件名必须唯一，随后报错 `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`。 |
| 将共享基类中的事件方法声明为 `protected`。 | 基类中声明为 `private` 的事件方法会导致构建报错 `CS0122`。 |
| 公有字段不能声明为 `readonly`。 | 构建会报错 `CS0192`（见[序列化](serialization.md#which-fields-are-included)）。 |

可以使用抽象基类，但添加到对象上的类必须是非抽象类。也支持文件范围的命名空间。

## 脚本间的协作 [#how-scripts-work-together]

同一内容中的所有脚本都在同一个模块内运行，因此可以像 Unity 脚本一样相互协作。声明一个以自定义脚本类为类型的字段后，该字段会显示在 Inspector 中，进入游戏后其值就是所引用的脚本对象。`GetComponent<T>()`、`GetComponentInChildren<T>()`、`GetComponentInParent<T>()` 及其复数形式可以按类查找同一内容中的脚本。`static` 字段由该内容中的所有脚本共享。调用其他脚本的方法是普通的 C# 调用，没有额外开销。

以下两个脚本可用于世界和道具：

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

`[ExternallyVisible]` 允许 UI 按钮或 CVR Interactable 调用 `Hit`（见[从 Unity 事件调用脚本](unity-events-rewiring.md)）。脚本无法访问其他内容的脚本，例如道具无法查找或调用世界脚本。要与同一内容在其他客户端上的副本通信，可通过[网络通信](networking.md)发送消息。

## 运行时添加脚本 [#adding-scripts-at-run-time]

对自定义脚本类调用 `AddComponent<T>()` 可以通过编译，也能在 CCK 的编辑器测试模式下运行，但在当前游戏版本中，世界和道具脚本执行此调用会抛出异常。可以预先在 Unity 中将脚本添加到对象上，取消勾选该组件，再通过代码设置其字段，并用 `enabled = true` 启用组件。此时会立即执行 `OnEnable`，并在下一次 `Update` 前执行 `Start`。以下两个脚本可用于世界和道具：

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

添加 `Light` 等 Unity 组件的操作仅限世界使用（见[仅限世界脚本调用的 API](architecture.md#what-only-world-scripts-can-call)）。当前游戏版本中的 avatar 脚本无法添加任何组件。

## 编译常量 [#compile-defines]

构建时只会定义一个表示内容类型的编译常量，因此可以排除不适用于该类型的代码：

| 编译常量 | 定义条件 |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | 构建世界 |
| `CVR_SCRIPTING_CONTEXT_PROP` | 构建道具 |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | 构建 avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | WASM 构建时始终定义，Unity 自身编译时不定义 |

将仅限世界的调用放入 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块。这些调用在道具或 avatar 中虽然能编译，但没有效果。用 `#if !CVR_SCRIPTING_ENVIRONMENT` 包含仅供 Unity 编译的代码，例如编辑器辅助代码或模块中不存在的特性。自定义编译常量通过项目描述符中的 Project Defines 设置。

此示例适用于世界或道具。在当前游戏版本中，avatar 脚本执行 `lamp.enabled = true` 会抛出异常（见[avatar 脚本](permissions.md#avatar-scripts)）。

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## 不可用的功能 [#what-is-not-available]

| 不可用的功能 | 替代方法 |
| --- | --- |
| `StartCoroutine`、`Invoke`、`InvokeRepeating` | 无法通过编译。可在 `Update` 中计时。 |
| 线程及需要等待的 `async` 代码 | 模块不支持多线程，也没有机制恢复处于等待状态的方法（见[脚本的运行方式](architecture.md#one-thread-one-call-at-a-time)）。 |
| `System.IO`、`System.Net`、`UnityEngine.Application` 及其他沙箱之外的 API | [未开放的 API](api/not-exposed.md)列出了替代接口，例如世界中的[文件存储](file-storage.md)。 |
| 反射（`Type.GetType`、`GetMethod`、`Activator.CreateInstance`） | 使用 `switch` 或委托，或者启用 Enable Reflection（见[构建流程](build-pipeline.md#reflection)）。 |
| `OnMouseDown` 和其他鼠标事件、`OnGUI` | 使用 UI 按钮、CVR Interactable 或 `CVRInput`（见[事件](events.md#mouse-events)）。 |
| `Debug.DrawLine` 和 `Debug.DrawRay` | 能通过编译，但不会绘制任何内容。 |
| 自定义 ScriptableObject 资源中的数据 | 将共享数据保存在脚本字段中。 |
| 场景外的预制件资源上的脚本 | 将对象放入场景或道具中，必要时保持非激活，再用 `Instantiate` 创建副本（仅限世界）。 |
| 通过 `Animator` 为脚本字段制作动画 | 通过代码控制字段值，或读取 Animator 参数。 |

## 构建前检查 [#before-you-build]

确认对象上的所有脚本类均继承自 `WasmBehaviour`，且声明为 `partial`。共享脚本中仅限世界的调用应放在 `#if CVR_SCRIPTING_CONTEXT_WORLD` 条件编译块中，按钮调用的每个方法都应带有 `[ExternallyVisible]`。[脚本验证器](validator.mdx)可以在 Unity 构建前检查脚本是否符合这些规则。

## 相关页面 [#related]

[事件](events.md)列出了所有事件及其签名，[序列化](serialization.md)说明哪些字段会传入游戏，[脚本的访问范围](permissions.md)说明调用可能被拒绝的原因，[构建流程](build-pipeline.md)介绍点击构建按钮后发生的操作。
