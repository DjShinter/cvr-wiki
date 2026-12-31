---
title: Avatar Context Examples
description: "What a WASM script on an avatar can and cannot do in the current game build, and the patterns to use instead."
tags: [wasm, examples, avatar]
---

An avatar script runs on every client that loads the avatar and lets its scripts run, not only on the wearer's. By default a viewer's Scripts content filter only lets it run when the wearer is that viewer or one of their friends, unless they force show the avatar (see [Who runs your code](/wasm/runtime-lifecycle#who-runs-your-code)). In the current game build avatar scripts can do very little: almost every call that touches a Unity object fails, even on the avatar's own children. Read the next section before you build anything on an avatar, because a prop attached to the avatar is usually the better home for the script.

## What runs on an avatar today

In the current game build (public-scripting 27800895) the game treats an avatar script as having no owner and treats every object, including the avatar's own children, as someone else's content. The result is that every call that reads or writes a Unity object throws an exception. That covers `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` and nearly every other Unity member, plus CVR calls such as `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` and the `LocalPlayer.CharacterController` setters. The exception message names the member and the reason, for example `requires Any owner context, this script runs as None.` for a read or `requires Self scope, the target object is ExternalContent.` for a write, and the game log shows the same text.

These calls still work:

| Works in an avatar | Notes |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Written to the game log. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` and the other `Player`, `Avatar`, `AvatarPoint`, `Prop` and `Portal` getters | `Player.GetAllPlayers`, `GetRemotePlayers` and `GetNetworkId` included. `GetUsername` and `GetUserId` are not. |
| `LocalPlayer.PlayerObject` and the `LocalPlayer.CharacterController` getters | The setters throw. |
| Reading `CVRInput` | Always the input of the player at this client. |
| `Networking.SendMessage` and `Networking.OnReceiveMessage` | They run, but see the caveat below. |
| `WasmUtils.GetObjectContext()` | Returns `Avatar`. It is fixed when the CCK builds the script. |
| `WasmUtils.GetOwnerContext()` | Returns `None` on every client, so it cannot tell the wearer from a viewer. |

To find the wearer, compare `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject`. Both calls work in an avatar.

Networking does not get you far. The wearer's copy of the avatar and the copies on everyone else's clients don't recognise each other as the same object, so messages the wearer's copy sends never reach the other copies, and messages sent to the wearer's copy never arrive. Copies on two viewers' clients can reach each other. [Networking](/wasm/networking/#batching-and-flushing) explains how copies are matched.

Each [Type Reference](/wasm/api/types/) page marks which members run in avatars. Test avatar scripts in the game itself, not only in the editor.

## What avatar scripts are meant to do

The CCK module describes avatar scripts that tell the wearer (`Self`) from viewers (`Other`) and change objects inside their own avatar. The current game build does not hand avatar scripts that context yet, so plan anything visible or networked around a prop instead, and keep avatar scripts to the calls in the table above.

## What avatar scripts cannot do

`FileStorage`, `WorldPermissions`, `WorldSettings` and `World` are world-only: in an avatar the calls compile but do nothing and return default values. `OnWorldPermissionsChanged` never runs on other players' copies of an avatar; in the current game build the wearer's own copy does receive the world's choices, but it still cannot request anything or use `FileStorage` (see [World Permissions](/wasm/world-permissions/#props-and-avatars)). Creating objects (`Instantiate`, `AddComponent`, `new GameObject()` and the like) and the world-only Unity types such as `Graphics`, `ComputeShader` and `Input` behave the same way. Everything else that touches a Unity object throws, as described above, so keep avatar scripts to the calls in the table.

There is no avatar storage API, so state lives only as long as the avatar is loaded. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` and `OnGUI` are never called on any script ([Events](/wasm/events/) lists what you can hook).

## Working with these limits

For plain toggles you don't need a script at all: the avatar's Advanced Settings show and hide objects and the game syncs them for every viewer.

Anything visible or networked is better off in a prop worn on the avatar with a `CVR Attachment`. In a prop, `SetActive` works on the prop's own children on every client that runs the script, `WasmUtils.GetOwnerContext()` tells the spawner apart, and messages reach every copy of the script. The [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/) example does exactly this.

If you keep a script on the avatar, remember that it runs on every client that allows it. Gate anything that should happen once on the wearer check above, and only act on `CVRInput` on the wearer's client, since on a viewer's client it describes the viewer.

## Test it

Upload the avatar (or use Build & Test in the CCK, which loads it on your own client only), wear it, and open the game log as described in [Game Logs](/logs/). Every failing call leaves an exception line there. To see what viewers get, join an instance with a second client, because the script runs separately on each one. A friend's client shows you a viewer's copy of the script; a client that isn't your friend shows what most viewers get, which with the default Scripts filter is no copy of the script at all.

## Example in this section

[Accessory Toggle](/wasm/examples/avatar/accessory-toggle/) shows how to toggle accessories in the current game build, either with an Advanced Settings toggle that needs no script or with a scripted prop attached to the avatar that keeps the viewers who run its script in sync.

## Related

[Permissions](/wasm/permissions/) covers the access model, [Networking](/wasm/networking/) reaching other clients, and [CVR Input](/wasm/api/cvr-input/) the input read and write rules.
