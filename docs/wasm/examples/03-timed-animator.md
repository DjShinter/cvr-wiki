---
title: "03: Timed Animator"
description: A transform that oscillates along a configurable axis, with public methods to control it at runtime.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
---

This script moves a `Transform` along a sine wave around its starting position, which is enough for floating pickups, bobbing platforms and similar idle motion. Amplitude, frequency and axis are inspector fields, and `Play`, `Stop`, `SetAmplitude` and `SetFrequency` are `[ExternallyVisible]` methods you can call from UI buttons, a `CVR Interactable` or other scripts. It works in a world or a prop.

## Scene setup

1. Add the `TimedAnimator` component to a GameObject in your world or prop.
2. Leave `Target` empty to move that GameObject, or drag in another transform that is part of the same world or prop.
3. Set `Axis`, `Amplitude` (metres) and `Frequency Hz`, and untick `Auto Start` if a button should start it.
4. Optionally wire buttons to `Play` and `Stop` in their On Click () lists, as in [02: Click Counter](02-click-counter.md).

## Code

This script runs in a world or a prop.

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

You can also download it as [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

The `cachedAxis` field saves normalizing the axis every frame. `axis` stays a public field so you can tune it in the inspector, but a change only takes effect on the next `Play()`.

## Why store `originLocalPosition`

Without it, the animator would oscillate around `(0,0,0)` in local space instead of around the position you placed the object at in the editor. Capturing the starting position in `Start` keeps your placement. Note that `[WasmSerialized]` only means a field's build-time value is saved; the script still starts fresh on every load ([Serialization](../serialization.md) covers the rules).

## Where it works

Reading a transform works on any object, but writing `localPosition` only works on objects inside your own content: objects in the world's scene for a world script, objects under the prop for a prop script. If you drag a transform from other content into `Target`, such as another player's prop or an avatar, the first write throws an exception saying the target is not your own content, and the error shows in the game log. `Mathf.Sin` and the vector math run inside your script and work everywhere, and `Time.time` works in worlds and props. On an avatar, `Time.time` and the transform calls throw in the current game build ([Avatar Context Examples](avatar/index.md)).

Every client runs its own copy of the script, so the motion is not synced between players. Each one starts the wave when the content loads for them, so two players may see the object at different points of the wave. For a world that is usually fine; if it matters, drive the phase from a shared value sent over [Networking](../networking.md).

## Test it

Use Build & Test in the CCK's builder and watch the object move. If you wired buttons, press Stop to send it back to its starting position and Play to start again.

## Things to try

Set `axis` to `new Vector3(1f, 0f, 1f)` to move diagonally, or swap the `target.localPosition` write for a rotation with `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Adding `[Range(0.1f, 5f)]` to `frequencyHz` gives you an inspector slider (it only affects the editor; `[Header]` and `[Tooltip]` work too, but `[Min]` and `[TextArea]` fail the build in the current CCK module), and binding `SetAmplitude(float)` to a UI slider lets you tune the motion live.
