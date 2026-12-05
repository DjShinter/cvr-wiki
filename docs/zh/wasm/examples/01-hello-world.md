---
title: "01：Hello World"
description: "一个最小的 WASM 脚本，在 Start 中写日志，在 Update 中统计帧数，在 OnDestroy 中再写一条日志。"
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

先构建这个脚本，确认工具链能正常工作，再编写自己的功能。它继承 `WasmBehaviour`，用 `Debug.Log` 写日志，读取 `Time.time`，并序列化一个私有的 `int` 字段。世界和道具脚本都能执行这些操作。

## 场景设置

在内容根对象下准备一个 GameObject，并在内容根对象上添加 `CCKWasmProjectDescriptor`。把 `HelloWorld` 脚本挂到这个 GameObject 上，或者把它添加到描述符的 `includedScripts` 中。

## 代码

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

源文件为 `examples/01_HelloWorld.cs`。

## 运行结果

内容加载后，控制台会先显示 `HelloWorld: script started.`，之后每隔 `logEveryNFrames` 帧输出一条日志。默认间隔为 60 帧，也就是在 60 fps 时大约每秒一次。把该值设为 `0` 或更小即可关闭定期日志。当脚本实例被释放时，例如你传送离开或世界卸载时，控制台会显示 `HelloWorld: script stopped.`。

## 代码说明

`public int logEveryNFrames = 60;` 是公有字段，默认会序列化，你可以在 Unity 的 Inspector 中编辑。

`[WasmSerialized] private int frames;` 是私有字段，靠这个特性才会被序列化。构建时的值会写入模块，内容重新加载后，计数会从这个值重新开始。

`Debug.Log` 是游戏中手写的绑定（`DebugLinks`），会写入 CVR 日志。`Time.time` 是已绑定的只读属性，返回自场景加载以来经过的秒数。

## 权限模型

`Debug.Log` 无需访问检查，`Time.time` 的访问检查允许所有所有者和目标通过，所以 `HelloWorld` 可以在世界和道具中运行。角色脚本的当前支持情况见[角色上下文](avatar/index.md)。

## 动手试试

脚本运行起来后，在 Inspector 中修改 `logEveryNFrames`，重新构建并确认新值已生效。你也可以添加 `void OnEnable() => Debug.Log("Enabled");` 和 `void OnDisable() => Debug.Log("Disabled");`，观察脚本何时启用和禁用。如果再给 `logEveryNFrames` 加上 `[NonWasmSerialized]`，Inspector 中的修改就不会传到运行时。

其他可添加的 Unity 事件见[事件](../events.md)，特性的使用规则见[序列化](../serialization.md)。
