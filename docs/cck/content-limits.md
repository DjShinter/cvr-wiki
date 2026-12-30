---
title: "Content Limits"
description: "Every hard limit the current game build enforces on avatars, props and worlds when they load, with the value and what happens when your content goes over it."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
---

Before an avatar, prop or world appears, the game runs it through a content filter that removes components it doesn't allow and enforces a handful of fixed caps. This page lists those caps per content type, so you know where the ceiling is before you build something that only works in the editor.

Everything here was checked against the public build 27541677 (December 20, 2026); the script startup rows come from the scripting build (public-scripting, build 27542724). Which components may exist at all is a separate list, covered on [Allowed Components](/cck/allowed-components).

## How the filter applies limits

The filter (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) walks every component under the content root, inactive objects included, in Unity's `GetComponentsInChildren` order. A component that fails a check is destroyed, and so is every component on the same GameObject that has a `[RequireComponent]` on it. When a count limit is reached, the first components in that order survive and the later ones are removed, so a source on a deep or late child is the one that disappears.

Avatars and props are filtered twice: once when the bundle's prefab is prepared and again for each copy that spawns. Worlds get both passes at once when the scene loads. The per copy work (material instancing and the count limits) is spread over several frames with a shared budget of 3 ms per frame across all loads in progress. If you turn on the experimental content filter verbose logging setting, the game logs every component it destroys and why, which is the quickest way to find out what happened to something that is missing in game.

## Avatars

| Limit | Value | What happens past it |
|-------|-------|----------------------|
| Audio sources | 100 per avatar | The 101st `AudioSource` and every later one is removed. |
| Audio filters | 100 per avatar | Counts the six Unity audio filter components plus `SteamAudioSource`. Extra ones are removed. |
| Active pointers and triggers | 256 on your own avatar, 64 on everyone else's | The oldest registered one on that avatar is dropped to make room. See [Pointers and triggers](#pointers-and-triggers). |
| Cameras | Must have a Target Texture | A camera without one is removed. Depth is clamped to 1 to 99. |
| `RectTransform` | Not allowed | The whole GameObject is deleted, children included, because the filter removes a disallowed transform by destroying its GameObject. |
| Layers | Fixed by the game | Every object is moved to layer 8 (PlayerLocal) on your own avatar and layer 10 (PlayerNetwork) on other players' avatars. |
| Tags | Reset | Every GameObject is set to `Untagged`. |
| Renderer sorting | Default sorting layer, order at most 1 | `sortingLayerID` is reset and `sortingOrder` is capped at 1. |
| Non-trigger colliders | Under the hip bone on your own avatar | Removed. Colliders that stay get a kinematic `Rigidbody` if they have none. Trigger colliders on your own avatar are not affected by this rule. |
| Particle collision | Never hits layer 2 (Ignore Raycast) | The layer is cleared from `collidesWith`, and `colliderForce` is capped at 1,000,000. |
| Script startup | 30 seconds | On the scripting build, Lua scripts on the avatar must finish starting within `ContentLoadMeta.TaskTimeoutSeconds`, or the avatar fails to load with "Async Error". |

Components that are only allowed on the local avatar (for example [FPR Exclusion](/cck/components/fpr-exclusion) and [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) are removed from the copies other players see.

## Props

| Limit | Value | What happens past it |
|-------|-------|----------------------|
| Audio sources | 100 per prop | Later `AudioSource` components are removed. |
| Audio filters | 100 per prop | Same counting as on avatars. |
| Video players | 1 per prop | Only the first [CVR Video Player](/cck/components/cvr-video-player) is kept. |
| Active pointers and triggers | 64 per prop | The oldest registered one on that prop is dropped. |
| Canvases | World Space only | A `Canvas` in Screen Space Overlay or Screen Space Camera mode is deleted together with its GameObject and children. |
| Cameras | Must have a Target Texture | A camera without one is removed. Depth is clamped to 1 to 99. |
| Layers | 0, 1, 2, 4, 5, 6, 7, 11 and 12 | Any other layer is changed to 0 (Default). |
| Tags | Reset | Every GameObject is set to `Untagged`. |
| Renderer sorting | Default sorting layer, order at most 1 | Same as avatars. |
| Nested content roots | Not allowed | The root [CVR Spawnable](/cck/components/cvr-spawnable) is the prop itself. A second `CVRSpawnable` or a `CVRAvatar` inside the prop is removed. |
| [CVR Interactable](/cck/components/cvr-interactable) | Prop triggers only | Triggers outside the prop list are removed, every action becomes Local Not Networked and Spawn Object operations are removed. |
| Local only Lua scripts | Spawner only | A `CVRLuaClientBehaviour` with Local Only set is removed for everyone except the player who spawned the prop. |
| Particle collision | Same as avatars | Layer 2 is cleared and `colliderForce` is capped at 1,000,000. |
| Script startup | 30 seconds | Same as avatars; the prop fails with "Async Error". |

The allowed layers are Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) and CameraOnly (12).

## Worlds

| Limit | Value | What happens past it |
|-------|-------|----------------------|
| Audio sources, filters, video players | No cap | The world profile sets no count limits. |
| Active pointers and triggers | Whatever is left of 4096 | Worlds have no per content cap and share the scene total with every avatar and prop. |
| Reserved layers | 9, 13, 14 and 15 | Objects on PlayerClone (9), the two reserved CVR layers (13, 14) or UIInternal (15) are moved to layer 0. Tree prefabs on a `Terrain` get the same treatment. |
| Tags | Reset | Every GameObject is set to `Untagged`. |
| Cameras | Depth 1 to 99 | Depth is clamped. A camera without a Target Texture is kept but disabled. |
| `CVRWorld` | Exactly one, required | If the scene has no [CVR World](/cck/components/cvr-world), the load fails. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 per world, 16 teams each | A controller with more than 16 teams is removed when the world loads. Past five registered controllers, the game ignores the rest. |
| LOD bias | 2 at a 60 degree field of view | Set on every world load as `2 * tan(fov / 2) / tan(30)`, scaled by the active camera's field of view. |

## One shot sounds

[CVR Particle Sound](/cck/components/cvr-particle-sound) and [Gun Controller](/cck/components/gun-controller) play their clips through the game's one shot audio manager, `ABI_RC.Systems.Audio.CVROneShotAudioManager`. It caps how many of these sounds play at once across everything loaded, per category.

| Category | Sounds at once |
|----------|----------------|
| Avatars | 10 |
| Props | 25 |
| Worlds | 50 |

When a category is full, the game looks for another avatar, prop or world in that category that holds more one shot sounds than the requester would after this one. If it finds one, it stops the oldest sound of the one holding the most and plays the new one; if not, the new sound is dropped. A sound waiting on its speed of sound delay already counts. Each sound is released once it stops playing or once the clip length divided by the absolute pitch (treated as at least 0.1), plus one second, has passed since its scheduled start, whichever comes first. Destroying the particle sound or gun that started a sound stops it.

## Pointers and triggers

[CVR Pointer](/cck/components/cvr-pointer) and the trigger components no longer use Unity colliders. Each one becomes a contact sender or receiver in `NAK.Contacts.ContactManager`, and that system has fixed capacities from `NAK.Contacts.ContactLimits`.

| Limit | Value | What happens past it |
|-------|-------|----------------------|
| Contacts in the scene | 4096 | Once the scene is full, newly enabled pointers and triggers are not registered at all. |
| Your own avatar | 256 | When another one is enabled, the oldest registered contact of that avatar is unregistered. |
| Other players' avatars | 64 each | Same eviction. |
| Each prop | 64 | Same eviction. |
| The world | No own cap | Limited only by the 4096 total. |
| Pointers the game adds to players | Not counted per avatar | The automatic Head, Hand, Finger, Foot, Torso and Mouth pointers belong to the player, so they don't use your avatar's 256 or 64, but they do count toward 4096. |
| Types per trigger | 16 | Only the first 16 entries of a trigger's allowed types are used. If the trigger has an allowed pointer list, that list replaces the types and is cut to 16 the same way. |
| Particle pointers | 2 contacts each | A pointer on a Particle System uses a pool of two sphere senders. It takes at most 2 entering particles per trigger event, and each sender stays active for 10 frames. |
| New collision pairs | 512 per frame | Pairs past 512 aren't collected that frame. |

Only enabled contacts count. A pointer that gets evicted stays unregistered until its GameObject or component is disabled and enabled again. Tags are compared in lower case, so `Hand` and `hand` match.

## Rendering and textures

| Setting | Value | Effect |
|---------|-------|--------|
| Skin weights | 4 bones per vertex | Both quality levels the game ships (Low PC and High PC) use four skin weights, so weights past the fourth are dropped. |
| Mipmap streaming | On by default | The texture budget is 80 percent of the graphics card's memory in MB. If that comes to less than 2048 MB, streaming is turned off. Players can switch it off in the experimental settings. |
| Mipmap level reduction | At most 2 | The game's quality settings let the streamer drop a texture by no more than two mip levels. |
| Nameplate render queue | 3010 | Nameplate text, indicator plates and chat bubbles draw at queue 3010. A material with a higher queue draws after them and can cover them. |
| Camera depth | 1 to 99 | Applies to cameras in every content type. |

Mipmap streaming only affects textures imported with Streaming Mipmaps on. Skin weights and the mipmap level reduction come from the game's quality settings rather than from a script.

## Player scaling and world bounds

| Limit | Value | What happens past it |
|-------|-------|----------------------|
| Avatar height you set yourself | 0.2 m to 5 m | Gesture and menu scaling are clamped to `UniversalScaling.UserMinHeight` and `UserMaxHeight`. |
| Avatar height from any other source | 0.01 m to 10,000 m | `AbsoluteMinHeight` and `AbsoluteMaxHeight`, used for heights set over OSC and by the game itself. |
| Distance from the world origin | 50,000 m | `CVRTools.MaxWorldBounds`. A teleport or move that would end past it is refused, sitting down in a seat that is past it does nothing, and a player who ends up past it is respawned. |

The respawn height is a separate check, described on [CVR World](/cck/components/cvr-world).

## Limits viewers set

Some removals depend on the person looking at your content, not on the content. Each player's content filter settings decide, separately for friends and for everyone else, whether categories such as audio, audio filters, long range audio, particles, cameras, lights, colliders, dynamic bones, scripts or custom shaders are stripped from avatars and props. Which category each component falls into is listed on [Allowed Components](/cck/allowed-components). The long range audio category removes nothing; it marks avatar and prop audio as short range, as described on [Content Filtering](/cck/content-filtering#audio).

A player can also set a maximum download size. It only applies to avatars, is off by default (0), and never applies to your own avatar; an avatar over the size shows as "Blocked by Max Size".

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the maximum download size becomes two limits, each set separately for avatars (`ContentFilterMaxDownloadSize`, `ContentFilterMaxDecompressedSize`) and props (`ContentFilterPropsMaxDownloadSize`, `ContentFilterPropsMaxDecompressedSize`): the download size defaults to 200 MiB and the decompressed size to 500 MiB, and `0` turns a limit off. A positive old limit carries over, but an old `0` does not, so out of the box an avatar or prop whose bundle is over 200 MiB, or unpacks to more than 500 MiB, is blocked. Your own avatar and anything the viewer force shows are never checked, but your own props are; see [Content Filtering](/cck/content-filtering#blocked-content-and-the-fallback-avatar) for the messages.
:::

The experimental Advanced Safety option (off by default, and skipped for friends unless the player turns that on) adds its own caps to avatars and props. These are the defaults:

| Advanced Safety limit | Default |
|-----------------------|---------|
| Transforms | 3000 |
| Hierarchy depth | 50 |
| Audio sources | 128 |
| Rigidbodies | 32 |
| Constraints | 512 |
| Colliders | 256 |
| Animators | 64 |
| Lights (not counting Not Important lights) | 2 |
| Particles | 1,000,000 |
| Particle ribbons | 10,000 |
| Meshes | 100 |
| Polygons | 2,000,000 |
| Projectors | 20 |

With Advanced Safety on, the game also caps particle bursts at 10,000, particle collision shapes at 256, mesh particle polygons at 100,000, materials at 750 and spring joint values at 512,000. It keeps components on active, shallow objects first and removes the rest.

## Limits from older release notes

Some limits announced in earlier releases are not in the current build. The 1000 renderer cap per avatar and per prop (2025r181) is gone: nothing in the loading or filtering code counts renderers any more. The RectMask2D rule for props (one per prop with at most 250 renderers under it, from 2022r170) is gone too; `RectMask2D` is simply allowed on props and worlds. The 256 pointer limit announced for avatars in 2026r181 applies only to your own avatar, and everyone else's avatars get 64.

## Related

The code behind this page is `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling`, `ABI_RC.Core.CVRTools`, `ABI_RC.Systems.Audio.CVROneShotAudioManager` and `ABI_RC.Systems.GameInstanceController.GameInstanceControllerManager` in `Assembly-CSharp.dll`. For which components survive the filter, see [Allowed Components](/cck/allowed-components); for script budgets, see [WASM Limits](/wasm/limits).
