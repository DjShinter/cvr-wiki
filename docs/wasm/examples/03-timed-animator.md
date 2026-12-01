---
title: "03: Timed Animator"
description: A transform that oscillates along a configurable axis, with public methods to control it at runtime.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
---

This script moves a `Transform` along a sine wave around its starting position, which is enough for floating pickups, bobbing platforms and similar idle motion. Amplitude, frequency and axis are public fields, and `Play`, `Stop`, `SetAmplitude` and `SetFrequency` are `[ExternallyVisible]` methods you can bind to UI buttons or triggers or call from other scripts. Writing the position requires the target to be inside your own content (scope `Self`).

## Scene setup

Put the `TimedAnimator` script on one GameObject and a `CCKWasmProjectDescriptor` on the content root. Either leave the `Target` field empty, in which case it defaults to the script's own transform, or wire it to a child Transform of your content root.

## Code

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

The `cachedAxis` field saves a per-frame `sqrt` inside `axis.normalized`. `axis` stays a public field so you can tune it in the inspector, but a change only takes effect on the next `Play()`.

Source file: `examples/03_TimedAnimator.cs`.

## Permission model

| Call | Owner | Scope |
| --- | --- | --- |
| `Transform.localPosition` (get) | Any | `Self` or external content |
| `Transform.localPosition` (set) | Any | `Self` only |
| `Time.time` | Any | Any |

`Mathf.Sin` and `Vector3.normalized` are plain guest C# and make no host call. If you drag a transform from other content (another prop, a player) into `Target`, the first assignment throws `WasmAccessDeniedException`. [Permissions](../permissions.md) explains why writes need `Self` scope.

## Why store `originLocalPosition`

Without it, the animator would oscillate around `(0,0,0)` in local space instead of around the position you placed the object at in the editor. Capturing the starting position in the first `Start` keeps your placement, and `[WasmSerialized]` keeps the private field in the serialized state ([Serialization](../serialization.md) covers why private fields need it).

## Things to try

Set `axis` to `new Vector3(1f, 0f, 1f)` to move diagonally, or swap the `target.localPosition` write for a rotation with `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Adding `[Range(0.1f, 5f)]` to `frequencyHz` gives you an inspector slider (it is an editor attribute with no runtime effect), and binding `SetAmplitude(float)` to a UI slider lets you tune the motion live.
