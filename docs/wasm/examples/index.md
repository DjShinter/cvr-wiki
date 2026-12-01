---
title: Examples
description: Index for six progressive WASM examples (logging, UI, animation, a full racing system, persistent storage, and networked state) plus context packs and UdonSharp ports.
tags: [wasm, examples]
---

TL;DR: Six self-contained scripts that show the common shapes of a CVR WASM script, plus context packs (avatar, prop, world) and [UdonSharp ports](/wasm/examples/ports/) for creators coming from VRChat. All examples target CCK 4.0.2 Preview.3-Wasm.44.

## How to use

1. In your Unity project with the `CVR.CCK.Wasm` package, add a `CCKWasmProjectDescriptor` to your content root (world or prop root).
2. Copy the example's `.cs` file into your project's `Assets/` folder.
3. Add the component to a GameObject in that content, or add the script to the descriptor's `includedScripts` list.
4. Wire the serialized references (TMP text, buttons, transforms, checkpoint array) in the inspector.
5. Build through the CCK. The build compiles every included script into one module for the content and binds it at runtime.

## The examples

| # | Example | Context | Demonstrates |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | world, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Click Counter](/wasm/examples/02-click-counter/) | world | `Button.onClick` rewiring, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Timed Animator](/wasm/examples/03-timed-animator/) | world, prop | `Update`-driven transform animation, runtime control methods, `Self` scope writes |
| 04 | [Racing System with Laps](/wasm/examples/04-racing-system/) | world | Multi-script setup, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, lap validation, HUD |
| 05 | [File-Storage Notepad](/wasm/examples/05-file-storage-notepad/) | world | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, graceful degradation |
| 06 | [Networked Counter](/wasm/examples/06-networked-counter/) | world | `Networking.SendMessage` + `OnReceiveMessage`, `BufferWriter` / `BufferReader`, owner authority, `OnInstanceOwnerChange` |

## Context packs

Small scripts grouped by the content type they target: [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/), [World](/wasm/examples/world/).

## UdonSharp ports

The [ports index](/wasm/examples/ports/) covers five community packages (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) and [six VRChat docs snippets](/wasm/examples/ports/snippets/) converted to CVR WASM, with notes on what translates and what doesn't.

## Before you build

Make sure the `CVR.CCK.Wasm` package is imported. The first build downloads the build tools and caches them under `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. Later builds are fast.

Worlds and props get different binding sets. Avatars and props share the prop set; the world set adds `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` and the world-only Unity types (`Graphics`, `ComputeShader`, `Input`, ...). A world-only call in a prop or avatar module is replaced by an empty stub that does nothing and returns a default value. In avatars the current game build also throws on every member that runs an access check, so most Unity calls fail there; see [Avatar Context Examples](/wasm/examples/avatar/).

All examples follow the [Permissions](/wasm/permissions/) model: writes need the target inside your own content, and some calls need a specific owner context.

## Related

See [Authoring](/wasm/authoring/) for the underlying workflow, [Events](/wasm/events/) for the method names the build scans for, and [API Overview](/wasm/api/) for where to find the types used by each example.
