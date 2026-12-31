---
title: "Content Filtering"
description: "What the game does to an avatar, prop or world while it loads: the player's filter settings and size limits, blocked avatars, Lookalikes and the fallback figure, server processing, shader filtering, non-SPI handling and material instancing."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
---

Every avatar, prop and world passes through the game's content filter on its way into the scene. The game strips components that aren't allowed, removes the ones the viewing player has switched off, swaps shaders when it has to, and copies materials for each loaded copy. Knowing what it does tells you why something works in the editor and disappears in game, and what you can change so other players see your content the way you built it.

## What happens when content loads

1. If ChilloutVR's servers are still processing the upload, the game waits for that first (see [Server processing](#server-processing)).
2. Before an avatar downloads, the game checks whether the viewer would show it at all: self moderation, content tags, the Show Avatars for setting, and the download size and decompressed size limits. If not, the avatar is not downloaded, and the viewer sees the wearer's Lookalike or the fallback figure in its place, with the reason as a status on the wearer's nameplate (see [Blocked content, Lookalikes and the nameplate status](#blocked-content-lookalikes-and-the-nameplate-status)). Your own avatar is always downloaded and is never checked against your own size limits, but when it loads, your mature content setting still applies to it, and so do your tag filters while Filter Own Avatar is on (see [Mature content and content tags](#mature-content-and-content-tags)). If they block it, you wear the fallback figure as a red hologram.
3. When the bundle loads, the game reads whether the upload is flagged as non-SPI. The flag no longer changes avatars or props; for a world it only decides the manual multi pass fallback in VR (see [Shaders without single pass instanced support](#shaders-without-single-pass-instanced-support)). The game no longer applies [legacy fixes](#legacy-content-fixes) to old bundles.
4. Once per bundle, the game removes every component type that isn't allowed for this kind of content (the lists on [Allowed Components](/cck/allowed-components)), switches off Unity Event calls that aren't allowed, resets every GameObject tag to `Untagged` and fixes layers.
5. Each copy that spawns is then prepared for the viewer: their filter settings apply, per copy limits are counted, avatars move to the player layers and materials are copied where needed. When many things load at once, the game spreads this work over several frames, so content can take a moment to appear.
6. If preparing a copy fails, the avatar is removed and viewers see the fallback figure as a red hologram, with Failed to load on the wearer's nameplate. If only one component fails, that component is removed and the rest carries on.

Worlds go through steps 4 and 5 together when the scene loads, and again for every prefab they instantiate later. Worlds don't get the viewer's filter settings: none of the settings below remove anything from a world.

## Filter settings

Each player sets the filters in Settings, on the Content Filters tab, with one list for avatars and one for props. A few collision settings for avatars live on the Interactions tab. Every filter has three choices:

| Choice | Meaning |
|--------|---------|
| Hide (Disable on the collision settings) | Removed for everyone. |
| Friends | Removed unless the content is a friend's (for avatars, worn by a friend; for props, spawned by a friend). Your own avatar and props count as a friend's. |
| Show (Everyone on the collision settings) | Never removed. |

The table lists what each setting removes and its default. A blank prop default means the setting has no prop version.

| Menu setting | What goes | Avatar default | Prop default |
|--------------|-----------|----------------|--------------|
| Loud Audio | Every `AudioSource`, every [CVR Particle Sound](/cck/components/cvr-particle-sound) and all audio filters, however loud they are | Show | Show |
| Audio Filters | Unity audio filters (chorus, distortion, echo, high pass, low pass, reverb) and `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Nothing. `AudioSource` and [CVR Particle Sound](/cck/components/cvr-particle-sound) on the avatar or prop are marked short range instead (see [Audio](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, its renderer and force fields | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`, and the Lights module of particle systems is switched off | Show | Show |
| Collider/Trigger (for props, under Prop Animator Triggers Interaction) | Box, capsule, sphere and mesh colliders (and wheel colliders on avatars) | Show | Show |
| Enable Colliders (Interactions tab for avatars, Prop Physics Intercollision for props) | Avatars: every collider except triggers on your own avatar. Props: solid colliders; triggers and wheel colliders stay but stop colliding with you | Everyone | Everyone |
| Enable Selfcollision (Interactions tab, a switch) | Solid colliders on your own avatar when switched off | On | |
| Enable Particle Collision (Interactions tab for avatars, Prop Physics Intercollision for props) | Particle collision with the local player layer | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone, and Magica Cloth bone cloth and bone spring | Show | Show |
| Cloth Dynamics | Magica Cloth mesh cloth | Show | Show |
| Dynamics Colliders | Dynamic Bone and Magica Cloth colliders | Show | Show |
| Enable Movement Parent (Interactions tab, one setting for avatars and props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Unity and Magica wind zones | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Nothing is removed; shaders are replaced (see below) | Show | Show |
| Scripts | Lua scripts don't start. On the scripting branch, WASM scripts are removed as well | Friends | Friends |

Some menu tooltips describe these loosely. Loud Audio removes every audio source, not only loud ones, and Long Range Audio shortens the range of audio instead of removing it.

On the scripting branch (public-scripting), the Scripts filter removes WASM scripts from avatars and props, so a viewer whose setting hides them has no copy of the script at all. By default that leaves the scripts running for the wearer or spawner and their friends. Worlds are never filtered, so world scripts run for everyone.

In the Quick Menu player list, Avatar Visibility offers Force Hide, Force Lookalike, Use Content Filter (the default) and Force Show, and Prop Visibility offers Force Hide, Use Content Filter and Force Show. When a player force shows an avatar in self moderation (Force Show, for the player or for that avatar), cameras, lights, dynamic bones, dynamic mesh, dynamics colliders and scripts stay even if the filter would remove them. Audio, particles, colliders and shader filtering still apply. Force Show on a prop keeps none of these.

Filter Own Avatar (on by default) applies these filters to your own avatar, as a friend's. With it off, your own avatar is treated as if you had chosen Force Show on it. Keep it in mind when you test: what you see on yourself depends on your own Friends settings.

On the default `public` branch, Lua and WASM scripts are not on the allow list at all, so they are removed from every avatar, prop and world. They only run on the scripting branch (public-scripting).

On avatars, colliders that survive get a kinematic `Rigidbody` without gravity if they don't already have one. On your own avatar, solid colliders under the hips bone are always removed so they can't push you around. Particle collision on avatars and props never hits layer 2 (`Ignore Raycast`), and collider force is capped at `1000000`.

Show Lookalikes for (Nobody, Friends or Everyone, default Everyone; saved as `ContentFilterLookalikes`) removes nothing. It decides whose Lookalike you see in place of an avatar that isn't shown; for anyone it leaves out, you see the fallback figure (see [Lookalikes](/avatars/lookalikes)).

### Size limits

Each player also sets two size limits for avatars and two for props: a download size limit, `200` MB by default (`ContentFilterMaxDownloadSize`, and `ContentFilterPropsMaxDownloadSize` for props), and a decompressed size limit, `500` MB by default (`ContentFilterMaxDecompressedSize` and `ContentFilterPropsMaxDecompressedSize`). One MB here is 1,048,576 bytes. The download size is the file size. The decompressed size is the figure ChilloutVR's servers report for the upload, which the 2026.6.0 release notes describe as estimated memory use. The game checks the download size first, a limit of `0` means no limit, and an upload without a reported decompressed size always passes that limit. A player who had picked a limit in the older single size setting keeps it as their download size limit.

Your own avatar is never size checked, and neither is a Build & Test avatar, an avatar or prop the player force shows in self moderation, or a world. Your own props are held to your own limits as long as your own props are filtered (`PlayerLocalPropFiltering`, on by default): spawning one over a limit is refused with Prop spawn refused, "Over your max download size" or "Over your max decompressed size", and one that still arrives over a limit is removed with Your prop was removed.

## Limits applied while filtering

Some components are counted per loaded copy and anything over the cap is removed: 100 audio sources and 100 audio filters on avatars and props, and one video player per prop. The other numbers, and the experimental Advanced Safety limits a player can turn on, are on [Content Limits](/cck/content-limits).

## Audio

When each copy is prepared, every `AudioSource` is routed to the avatar, prop or world mixer group and gets a starting priority: 64 for worlds, 128 for avatars and 192 for props. The game sets the priority once at load and doesn't reset it later.

Audio sources on avatars and props are always set to spatialize, whatever their Spatial Blend, and go through the game's spatializer. The game gives the spatializer a range limit of 40 m for avatar sources, 80 m for prop sources and 15 m for short range sources. A source is short range when the viewer's Long Range Audio setting hides long range audio for that avatar or prop; the source itself stays. World sources keep the spatialize setting you gave them. Sounds from [CVR Particle Sound](/cck/components/cvr-particle-sound) follow the same avatar, prop or world rules, based on the content they belong to.

## Blocked content, Lookalikes and the nameplate status

When an avatar can't or mustn't load for a viewer, the game no longer swaps in a fallback avatar with the reason written on it. The viewer sees the wearer's [Lookalike](/avatars/lookalikes), or the fallback figure, the game's built in stand in tinted with the wearer's player colours, and the reason appears as a status line on the wearer's nameplate. If the wearer uses a generic avatar, a humanoid Lookalike or the fallback figure is replaced by the game's generic stand in model.

The Lookalike is used only when every reason is one of these: incompatible content, a Build & Test avatar or Lookalike preview, either size limit, the Show Avatars for setting, the Flashing Effects, Screen Effects or Jumpscare tags, server processing, or Force Lookalike. If the creator marked the Lookalike as having none of the avatar's tags, mature content and the Explicit, Suggestive, Violence, Gore and Horror tags allow it too. Apart from Force Lookalike, the viewer's Show Lookalikes for setting must include the wearer. A viewer who force hid the avatar always gets the fallback figure, and so does a viewer whose copy failed to load, who sees it as a red hologram.

The old texts on the fallback avatar map to these nameplate statuses:

| Old text on the fallback avatar | Nameplate status |
|---------------------------------|------------------|
| Not Logged In | Not logged in, on your own nameplate in the login room |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, which also covers failed server processing and a wearer whose own client couldn't load the avatar |
| Content Incompatible | Incompatible, which also covers Build & Test avatars and now Lookalike previews |
| Blocked by Max Size | Download size or Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, which is also what force hiding gives |
| Avatar Blocked by Visibility | Visibility, from the Show Avatars for setting |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | The tag name, followed by ` +` when more reasons apply |

New statuses show progress and self moderation: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike and Shown. [Lookalikes](/avatars/lookalikes#the-nameplate-status) lists every status with its meaning.

When your own avatar can't load, you wear the fallback figure yourself, as a red hologram. A Lookalike or fallback figure is neither filtered nor prepared like an avatar. It is drawn on the same player layers: `PlayerLocal` (8) for your own and `PlayerNetwork` (10) for everyone else's.

Props have no fallback model: a blocked prop is simply not spawned. When it is your own prop, the HUD says Your prop was removed with the reason ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size", the tag names). Your own props skip the visibility filter, and a prop spawned by the system is never blocked.

## Mature content and content tags

The tags come from the content's metadata, set when it is uploaded: `Gore`, `Horror`, `Jumpscare`, `Explicit` (nudity), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` and `LongRangeAudio`. The game checks them in this order:

1. An avatar you set to Force Lookalike in self moderation, for the player or for that avatar, shows its Lookalike (or the fallback figure, if it has none) before any other check, with the status Lookalike. If it is tagged `Explicit` or `Gore` and you don't have mature content enabled, it is blocked for mature content instead (status Mature). Your own avatar is never forced.
2. A force hidden avatar or prop is blocked. An avatar shows the status Self Moderation, and a prop gives Prop Blocked by Self Moderation.
3. Content tagged `Explicit` or `Gore` is mature content. If the player doesn't have mature content enabled (the account must own the unlock and have it switched on), it is blocked, with the status Mature (Prop Blocked for Mature Content for a prop), and showing it from self moderation doesn't help.
4. Force shown content is shown from here on.
5. Each of `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` and `Jumpscare` blocks the content if the matching setting under Avatar Tag Blocking or Prop Tag Blocking hides it for this wearer or spawner. Explicit and Gore, Death, Cruelty default to Hide, the others to Show.
6. The Show Avatars for or Show Props for setting applies (status Visibility). Your own avatar and your own props skip it.
7. Avatars and props that pass, except force shown ones and your own avatar, are checked against the download size limit and then the decompressed size limit.

Steps 5 and 6 can both apply; the status then names Visibility first and adds ` +`. For avatars, these results still show the wearer's Lookalike: Force Lookalike, Visibility, the size limits, and the Flashing Effects, Screen Effects and Jumpscare tags. Except for Force Lookalike, that also needs the viewer's Show Lookalikes for setting to include the wearer. Mature content and the other tags show it only when the creator marked the Lookalike as having none of the avatar's tags, and a force hidden avatar always gives the fallback figure. [Lookalikes](/avatars/lookalikes#content-tags-and-filters) has the details.

`LoudAudio` and `LongRangeAudio` tags never block a whole avatar or prop. The audio filters in the table above work on the components, whatever the tags say.

On avatars, [Advanced Tagging](/cck/components/cvr-avatar) lets you tag single GameObjects. The entries only count while Enable Advanced Tagging (`enableAdvancedTagging`) is on; with it off, a filled list is ignored by every check below. When a copy is prepared, every entry whose tags the viewer filters is destroyed and its `fallbackGameObject` is switched on. Entries tagged `Explicit` or `Gore` are also removed when the viewer has mature content disabled, and already when the bundle loads if the account hasn't unlocked it.

## Server processing

ChilloutVR's servers process uploaded avatars, props and worlds. If the API reports that an upload is still being processed, the game waits for the job to finish before it downloads the file, with no time limit. The 2026.6.0 release notes say processing repairs content for the current Unity version and patches non-SPI shaders so they render in VR. A Build & Test bundle loads from your disk and is never processed.

| Content | While it is processed | Processing failed | Processing paused |
|---------|-----------------------|-------------------|-------------------|
| World | The loading indicator says Server Processing World. | HUD alert World unavailable, "Processing it failed, job <id>". The indicator says Processing Failed. | HUD alert World unavailable, "Processing is paused for maintenance". The indicator says Processing Paused. |
| Your avatar | You wear the fallback figure, and your nameplate status says Processing. | HUD Avatar unavailable, "Processing it failed, job <id>", and you wear the fallback figure as a red hologram. | HUD Avatar unavailable, "Processing is paused for maintenance", and you wear the fallback figure as a red hologram. |
| Someone else's avatar | Their status says Processing, and you see their Lookalike or the fallback figure. | Failed to load, fallback figure as a red hologram | Processing paused, fallback figure |
| Prop in an instance | The prop stays in its loading state for everyone and loads when processing is done. | The spawner sees Your prop was removed, "Processing it failed, job <id>", and the prop is deleted. | The prop doesn't load. |
| Prop spawned offline | HUD Prop is being processed, "It spawns once it's ready". It spawns only if you are still in the same world. | HUD Cannot spawn prop, "Processing it failed, job <id>". | HUD Cannot spawn prop, "Processing is paused for maintenance". |

A refused prop spawn can also say Prop spawn refused with "Prop is being processed", "Processing it failed" or "Processing is paused for maintenance". The log records a failed world as `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, a paused one as `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes`, and a failed prop as `Prop <prop id> (<instance id>) failed processing, job <id>`. Give the job ID when you report a failed upload.

## Custom shader filtering

When Custom Shaders is set to hide an avatar's or prop's shaders, every material in that copy gets its own instance, and the instance's shader is looked up again by name with `Shader.Find`. If a shader with that name is found, the material uses it. If not, it falls back to Unity's `Standard` shader. Materials used only by animation material swaps are included, so swaps can't bring the original shader back. The avatar preview in the menus only applies the particle and custom shader filters.

Because `Standard` keeps properties that share its names, a material that also stores its main texture in `_MainTex` and its colour in `_Color` still looks roughly right after the fallback.

## Shaders without single pass instanced support

ChilloutVR renders VR with single pass instanced (SPI) stereo. Shaders written for the old double wide stereo path can show in one eye only. The API can still flag an upload as non-SPI, but the details pages no longer warn about it, and the game no longer replaces the shaders of non-SPI avatars and props in any world. The 2026.6.0 release notes say ChilloutVR's servers now patch non-SPI content so it renders under SPI.

A world the game still treats as non-SPI renders with the manual multi pass fallback in VR: each eye is drawn by its own camera and the global shader keyword `CVR_NON_SPI_HACK` is on. The log says `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Switching into VR in such a world no longer asks you to confirm. Desktop mode is unaffected, so test old content in VR.

## Legacy content fixes

The current game build no longer repairs old bundles while they load. A `MeshCollider` whose mesh isn't readable is left as it is. Content flagged non-SPI keeps its shaders. Grass on terrain in Unity 2019 worlds isn't switched back to the bundle's waving grass shader. TextMeshPro text in content built before Unity 6 no longer gets `keepGammaVertexColors`. The 2026.6.0 release notes say ChilloutVR's servers repair uploads for the current Unity version instead (see [Server processing](#server-processing)). Worlds built before Unity 6 still have their TextMeshPro materials looked up again by shader name.

Unity has to read a mesh to build a Mesh Collider from it when the collider has non default Cooking Options or a non uniform scale, so turn on Read/Write for those meshes; the game no longer makes a readable copy for you.

## Material instancing

Avatars and props don't always get their own copy of every material. With Minimal Instancing on (Settings, Experimental, Content Filter; on by default), a loaded copy only gets its own instance of a material that holds a render texture. Every material is copied when the content has a Lua or WASM script, when the custom shader filter replaces its shaders, or when the player turns the setting off. Everything else stays the shared material from the bundle, used by every loaded copy of that avatar or prop.

Render textures used by copied materials, camera targets and video player outputs get their own copy too, and realtime custom render textures are updated by the game instead of by Unity. When any material is copied, the animator controller is copied as well, so material swap animations point at the copies. Worlds never get per copy materials.

In practice, anything that writes to a shared material changes every copy in the instance. [CVR Material Driver](/cck/components/cvr-material-driver) writes to the shared material, so for per avatar looks animate material properties on the renderer instead, which Unity applies per renderer and not to the asset.

## Other things the filter always does

| On | Change |
|----|--------|
| All content | Every GameObject tag becomes `Untagged`. UnityEvent calls without a target, calls to a type or method that isn't allowed for this kind of content, and calls into objects outside the content are switched off. |
| Avatars and props | Renderers get sorting layer `0` and a sorting order of at most `1`. A `Camera` without a target texture is removed, and camera depth is clamped to `1` to `99`. Every audio source is set to spatialize (see [Audio](#audio)). |
| Worlds | A `Camera` without a target texture is disabled. Objects on reserved layers move to `Default` (see [Layers](/cck/layers)). |
| Props | Objects on layers props may not use move to `Default` (see [Layers](/cck/layers)). |
| Avatars | Every object moves to the local or remote player layer. |

## Making your content survive the filter

| If you use | Do this |
|------------|---------|
| Audio | Stay under 100 sources, and design sounds to work within the spatializer's range limits (see [Audio](#audio)) instead of relying on Spatial Blend to make them heard everywhere. Don't rely on audio filters, since most players only allow them for friends. |
| Cameras and projectors | Give every camera a target render texture, and make sure the content still looks right when cameras are filtered. |
| Custom shaders | Keep `_MainTex` and `_Color` filled so the `Standard` fallback looks sensible, and use shaders that support SPI. |
| Old uploads | Reupload with a current CCK. The game no longer patches old content itself while it loads. |
| Mesh colliders | Turn on Read/Write for meshes used by a Mesh Collider with non default Cooking Options or a non uniform scale. |
| Tagged parts | Tag the avatar honestly and add Advanced Tagging entries with a `fallbackGameObject`, so filtered parts get a replacement. |
| Colliders, cloth, lights | Treat them as optional. Each of them can be switched off by the viewer. |
| Scripts | Make the content usable when its scripts don't run: by default Lua scripts only start, and WASM scripts on the scripting branch only exist, for the wearer or spawner and their friends, and the public branch removes Lua and WASM scripts entirely. |
| File size | Keep avatars and props under 200 MB to download and 500 MB decompressed, the limits every player starts with, and smaller still for players who lower them. |
| How you look when you aren't shown | Check your avatar's [Lookalike](/avatars/lookalikes), which players see when they filter, hide or haven't loaded your avatar. |
| GameObject tags | Don't depend on them. They are all reset to `Untagged`. |
| UnityEvents | Only call allowed targets inside your own content. |
| Shared materials | Expect material changes to show on every copy unless the material is instanced (see above). |

## Cameras that render to a texture

Once a camera has rendered into a `targetTexture`, the game ties it to its GameObject. When that GameObject is deactivated, the camera is disabled if it was enabled, and when the GameObject is activated again the camera is enabled, even if a script or an animation disabled the camera in the meantime. If you turn such a camera off by disabling the component while its GameObject is inactive, expect it to come back on when the GameObject is activated.

## Related

[Allowed Components](/cck/allowed-components) lists which components each kind of content may keep and how to see what was removed, [Content Limits](/cck/content-limits) the per content caps, [Layers](/cck/layers) the layer rules, and [Lookalikes](/avatars/lookalikes) what players see in place of an avatar they don't show. Component pages under [CCK Components](/cck/components/) note which filter category each component belongs to.
