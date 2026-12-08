---
title: Examples
description: Six WASM examples that build on each other, from logging to networked state, plus context packs for avatars, props and worlds and a set of UdonSharp ports.
tags: [wasm, examples]
---

These are six self-contained scripts that cover the common shapes a CVR WASM script takes, from a plain logger up to networked state. Alongside them are context packs for avatars, props and worlds, and [UdonSharp ports](/wasm/examples/ports/) for creators coming from VRChat. Every example targets CCK 4.0.3-Preview.2-WASM.

## How to use

1. In your Unity project with the `CVR.CCK.Wasm` package, add a `CCKWasmProjectDescriptor` to your content root (world or prop root).
2. Copy the example's `.cs` file into your project's `Assets/` folder.
3. Add the component to a GameObject in that content, or add the script to the descriptor's `includedScripts` list.
4. Wire the serialized references (TMP text, buttons, transforms, checkpoint array) in the inspector.
5. Build through the CCK. The build compiles every included script into one module for the content and binds it at runtime.

## The examples

Each one adds a little to the one before it, so if you are new to WASM scripting it is worth going through them in order.

| # | Example | Context | Demonstrates |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | world, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Click Counter](/wasm/examples/02-click-counter/) | world | `Button.onClick` rewiring, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Timed Animator](/wasm/examples/03-timed-animator/) | world, prop | `Update`-driven transform animation, runtime control methods, `Self` scope writes |
| 04 | [Racing System with Laps](/wasm/examples/04-racing-system/) | world | Multi-script setup, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, lap validation, HUD |
| 05 | [File-Storage Notepad](/wasm/examples/05-file-storage-notepad/) | world | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, graceful degradation |
| 06 | [Networked Counter](/wasm/examples/06-networked-counter/) | world | `Networking.SendMessage` + `OnReceiveMessage`, `BufferWriter` / `BufferReader`, lowest network id authority, `OnPlayerJoined` / `OnPlayerLeft` handoff |

## Context packs

The context packs are smaller scripts grouped by the content type they run on: [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) and [World](/wasm/examples/world/).

## UdonSharp ports

If you are moving a project over from VRChat, the [ports index](/wasm/examples/ports/) walks through five community packages (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) and [six VRChat docs snippets](/wasm/examples/ports/snippets/) converted to CVR WASM, with notes on what carries over and what doesn't.

## Before you build

Make sure the `CVR.CCK.Wasm` package is imported. The first build downloads the build tools and caches them under `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, so later builds are fast.

Worlds and props get different binding sets. Avatars and props share the prop set, while the world set adds `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` and the world-only Unity types (`Graphics` apart from one `DrawMeshInstanced` overload, `ComputeShader`, `Input`, ...). If a prop or avatar module calls something world-only, the call is replaced by an empty stub that does nothing and returns a default value. Avatars have a further problem: in the current game build every member that runs an access check throws, so most Unity calls fail there. [Avatar Context Examples](/wasm/examples/avatar/) has the details.

All the examples follow the [Permissions](/wasm/permissions/) model. Writes need the target to be inside your own content, and some calls also need a specific owner context.

## Related

[Authoring](/wasm/authoring/) covers the underlying workflow, [Events](/wasm/events/) lists the method names the build scans for, and [API Overview](/wasm/api/) tells you where to find the types each example uses.
