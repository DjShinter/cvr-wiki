---
title: Quickstart
description: 'Write, build and run your first CVR WASM script, a "Hello, world!" log.'
tags: [wasm, quickstart, tutorial]
---

This walkthrough gets a CVR WASM script running from nothing: you install the CCK Wasm package, add a `CCKWasmProjectDescriptor` to your content root, write a `WasmBehaviour` that logs "Hello, world!", then build and upload. If you have written a Unity script before, it takes under five minutes.

## What you need

You need the Unity version that matches the CVR CCK, with the `CVR.CCK.Wasm` package imported into your project. The first build also needs an internet connection, because the pipeline downloads the .NET 10 preview SDK, WASI SDK 25 and CCK WASM module 0.0.86 into `ChilloutVR/CVRBuildTools/` under your local application data folder.

## Status

WASM scripts already run in the game on the public-scripting branch, which follows the stable release, and on public-nightly, but the WASM CCK you need to build them is still in closed, invite-only testing. The long-term plan is for this system to replace CVR's Lua scripting.

## Step 1: Create the script

In Unity, use `Assets > Create > CVR Wasm Behavior (C#)` and name the file `HelloWorld.cs`. You get this template:

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Three parts of the template matter:

| Part | Why it matters |
| --- | --- |
| `using WasmScripting;` | The namespace containing `WasmBehaviour` and the serialization attributes. |
| `: WasmBehaviour` | Every WASM-authorable script inherits from this, not `MonoBehaviour` directly. |
| `partial` | Required. The serialization generator emits a companion partial at build time. |

## Step 2: Say hello

Put a log call in `Start()`:

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` is bound to CVR's logging system, so the string goes to the Unity console during Play Mode and to the CVR log in game.

## Step 3: Attach to a GameObject

1. Drop a primitive in the scene: `GameObject > 3D Object > Cube`.
2. Select it.
3. In the inspector, click Add Component, search for `HelloWorld`, and add it.

## Step 4: Wire a content descriptor

Your root content GameObject (the avatar, prop or world root) needs a `CCKWasmProjectDescriptor`. Use a prop or a world for your first test. In the current client, avatar scripts throw on every call that runs an access check, which is nearly every Unity call (see [Permissions](permissions.md#layer-2-the-script-context)). `Debug.Log` has no access check, so this particular example would also run on an avatar, but the next thing you try probably would not.

1. Select the content root.
2. Choose Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Leave everything at the defaults. The build processor finds your `WasmBehaviour` components automatically.

If your `HelloWorld` GameObject is not already a child of the content root, make it one.

## Step 5: Build

Build through the normal CCK flow: for a prop, select the `CVRSpawnable` and click Upload, and for an avatar or world use the equivalent upload button. On the first build the Unity console shows `Installing .NET SDK` and `Installing WASI SDK` progress bars, and this one-time setup takes a few minutes. After that the pipeline is cached and a build finishes in a few seconds.

The output lands at `Assets/WasmModule.wasm`, and a `WasmVMAnchor` pointing at it is added to the content root.

## Step 6: See the log

When you join an instance with the built content, CVR loads the WASM module and dispatches `Start`. The client log (or the Unity console, if you tested in Play Mode) should show:

```text
Hello, world!
```

## What to read next

[Authoring](authoring.md) covers the full workflow, serialization attributes and descriptor fields. [Events](events.md) lists what else you can hook (`Update`, `OnPlayerJoined`, triggers, etc.), and [Permissions](permissions.md) explains why certain calls throw and how to structure code around the sandbox.

[Examples](/wasm/examples/) builds up step by step to a full racing system, and [Performance](performance.md) shows how to keep your script fast as it grows.

## If something went wrong

[Troubleshooting](troubleshooting.md) covers the usual first-time problems: the first-build download hang, `error CS0103` on a type that looks imported, `WasmAccessDeniedException`, and a script that compiles but silently does nothing.
