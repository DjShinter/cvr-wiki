---
title: "03：周期摆动动画"
description: 让 Transform 沿可配置的轴往复移动，并通过公有方法在运行时控制运动。
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

此脚本让 `Transform` 围绕初始位置做正弦往复运动，可用于悬浮的可拾取对象、上下浮动的平台等静置时的运动效果。振幅、频率和运动轴都可通过 Inspector 字段设置，`Play`、`Stop`、`SetAmplitude` 和 `SetFrequency` 则是带有 `[ExternallyVisible]` 特性的方法，可以通过 UI 按钮、`CVR Interactable` 或其他脚本调用。此脚本适用于世界和道具。

## 场景配置 [#scene-setup]

1. 在世界或道具中的一个 GameObject 上添加 `TimedAnimator` 组件。
2. 将 `Target` 留空即可移动该 GameObject，也可将同一世界或道具中的另一个 Transform 拖入该字段。
3. 设置 `Axis`、`Amplitude`（单位为米）和 `Frequency Hz`，如果希望通过按钮启动运动，则取消勾选 `Auto Start`。
4. 如有需要，可参照 [02：点击计数器](02-click-counter.md)，在按钮的 On Click () 列表中分别绑定 `Play` 和 `Stop`。

## 代码 [#code]

此脚本可在世界或道具中运行。

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

也可下载脚本文件 [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs)。

`cachedAxis` 字段保存归一化后的轴，省去每帧归一化的开销。`axis` 仍为公有字段，因此可在 Inspector 中调整，但修改后要等下次调用 `Play()` 才会生效。

## 保存 `originLocalPosition` 的原因 [#why-store-originlocalposition]

如果没有记录初始位置，物体就会以局部空间的 `(0,0,0)` 为中心往复移动。在 `Start` 中记录初始位置，就能以物体在编辑器中摆放的位置作为运动中心。注意，`[WasmSerialized]` 仅表示保存字段在构建时的值，每次加载内容时脚本仍会重新开始运行（具体规则见[序列化](../serialization.md)）。

## 适用范围 [#where-it-works]

读取 Transform 适用于任意对象，但只能对脚本所在内容内的对象写入 `localPosition`。对世界脚本而言，这些对象位于世界场景内。对道具脚本而言，则位于该道具下。如果将其他内容的 Transform（例如其他玩家的道具或 avatar）拖入 `Target`，首次写入便会抛出异常，提示目标不属于脚本所在的内容，并在游戏日志中显示错误。`Mathf.Sin` 和矢量运算均在脚本内部执行，适用于所有内容类型，`Time.time` 则可在世界和道具中使用。当前游戏版本中，avatar 脚本调用 `Time.time` 和 Transform 的相关成员时均会抛出异常（见 [avatar 上下文示例](avatar/index.md)）。

每个客户端都会独立运行一份脚本，因此玩家之间的运动不同步。各客户端在加载内容时分别开始正弦运动，两位玩家可能会看到物体处于运动周期中的不同位置。世界中的这类效果通常无需同步。如果必须保持一致，可通过[网络通信](../networking.md)发送共享值来控制正弦运动的相位。

## 测试方法 [#test-it]

在 CCK 的构建工具中使用 Build & Test，观察物体是否移动。如果已绑定按钮，点击 Stop 应使物体回到初始位置，点击 Play 则会重新开始运动。

## 可选练习 [#things-to-try]

将 `axis` 设为 `new Vector3(1f, 0f, 1f)`，使物体沿斜线移动，也可将写入 `target.localPosition` 的操作改为旋转，即 `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`。为 `frequencyHz` 加上 `[Range(0.1f, 5f)]`，即可在 Inspector 中通过滑动条调整频率（此特性只影响编辑器，`[Header]` 和 `[Tooltip]` 也有效，但在当前 CCK 模块中使用 `[Min]` 和 `[TextArea]` 会导致构建失败）。将 `SetAmplitude(float)` 绑定到 UI 滑动条，还可在运行时实时调整运动效果。
