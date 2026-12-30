---
title: "Testing and Performance Tools"
description: "In game tools for testing and optimising your content: the Shader Performance Viewer, non-SPI warnings, MockHMD, runtime gizmos, local test content, offline props and useful launch options."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
---

ChilloutVR ships a handful of tools that help you check content in the game itself rather than only in the Unity editor. This page covers where to find them, what they show, and what other players see while you test.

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

The game renders VR with single pass instanced (SPI) stereo. Older content that was built before that switch can render wrongly in VR, for example only in one eye. The API stores a compatibility version for every upload (`NotSpi`, `ShouldBeSpi` or `Unity2022`, in `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`), and the game warns about and works around content marked `NotSpi`. It does not inspect your individual shaders for this warning; the flag comes from the upload.

| Where | What happens |
| --- | --- |
| Avatar and prop details pages | The page is told the upload is `NotSpi`, so the menu can warn you before you wear or spawn it. |
| World details | World data carries the same flag. |
| Switching into VR in a `NotSpi` world | A "NonSpi World Detected" dialog warns that slower multi-pass rendering will be used, and that avatars and props will not be shader replaced in this world. |
| `NotSpi` world in VR | The game renders with its manual multi-pass fallback. |
| `NotSpi` avatars and props in an SPI world in VR | The game swaps their shaders for best effort replacements. The log marks this with the `AF0010` asset filter line described on [Game Logs](/logs/). |
| Desktop | No mitigation runs. |

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), `NotSpi` avatars, props and worlds no longer get their shaders replaced in VR, so the `AF0010` line no longer appears and content with double wide shaders keeps them and can render in one eye only. Non-SPI content in the newer bundle format counts as modern, so such a world no longer switches VR to manual multi-pass. Test old content in VR and rebuild it with SPI shaders and a current CCK.
:::

Animated material swaps go through the same shader filtering as the materials an object starts with, so a material you swap in from an animation is replaced too.

The Force Multi-Pass toggle in Developer Tools makes every world render with the manual multi-pass fallback, as if it were a `NotSpi` world. It only does anything in VR, it doubles the rendering work, and the game asks you to confirm the first time you turn it on. Use it to compare how your content looks with and without the fallback.

## MockHMD

MockHMD simulates stereo VR rendering on desktop, with a left and right eye, so you can check whether your shaders survive stereo rendering without putting on a headset. Press Toggle MockHMD in the Developer Tools category. The game asks you to confirm, and if you are in VR at the time it asks again because switching exits VR. Press it again to go back to normal desktop mode.

While MockHMD is active the game still treats you as a desktop player: controls and menus behave as on desktop. The non-SPI mitigations from the previous section do not run in this mode, so you see your content's own shaders exactly as they render in stereo. That is the point of the tool, but it also means legacy content from other creators may look broken while you use it.

You can also start the game straight into MockHMD with the `--xrloader=mockhmd` launch option. WASM scripts can tell that the camera is rendering this way through `CVRCameraRenderingMode.MockHMD`, see [CVR Camera](/wasm/api/cvr-camera).

## Runtime gizmos

Runtime gizmos draw the shape and state of several CCK components in the running game: trigger volumes, pointer shapes, pickup grab areas, interactable ranges, movement parents, physics influencers, damage rays and so on. They are off by default. Turn them on in the Experimental settings, where each gizmo type also has its own toggle.

| Setting | Default | What it does |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | off | Master switch. Nothing is drawn while this is off. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | off | Draws gizmos over geometry instead of being hidden by it. |
| Show text (`ExperimentalGizmosShowText`) | on | Draws the text labels some gizmos add. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | on | Draws gizmos for objects on your own avatar. Turn it off when your own triggers and pointers get in the way of what you are looking at. |

The per type toggles all default to on.

| Gizmo type setting | Covers |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Pointers (every contact sender, see [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Triggers that belong to an avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Triggers that belong to a prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), plus damage numbers on [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) and [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Lua scripts that draw their own gizmos, see [DebugAPI](/lua/api/debug-api) |

Pointer and trigger gizmos come from the contact system and are only drawn for contacts within 15 metres of your camera. Trigger gizmos are drawn for triggers on avatars and props.

"Show Own Gizmos" works by layer: gizmos drawn on the local player layer (layer 8, where your own avatar lives) are skipped when it is off.

### Hiding one object's gizmo

Put `[NoGizmo]` anywhere in a GameObject's name to stop the game from drawing runtime gizmos for components on that object. The check is case sensitive and happens once, the first time the component is enabled, so renaming the object at runtime has no effect. It applies to the components that register a runtime gizmo themselves (interactables, pickups, movement parents, physics influencers, force applicators, damage raycasters, legs, wheels and Lua behaviours). Pointer and trigger gizmos are drawn by the contact system, which does not read the name.

## Testing local builds

The CCK's Build & Test button builds your content and hands the bundle to the running game through a `chilloutvr://test/...` link, so you can try it without uploading. It works for avatars, worlds and props, and the HUD shows "Loading local test avatar", "Loading local test prop" or "Loading local test world".

A local test world disconnects you from your instance first. You end up alone in a local test instance, and the instance details page only says that no details are available.

### Local test avatars and other players

If you load a local test avatar while you are in an online instance, the game announces the switch to the server as a local test instead of sending the bundle. Other players never download your test build. Their clients show the placeholder avatar the game uses for content it cannot load, labelled "Content Incompatible", in your place.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), other players see your avatar's Lookalike or a plain fallback body in your colours instead of that placeholder, and their nameplate for you shows "Incompatible". They still never download your test build.
:::

While you wear a local test avatar the game does not send your Advanced Avatar Settings, so nobody receives your parameter values. Avatar switches are rate limited; if you build and test too quickly the HUD shows "Switching avatar too fast" with "Others still see your previous avatar".

Reloading your avatar while you wear a local test avatar loads it again from the same file on disk instead of fetching your last uploaded avatar. If the file is gone (the CCK deletes the previous test bundle when it makes a new one), nothing is reloaded and the log says so. The game tells local test bundles apart by file name, size and last write time, so a rebuild that comes out the same size still loads as a new bundle.

## Spawning props offline

You can spawn your uploaded props while you are not connected to an instance, for example in a local test world. When you spawn a prop without a connection, the game fetches the prop's details from the API and spawns it locally only. Nothing is synced, and you count as the spawner, so owner only logic runs for you.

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
