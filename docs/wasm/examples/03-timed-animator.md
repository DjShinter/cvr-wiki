---
title: "03: Timed Animator"
description: A transform oscillates along a configurable axis; runtime control via public methods.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
---

TL;DR: Moves a `Transform` along a sine wave around its starting position. Amplitude, frequency and axis are public fields; `Play`, `Stop`, `SetAmplitude` and `SetFrequency` are `[ExternallyVisible]` methods you can bind to UI buttons or triggers, or call from other scripts. Writing the position requires the target to be inside your own content (scope `Self`).

## Scene setup

Put the `TimedAnimator` script on one GameObject and a `CCKWasmProjectDescriptor` on the content root. Leave the `Target` field empty (it defaults to the script's own transform) or wire it to a child Transform of your content root.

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

The `cachedAxis` field avoids a per-frame `sqrt` inside `axis.normalized`. `axis` stays a public field so the inspector can tune it; changes take effect on the next `Play()`.

Source file: `examples/03_TimedAnimator.cs`.

## Permission model

| Call | Owner | Scope |
| --- | --- | --- |
| `Transform.localPosition` (get) | Any | `Self` or external content |
| `Transform.localPosition` (set) | Any | `Self` only |
| `Time.time` | Any | Any |

`Mathf.Sin` and `Vector3.normalized` are plain guest C#, with no host call. Dragging a transform from other content (another prop, a player) into `Target` throws `WasmAccessDeniedException` at the first assignment.

## Why store `originLocalPosition`

Without it, the animator would oscillate around `(0,0,0)` in local space instead of the position you placed the object at in the editor. Capturing the starting position in the first `Start` preserves the author's placement, and `[WasmSerialized]` keeps the private field in the serialized state.

## Extensions to try

Set `axis` to `new Vector3(1f, 0f, 1f)` to move diagonally, or replace the `target.localPosition` write with rotation: `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`.

Add `[Range(0.1f, 5f)]` to `frequencyHz` for an inspector slider. It is an editor attribute with no runtime effect.

Bind `SetAmplitude(float)` to a UI slider to tune it live.

## Related

See [Permissions](../permissions.md) for why `Self` scope matters for writes and [Serialization](../serialization.md) for why the private fields need `[WasmSerialized]`.
