---
title: "03：周期摆动动画"
description: 让 Transform 沿可配置的轴往复移动，并提供可在运行时控制运动的公有方法。
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

这个脚本让 `Transform` 围绕初始位置做正弦往复运动，适合给悬浮的可拾取对象、上下浮动的平台等添加待机动作。振幅、频率和运动轴都是公有字段。你可以将 `Play`、`Stop`、`SetAmplitude` 和 `SetFrequency` 这些带有 `[ExternallyVisible]` 特性的方法绑定到 UI 按钮或触发器，也可以从其他脚本调用它们。只有目标位于你自己的内容中（作用域为 `Self`），脚本才能写入它的位置。

## 场景设置

把 `TimedAnimator` 脚本挂到一个 GameObject 上，并在内容根对象上添加 `CCKWasmProjectDescriptor`。将 `Target` 字段留空时，脚本默认使用自身的 Transform。你也可以把它设为内容根对象下某个子对象的 Transform。

## 代码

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

有了 `cachedAxis`，每帧就能省去 `sqrt` 运算，也就是 `axis.normalized` 里求平方根的那一步。`axis` 仍是公有字段，可以在 Inspector 中调整，修改会在下次 `Play()` 开始播放时生效。

源文件为 `examples/03_TimedAnimator.cs`。

## 权限模型

| 调用 | 所有者 | 作用域 |
| --- | --- | --- |
| `Transform.localPosition`（读取） | 任意 | `Self` 或外部内容 |
| `Transform.localPosition`（写入） | 任意 | 仅限 `Self` |
| `Time.time` | 任意 | 任意 |

`Mathf.Sin` 和 `Vector3.normalized` 都是 WASM 模块内的普通 C# 运算，无需调用宿主。如果把其他内容中的 Transform（例如另一个道具或玩家的 Transform）拖到 `Target`，首次写入位置时就会抛出 `WasmAccessDeniedException`。[权限](../permissions.md)解释了写入为何要求 `Self` 作用域。

## 为什么要保存 `originLocalPosition`

如果没有这个值，物体就会围绕局部空间的 `(0,0,0)` 往复移动。要以你在编辑器中摆放的位置为中心，就在首次运行 `Start` 时记录初始位置，再用 `[WasmSerialized]` 把这个私有字段纳入序列化状态。私有字段为何需要这个特性，见[序列化](../serialization.md)。

## 动手试试

把 `axis` 设为 `new Vector3(1f, 0f, 1f)`，让物体斜向移动。也可以把对 `target.localPosition` 的写入换成 `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`，让物体来回旋转。用 `[Range(0.1f, 5f)]` 修饰 `frequencyHz`，Inspector 就会显示一个滑动条。这个特性只影响编辑器界面。把 `SetAmplitude(float)` 绑定到 UI 滑动条，就能在运行时调整振幅。
