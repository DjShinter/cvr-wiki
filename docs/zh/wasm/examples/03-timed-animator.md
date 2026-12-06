---
title: "03：周期摆动动画"
description: 让 Transform 沿可配置的轴往复移动，并通过公有方法在运行时控制运动。
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

这个脚本让 `Transform` 沿指定轴以初始位置为中心做正弦往复运动，可用于悬浮的可拾取物、上下浮动的平台等待机动画。振幅、频率和运动轴都是公有字段，`Play`、`Stop`、`SetAmplitude` 和 `SetFrequency` 则是带有 `[ExternallyVisible]` 特性的方法，既可绑定到 UI 按钮或触发器，也可由其他脚本调用。只有目标位于脚本所在的内容中（作用域为 `Self`），脚本才能写入其位置。

## 场景配置 [#scene-setup]

将 `TimedAnimator` 脚本挂到一个 GameObject 上，并在内容根对象上添加 `CCKWasmProjectDescriptor`。将 `Target` 留空时，脚本默认使用自身所在对象的 Transform，也可将内容根对象下某个子对象的 Transform 指定为目标。

## 代码 [#code]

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

`cachedAxis` 缓存的是归一化后的轴，省去每帧执行 `sqrt` 的开销，这一步原本由 `axis.normalized` 完成。`axis` 保留为公有字段，可在 Inspector 中调整，改动要等下次通过 `Play()` 开始播放时才会生效。

脚本源文件为 `examples/03_TimedAnimator.cs`。

## 权限模型 [#permission-model]

| 调用 | 所有者 | 作用域 |
| --- | --- | --- |
| `Transform.localPosition`（读取） | 任意 | `Self` 或外部内容 |
| `Transform.localPosition`（写入） | 任意 | 仅限 `Self` |
| `Time.time` | 任意 | 任意 |

`Mathf.Sin` 和 `Vector3.normalized` 由 WASM 模块内的 C# 代码直接计算，无需调用宿主。若将其他内容中的 Transform（例如另一个道具或玩家的 Transform）拖入 `Target` 字段，第一次写入位置时就会抛出 `WasmAccessDeniedException`。写入时对 `Self` 作用域的要求见[权限](../permissions.md)。

## 初始位置字段 `originLocalPosition` [#why-store-originlocalposition]

若不记录初始位置，物体就会以局部空间的 `(0,0,0)` 为中心来回移动。脚本在 `Start` 首次运行时记录物体在编辑器中摆放的位置，以此作为运动中心，并通过 `[WasmSerialized]` 将这个私有字段纳入序列化状态。私有字段需要此特性的原因见[序列化](../serialization.md)。

## 可选练习 [#things-to-try]

将 `axis` 设为 `new Vector3(1f, 0f, 1f)`，物体就会沿斜线移动。若要改为往复旋转，可将对 `target.localPosition` 的写入改为 `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`。用 `[Range(0.1f, 5f)]` 修饰 `frequencyHz` 后，便可在 Inspector 中用滑动条调整频率。此特性只影响编辑器，对运行时无效。将 `SetAmplitude(float)` 绑定到 UI 滑动条，则可在运行中实时调整振幅。
