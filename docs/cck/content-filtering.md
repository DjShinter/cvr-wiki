---
title: "Content Filtering"
description: "What the game does to an avatar, prop or world while it loads: the player's filter settings, blocked content and the fallback avatar, shader filtering, non-SPI handling, legacy fixes and material instancing."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
---

Every avatar, prop and world passes through the game's content filter on its way into the scene. The filter strips components that aren't allowed, removes the ones the viewing player has switched off, swaps shaders when it has to, and copies materials for each loaded copy. Knowing what it does tells you why something works in the editor and disappears in game, and what you can change so other players see your content the way you built it.

## The load pipeline

1. Before downloading an avatar, the game checks the wearer's block reasons (self moderation, content tags, visibility) and the player's maximum download size. An avatar nobody in the instance would show is not downloaded at all, and the wearer gets the fallback avatar.
2. The bundle is mounted. The game reads the content's compatibility version from the API and, from the bundle header, whether it was built with Unity 2019. Both decide which legacy fixes apply (see below).
3. The **source pass** runs once per bundle on the prefab. It removes every component type that has no rule for this kind of content (the allow list on [Allowed Components](/cck/allowed-components)), disables UnityEvent calls that aren't allowed, resets every GameObject tag to `Untagged`, fixes layers and prepares readable collider meshes.
4. Each copy is instantiated inactive and goes through the **instance pass**. This is where the viewer's filter settings apply, where per-copy limits are counted, where avatars are moved to the player layers and where materials are copied. The work is time sliced: all loads share a budget of 3 ms per frame.
5. When the instance pass throws, the avatar is replaced with the fallback avatar showing `Error`. A single component that throws while being filtered is destroyed and the rest carries on.

Worlds run both passes at once on the scene and again on every prefab they instantiate later. Worlds don't get the viewer's filter settings: none of the toggles below remove anything from a world.

## Filter settings

Each player sets the filters separately for avatars and for props. Every filter has three values, stored as an integer:

| Value | Meaning |
|-------|---------|
| `0` | Removed for everyone. |
| `1` | Removed unless the content is a friend's (for avatars, worn by a friend; for props, spawned by a friend). Your own avatar and props count as a friend's. |
| `2` | Never removed. |

The table lists what each filter removes, the `Removable` flag it sets on the component rule, and the defaults. Avatar keys are `ContentFilter<Name>` and prop keys `ContentFilterProps<Name>` unless the table says otherwise.

| Filter (`Name`) | `Removable` flag | What goes | Avatar default | Prop default |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), also `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) and all audio filters | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unity audio filters (chorus, distortion, echo, high pass, low pass, reverb) and `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Nothing. `AudioSource` and [CVR Particle Sound](/cck/components/cvr-particle-sound) on the avatar or prop are marked short range instead (see [Audio](#audio)) | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, its renderer and force fields | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`, and the Lights module of particle systems is switched off | 2 | 2 |
| `Collider` | `Colliders` (64) | Box, capsule, sphere and mesh colliders (and wheel colliders on avatars) | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Avatars: every collider except triggers on your own avatar. Props: solid colliders; triggers and wheel colliders stay but stop colliding with you | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Solid colliders on your own avatar | own avatar only | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Particle collision with the local player layer | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone and Magica Cloth bone cloth and bone spring | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Magica Cloth mesh cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Dynamic Bone and Magica Cloth colliders | 2 | 2 |
| `InteractionMovementParentEnabled` (shared) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | props only | 1 |
| `WindZones` | `WindZone` (32768) | Unity and Magica wind zones | props only | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | props only | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | props only | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Nothing is removed; shaders are replaced (see below) | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Lua scripts don't start | 1 | 1 |

When a player chooses **Show** on an avatar in self moderation, cameras, lights, dynamic bones, dynamic mesh, dynamics colliders and scripts stay even if the filter would remove them. Audio, particles, colliders and shader filtering still apply.

Scripts only matter on the scripting branches. On the default `public` branch the Lua and WASM components have no rule in the allow list, so they are removed from every avatar, prop and world.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the `Scripts` filter also covers WASM scripts on avatars and props. When it applies, the WASM components are removed while the content loads and no script runs for that viewer, with no error on your side; by default that means everyone except friends and the wearer or spawner. Showing an avatar from self moderation keeps its WASM scripts, but showing a prop does not, and worlds are never filtered.
:::

On avatars, colliders that survive get a kinematic `Rigidbody` without gravity if they don't already have one. On your own avatar, solid colliders under the hips bone are always removed so they can't push you around. Particle collision on avatars and props never hits layer 2 (`Ignore Raycast`), and collider force is capped at `1000000`.

## Limits applied while filtering

Some components are counted per loaded copy and anything over the cap is removed: 100 audio sources and 100 audio filters on avatars and props, and one video player per prop. The other numbers, and the experimental Advanced Safety limits a player can turn on, are on [Content Limits](/cck/content-limits).

## Audio

In the instance pass every `AudioSource` is routed to the avatar, prop or world mixer group and gets a starting priority: 64 for worlds, 128 for avatars and 192 for props. The game sets the priority once at load and doesn't reset it later.

Audio sources on avatars and props are always set to spatialize, whatever their Spatial Blend, and go through the game's spatializer. The game gives the spatializer a range limit of 40 m for avatar sources, 80 m for prop sources and 15 m for short range sources. A source is short range when the viewer's `LongRangeAudio` filter removes long range audio for that avatar or prop; the source itself stays. World sources keep the spatialize setting you gave them. Sounds from [CVR Particle Sound](/cck/components/cvr-particle-sound) follow the same avatar, prop or world rules, based on the content they belong to.

## Blocked content and the fallback avatar

When an avatar can't or mustn't load, the wearer gets the game's fallback avatar instead, and it shows the reason as text on itself. The reasons come from `ABI_RC.Systems.ContentLoading.BlockReasons`, a flag enum:

| Reason | Value | Text on the fallback avatar | Cause |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Your avatar in the login room. |
| `AvatarRemoved` | 2 | Avatar Removed | The avatar is no longer available. |
| `LoadFailed` | 4 | Failed to load Avatar | Spawning from the bundle failed. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | The asset bundle couldn't be loaded. |
| `AsyncError` | 16 | Async Error | A setup task failed after filtering. |
| `FilterError` | 32 | Error | The content filter threw. |
| `Incompatible` | 64 | Content Incompatible | The API marks the avatar incompatible (wrong platform, unsupported version, no valid key). |
| `MaxSize` | 128 | Blocked by Max Size | The file is larger than the player's `ContentFilterMaxDLSize` (in MB, `0` means no limit). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | The player blocked you or this avatar. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | The player force hid the avatar. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Tagged `Explicit` or `Gore` and the player doesn't have mature content enabled. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | The player's `ContentFilterVisibility` hides avatars of non friends or everyone. |
| `Explicit` to `Jumpscare` | 8192 to 1048576 | Avatar Blocked by (tag names) | The avatar carries a tag the player filters (see below). |

The fallback avatar sits on the same player layers as a real avatar and goes through the same instance pass. Props have no fallback model: a blocked prop is simply not spawned, and the reason ("Prop Blocked by Self Moderation", "Blocked by Max Size", the tag names) appears as a HUD message. The max size check for props uses `ContentFilterPropsMaxDLSize`. Your own props skip the visibility filter, and a prop spawned by the system is never blocked.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the single maximum size is replaced by a download size limit (default 200 MiB) and a decompressed size limit (default 500 MiB), set separately for avatars and props, and `0` turns a limit off. Only an old maximum above `0` carries over, so players who had no limit get the 200 MiB default, and content that goes over shows "Blocked by Download Size" or "Blocked by Decompressed Size" (`MaxDownloadSize` 128, `MaxDecompressedSize` 256). Your own avatar and force shown avatars and props are never checked (your own props are), each other wearer's copy of an avatar is checked on its own, and content whose decompressed size the API doesn't report is never blocked by that limit.
:::

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the fallback avatar with text on it is gone. An avatar that is blocked, still loading or hidden by culling is shown as its Lookalike, a simplified body generated from the upload that follows the wearer's pose but runs none of the avatar's components, and viewers get a plain fallback body in the player's colours when there is no Lookalike or the reason rules one out (self moderation, a force hide, a load failure, or a mature, `Explicit`, `Suggestive`, `Violence`, `Gore` or `Horror` block unless the owner lets the Lookalike skip content tags). The reason now shows on the player's nameplate, for example "Loading", "Waiting for wearer", "Processing", "Failed to load", "Download size" or the tag name.
:::

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), each viewer chooses whose Lookalikes appear with the `ContentFilterLookalikes` filter (default `2`, everyone's) and can pick Force Lookalike for a player or for an avatar, where the player choice wins. On the details page of an avatar you own you can preview its Lookalike, wear it locally (other players are told you are on a local test), enable or disable it and let it skip the avatar's content tags. Wearing the preview only works while your regular avatar is loaded and an owner preview exists for your platform, and if the server has replaced the Lookalike the game asks you to review the new one before you confirm settings again. Saved changes reach other players after you switch avatars or rejoin.
:::

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), avatars, props and worlds that the server is still processing wait and then load on their own (an avatar shows "Processing" on the nameplate meanwhile), and when processing fails or is paused the game says "Processing it failed" or "Processing is paused for maintenance"; a networked prop whose processing fails is deleted by its spawner's client with "Your prop was removed". When your avatar fails to load on your own client, other players stop loading their copy and show the failed state, and they try again once your client reports the avatar ready.
:::

## Mature content and content tags

The tags come from the content's metadata, set when it is uploaded: `Gore`, `Horror`, `Jumpscare`, `Explicit` (nudity), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` and `LongRangeAudio`. The game checks them in this order:

1. A force hidden avatar or prop is blocked as `Hidden`.
2. Content tagged `Explicit` or `Gore` is mature content. If the player doesn't have mature content enabled (the account must own the unlock and have it switched on), it is blocked as `MatureContent`, and showing it from self moderation doesn't help.
3. Force shown content is shown from here on.
4. Each of `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` and `Jumpscare` blocks the content if the matching filter removes it for this wearer or spawner. `Explicit` and `Gore` default to `0`, the others to `2`.
5. The visibility filter applies last.

`LoudAudio` and `LongRangeAudio` tags never block a whole avatar or prop. The audio filters in the table above work on the components, whatever the tags say.

On avatars, [Advanced Tagging](/cck/components/cvr-avatar) lets you tag single GameObjects. The entries only count while Enable Advanced Tagging (`enableAdvancedTagging`) is on; with it off, a filled list is ignored by every check below. In the instance pass every entry whose tags the viewer filters is destroyed and its `fallbackGameObject` is switched on. Entries tagged `Explicit` or `Gore` are also removed when the viewer has mature content disabled, and already in the source pass when the account hasn't unlocked it.

## Custom shader filtering

When `CustomShaders` is filtered for an avatar or prop, every material in that copy gets its own instance, and the instance's shader is looked up again by name with `Shader.Find`. If a shader with that name is found, the material uses it. If not, it falls back to Unity's `Standard` shader. Materials used only by animation material swaps are included, so swaps can't bring the original shader back. The avatar preview in the menus only applies the particle and custom shader filters.

Because `Standard` keeps properties that share its names, a material that also stores its main texture in `_MainTex` and its colour in `_Color` still looks roughly right after the fallback.

## Shaders without single pass instanced support

ChilloutVR renders VR with single pass instanced (SPI) stereo. Shaders written for the old double wide stereo path can show in one eye only. The API gives every avatar, prop and world a compatibility version, and content marked `NotSpi` gets the `ShaderReplacement` fix. What happens next depends on the world you are in, through `ABI_RC.Core.LegacyMitigation.NonSpiHelper`:

| Current world | Your mode | Strategy | Effect |
|---------------|-----------|----------|--------|
| Non-SPI | VR or desktop | Manual multi pass | In VR each eye is drawn by its own camera and the global shader keyword `CVR_NON_SPI_HACK` is on. Non-SPI avatars and props keep their shaders. The world itself is never shader replaced. |
| SPI | VR | Shader replacement | Non-SPI avatars and props get the same name lookup as the custom shader filter. |
| SPI | Desktop | None | Nothing changes. |

Switching between desktop and VR picks the strategy again and replaces shaders on anything still waiting for it. The API can also mark a non-SPI bundle to skip legacy mitigations, for example once it has been processed on the server, and the game then treats it as modern content. Desktop mode doesn't need any of this, so always test non-SPI content in VR, in a modern world.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), non-SPI avatars, props and worlds no longer get their shaders replaced in VR, so content with double wide shaders keeps them and can render in one eye only. Non-SPI content in the newer bundle format is treated as modern content whatever the API says, so such a world no longer switches VR to manual multi pass, while older non-SPI worlds still do. Rebuild old content with SPI shaders and a current CCK.
:::

## Legacy content fixes

Every bundle gets a set of `ContentFixes` when it is mounted:

| Fix | Value | Applies to | What it does |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Every bundle | A `MeshCollider` whose mesh isn't readable gets a readable copy, unless it uses the default cooking options at a uniform scale. |
| `ShaderReplacement` | 2 | Compatibility version `NotSpi` | Allows the shader replacement described above. |
| `TerrainFoliage` | 4 | Bundles built with Unity 2019 | In worlds with terrain, grass that loaded as `Legacy Shaders/Diffuse` is switched back to the bundle's `Hidden/TerrainEngine/Details/WavingDoublePass` shader. |
| `GammaTextColors` | 8 | Bundles built before Unity 6 | Every TextMeshPro text component gets `keepGammaVertexColors` switched on, so its vertex colours are not converted to linear space. |

Worlds built before Unity 6 also have their TextMeshPro materials looked up again by shader name.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), no bundle gets any of the four fixes above. A mesh collider with a mesh that isn't readable keeps that mesh, Unity 2019 terrain grass keeps the shader it loaded with, and TextMeshPro text from before Unity 6 no longer gets `keepGammaVertexColors` switched on, so old text can show a different colour. The TextMeshPro material lookup for worlds built before Unity 6 stays.
:::

## Material instancing

Avatars and props don't always get their own copy of every material. With the experimental setting `ExperimentalContentFilterMinimalInstancing` on, which is the default, a loaded copy only gets its own instance of a material that holds a render texture. Every material is copied when the content has a Lua or WASM script, when its shaders are being replaced (custom shader filter or non-SPI replacement), or when the player turns the setting off. Everything else stays the shared material from the bundle, used by every loaded copy of that avatar or prop.

Render textures used by copied materials, camera targets and video player outputs get their own copy too, and realtime custom render textures are updated by the game instead of by Unity. When any material is copied, the animator controller is copied as well, so material swap animations point at the copies. Worlds never get per copy materials.

In practice, anything that writes to a shared material changes every copy in the instance. [CVR Material Driver](/cck/components/cvr-material-driver) writes to the shared material, so for per avatar looks animate material properties on the renderer instead, which Unity applies per renderer and not to the asset.

## Other things the filter always does

| On | Change |
|----|--------|
| All content | Every GameObject tag becomes `Untagged`. UnityEvent calls without a target, calls to a type or method that isn't allowed for this kind of content, and calls into objects outside the content are switched off. |
| Avatars and props | Renderers get sorting layer `0` and a sorting order of at most `1`. A `Camera` without a target texture is removed, and camera depth is clamped to `1` to `99`. Every audio source is set to spatialize (see [Audio](#audio)). |
| Worlds | A `Camera` without a target texture is disabled. Objects on reserved layers move to `Default` (see [Layers](/cck/layers)). A scene without a `CVRWorld` has all its UnityEvent calls disabled. |
| Props | Objects on layers props may not use move to `Default` (see [Layers](/cck/layers)). |
| Avatars | Every object moves to the local or remote player layer. |

## Making your content survive the filter

| If you use | Do this |
|------------|---------|
| Audio | Stay under 100 sources, and design sounds to work within the spatializer's range limits (see [Audio](#audio)) instead of relying on Spatial Blend to make them heard everywhere. Don't rely on audio filters, since most players only allow them for friends. |
| Cameras and projectors | Give every camera a target render texture, and make sure the content still looks right when cameras are filtered. |
| Custom shaders | Keep `_MainTex` and `_Color` filled so the `Standard` fallback looks sensible, and use shaders that support SPI. |
| Old uploads | Reupload with a current CCK. Content marked non-SPI or built with Unity 2019 goes through the legacy paths above. |
| Tagged parts | Tag the avatar honestly and add Advanced Tagging entries with a `fallbackGameObject`, so filtered parts get a replacement. |
| Colliders, cloth, lights | Treat them as optional. Each of them can be switched off by the viewer. |
| Scripts | Make the content usable when scripts don't run, since the default is friends only and the stable branch removes them. |
| File size | Keep the bundle small, because players can set a maximum download size. |
| GameObject tags | Don't depend on them. They are all reset to `Untagged`. |
| UnityEvents | Only call allowed targets inside your own content. |
| Shared materials | Expect material changes to show on every copy unless the material is instanced (see above). |

## Cameras that render to a texture

The first time any camera renders into a `targetTexture`, the game adds `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (in `Assembly-CSharp.dll`) to the camera's GameObject. When that GameObject is deactivated, the guard disables the camera if it was enabled, and when the GameObject is activated again it enables the camera, even if a script or an animation disabled the camera in the meantime. If you turn such a camera off by disabling the component while its GameObject is inactive, expect it to come back on when the GameObject is activated.

## Related

[Allowed Components](/cck/allowed-components) lists which components each kind of content may keep, [Content Limits](/cck/content-limits) the per content caps, and [Layers](/cck/layers) the layer rules. Component pages under [CCK Components](/cck/components/) note which filter category each component belongs to.

## Source

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` and `ABI_RC.Core.LegacyMitigation.NonSpiHelper` in `Assembly-CSharp.dll`.
