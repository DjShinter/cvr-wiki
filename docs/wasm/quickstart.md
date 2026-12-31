---
title: Quickstart
description: 'Write, build and run your first ChilloutVR WASM script, a "Hello, world!" line in the game log.'
tags: [wasm, quickstart, tutorial]
---

This walkthrough takes you from an empty script to a line in the game log: you create a `WasmBehaviour`, put it on an object in a world, build with Build & Test and find your message in the log. If you have written a Unity script before, it takes a few minutes plus the one-time tool download.

## What you need

You need ChilloutVR on the public-scripting beta branch (public-nightly works too). On the default branch the game removes WASM scripts from every world, prop and avatar it loads, so your script never runs. In Unity you need a project with the ChilloutVR CCK and its WASM scripting package, in an editor from 2021.3.19f1 to 2022.3.61f1 on Windows or Linux, with the build target set to Windows. The CCK refuses editors outside that range with "Unity version '...' is not supported." On Linux, add Windows Build Support as described on [Linux](/linux). The WASM CCK is still in closed testing, and its API still changes between releases.

The first build downloads the compiler tools, so it needs an internet connection and a few minutes. Later builds take seconds.

## Step 1: Create the script

In the Project window choose Create > CVR Wasm Behavior (C#) and name the file `HelloWorld`. Open it and add a log line to `Start`:

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Three parts of the template matter. `using WasmScripting;` brings in `WasmBehaviour` and the attributes. `: WasmBehaviour` replaces `MonoBehaviour`, which scripts cannot use. `partial` is required, because the build generates the other half of the class. The `[HelloWorld]` tag at the start of the message makes it easy to find in the log, since the log does not say which script wrote a line.

## Step 2: Put it in your content

Use a world for your first test. In the current game build Build & Test does not spawn props (ChilloutVR shows "Loading local test prop" and nothing appears), and avatar scripts throw on almost every call (see [Avatar scripts](permissions.md#avatar-scripts)). To try a prop script, upload the prop and spawn it.

1. Select an object in your world scene. An empty object is fine.
2. In the inspector, choose Add Component, search for `HelloWorld` and add it.

No other setup is needed. The CCK finds the script when you build.

## Step 3: Build and test

1. Open the CCK control panel and select your world.
2. Switch the build mode to Local Test and press Build & Test.
3. On the first build, wait while the progress bar shows "Installing .NET SDK", "Installing WASI SDK" and "Installing CCK Wasm Module". Then "Compiling Wasm" runs, and ChilloutVR starts with your content.

If the build fails, the red lines in the Unity Console say why. [Building](build-pipeline.md#where-build-errors-appear) explains how to read them.

## Step 4: Find your message

You do not need to join anything: ChilloutVR leaves the instance you are in and loads the world into a local test instance where you are alone, showing "Loading local test world". The script runs `Start` as soon as the world has loaded. Open the game log and search for `[HelloWorld]`:

```text
[HelloWorld] Hello, world!
```

On Windows the log is `Player.log` in `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Under Proton it is in the same folder inside the game's Proton prefix, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. In game, Settings > Support > Open Logs Folder opens it. The game starts a new log on each launch, so look before you restart. [Compiler Errors and Debugging](errors-and-debugging.md) has more on reading it.

## What to read next

[Authoring](authoring.md) covers the rules for script classes and how scripts work together. [Events](events.md) lists everything you can react to, such as `Update`, `OnPlayerJoined` and triggers, and [What a Script Can Touch](permissions.md) explains why some calls throw. [Script Lifecycle](runtime-lifecycle.md) shows what runs when and on which clients.

The [Examples](/wasm/examples/) build up from here to a full racing system, and [Troubleshooting](troubleshooting.md) covers the usual first-time problems: a first build that seems stuck, a type that compiles in Unity but not in the build, and a script that compiles but does nothing.
