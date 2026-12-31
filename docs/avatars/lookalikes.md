---
title: "Lookalikes"
description: "What other players see when your avatar isn't shown: the Lookalike ChilloutVR's servers make of every uploaded avatar, the fallback figure, the nameplate status, your Lookalike settings, the choices players make and how to test it."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
---

A Lookalike is a lightweight copy of an uploaded avatar that ChilloutVR's servers make. Other players' games draw it in place of your avatar whenever they don't show the avatar itself: while it downloads, while it is hidden at a distance, when their filters block it, or when there is no version of it for their platform. You set nothing up for it in Unity, but you decide whether other players get it, and it is worth knowing what it can and can't show.

## What a Lookalike is

CCK 4.0.3-Preview.2 has no Lookalike component or setting; the servers make the Lookalike from your upload. When you put an avatar on, each viewer's game that may show your Lookalike downloads it like other content, so it is ready whenever the avatar itself isn't shown. A viewer downloads the Lookalike even when your avatar is over their size limits, because the size limits only apply to the avatar.

A Lookalike has up to three detail levels. Each level is one mesh with one compressed texture of at most 8192 by 8192 pixels. For a humanoid avatar the mesh is skinned to a copy of your armature; for a generic avatar it is a static model. The file also stores a view point and a voice point.

The game draws a Lookalike with its own shader, never with your materials. It is lit by the world's lights and light probes; reflection probes are not used. On PC the most detailed level gets full shading and casts and receives realtime shadows. The two simpler levels, and every level on Android, use per vertex lighting and no shadows. Other players' Lookalikes are drawn on the `PlayerNetwork` layer (10), like their avatars, so mirrors and cameras that show other players show Lookalikes as well.

## When other players see it

For every other player whose avatar isn't shown, each viewer's game picks one of three bodies: the player's Lookalike, the fallback figure, or the generic stand in. The fallback figure is the game's built in stand in. It is tinted with the player's primary and secondary player colours and moves the same way a Lookalike does.

| Situation on the viewer's client | What the viewer sees |
| --- | --- |
| Your avatar is queued, downloading or being prepared, or their copy waits for your own client | Your Lookalike |
| Avatar Distance Disabling hides your avatar (Disable Avatars at Distance or Max Shown Avatar Limit), also after Unload Hidden Avatars After has unloaded it | Your Lookalike, while you are in their view or Cull Avatars by View is off |
| Cull Avatars by View hides you because you are outside their view | Nothing |
| Their Show Avatars for setting, their download or decompressed size limit, or their Flashing Effects, Screen Effects or Jumpscare tag filter blocks the avatar | Your Lookalike |
| There is no usable version for them (a PC only avatar seen on Android, for example), the upload is one their game can't use, or the servers are still processing it | Your Lookalike |
| They chose Force Lookalike for you or for your avatar | Your Lookalike |
| No Lookalike is available: none was sent for the avatar (for example because you switched it off), or its file couldn't be downloaded or read | Fallback figure |
| Their Show Lookalikes for setting leaves you out | Fallback figure |
| They force hid your avatar | Fallback figure |
| They block it for mature content or for its Explicit, Suggestive, Violence, Gore or Horror tag, and you haven't marked the bake as having none of the avatar's tags | Fallback figure |
| The avatar was removed, or its server processing is paused | Fallback figure |
| You wear a Build & Test avatar or preview your own Lookalike | Fallback figure (a Lookalike only if the server sends one) |
| Their copy failed to load, server processing failed, or your own client reported that it couldn't load the avatar | Fallback figure as a red hologram |

While your avatar is still loading and no Lookalike is drawn in its place (they leave you out, there is no Lookalike for the avatar, or the Lookalike itself is still loading), the fallback figure is drawn as a hologram.

If you wear a generic avatar, or one your own client couldn't set up IK for, viewers swap a humanoid Lookalike or the fallback figure for the game's generic stand in model, scaled to your height (see [Scaling and Culling](/avatars/scaling-and-culling)). A Lookalike made from a generic avatar is used as it is, and the red failure hologram is never swapped.

If your Lookalike only becomes available while you already wear the avatar, viewers switch to it as soon as the server sends it. While their culling settings hide you, their games also hold back the download of your avatar, so you stay a Lookalike until you come back into range.

## How it moves

Every frame, a Lookalike is posed from your network IK. Its humanoid bones, fingers included, follow the pose the viewer's game receives from you, and its hips follow your network pose too, except for a moment right after your client puts a new body on you, when they hold their rest position. Bones outside the humanoid rig (hair, tails, ears, skirts, accessories) stay in their rest pose.

A Lookalike has no blend shapes, so it shows no facial expressions, visemes, blinking or eye movement. Nothing on your avatar runs on it: no toggles, material animations, particles, lights, audio, Dynamic Bones, Magica Cloth, constraints or scripts.

Its fingers copy your avatar's finger pose from network IK, so whatever your gesture animations or finger tracking do to your avatar's fingers shows on it, but only while the viewer's game receives your finger data. That needs you to be in their view and close enough. For a player who is hidden by distance or rank and drawn as a Lookalike, the viewer's game asks for body data only, so the fingers stop following. [Hand Gestures](/avatars/hand-gestures) has the gesture side.

Its size follows your current eye height, so universal scaling applies to it. A Lookalike made from a generic avatar is a static model scaled to your height. While a Lookalike is shown, your nameplate sits above its head, and your voice and your view point follow its head.

## Detail levels

The level a viewer sees depends on how tall the Lookalike appears on their screen: its full height compared with the screen height, as seen from the nearest camera that counts for culling (see [Cameras that count](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Most detailed level | From about 6% of the screen height | From about 18% |
| Middle level | From about 2% | From about 6% |
| Simplest level | Below that | Below that |
| Lookalikes at the most detailed level at once | No limit | 20 |
| Full shading and realtime shadows | Most detailed level | None |
| Time budget for building Lookalikes, per frame | 2 ms | 1 ms |

The game loads the two simpler levels first and the most detailed one only while a Lookalike is big enough on screen to need it, then drops it again about 10 seconds after it was last needed. A Lookalike can take a moment to sharpen when someone walks up to it, and in a crowded instance new Lookalikes can take a few frames to appear.

## Content tags and filters

A viewer's game uses your Lookalike only when every reason it doesn't show your avatar is one of these: the avatar is still loading or hidden by Avatar Distance Disabling, the Show Avatars for setting, the download or decompressed size limit, the Flashing Effects, Screen Effects or Jumpscare tag filter, an upload that is incompatible or still being processed, a Build & Test avatar or Lookalike preview, or Force Lookalike. On top of that, the viewer's Show Lookalikes for setting must include you, unless they forced you into your Lookalike.

Mature content (an avatar tagged `Explicit` or `Gore` while the viewer has mature content off) and the `Explicit`, `Suggestive`, `Violence`, `Gore` and `Horror` tag filters hide the Lookalike as well, unless you marked the current bake as having none of the avatar's tags. With that switch on, those reasons allow the Lookalike too. A viewer who force hid you, and a viewer whose copy of your avatar failed to load, always get the fallback figure.

The official Lookalikes page says any blocked content tag hides the Lookalike. In the current game build that holds for Explicit, Suggestive, Violence, Gore and Horror, but a viewer who blocks Flashing Effects, Screen Effects or Jumpscare still sees your Lookalike. The full order of the filter checks is on [Content Filtering](/cck/content-filtering#mature-content-and-content-tags).

## What players choose

| Choice | Where | What it does |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (saved as `ContentFilterLookalikes`) | Nobody, Friends or Everyone (the default). Friends means the player wearing the avatar is your friend. Anyone it leaves out gets the fallback figure wherever their Lookalike would be drawn. A change, and a change to your friend list, applies at once to everyone in the instance. |
| Avatar Visibility | Quick Menu, on a player's page | Force Hide, Force Lookalike, Use Content Filter (the default) or Force Show. |
| The self moderation choice for an avatar | The avatar's self moderation setting | Has the same Lookalike choice, which then applies to everyone wearing that avatar. A choice made for the player wins over one made for the avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Avatars it hides are drawn as Lookalikes. For new settings it is on at 25 m, friends included (see [Scaling and Culling](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | A player setting (`GeneralPlayerHighlightCapsule`, off by default, always on for Android) | Pointing at any player highlights a capsule instead of their avatar. A player shown as a Lookalike or fallback figure always gets the capsule. |

Force Lookalike always draws that player's Lookalike, with the status Lookalike, even when Show Lookalikes for leaves them out, and their avatar is never downloaded on your client. The one exception is mature content: if the avatar is tagged `Explicit` or `Gore` and you have mature content off, the status reads Mature, and you see the Lookalike only when its owner marked the bake as having none of the avatar's tags and your Show Lookalikes for includes them. Otherwise you get the fallback figure. Force Hide draws the fallback figure with the status Self Moderation, and Force Show adds the status Shown once the avatar has loaded.

## The nameplate status

The reason a player's avatar isn't shown, and its loading progress, appear as a short status line on their nameplate. The line only shows while the nameplate itself shows, which needs the player to be in view and within 25 m. A player whose loaded avatar is hidden by distance shows no status, unless you force showed them (Shown) or the Lookalike drawn in its place is still loading (Loading). These are the texts exactly as the game writes them:

| Status | When |
| --- | --- |
| Queued | The avatar download waits its turn, or waits until the player comes back into range. |
| Downloading N% | The avatar is downloading. |
| Loading | The avatar is downloaded and being prepared, or the Lookalike drawn in its place is still loading. |
| Waiting for wearer | The copy is ready and waits until the wearer's own client has loaded the avatar and sent its pose and avatar settings (see [AAS Bookkeeping](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | ChilloutVR's servers are still processing the avatar. |
| Processing paused | Server processing is paused for maintenance. |
| Failed to load | The bundle couldn't be loaded, preparing it failed (for example a Lua or WASM script didn't finish setting up within 30 seconds), server processing failed, or the wearer's own client reported that it couldn't load the avatar. |
| Removed | The avatar is no longer available. |
| Incompatible | There is no usable version for the viewer (wrong platform, unsupported version, no valid key), or the player wears a Build & Test avatar or previews their Lookalike. |
| Download size, Decompressed size | The avatar is over the viewer's download or decompressed size limit. |
| Mature | The avatar is tagged `Explicit` or `Gore` and the viewer has mature content off. |
| Lookalike | The viewer chose Force Lookalike. |
| Self Moderation | The viewer force hid the player or the avatar. |
| Visibility | The viewer's Show Avatars for setting hides it. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | A tag the viewer filters. |
| Shown | The viewer chose Force Show and the avatar has loaded. |
| Not logged in | Your own nameplate in the login room. |

When several reasons apply, the status names the first one in the order Self Moderation, Visibility, then the tags in the order above, and adds ` +`, for example `Visibility +`.

## Your Lookalike settings

The details page of one of your own uploaded avatars has a Lookalike panel; other people's avatars don't get it. The panel shows the Lookalike in its rest pose, at the most detailed level the game could load within about 5 seconds, and you turn it by dragging. It has two switches, which are stored on ChilloutVR's servers for that avatar. The labels below are the ones the official documentation uses:

| Switch | What it does |
| --- | --- |
| Show my Lookalike to others | Whether other players get your Lookalike at all. With it off they get none, so they see the fallback figure wherever your Lookalike would be drawn. |
| My Lookalike has none of my avatar's tags | Lets your Lookalike show to players who would otherwise get the fallback figure because of the avatar's mature content or its Explicit, Suggestive, Violence, Gore or Horror tag. The switch belongs to one bake. |

Saving shows one of these messages:

| Message | Meaning |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Saved. Players already in your instance only get the change after you switch avatars or rejoin. |
| This lookalike was replaced. Check the new preview before confirming. | A newer bake replaced the one you were looking at. The panel now shows the new bake. |
| Could not save lookalike settings. | The save failed. |
| Unable to load your lookalike settings. Try again. | The panel couldn't fetch your settings. |

The game itself can't request a new bake. How the servers bake Lookalikes, how to ask for a new bake on the Community Hub, and which materials bake poorly are explained on the official [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) page.

## Wearing your Lookalike

Wear Lookalike in the panel puts that avatar's Lookalike on you, on your own client only, so you can look at it in a mirror and move in it. It needs an uploaded avatar on you that is no longer loading. The game fetches your settings again, waits up to 5 seconds for the most detailed level, then swaps your avatar for the Lookalike, on a humanoid rig that your IK drives (a Lookalike of a generic avatar is worn as a static model), and shows "Wearing lookalike locally".

| Message | Meaning |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | You don't wear an uploaded avatar, it is still loading, you wear a Build & Test avatar, or you are already previewing. |
| No owner preview is available for this avatar on this platform. | The game couldn't get your Lookalike settings, or there is no Lookalike of this avatar for your platform. |
| The lookalike changed. Review the new bake first. | The bake changed since you opened the panel. The panel now shows the new one. |
| Could not load the owner preview. | Starting the preview ran into an error. |
| Failed to wear the lookalike. | The file couldn't be loaded, or the rig couldn't be built. In the second case your avatar is loaded again. |

While you preview, other players see you as a local test: the fallback figure in your player colours with the status Incompatible, and they get none of your avatar settings. Reload Avatar ends the preview by loading the avatar you wore before, and switching avatars ends it too.

## Your own avatar while it loads

While your own avatar downloads and loads, you wear the fallback figure in your player colours, drawn as a hologram, on a humanoid rig that your IK drives, and your chosen height carries over the switch. Your own nameplate status shows Queued, Downloading N% and Loading. If your avatar can't load or is blocked on your own client, for any reason except the login room, you wear the fallback figure as a red hologram. In the login room it is the plain fallback figure, with the status Not logged in. Your own avatar is never checked against your own size limits.

On desktop, your view keeps its offset from the old view point while you wear the loading figure and eases into the new avatar's view point once that avatar has loaded.

## What a bake can show

A Lookalike's look comes only from its bake: one texture per level, drawn with the game's shader. Anything that needs your shaders while the game runs, your blend shapes or your animations can't appear on it, and neither can particles or anything a script draws. Generic avatars get Lookalikes too, and theirs are static.

The tag switch is stored per bake, so it applies to the bake you saw in the panel. A missing, unavailable or broken Lookalike shows the fallback figure instead. An avatar that has no version for a viewer's platform still shows its Lookalike to them when one is available.

## Pointers, highlighting and scripts

A player drawn as a Lookalike or fallback figure on your client has none of the colliders, pointers or contacts of their avatar there; the game adds none to the stand in. Only the player capsule remains, so their hands and head can't set off triggers or contacts on your client until their avatar is shown. The fallback figure you wear yourself while your avatar loads is a humanoid rig and does get the game's generated contacts.

Scripts see no avatar for a player whose avatar isn't loaded on that client. WASM `Player.GetWornAvatar()` returns `null` while the avatar is still loading, waits for its wearer, is blocked or filtered, is forced into its Lookalike, or was unloaded after being hidden too long. For a player drawn as a Lookalike only because distance or rank hides them, it still returns their avatar, with its root inactive, until the avatar is unloaded (see [Animator Parameters](/avatars/animator-parameters#scripting-view)). Lua's avatar loaded and cleared events only fire for real avatars, never for a Lookalike or the fallback figure. A remote player's view point and voice point (WASM `Player.GetViewPoint()` and `GetVoicePoint()`) follow the Lookalike's head while it is shown.

## Log lines

These lines in `Player.log` (see [Game Logs](/logs/)) explain a Lookalike that didn't show or couldn't be worn:

| Log line | Meaning |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | The downloaded file couldn't be decrypted or read (a Lookalike whose download failed logs `Unable to finish download job for lookalike/<id>` instead). Reasons include `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` and `Lookalike file ended early`. If it happens when the Lookalike first loads, the client that logged it shows the fallback figure; if it happens later for the most detailed level, the Lookalike stays at its simpler levels. |
| `Lookalike for avatar <id> could not be created: <reason>` | The file was read, but a level couldn't be set up. The same rule applies. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (or `its rig could not be built`) | Wear Lookalike failed. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | The rig for Wear Lookalike couldn't be built, for example `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | The preview in the Lookalike panel failed. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | The server announced an avatar whose processing failed. Give the job ID when you report it. |

## Testing

1. Open the details page of your uploaded avatar, open its Lookalike panel and turn the preview to check the bake.
2. Press Wear Lookalike and look at yourself in a mirror while you move around, to see how the Lookalike bends.
3. Reload your avatar, then join an instance with a second client or a friend. In their Quick Menu, set your Avatar Visibility to Force Lookalike and check that they see your Lookalike with the status Lookalike. Make gestures close to them: the Lookalike's fingers follow your avatar's, its face doesn't move.
4. If your avatar carries content tags, check from an account that blocks them, before and after you change the tag switch. Remember that other players only get a saved change after you switch avatars or rejoin.
5. Set Avatar Visibility back to Use Content Filter.

## Related

[Scaling and Culling](/avatars/scaling-and-culling) covers distance hiding and generic avatars, [Content Filtering](/cck/content-filtering) the filters and the order of their checks, and [Testing and Performance Tools](/cck/testing-and-performance#local-test-avatars-and-other-players) what other players see while you test.
