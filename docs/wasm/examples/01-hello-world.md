---
title: "01: Hello World"
description: "A minimal WASM script that logs on Start, counts frames in Update and logs again on OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
---

This is the script to build first, to confirm your setup works before you write anything real. It writes a line to the game log when it starts, another every 60 frames, and a last one when it is destroyed. It works in a world or a prop.

## Scene setup

1. In your world or prop, create an empty GameObject (for a prop, put it under the object that has the `CVR Spawnable`).
2. Add the `HelloWorld` component to it.
3. Leave `Log Every N Frames` at `60`, or change it.

## Code

This script runs in a world or a prop.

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

You can also download it as [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## What you should see

Once the content loads, the game log shows `HelloWorld: script started.` and then a line every `logEveryNFrames` frames, about once per second at 60 fps. Set the field to `0` or less to turn the periodic line off. When the object is destroyed, for example when the world unloads or you delete the prop, the log shows `HelloWorld: script stopped.`

## Test it

Use Build & Test in the CCK's builder on a world, which loads it into ChilloutVR on your own client. In the current game build Build & Test does not spawn props (ChilloutVR shows "Loading local test prop" and nothing appears), so to try the script in a prop, upload the prop and spawn it. Then open the game log as described in [Game Logs](/logs/) and search for `HelloWorld`. WASM log lines carry no tag of their own, which is why the messages start with the script's name.

If nothing shows up, check that you are on a scripting branch of the game (public-scripting or public-nightly), and look in the log for an exception near the time the content loaded.

## Walkthrough

`public int logEveryNFrames = 60;` is a public field, so the value you set in the inspector is saved when you build and the script starts with it.

`[WasmSerialized] private int frames;` is private, so it is only saved because of the attribute. It starts from its build-time value every time the content loads; nothing is kept between sessions.

`Debug.Log` writes to the game log. `Time.time` is Unity's `Time.time`: the seconds since the game started, so it is not zero when your content loads.

## Where it works

Worlds and props both run this script unchanged. On an avatar, `Debug.Log` works but `Time.time` throws in the current game build, so the periodic line fails; [Avatar Context Examples](avatar/index.md) explains why.

## Things to try

Change `logEveryNFrames` in the inspector, rebuild and check that the new value is used. Add `void OnEnable() => Debug.Log("Enabled");` and `void OnDisable() => Debug.Log("Disabled");` and toggle the GameObject to watch them run. If you mark `logEveryNFrames` `[NonWasmSerialized]`, the inspector value is no longer saved and the script uses the default from the code.

[Events](../events.md) lists the other Unity events you can add, and [Serialization](../serialization.md) has the attribute rules.
