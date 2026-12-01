---
title: Quickstart
description: 'Walkthrough from zero to a running "Hello, world!" CVR WASM script.'
tags: [wasm, quickstart, tutorial]
---

TL;DR: Install the CCK Wasm package, add a `CCKWasmProjectDescriptor` to your content root, create a `WasmBehaviour`, log "Hello, world!", build, and upload. If you've written a Unity script before, this takes under five minutes.

## What you need

You need the Unity version matching the CVR CCK and the `CVR.CCK.Wasm` package imported into your project. You also need an internet connection on the first build. The pipeline downloads the .NET 10 preview SDK, WASI SDK 25 and CCK WASM module 0.0.86 into `ChilloutVR/CVRBuildTools/` under your local application data folder.

## Status

C# WASM scripting is currently in **closed (invite-only) testing**. If you're reading this from a published book, you're either on the testing branch or documenting internally. The long-term plan is to replace CVR's existing Lua scripting with this system.

## Step 1: Create the script

Unity menu: `Assets > Create > CVR Wasm Behavior (C#)`.

Name the file `HelloWorld.cs`. You get:

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Three things to notice:

| Part | Why it matters |
| --- | --- |
| `using WasmScripting;` | The namespace containing `WasmBehaviour` and the serialization attributes. |
| `: WasmBehaviour` | Every WASM-authorable script inherits from this, not `MonoBehaviour` directly. |
| `partial` | **Required**. The serialization generator emits a companion partial at build time. |

## Step 2: Say hello

Replace the body of `Start()`:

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

`Debug.Log(string)` is bound to CVR's logging system. Strings go to the Unity console during Play Mode and to the CVR log in-game.

## Step 3: Attach to a GameObject

1. Drop a primitive in the scene: `GameObject > 3D Object > Cube`.
2. Select it.
3. In the inspector, click **Add Component**, search for `HelloWorld`, and add it.

## Step 4: Wire a content descriptor

Your root content GameObject (the avatar, prop, or world root) needs a `CCKWasmProjectDescriptor`. For a first test, use a prop or a world: in the current client, avatar scripts throw on every call that runs an access check, which is nearly every Unity call (see [Permissions](permissions.md#layer-2-the-script-context)). `Debug.Log` itself has no access check, so this example also runs on an avatar.

1. Select the content root.
2. **Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor**.
3. Leave everything default. The build processor will find your `WasmBehaviour` components automatically.

If your `HelloWorld` GameObject isn't already a child of the content root, make it one.

## Step 5: Build

Use the normal CCK flow (for a prop, select the `CVRSpawnable` and click **Upload**; for an avatar or world, the equivalent upload button). On the first build, watch the Unity console for `Installing .NET SDK` and `Installing WASI SDK` progress bars. It takes a few minutes once. On subsequent builds the pipeline is cached and completes in a few seconds.

Output lands at `Assets/WasmModule.wasm`, and `WasmVMAnchor` is added to the content root pointing at it.

## Step 6: See the log

When you join an instance with the built content, CVR loads the WASM module and dispatches `Start`. You should see:

```text
Hello, world!
```

in the client log (or the Unity console if you tested in Play Mode).

That's it: you have a running WASM script.

## What to read next

[Authoring](authoring.md) covers the full workflow, serialization attributes and descriptor fields. [Events](events.md) lists what else you can hook (`Update`, `OnPlayerJoined`, triggers, etc.), and [Permissions](permissions.md) explains why certain calls throw and how to structure code around the sandbox.

[Examples](/wasm/examples/) has progressive examples up to a full racing system, and [Performance](performance.md) shows how to keep your script fast as it grows.

## If something went wrong

See [Troubleshooting](troubleshooting.md) for the common errors: the first-build download hang, `error CS0103` on a type that looks imported, `WasmAccessDeniedException`, or a script that compiles but silently does nothing.
