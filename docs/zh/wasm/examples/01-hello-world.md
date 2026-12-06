---
title: "01：Hello World"
description: "最简 WASM 脚本，在 Start 中写入日志，在 Update 中统计帧数，并在 OnDestroy 中再次写入日志。"
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

在编写实际功能前，可以先构建这个最简脚本，确认工具链能正常工作。脚本继承 `WasmBehaviour`，通过 `Debug.Log` 写入日志，同时读取 `Time.time` 并序列化一个私有的 `int` 字段。这些操作对世界脚本和道具脚本都开放。

## 场景配置 [#scene-setup]

在内容根对象下准备一个 GameObject，并为根对象添加 `CCKWasmProjectDescriptor`。将 `HelloWorld` 脚本挂到该 GameObject 上，或将脚本加入项目描述符的 `includedScripts`。

## 代码 [#code]

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

脚本源文件为 `examples/01_HelloWorld.cs`。

## 运行结果 [#what-to-look-for]

内容加载后，控制台会先显示 `HelloWorld: script started.`，随后每隔 `logEveryNFrames` 帧输出一条日志。默认间隔为 60 帧，帧率为 60 fps 时约每秒输出一次。将该值设为 `0` 或更小即可关闭定期输出。传送离开、世界卸载等情况会使脚本实例被释放，此时控制台会显示 `HelloWorld: script stopped.`。

## 字段与 API [#walkthrough]

`public int logEveryNFrames = 60;` 声明的是公有字段，因此默认参与序列化，也可在 Unity 的 Inspector 中修改。

`[WasmSerialized] private int frames;` 声明的是私有字段，只有加上这个特性才会序列化。CCK 在构建时将字段值写入模块，内容每次重新加载时都从该值开始计数。

`Debug.Log` 通过游戏中的手写绑定（`DebugLinks`）将输出写入 CVR 日志。`Time.time` 是已绑定的只读属性，返回场景加载后经过的时间，单位为秒。

## 权限模型 [#permission-model]

调用 `Debug.Log` 时无需进行访问检查，`Time.time` 的访问检查则对任意所有者和目标均会通过，因此 `HelloWorld` 可在世界和道具中运行。avatar 脚本目前的支持情况见 [avatar 上下文](avatar/index.md)。

## 可选练习 [#things-to-try]

确认脚本能运行后，在 Inspector 中修改 `logEveryNFrames`，再重新构建并检查新值是否生效。也可添加 `void OnEnable() => Debug.Log("Enabled");` 和 `void OnDisable() => Debug.Log("Disabled");`，通过日志观察脚本的启用和禁用。如果随后为 `logEveryNFrames` 加上 `[NonWasmSerialized]`，Inspector 中的修改便不会传到运行时。

脚本还可实现哪些 Unity 事件，见[事件](../events.md)。各项特性的用法见[序列化](../serialization.md)。
