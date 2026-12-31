---
title: "01：Hello World"
description: "最简 WASM 脚本，在 Start 中写入日志，在 Update 中统计帧数，并在 OnDestroy 中再次写入日志。"
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

编写实际功能前，先构建这个脚本，确认开发环境可以正常工作。脚本启动时向游戏日志写入一条消息，此后每隔 60 帧写入一条，并在销毁时再写入最后一条。世界和道具均可运行此脚本。

## 场景配置 [#scene-setup]

1. 在世界或道具内创建一个空 GameObject（对于道具，将其放在挂有 `CVR Spawnable` 的对象下）。
2. 为其添加 `HelloWorld` 组件。
3. 保留 `Log Every N Frames` 的默认值 `60`，或按需修改。

## 代码 [#code]

此脚本可在世界或道具中运行。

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

也可下载脚本文件 [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs)。

## 运行结果 [#what-you-should-see]

内容加载后，游戏日志会显示 `HelloWorld: script started.`，随后每隔 `logEveryNFrames` 帧写入一条消息。帧率为 60 fps 时约每秒写入一次。将该字段设为 `0` 或更小的值即可关闭定期输出。对象被销毁时，例如世界卸载或道具被删除时，日志会显示 `HelloWorld: script stopped.`。

## 测试方法 [#test-it]

在 CCK 的构建工具中对世界使用 Build & Test，即可在本地 ChilloutVR 客户端中加载该世界。当前游戏版本的 Build & Test 无法生成道具（ChilloutVR 显示 "Loading local test prop"，之后没有道具出现），因此要测试道具中的脚本，需要先上传道具，再在游戏中生成。随后按照[游戏日志](/logs/)中的说明打开日志，搜索 `HelloWorld`。WASM 输出的日志没有专用标签，因此这些消息均以脚本名称开头。

如果没有看到任何输出，检查游戏是否使用支持脚本的分支（public-scripting 或 public-nightly），并在日志中查看内容加载时是否出现异常。

## 字段与 API [#walkthrough]

`public int logEveryNFrames = 60;` 声明了一个公有字段，构建时会保存 Inspector 中设置的值，脚本启动时即采用该值。

`[WasmSerialized] private int frames;` 是私有字段，只有加上此特性才会保存。每次加载内容时，字段都从构建时保存的值开始，不会保留上一次会话中的状态。

`Debug.Log` 将消息写入游戏日志。`Time.time` 是 Unity 的 `Time.time`，返回从游戏启动至今经过的秒数，因此加载内容时其值并非零。

## 适用范围 [#where-it-works]

世界和道具均可直接运行此脚本。在 avatar 中，`Debug.Log` 可以正常使用，但当前游戏版本的 `Time.time` 会抛出异常，导致定期输出失败。原因见 [avatar 上下文示例](avatar/index.md)。

## 可选练习 [#things-to-try]

在 Inspector 中修改 `logEveryNFrames`，重新构建并检查新值是否生效。添加 `void OnEnable() => Debug.Log("Enabled");` 和 `void OnDisable() => Debug.Log("Disabled");`，切换 GameObject 的活动状态，观察这两个方法的执行情况。如果为 `logEveryNFrames` 加上 `[NonWasmSerialized]` 特性，Inspector 中设置的值就不会被保存，脚本将使用代码中声明的默认值。

[事件](../events.md)列出了还可以添加的其他 Unity 事件，[序列化](../serialization.md)介绍各项特性的使用规则。
