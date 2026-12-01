---
title: "01: Hello World"
description: "The simplest possible WASM script: logs on Start, counts frames in Update, logs on OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
---

TL;DR: Confirms the toolchain works. Subclasses `WasmBehaviour`, logs via `Debug.Log`, reads `Time.time`, and serializes one private `int`. It touches nothing that a world or prop script could be denied.

## Scene setup

You need one GameObject in your content root and a `CCKWasmProjectDescriptor` on the content root. Attach the `HelloWorld` script to the GameObject (or add it to `includedScripts` on the descriptor).

## Code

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

Source file: `examples/01_HelloWorld.cs`.

## What to look for

The console shows `HelloWorld: script started.` once the content loads. After that you get a log line every `logEveryNFrames` frames (default 60, about once per second at 60 fps). A value of `0` or less turns the periodic log off.

On instance disposal (teleport away, world unload) the console shows `HelloWorld: script stopped.`

## Walkthrough

`public int logEveryNFrames = 60;` is a public field, so it is serialized by default and editable in the Unity inspector.

`[WasmSerialized] private int frames;` is a private field that is serialized because of the attribute. Its build-time value is baked into the module; a content reload starts it again from that value.

`Debug.Log` is a hand-written binding in the game (`DebugLinks`) that writes to the CVR log. `Time.time` is a bound read-only property; it returns seconds since scene load.

## Permission model

`Debug.Log` runs no access check. `Time.time` runs one that any owner and any target pass. `HelloWorld` works in worlds and props. See the [Avatar context](avatar/index.md) page for the current state of avatar scripts.

## Extensions to try

Change `logEveryNFrames` in the inspector and confirm the rebuild picks it up.

Add `void OnEnable() => Debug.Log("Enabled");` and `void OnDisable() => Debug.Log("Disabled");` and watch the enable and disable transitions.

Mark `logEveryNFrames` `[NonWasmSerialized]` and observe that inspector edits no longer reach the runtime.

## Related

See [Events](../events.md) for the other Unity events you can add and [Serialization](../serialization.md) for the attribute rules.
