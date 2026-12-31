---
title: "Testing and Performance Tools"
description: "In game tools for testing and optimising your content: the Shader Performance Viewer, the non-SPI fallback, MockHMD, runtime gizmos, logs, local test content, previewing your Lookalike, offline props and useful launch options."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
---

ChilloutVR ships a handful of tools that help you check content in the game itself rather than only in the Unity editor. This page covers where to find them, what they show, which logs tell you what happened to your content, and what other players see while you test.

Most of the rendering tools live in the Quick Menu on the Toolbox tab, in the Developer Tools category: Toggle MockHMD, Force Multi-Pass and the Shader Performance Viewer page.

## Shader Performance Viewer

The Shader Performance Viewer overlays shader cost straight onto your view as a heatmap, in desktop and in VR. Open the Quick Menu, go to Toolbox, then Developer Tools, and open the Shader Performance Viewer page. The big switch at the top turns it on and off.

Turning the viewer on or off reloads the current world, and the switch stays locked for 5 seconds after each press. The first time you turn it on in a session the game warms up every shader before the world loads, so that first reload can take noticeably longer. The log records how long it took with a line starting `Shader warmup completed in`.

The viewer has four views. Only one is active at a time, and the button for the active view is greyed out. Instructions is the default.

| View | What each pixel shows | Default heatmap range |
| --- | --- | --- |
| Instruction Visualizer | The total number of shader instructions executed for that pixel, summed over every draw that touched it. | 8192 |
| Texture Fetch Visualizer | How many texture sample operations the shaders performed for that pixel. | 256 |
| Overdraw Visualizer | How many times the pixel was written to. | 128 |
| Surface Instruction Visualizer | The instruction count of only the last draw that wrote the pixel, so you see the cost of the shader on the visible surface rather than the sum of everything behind it. | 2048 |

The Heatmap Range slider sets the value that maps to the top of the heatmap. The slider is exponential: the range is `2^(16 × slider)`, so it goes from 16 at the lowest setting to 65536 at the highest, and the text above it shows the current number. Anything above the range is drawn cyan. Picking a view resets the slider to that view's default from the table.

A practical way to use it:

1. Load your avatar or world and stand where you would normally look at it.
2. Turn the viewer on and wait for the world to reload.
3. Start with the Surface Instruction view to spot the single most expensive material, then switch to Instructions to see how layered transparent effects add up.
4. Check Overdraw on particles, hair cards, fur shells and stacked transparent planes, since those are the usual causes of a pixel being written many times.
5. Turn the viewer off when you are done; it reloads the world again.

## Content without single pass instanced support

The game renders VR with single pass instanced (SPI) stereo. Older content that was built before that switch can render wrongly in VR, for example only in one eye. The API can still flag an upload as non-SPI, but the game no longer warns about such uploads or replaces their shaders; the 2026.6.0 release notes say ChilloutVR's servers now patch them so they render under SPI (see [Content Filtering](/cck/content-filtering#shaders-without-single-pass-instanced-support)). The flag comes from the upload; the game doesn't inspect your shaders.

| Where | What happens |
| --- | --- |
| Non-SPI world in VR | The game renders with its manual multi-pass fallback. Switching into VR there no longer asks you to confirm. |
| Desktop | No mitigation runs. |

The Force Multi-Pass toggle in Developer Tools makes every world render with the manual multi-pass fallback, as if it were a non-SPI world. It only does anything in VR, it doubles the rendering work, and the game asks you to confirm the first time you turn it on. Use it to compare how your content looks with and without the fallback.

## MockHMD

MockHMD simulates stereo VR rendering on desktop, with a left and right eye, so you can check whether your shaders survive stereo rendering without putting on a headset. Press Toggle MockHMD in the Developer Tools category. The game asks you to confirm, and if you are in VR at the time it asks again because switching exits VR. Press it again to go back to normal desktop mode.

While MockHMD is active the game still treats you as a desktop player: controls and menus behave as on desktop. The non-SPI mitigations from the previous section do not run in this mode, so you see your content's own shaders exactly as they render in stereo. That is the point of the tool, but it also means legacy content from other creators may look broken while you use it.

You can also start the game straight into MockHMD with the `--xrloader=mockhmd` launch option. The `CVRCameraRenderingMode` type the CCK shows in Unity, with its `MockHMD` value, is not in the API WASM scripts build against, so a script that uses it fails to build (see [CVR Camera](/wasm/api/cvr-camera)).

## Runtime gizmos

Runtime gizmos draw the shape and state of several CCK components in the running game: trigger volumes, pointer shapes, pickup grab areas, interactable ranges, movement parents, physics influencers, damage rays and so on. They are off by default. Turn them on in Settings, on the Experimental tab, under Runtime Gizmos, where each gizmo type also has its own toggle.

| Setting | Default | What it does |
| --- | --- | --- |
| Enable Gizmos | off | Master switch. Nothing is drawn while this is off. |
| Render on Top | off | Draws gizmos over geometry instead of being hidden by it. |
| Show Text | on | Draws the text labels some gizmos add, such as pointer and trigger tags. |
| Show Own Gizmos | on | Draws gizmos for objects on your own avatar. Turn it off when your own triggers and pointers get in the way of what you are looking at. |

The per type toggles all default to on.

| Gizmo type setting | Covers |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Every pointer, including the ones the game adds to players (see [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Triggers that belong to an avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Triggers that belong to a prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), plus damage numbers on [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) and [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Lua scripts that draw their own gizmos, see [DebugAPI](/lua/api/debug-api) |

Pointer and trigger gizmos are only drawn within 15 metres of your camera. Trigger gizmos are drawn for triggers on avatars and props, not for triggers that are part of a world.

"Show Own Gizmos" works by layer: gizmos drawn on the local player layer (layer 8, where your own avatar lives) are skipped when it is off.

### Hiding one object's gizmo

Put `[NoGizmo]` anywhere in a GameObject's name to stop the game from drawing runtime gizmos for components on that object. The check is case sensitive and happens once, the first time the component is enabled, so renaming the object at runtime has no effect. It applies to interactables, pickups, movement parents, physics influencers, force applicators, damage raycasters, legs, wheels and Lua behaviours. Pointer and trigger gizmos don't read the name, so `[NoGizmo]` doesn't hide them.

## Logs that explain missing content

Two more switches on the Experimental tab write extra lines to `Player.log` (see [Game Logs](/logs/) for where it is). Both log a lot in a busy instance, so turn them off again when you are done.

| Setting | What it logs |
| --- | --- |
| Content Filter, Enable Verbose Logging | Every component the game removes from an avatar, prop or world and every Unity Event call it switches off, with the reason, plus how long each load took to check. [Finding out what was removed](/cck/allowed-components#finding-out-what-was-removed) lists the lines. |
| Synced Objects, Enable Verbose Logging | Lines starting with `[sync]` about synced props and world objects: who owns and claims them, missed updates (`missed 1 relay(s), asking for a resync`), and a synced value that disagrees with its animator parameter, which ends with "so something is writing the parameter without going through the spawnable". |

Other lines are always written. Search for them when an avatar or its Lookalike doesn't show:

| Log line | Meaning |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Your filters stopped an avatar download. The reasons are names such as `Visibility`, `Explicit`, `MaxDownloadSize` or `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | The server announced a player's avatar. It ends with `, failed job <id>` when server processing failed. |
| `Lookalike for avatar <id> could not be read: <reason>` | A downloaded Lookalike file couldn't be read (a failed download logs `Unable to finish download job for lookalike/<id>` instead). If that happens when it first loads, your client shows the fallback figure for that player. |
| `Lookalike for avatar <id> could not be created: <reason>` | A Lookalike file was read, but a detail level couldn't be set up. The same rule applies. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (or `its rig could not be built`) | Wear Lookalike failed. |

[Lookalikes](/avatars/lookalikes#log-lines) lists the reasons, and [Server processing](/cck/content-filtering#server-processing) the lines for uploads whose processing failed.

## Testing local builds

The CCK's Build & Test button builds your content and hands the bundle to the running game through a `chilloutvr://test/...` link, so you can try it without uploading. It works for avatars and worlds, and the HUD shows "Loading local test avatar" or "Loading local test world". A prop doesn't work in the current game build: the HUD shows "Loading local test prop", but the prop never spawns and other players get nothing, so upload the prop and spawn it instead (that works offline too, see [Spawning props offline](#spawning-props-offline)).

A local test world disconnects you from your instance first. You end up alone in a local test instance, and the instance details page only says that no details are available.

### Local test avatars and other players

If you load a local test avatar while you are in an online instance, the game announces the switch to the server as a local test instead of sending the bundle. Other players never download your test build. Their clients show the fallback figure in your player colours in your place (your Lookalike only if the server sends one), with Incompatible as the status under your nameplate.

While you wear a local test avatar the game does not send your Advanced Avatar Settings, so nobody receives your parameter values. Avatar switches are rate limited; if you build and test too quickly the HUD shows "Switching avatar too fast" with "Others still see your previous avatar".

Reloading your avatar while you wear a local test avatar loads it again from the same file on disk instead of fetching your last uploaded avatar. If the file is gone (the CCK deletes the previous test bundle when it makes a new one), nothing is reloaded and the log says so. The game tells local test bundles apart by file name, size and last write time, so a rebuild that comes out the same size still loads as a new bundle.

### Previewing your Lookalike

Wear Lookalike, in the Lookalike panel on the details page of one of your uploaded avatars, puts that avatar's Lookalike on you on your own client (see [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). For other players it counts as a local test: they see the fallback figure with the status Incompatible, and the game sends none of your avatar settings. Reload Avatar ends the preview by loading the avatar you wore before, and so does switching avatars.

## Spawning props offline

You can spawn your uploaded props while you are not connected to an instance, for example in a local test world. When you spawn a prop without a connection, the game fetches the prop's details from the API and spawns it locally only. Nothing is synced, and you count as the spawner, so owner only logic runs for you.

If the prop is still being processed by ChilloutVR's servers, the HUD says Prop is being processed and the prop spawns once processing is done, as long as you are still in the same world. If processing failed or is paused, the HUD says Cannot spawn prop with the reason (see [Server processing](/cck/content-filtering#server-processing)).

The usual checks still apply: the world must allow props, props must be enabled in your content filter, the world must not hide props for you, and your per player prop limit counts offline props too.

Offline props and instance props never mix. Props you spawned offline are destroyed as soon as you connect to an instance, and props spawned in an instance are destroyed when you disconnect from it.

## Launch options for testing

Launch options go in the game's Properties in Steam. [ChilloutVR on Linux](/linux) lists the video and VR options.

| Launch option | What it does |
| --- | --- |
| `--xrloader=mockhmd` | Starts the game in MockHMD mode. |
| `--safe-mode` | Loads the default avatar and the default home world instead of your own, and turns the OSC server setting off. Use it when your avatar or home world crashes the game. Holding Left Ctrl, Left Shift and S while the game enters the world after login does the avatar and world part without the launch option. |
| `--profile=<name>` | Keeps the saved login in a separate file for that profile name, so you can stay signed in to a test account alongside your main one. Characters that are not allowed in file names are stripped. |
| `--videoplayer-debug` | Turns on verbose logging in the VLC video backend, useful when a world's video player misbehaves. |
