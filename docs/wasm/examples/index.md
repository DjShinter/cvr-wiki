---
title: Examples
description: Six WASM examples that build on each other, from logging to networked state, plus context packs for avatars, props and worlds and a set of UdonSharp ports.
tags: [wasm, examples]
---

These are six complete scripts that cover the common shapes a CVR WASM script takes, from a plain logger up to state shared by everyone in an instance. Alongside them are context packs for avatars, props and worlds, and [UdonSharp ports](/wasm/examples/ports/) for creators coming from VRChat. Every example targets CCK 4.0.3-Preview.2-WASM and was checked against game build public-scripting 27823568.

## How to use an example

1. Import the CCK with the `CVR.CCK.Wasm` package into your Unity project.
2. Copy the example's script into your project's `Assets/` folder. Every script is also served under `/assets/examples/`, so you can download it from the link on its page.
3. Add the component to a GameObject inside your world, prop or avatar, as the page's scene setup describes.
4. Fill in the fields in the inspector (labels, buttons, transforms, checkpoint arrays) and wire any buttons to the script's methods.
5. Build with the CCK and test it in game as the page's test section describes.

You don't need a `CCK Wasm Project Descriptor` for these examples. The CCK compiles every `WasmBehaviour` it finds on the content into one module when you build. Add the descriptor to the content root only when you want to compile extra script files, set project defines, or turn on Enable Debugging or Enable Reflection.

## The examples

Each one adds a little to the one before it, so if you are new to WASM scripting it is worth going through them in order.

| # | Example | Content type | Demonstrates |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | world, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Click Counter](/wasm/examples/02-click-counter/) | world | Calling script methods from a UI button, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Timed Animator](/wasm/examples/03-timed-animator/) | world, prop | `Update`-driven transform animation, methods you can call from buttons, writing objects inside your own content |
| 04 | [Racing System with Laps](/wasm/examples/04-racing-system/) | world | Two scripts working together, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, lap validation, a HUD |
| 05 | [File-Storage Notepad](/wasm/examples/05-file-storage-notepad/) | world | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, carrying on when the player says no |
| 06 | [Networked Counter](/wasm/examples/06-networked-counter/) | world | `Networking.SendMessage` and `OnReceiveMessage`, `BufferWriter` and `BufferReader`, one authority picked by lowest network id, handing over in `OnPlayerJoined` and `OnPlayerLeft` |

## Context packs

The context packs are smaller scripts grouped by the content type they run on: [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) and [World](/wasm/examples/world/).

## UdonSharp ports

If you are moving a project over from VRChat, the [ports index](/wasm/examples/ports/) walks through five community packages (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) and [six VRChat docs snippets](/wasm/examples/ports/snippets/) converted to CVR WASM, with notes on what carries over and what doesn't.

## Before you build

The first build on a machine downloads the build tools into `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, so it takes a while. Later builds reuse them.

What a script can call depends on where it runs. World scripts get the most: `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, creating objects (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) and the world-only Unity types such as `Graphics`, `ComputeShader` and `Input` are only for worlds. In a prop or avatar those calls still compile, but they do nothing and return default values, which can hide a bug. Avatars are far more limited than that in the current game build; [Avatar Context Examples](/wasm/examples/avatar/) has the details.

Writes only work on objects inside your own content: a world script can change objects in the world's scene, and a prop script objects under its own prop. Changing anything else throws an exception that says so. [Permissions](/wasm/permissions/) covers the rules.

## Testing

In the CCK's builder, Build & Test builds a world or avatar and opens it in ChilloutVR on your own machine, launching the game if it isn't running. That is the quickest way to check most examples. Props are the exception: in the current game build Build & Test does not spawn them (ChilloutVR shows "Loading local test prop" and nothing appears), so upload a prop and spawn it. Networked examples need a second client in the same instance (another player or a second account), so upload them and join the same instance from both. For a prop, that second player has to be your friend or set the Scripts filter for props to Show, or their client doesn't run its script. `Debug.Log` output and script exceptions go to the game log, which [Game Logs](/logs/) shows you how to find.

## Related

[Authoring](/wasm/authoring/) covers the workflow, [Events](/wasm/events/) lists the method names your script can define, and [API Overview](/wasm/api/) tells you where to find the types each example uses.
