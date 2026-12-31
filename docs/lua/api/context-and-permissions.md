---
title: "Context & Permissions"
description: "Which players run a ChilloutVR Lua script, what it may read and change on avatars, props and worlds, and the errors you get when a call is not allowed."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
---

Every Lua script runs inside the content it was uploaded with, and the game checks each call against three things: what kind of content the script is on (avatar, prop or world), whether the local player owns that content, and whether the object you touch belongs to your content. Reading is allowed almost everywhere. Changing things is mostly limited to your own content, and a few calls need you to be the owner. A call that is not allowed raises an error that stops your script, so this page is mostly about writing scripts that never hit one.

## Which players run your script

Lua has no networking, so every player who runs your script runs their own copy on their own computer. Which players run it at all depends on the content type and on one toggle on the `CVR Lua ClientBehaviour` component.

| Content | Toggle on (default) | Toggle off |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Only the wearer's client runs the script. On everyone else's client the script never starts. | Every client that loads the avatar runs its own copy. `IsWornByMe` is `true` only on the wearer's client. |
| Prop ("Run only for Prop's Spawner") | Only the spawner's client runs the script. On other clients the component is removed when the prop loads. | Every client that loads the prop runs its own copy. `IsSpawnedByMe` is `true` only on the spawner's client. |

World scripts have no toggle: every player in the world runs their own copy.

Keep the toggle on unless every viewer really needs to run the code, for example to animate something locally that the avatar's animator can't do. The CCK warns you when you turn it off on an avatar.

Players can also block scripts. The content filter in the game's settings has a Scripts filter for avatars and one for props, and by default both run scripts only on content worn or spawned by a friend; your own avatar and props count as a friend's. When a player force shows an avatar in self moderation (Force Show under Avatar Visibility in the Quick Menu's player list), its scripts run even if the filter would block them. Force showing a prop doesn't do that. World scripts are not affected by these filters. [Content Filtering](/cck/content-filtering#filter-settings) lists the filter values.

When a script is blocked, the player sees nothing: there is no message, the script simply never starts. Scripts also only run on the opt-in Steam branches public-scripting and public-nightly; the default public branch removes Lua components from all content. Build your avatar or prop so it still looks and works acceptably when its script doesn't run.

Lua can't send messages between players, but you can still show everyone the same result. Keep the toggle on, so only the owner's copy decides, and have that copy change things the game already syncs. On a prop, moving the root (the object with `CVR Spawnable`) or a child set up as a sub-sync reaches every player. `SetValue(index, value)` on the prop's `CVR Spawnable` changes one of its sync values (index `0` is the first one in the inspector; load the `CVR.CCK` module before you look the component up), and the animator parameter it drives changes for everyone. On an avatar, `SetParameter` on the wearer's own avatar changes a synced parameter for everyone, the same way the menu does ([AvatarAPI](./avatar-api#animator-parameters)).

## Reading and changing objects

Your script may read almost anything it can reach: another player's avatar, a prop someone else spawned, objects in the world, raycast hits. Apart from the few methods listed below the table, it may only change objects that belong to its own content.

| Your script is on | Objects you may change |
| --- | --- |
| An avatar | Everything under the avatar's root. |
| A prop | Everything under the prop's root (the object with `CVR Spawnable`). |
| A world | Objects in the world scene. |

Every property setter on an object outside your content raises an error, and so do most methods that change something, such as `SetActive`, the `Transform` methods and the `Animator` setters. Some methods skip that check and work on any object your script can reach. Examples are `Rigidbody.AddForce` and the other force methods, `AudioSource.Play` and `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` on TextMeshPro text, `SetParameter` on any avatar ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, most `CVRPickupObject` methods, `CVRAttachment.DeAttach`, and `CallGlobalFunction`, `Crash` and `Destroy` on another script's `CVR Lua ClientBehaviour` ([Lua Behaviour](./lua-behaviour)). Scripts on other content can call these on your objects too, so don't build content that breaks when they do. Objects you create from code with `UnityEngine.GameObject("name")` are removed together with your content, but they sit at the top of the scene rather than under your root, so an avatar or prop script counts them as outside its content too.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

The same rule applies to [Bound Objects](./globals#bound-objects). An entry that points outside your content comes through as `nil` and the script log explains why. Prefabs can only be bound in world scripts.

## Calls that need the owner

The owner of an avatar is its wearer and the owner of a prop is its spawner. World scripts always count as owner. With the run toggle on, only the owner runs your script anyway, so these calls matter once you turn it off.

| Call | Who may call it |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | The owner. See [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` and the other `SetBodyControl*` weights | The owner. |
| `Storage.Private`, and `Set*` and `Clear()` on either bin | The owner. Reading `Storage.Public` works for everyone. See [Storage](./storage). |

Movement calls such as `TeleportPlayerTo`, `AddForce` and `SetPosition` don't need the owner, but the game applies them only when the player's own movement setting and the world allow it. [Who can call what](./player-api#who-can-call-what) has the rules.

## Calls that only work on one content type

Most of the API works in avatar, prop and world scripts alike. These parts don't.

| Only in | Members |
| --- | --- |
| World scripts | Creating meshes (`UnityEngine.Mesh()` or `UnityEngine.NewMesh()`) and every `Mesh` and `MeshFilter` member, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` and `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, the CCK `CVRVideoPlayer` with its playlists, `CVRVariableBuffer`, and the `RCC` facade. |
| Avatar scripts | `AvatarAPI.CurrentAvatar`, and `UnityEngine.AudioRenderer` (for the wearer only). |

Calling one of these from the wrong content type raises an error naming the content type, for example `Access to property CurrentAvatar (get) denied in a PROP object context.`

## When a call is denied

A denied call raises a Lua error with a message that names the check that failed:

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

The error ends the event that made the call and stops the script for good: the game logs it as `Script Runtime Exception (Deferred): ...` followed by the message and the line, and disables the component. The script stays stopped until the content loads again. Scripts can't catch errors, because `pcall` and `xpcall` are not available, so check before you call. Just before the error the game also writes a line starting with `<CVRLuaContext` to the log, which shows the content type and owner the script ran with.

| The message says | What it means | What to do |
| --- | --- | --- |
| `AVATAR`, `PROP` or `WORLD object context` | The member doesn't work in this content type. | Use the table above, or move the code to content of the right type. Check `RunningInAvatar`, `RunningInProp` or `RunningInWorld` first if the script is shared. |
| `OTHER owner context` | This client is not the wearer or spawner. | Return early unless `IsWornByMe` or `IsSpawnedByMe` is true, or keep the run toggle on. |
| `EXTERNAL_CONTENT scope context` | The object belongs to another avatar, prop or the world. | Only read it. Change your own objects instead. |
| `INTERNAL scope context` | The object belongs to the game itself, such as the player rig or the menus. | Use the game APIs (`PlayerAPI`, `AvatarAPI`) instead of the objects. |
| `NONE scope context` | The object is a prefab asset, not an object in the scene. | You can't read or change a prefab asset from Lua; every member on it raises this error. A world script can bind one and pass it to `GameObject.Instantiate`, then work with the copy. |

## Guarding shared code

A script that might run on viewers' clients, or that you reuse across content types, should check before it calls owner-only or content-specific members:

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Loading `UnityEngine` is what lets the game hand the collider to `OnTriggerEnter` ([Events](./events#how-the-game-finds-your-functions)), and the layer check keeps other players' colliders and props from respawning you.

Remember that these checks run on each player's own computer. They decide what your script does on that client, not who is allowed to do what in the instance; [Security](../security) covers what that means for anything that matters.

## Related

[Globals](./globals) lists the context flags, [Events](./events) the functions the game calls, and the [Bindings Catalog](./bindings) the types Lua can reach. WASM scripts use a similar model, described on the WASM [Permissions](/wasm/permissions) page.
