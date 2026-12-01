---
title: "01: Hello World"
description: "A minimal WASM script that logs on Start, counts frames in Update and logs again on OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
---

This is the script to build first, to confirm your toolchain works before you write anything real. It subclasses `WasmBehaviour`, logs through `Debug.Log`, reads `Time.time` and serializes one private `int`, and none of that is something a world or prop script could be denied.

## Scene setup

You need one GameObject in your content root and a `CCKWasmProjectDescriptor` on the content root. Attach the `HelloWorld` script to the GameObject, or add it to `includedScripts` on the descriptor.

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

Once the content loads, the console shows `HelloWorld: script started.` and then a log line every `logEveryNFrames` frames (default 60, which is about once per second at 60 fps). Set it to `0` or less to turn the periodic log off. When the instance is disposed, for example when you teleport away or the world unloads, you get `HelloWorld: script stopped.`

## Walkthrough

`public int logEveryNFrames = 60;` is a public field, so it is serialized by default and editable in the Unity inspector.

`[WasmSerialized] private int frames;` is private, so it is only serialized because of the attribute. Its build-time value is baked into the module, and a content reload starts it again from that value.

`Debug.Log` is a hand-written binding in the game (`DebugLinks`) that writes to the CVR log. `Time.time` is a bound read-only property that returns seconds since scene load.

## Permission model

`Debug.Log` runs no access check, and `Time.time` runs one that any owner and any target pass, so `HelloWorld` works in worlds and props. Avatar scripts are a different story at the moment; the [Avatar context](avatar/index.md) page explains where they stand.

## Things to try

Once it runs, change `logEveryNFrames` in the inspector and check that the rebuild picks it up. You can also add `void OnEnable() => Debug.Log("Enabled");` and `void OnDisable() => Debug.Log("Disabled");` to watch the enable and disable transitions. If you then mark `logEveryNFrames` `[NonWasmSerialized]`, inspector edits stop reaching the runtime.

[Events](../events.md) lists the other Unity events you can add, and [Serialization](../serialization.md) has the attribute rules.
