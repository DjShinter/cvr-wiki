---
title: "Content Limits"
description: "Every hard limit the current game build enforces on avatars, props and worlds when they load, with the value and what happens when your content goes over it."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
---

Before an avatar, prop or world appears, the game removes components it doesn't allow and enforces a handful of fixed caps. This page lists those caps per content type, so you know where the ceiling is before you build something that only works in the editor.

Everything here was checked against the public build 27800784 (December 31, 2026); the script startup rows come from the scripting build (public-scripting, build 27800895). Which components may exist at all is a separate list, covered on [Allowed Components](/cck/allowed-components).

## How limits are applied

The game checks every component under the content root, inactive objects included, in the order Unity's `GetComponentsInChildren` returns them (depth first, in hierarchy order). A component that fails a check is removed, together with every component on the same GameObject that needs it through `[RequireComponent]`. When a count limit is reached, the first components in that order stay and the later ones are removed, so a source on a deep or late child is the one that disappears.

Count limits apply to each copy of an avatar or prop when it spawns, on every client, so everyone's copy is held to the same numbers. Nothing is shown to the player when something is removed. To see what went, turn on Enable Verbose Logging under Content Filter in the Experimental settings and read the log, as described in [Finding out what was removed](/cck/allowed-components#finding-out-what-was-removed).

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
| Script startup | 30 seconds | On the scripting build, Lua and WASM scripts on the avatar must finish setting up within 30 seconds, or the avatar fails to load on that client and the log says `Async tasks of ... did not finish in 30 seconds`. A viewer then sees the fallback figure as a red hologram with Failed to load on your nameplate, and on your own client you wear that red fallback figure yourself. A Lua script whose setup throws fails the avatar too. A WASM setup error is only logged, and the avatar loads with its WASM scripts stopped. |
| Synced parameters | 3200 bits | Parameters past the budget stay local, with no warning. See [AAS Bookkeeping](/avatars/aas-bookkeeping/). |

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
| Local only Lua scripts | Spawner only | A [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) with Local Only set is removed for everyone except the player who spawned the prop. |
| Particle collision | Same as avatars | Layer 2 is cleared and `colliderForce` is capped at 1,000,000. |
| Script startup | 30 seconds | Same rule as on avatars, checked on each client. When it happens on the spawner's own client, the HUD there shows Prop Failed to Load with the reason Async Error, and the prop is deleted for everyone. On anyone else's client the prop just doesn't appear and nobody gets a message. The Quick Menu prop list marks it `Prop failed to load` once the list is set to show all known props rather than only spawned ones. |
| Synced values and sub-syncs | 160 bytes, at most 160 entries in each list | Sync values are counted first, then sub-syncs. From the first entry that doesn't fit, nothing more syncs, and the log says `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (or sub-syncs). A list with more than 160 entries is dropped entirely. See [CVR Spawnable](/cck/components/cvr-spawnable). |

The allowed layers are Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) and CameraOnly (12).

## Worlds

| Limit | Value | What happens past it |
|-------|-------|----------------------|
| Audio sources, filters, video players | No cap | The world profile sets no count limits. |
| Active pointers and triggers | Whatever is left of 4096 | Worlds have no per content cap and share the scene total with every avatar and prop. |
| Reserved layers | 9, 13, 14 and 15 | Objects on PlayerClone (9), the two reserved CVR layers (13, 14) or UIInternal (15) are moved to layer 0. Tree prefabs on a `Terrain` get the same treatment. |
| Tags | Reset | Every GameObject is set to `Untagged`. |
| Cameras | Depth 1 to 99 | Depth is clamped. A camera without a Target Texture is kept but disabled. |
| `CVRWorld` | Exactly one, required | If the scene has no [CVR World](/cck/components/cvr-world), the load fails and the log says `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 per world, 16 teams each | A controller with more than 16 teams is removed when the world loads. Past five registered controllers, the game ignores the rest and logs `Ignoring game instance controller <id>, the world already has 5`. |
| LOD bias | 2 at a 60 degree field of view | Set on every world load as `2 * tan(fov / 2) / tan(30)`, scaled by the active camera's field of view. |
| Download and decompressed size | Not applied | Viewers' size limits only apply to avatars and props. |

## One shot sounds

[CVR Particle Sound](/cck/components/cvr-particle-sound) and [Gun Controller](/cck/components/gun-controller) play their clips as one shot sounds. The game caps how many of these play at once across everything loaded, per category.

| Category | Sounds at once |
|----------|----------------|
| Avatars | 10 |
| Props | 25 |
| Worlds | 50 |

When a category is full, the game looks for another avatar, prop or world in that category that holds more one shot sounds than the requester would after this one. If it finds one, it stops the oldest sound of the one holding the most and plays the new one; if not, the new sound is dropped. A sound waiting on its speed of sound delay already counts. Each sound is released once it stops playing or once the clip length divided by the absolute pitch (treated as at least 0.1), plus one second, has passed since its scheduled start, whichever comes first. Destroying the particle sound or gun that started a sound stops it.

In practice one avatar can't keep every place from the others, but each client plays at most 10 avatar one shot sounds at once, shared by every avatar loaded. Keep one shot clips short and don't fire many in the same moment, or some of them are cut off or never heard.

## Pointers and triggers

[CVR Pointer](/cck/components/cvr-pointer) and the trigger components no longer use Unity colliders. The game tracks every enabled pointer and trigger in its own contact system, which has fixed capacities.

| Limit | Value | What happens past it |
|-------|-------|----------------------|
| Contacts in the scene | 4096 | Once the scene is full, newly enabled pointers and triggers are not registered at all. |
| Your own avatar | 256 | When another one is enabled, the oldest registered contact of that avatar is unregistered. |
| Other players' avatars | 64 each | Same eviction. |
| Each prop | 64 | Same eviction. |
| The world | No own cap | Limited only by the 4096 total. |
| Pointers the game adds to players | Not counted per avatar | The automatic Head, Hand, Finger, Foot, Torso and Mouth pointers belong to the player, so they don't use your avatar's 256 or 64, but they do count toward 4096. |
| Types per trigger | 16 | Only the first 16 entries of a trigger's allowed types are used. If the trigger has an allowed pointer list, that list replaces the types and is cut to 16 the same way. |
| Particle pointers | 2 contacts each | A pointer on a Particle System touches triggers with at most 2 particles at a time. It takes at most 2 particles from each Enter trigger event of the particle system, places a sphere where each one is, sized by the particle's size times the Trigger module's Radius Scale, and keeps that sphere active for 10 frames. |
| Overlaps checked | 512 per frame | The game checks at most 512 pointer and trigger overlaps per frame across the scene. Overlaps that were already touching keep their place; new ones past the cap are not picked up that frame. |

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
| Avatar height you set yourself | 0.2 m to 5 m | Gesture and menu scaling are clamped to this range. |
| Avatar height from any other source | 0.01 m to 10,000 m | Heights set over OSC and by the game itself are clamped to this range. |
| Distance from the world origin | 50,000 m | A teleport or move that would end past it is refused, sitting down in a seat that is past it does nothing, and a player who ends up past it is respawned. |

The respawn height is a separate check, described on [CVR World](/cck/components/cvr-world).

## Limits viewers set

Some removals depend on the person looking at your content, not on the content. Each player's content filter settings decide, separately for friends and for everyone else, whether categories such as audio, audio filters, long range audio, particles, cameras, lights, colliders, dynamic bones, scripts or custom shaders are stripped from avatars and props. Which category each component falls into is listed on [Allowed Components](/cck/allowed-components). The long range audio category removes nothing; it marks avatar and prop audio as short range, as described on [Content Filtering](/cck/content-filtering#audio).

Every player also has two size limits, set separately for avatars and for props: a download size, 200 MB by default, and a decompressed size, 500 MB by default. The download size is the size of the file. The decompressed size is the figure ChilloutVR's servers report for the upload, which the 2026.6.0 release notes describe as estimated memory use. The game checks the download size first. An upload without a reported decompressed size always passes the second check, and a limit set to 0 means no limit. A player who had picked a limit in the older single size setting (Max Avatar Size or Max Prop Size) keeps it as their download size. Everyone else's download size starts at 200 MB, and everyone's decompressed size starts at 500 MB.

A few things skip these limits. Your own avatar is never checked against your own limits, Build & Test avatars included, and neither is an avatar or prop the player force shows in self moderation. Worlds have no size limits at all.

If your avatar is over either limit for a player, their client doesn't download it. They see your [Lookalike](/avatars/lookalikes) if it has one and they show Lookalikes for you, otherwise the fallback figure, and your nameplate status reads Download size or Decompressed size. To see which limit stopped an avatar, search that player's log for `Blocked download for <avatar id> - MaxDownloadSize` (or `MaxDecompressedSize`).

A prop over a limit isn't spawned on that player's client, and the prop list in their Quick Menu marks it with `Prop was filtered: Blocked by Download Size` (or `Blocked by Decompressed Size`) once that list is set to show all known props rather than only spawned ones. Your own props are held to your own limits as long as your own props are filtered (`PlayerLocalPropFiltering`, on by default). Your spawn request then carries your prop limits, and a prop over one of them is refused with the HUD message Prop spawn refused and "Over your max download size" or "Over your max decompressed size". A prop of yours that still arrives over a limit is removed, with the HUD message Your prop was removed and Blocked by Download Size or Blocked by Decompressed Size. With that setting off, your own props skip both limits.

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

Some limits announced in earlier releases are not in the current build. The 1000 renderer cap per avatar and per prop (2025r181) no longer applies; the current game build only limits renderers through the optional Advanced Safety caps above. The RectMask2D rule for props (one per prop with at most 250 renderers under it, from 2022r170) is gone too; `RectMask2D` is simply allowed on props and worlds. The 256 pointer limit announced for avatars in 2026r181 applies only to your own avatar, and everyone else's avatars get 64.

## Related

For which components survive at all, see [Allowed Components](/cck/allowed-components); for the player's filter settings, see [Content Filtering](/cck/content-filtering); for script budgets, see [WASM Limits](/wasm/limits).
