---
title: "Layers"
description: "The Unity layers ChilloutVR reserves, which layers props may use, what happens to reserved layers on world load, the world collision matrix and the camera only layer."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
---

ChilloutVR gives most of Unity's 32 layers a fixed job, and the game moves objects off layers your content isn't allowed to use. You care about this when you build world collision, barriers that only stop players, props that should stay on a special layer, or objects that only the portable camera should see.

## The layer table

The CCK writes the layer names into your project's tag manager. Layers 6 to 15 are always renamed back to the CCK names, and layers 16 to 31 keep any name you give them. The game's own constants in `ABI_RC.Core.CVRLayers` use slightly different names for layers 13 to 15, so both are listed.

| Index | Name in a CCK project | Game constant | What it is for | Props may use |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Ordinary geometry. Objects on layers that aren't allowed are moved here. | yes |
| 1 | `TransparentFX` | `TransparentFX` | Unity's built in layer. | yes |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Not hit by raycasts. [Gravity Zone](/cck/components/gravity-zone) triggers live here. Particles on avatars and props never collide with it. | yes |
| 3 | (empty) | `Layer3` | No game use. | no |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume) triggers live here. | yes |
| 5 | `UI` | `UI` | World and prop UI. The portable camera has its own toggle for it. | yes |
| 6 | `PassPlayer` | `PassPlayer` | Blocks `Default` but lets players walk through. | yes |
| 7 | `BlockPlayer` | `BlockPlayer` | Blocks players but lets `Default` pass. | yes |
| 8 | `PlayerLocal` | `PlayerLocal` | Your own avatar and the local player's collision. | no |
| 9 | `PlayerClone` | `PlayerClone` | Reserved by the game. | no |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Everyone else's avatars. | no |
| 11 | `MirrorReflection` | `MirrorReflection` | Part of the mirror **Reflect Players** preset. The player camera renders it too. | yes |
| 12 | `Camera Only` | `CameraOnly` | Seen by the portable camera, not by the player's eyes (see below). | yes |
| 13 | `CVRReserved1` | `CVRReserved2` | The game's own post processing volume. | no |
| 14 | `CVRReserved2` | `CVRReserved3` | World mirrors, so they don't reflect each other. | no |
| 15 | `CVRReserved3` | `UIInternal` | The game's menus and other internal UI. | no |
| 16 to 31 | `CVRContent1` to `CVRContent16` | `CVRContent1` to `CVRContent16` | Free for worlds, and covered by the custom collision matrix. | no |

`PassPlayer` and `BlockPlayer` get their behaviour from the game's physics settings, not from a component. Those physics settings are not part of the game code, so this part follows the release notes: since 2024r174 `PassPlayer` also collides with `Ignore Raycast`, and the game's menus no longer collide with either layer, so a barrier on them doesn't get in the way of the menus. The third person camera passes through `PassPlayer` as well as layers 2, 4, 8 to 14.

## Avatars

Avatars have no layer choice at all. When an avatar copy is filtered, every GameObject in it moves to `PlayerLocal` (8) if it is yours and to `PlayerNetwork` (10) if it is someone else's. The fallback avatar shown for blocked avatars goes to the same layers. The avatar preview in the menus is put on `Camera Only` (12), and the preview camera only renders that layer.

## Props

Props may only use layers 0, 1, 2, 4, 5, 6, 7, 11 and 12 (the mask `6391` in `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). When a prop bundle is filtered, every object on any other layer is moved to `Default`. This runs once on the prefab, so it covers whatever the prop is built with.

`MirrorReflection` is on that list in the current game build, even though older release notes left it out.

## Worlds

Worlds may use every layer except the four the game treats as internal: 9 (`PlayerClone`), 13, 14 and 15. `CVRLayers.IsInternalLayer` returns `true` for exactly these. When a world loads, every object on one of them is moved to `Default`, in the scene, in prefabs the world spawns later, and in terrain tree prototypes. World mirrors are put on layer 14 by the mirror component itself (see [CVR Mirror](/cck/components/cvr-mirror)).

Lua follows the same rule at runtime: setting `GameObject.layer` to an internal layer throws `InternalLayerUsedException`. Any other layer can be set from Lua, also on props and avatars, because the prop and avatar checks only run while the content loads.

## The collision matrix

The game only ever changes collisions that involve at least one content layer (16 to 31). Collisions among layers 0 to 15 always come from the game's own physics settings and you can't change them.

Without a custom matrix, every layer collides with layers 16 to 31, except `UI` (5) and `UIInternal` (15). With **Use Advanced Settings** and **Use Custom Collision Matrix** on in [CVR World](/cck/components/cvr-world), the game applies your `collisionMatrix` for those pairs instead. The CCK fills it from your project's Physics settings with Capture Collision Matrix, so set up the matrix in Unity's Project Settings first and capture it before you upload.

| Matrix row | Effect in game |
|------------|----------------|
| Any layer against 16 to 31 | `Physics.IgnoreLayerCollision` is set from your table. |
| `PlayerLocal` (8) against 16 to 31 | Also decides whether the local player controller and the third person camera collide with that content layer. |
| Pairs among 0 to 15 | Ignored. The game's settings stay. |

The matrix is set when the world loads and reset to the default one when you load a world without advanced settings.

## Cameras and the Camera Only layer

When the world has a reference camera, the game ignores its culling mask: the player camera renders every layer except 12 (`Camera Only`), 13 and 15. Without a reference camera the default mask is used, again without those three. The player camera's post processing also always includes the game's volume on layer 13 and never reads volumes on layer 12.

The portable camera starts from the player camera's mask, adds layer 12 and removes layer 15. It keeps its own toggles for `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) and `PlayerNetwork` (10), and it reads post processing volumes on layer 12. The path camera adds layer 12 too, and drops 5 and 15.

So anything on `Camera Only` is only visible in the portable camera and its path mode: hidden helpers, a backdrop for photos, or a post processing volume that only applies to pictures. Mirrors reflect it only if their reflect mask includes it, and the CCK warns you when a mirror does.

## Related

[Content Filtering](/cck/content-filtering) describes the load passes that move objects between layers, and [CVR Mirror](/cck/components/cvr-mirror) the mirror layer handling.

## Source

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` and `ABI_RC.Systems.Camera.PortableCamera` in `Assembly-CSharp.dll`.
