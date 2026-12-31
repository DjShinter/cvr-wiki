---
title: CVR API
description: The ChilloutVR scripting API by type (Player, LocalPlayer, Avatar, AvatarPoint, Prop, Portal, Networking, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) with signatures, results, where each member works and what it may act on.
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
---

These are the ChilloutVR types your script uses to find players, props, avatars and portals, move the local player, send network messages and save files. Each member is listed with its C# signature, what it returns or does, the content types it works in and the details you need when you call it.

The tables describe CCK 4.0.3-Preview.2-WASM (CCK WASM module 0.0.86) running in game build public-scripting 2026-12-31 (build 27800895).

## Reading the tables

The Works in column says where a call does something. "all" means world, prop and avatar scripts. "world, prop" means the member runs an access check: it works in worlds and props and throws in avatar scripts, because the current game build gives avatar scripts no owner and every check needs one (see [Your own content](index.md#your-own-content)). "world" means world scripts only. In a prop or avatar such a call still compiles, does nothing and returns a default value.

A call acts on your own client. Nothing here is sent to other players unless the row says so. World scripts run on every client in the instance, though, and prop scripts on every client that lets them run, so a line that changes the local player (respawn, teleport, speed) changes every player whose client runs it. When only one player should be affected, check first, for example `player == LocalPlayer.PlayerObject` in a trigger event, or `WasmUtils.GetOwnerContext()` in a prop.

`Player`, `Prop`, `Avatar` and the other objects are references into the game. Two references to the same player compare equal with `==`, and a reference to something that has gone (a player who left, a prop that was deleted) compares equal to `null`. Errors reach your script as exceptions carrying the game's message, see [When a call does not work where you are](index.md#when-a-call-does-not-work-where-you-are).

Put both `using CVR;` and `using WasmScripting;` at the top of your scripts. `Networking` and `SendType` sit in `WasmScripting` when Unity compiles your script and in `CVR` when the CCK builds it, so a fully qualified name fails on one side.

## Player

`CVR.Player` is one player in the instance, you or anyone else.

| Member | What you get or what it does | Works in | Notes |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Every player in the instance | all | Remote players first, you as the last entry |
| `static Player[] GetRemotePlayers()` | Everyone except you | all | |
| `string GetUserId()` | The player's user ID | world, prop | `00000000-0000-0000-0000-000000000000` unless the player granted the current world `AccessUserIdentity`, see below |
| `string GetUsername()` | The player's display name | world, prop | Not gated by a permission |
| `short GetNetworkId()` | The ID you address network messages to | all | Send this, not the `Player` object, when you tell other clients which player you mean |
| `GameObject GetGameObject()` | The player's root object | all | Read only, it is not your content |
| `AvatarPoint GetViewPoint()` | The avatar's eye point | all | See [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | The point the player's voice comes from | all | Head, a hand or the hips, as the avatar's voice parent is set |
| `float GetInitialHeight()` | The avatar's eye height as uploaded, in meters | all | 1.8 for a remote player whose avatar is not loaded |
| `float GetCurrentHeight()` | The current eye height above the player's feet, in meters | all | Changes with crouching, going prone and avatar scaling |
| `Vector3 GetGravity()` | The gravity acting on the player | all | Gravity zones included |
| `Avatar GetWornAvatar()` | The player's avatar | all | `null` while that player's avatar isn't loaded on your client: still downloading or being processed, waiting for its wearer, blocked or forced to its Lookalike by your filters or self moderation, failed, or unloaded after staying hidden by distance or by your limit on shown avatars for 60 seconds (the default). You see their Lookalike, the fallback figure or, for a generic avatar, the generic stand in meanwhile. On yourself it is `null` while your avatar loads, after it failed to load or was blocked, and while you preview your Lookalike. Before 2026.6.0 a blocked or failed avatar returned the game's fallback avatar |
| `Prop[] GetSpawnedProps()` | The props you spawned | all | Returns your own props whichever player you call it on. An entry is `null` while that prop is still loading |
| `void SetOriginPosition(Vector3 targetPos)` | Nothing | world, prop | Not implemented in the current game build: the call throws, and your script receives a `WasmRemoteException` with the message "The method or operation is not implemented." Use `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Nothing | world, prop | Not implemented in the current game build: the call throws, and your script receives a `WasmRemoteException` with the message "The method or operation is not implemented." Use `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` follows the choice the player made for the world they are in, in prop scripts too. Inside your `OnWorldPermissionsChanged` right after the player accepts the prompt it still returns the empty ID, because the game applies the new choice only after it has called your scripts; read it later, for example in the next `Update`. See [World Permissions](../world-permissions.md).

## LocalPlayer

`CVR.LocalPlayer` is a static class for the player at this computer. Movement and physics live in `LocalPlayer.CharacterController`, which has its own page: [LocalPlayer.CharacterController](character-controller.md).

| Member | What you get or what it does | Works in | Notes |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | You, as a `Player` | all | Compare with `==` to find yourself in events and lists |
| `static float GetPlaySpaceScale()` | Your avatar's height divided by your real height in VR, or by 1.6 m on desktop | all | |
| `static Vector3 GetPlaySpaceOffset()` | In VR, how far your headset is from the center of your play space, along the floor | all | `Vector3.zero` on desktop |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Hides your own avatar's head in what `camera` renders | world, prop | The camera must be your own content. Pass `false` to show the head again |
| `static void Respawn()` | Sends you to one of the world's spawn points | world, prop | Follows the world's spawn rule and spawn radius, stands you up from a seat, leaves open menus open and fires `OnPlayerRespawned` |

`Respawn()` and every `CharacterController` setter act on whoever runs the line. In a prop that is every player whose client runs the prop's script (by default the spawner and their friends), so a prop that calls `LocalPlayer.Respawn()` in `Start` respawns all of them. Older scripts that call `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` or `IgnoreCollision` need the `LocalPlayer.CharacterController` versions.

## Avatar

`CVR.Avatar` is an avatar loaded in the instance. Unity has an `Avatar` class too, so in a script with both `using CVR;` and `using UnityEngine;` write `CVR.Avatar`, or the build fails with CS0104.

| Member | What you get or what it does | Works in | Notes |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Every loaded avatar, yours included | all | |
| `static Avatar GetCurrentAvatar()` | In an avatar script, the avatar it runs on | all | `null` in world and prop scripts |
| `Player GetWearer()` | The player wearing it | all | `null` if nobody wears it |
| `string GetName()` | The avatar's name as published | all | |
| `string GetContentId()` | The avatar's content ID | all | |
| `GameObject GetRootObject()` | The avatar's root object | all | Read only |
| `Transform GetRootTransform()` | The avatar's root transform | all | Read only |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Makes every collider of the avatar ignore those layers | world, prop | Any avatar, on this client only. Replaces each collider's own exclude layers, inactive colliders included |
| `LayerMask GetCollisionExcludeLayers()` | The mask last set through this API | all | `0` until something sets it. It does not read the colliders |
| `void ResetCollisionExcludeLayers()` | Clears the exclude layers on every collider of the avatar | world, prop | Sets them to nothing, not back to what the avatar was uploaded with |

## AvatarPoint

`CVR.AvatarPoint` is a tracked point on a player's avatar. You get one from `Player.GetViewPoint()` or `Player.GetVoicePoint()`. None of these members has an access check, so all of them work in world, prop and avatar scripts.

| Member | What you get |
| --- | --- |
| `Transform GetPointTransform()` | The point's transform on the avatar, or `null` while no avatar is loaded (see below) |
| `Vector3 GetPointPosition()` | World position |
| `Vector3 GetLocalPointPosition()` | Position relative to the object the point hangs on (the head bone for the view point, the voice parent bone for the voice point, the avatar's root on a non-humanoid avatar) |
| `Vector3 GetRelativePointPosition()` | World position minus the avatar root's position (the player object's while no avatar is loaded), not rotated |
| `Quaternion GetPointRotation()` | World rotation |
| `Quaternion GetLocalPointRotation()` | Rotation relative to the object the point hangs on |
| `Quaternion GetRelativePointRotation()` | Rotation relative to the avatar root's rotation (the player object's while no avatar is loaded) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | The point's axes in world space |

When an avatar loads, the game places the view point on the avatar's head bone at the avatar's view position, turned so its forward matches the avatar's forward at rest. The voice point sits on the bone the avatar's voice parent names, at the voice position. Both move with their bone, so the view point follows head pitch as far as the avatar's head bone pitches. It is not the camera: for aim that must match the desktop crosshair, use `Camera.main` (see [CVR Cameras](cvr-camera.md#the-players-view-cameramain)).

On a non-humanoid avatar there is no head bone, so the game hangs both points on the avatar's root object, at the avatar's view and voice positions. `GetPointTransform()` still returns a transform, but the point turns only with the avatar root, so its forward vector never pitches.

While your client shows a remote player as their [Lookalike](/avatars/lookalikes) or as the fallback figure (their avatar is loading, hidden by distance, blocked or failed), every getter except `GetPointTransform()` reads that stand in's view or voice point, which follows its head; the local values are then relative to the stand in's head. `GetPointTransform()` keeps returning the point on the avatar itself: the hidden avatar's point while it stays loaded, and `null` once no avatar is loaded.

For a player whose avatar is networked as generic, viewers get the game's generic stand in instead of a humanoid Lookalike or the fallback figure, although an avatar that failed to load still shows the red fallback figure. That stand in has no view or voice point, so for such a player the getters read the hidden avatar's point while the avatar is still loaded, and otherwise a point 1.6 m above the player object with the player object's rotation. The same 1.6 m point is used for a remote player who has neither a loaded avatar nor a Lookalike or fallback figure.

On yourself, the fallback figure you wear while your avatar loads or after it failed to load or was blocked, and your Lookalike while you preview it, are set up like an avatar, so your points and `GetPointTransform()` follow them. Point transforms are not your content, so you can read them but not move them.

## Prop

`CVR.Prop` is a prop spawned in the instance.

| Member | What you get or what it does | Works in | Notes |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Every prop in the instance | all | An entry is `null` when that prop has no loaded object on this client, for example while it downloads or after the player hid it |
| `static Prop GetCurrentProp()` | In a prop script, the prop it runs on | all | `null` in world and avatar scripts |
| `Player GetSpawner()` | The player who spawned it | all | `null` when that player is not in the instance |
| `string GetName()` | The prop's name as published | all | |
| `string GetContentId()` | The prop's content ID | all | |
| `GameObject GetRootObject()` | The prop's root object | all | Read only unless it is your own prop |
| `Transform GetRootTransform()` | The prop's root transform | all | Read only unless it is your own prop |
| `void Destroy()` | Removes the prop | world, prop | In a prop only the spawner's copy may call it; every other copy throws. See below |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Makes every collider of the prop ignore those layers | world, prop | Any prop, on this client only. Replaces each collider's own exclude layers |
| `LayerMask GetCollisionExcludeLayers()` | The mask last set through this API | all | `0` until something sets it |
| `void ResetCollisionExcludeLayers()` | Clears the exclude layers on every collider of the prop | world, prop | Sets them to nothing |

What `Destroy()` does depends on who spawned the prop. If the player at this computer spawned it, the prop is deleted for everyone. Any other prop is only hidden on this client, the same as choosing Hide in the menu. Props that are part of the world or were spawned by the game are not touched. A world script runs on every client, so calling `Destroy()` everywhere deletes the prop: the spawner's client removes it for all.

This prop script removes its own prop after a minute. Only the spawner's copy acts, because only that copy may call `Destroy()`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal

`CVR.Portal` is a portal in the instance. Your script receives portals in `OnPortalCreated(Portal portal)` and `OnPortalDestroyed(Portal portal)`, see [Events](../events.md).

| Member | What you get or what it does | Works in | Notes |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | The player who placed it | all | `null` once the portal is gone or when that player is not in the instance |
| `GameObject RootObject { get; }` | The portal's root object | all | `null` once the portal is gone |
| `Transform RootTransform { get; }` | The portal's root transform | all | `null` once the portal is gone |
| `Vector3 GetPosition()` | Its position | all | `Vector3.zero` once the portal is gone |
| `Quaternion GetRotation()` | Its rotation | all | `Quaternion.identity` once the portal is gone |
| `void SetPosition(Vector3 position)` | Moves the portal | world, prop | Any portal, on this client only. Ignored once the portal is gone |
| `void SetRotation(Quaternion rotation)` | Turns the portal | world, prop | Same as `SetPosition` |
| `bool IsAnchored()` | Whether the portal is attached to a parent object | all | Normally true only for portals placed in the world with the CCK |

Unlike the other types, a `Portal` never compares equal to `null` after the portal closes. Test `portal.RootObject == null` instead.

## Networking

`Networking` sends bytes between the copies of your script on different clients. [Networking](../networking.md) covers delivery, budgets and authority patterns.

| Member | What you get or what it does | Works in | Notes |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Queues a message to the same content on other clients | all | `playerIds` of `null`, or an empty array, sends to everyone else. In a list, your own ID and IDs of players who are not here are skipped, and if none remain nothing is sent |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | The same, sending `writer.Span` | all | See [BufferReader and BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Your handler, `void (Player sender, Span<byte> message)` | all | A plain delegate field: add your handler with `+=`, because `=` replaces the handlers your other behaviours added. The span is only valid during the call, so copy what you keep |
| `static bool WillMessageBeDropped(int messageSize)` | Whether a message of that size would be dropped now | all | |
| `static float NetworkCloggedPercentage()` | How much of the send burst allowance is in use | all | A fraction from 0 to 1, not a percentage |
| `static int Ping { get; }` | Round trip time to the game server, in milliseconds | all | |
| `static Player GetInstanceOwner()` | Not a real player | all | Placeholder in this build: it never equals any player. Use the lowest network ID pattern on [Networking](../networking.md) |
| `static long GetServerStartTime()` | `0` | all | Placeholder in this build |
| `static long GetServerUptime()` | The current Unix time in milliseconds | all | Because the start time is `0` |

A message longer than 8113 bytes, or one that would push your queue past 262144 bytes, is dropped without an error, and so is everything you send while the client is not connected. `SendType` has `Unreliable`, `UnreliableSequenced` and `Reliable`, and the current game build sends `UnreliableSequenced` the same way as `Unreliable`. With `loopback: true` your own `OnReceiveMessage` also runs right away, with you as the sender, without going through the network.

## WasmUtils

`WasmScripting.WasmUtils` answers questions about the script itself and about objects. None of its members has an access check.

| Member | What you get | Notes |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` or `Avatar`: the content type you built for | Decided when you build, so it costs nothing at run time |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` for your own content, `ExternalContent` for anything else, `None` for a prefab asset | Check it before you change an object you did not create. A destroyed object keeps the value it had, so test `== null` first |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` on the spawner's client, `Other` on everyone else's. World: `Any`. Avatar: `None` in this build | A world gets `Any`, not `Self` as the CCK's comment says. In code shared by worlds and props, test `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

The values are `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4; `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3; and `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` adds `bool IsDestroyed(this object obj)`, which is true once the object no longer exists. It is the same test `obj == null` makes. Adding one of your own `WasmBehaviour` classes with `GameObject.AddComponent<T>()` looks usable but throws in the current game build (see [Not Exposed](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` does work in the game: it stops every script of your world, or of that copy of your prop or avatar, on this client until the content loads again. It exists only in the build's API, so keep the call inside `#if CVR_SCRIPTING_ENVIRONMENT` or Unity's compile fails (see [Limits](../limits.md#what-a-call-that-runs-over-does)).

## World

`CVR.World` is meant to describe the current world. All three members are bound for world scripts only, and none of them is implemented in the current game build: the call throws, and your script receives a `WasmRemoteException` with the message "The method or operation is not implemented." A `catch (NotImplementedException)` never matches; catch `Exception`.

| Member | Meant to return |
| --- | --- |
| `static World GetCurrentWorld()` | The current world |
| `string Name { get; }` | The world's name |
| `string ContentId { get; }` | The world's content ID |

## WorldSettings

`CVR.WorldSettings` hides props or other players for the local player. Both members work in world scripts only; in props and avatars they do nothing. [World Settings](world-settings.md) describes what the player sees.

| Member | What it does |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` removes your own props, hides everyone else's and blocks spawning on this client |
| `static void SetPlayerVisibility(bool visibility)` | `false` hides every other player on this client |

## WorldPermissions

`WasmScripting.WorldPermissions` asks the player for access to user IDs and file storage. Requesting works in world scripts only. [World Permissions](../world-permissions.md) shows the prompt and where the choices are saved.

| Member | Type and default | Meaning |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` returns real IDs |
| `FileStorageApiAllowed` | `bool`, `false` | The `FileStorage` calls work |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` can read files the player put in the world's storage folder. In the current game build it is also needed to create new files, see [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Storage quota in bytes (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Reserved: the current game build has no HTTP API |
| `HttpAllowedDomains` | `string[]`, `null` | Reserved. Every entry must start with `https://`, or `Request` throws |
| `static WorldPermissions CurrentPermissions { get; }` | | What the player granted, updated before `OnWorldPermissionsChanged` runs |
| `static void Request(WorldPermissions permissions)` | | Shows the prompt, at most once per world load and only if the request differs from what the player already chose |

The player's answer arrives in `void OnWorldPermissionsChanged(WorldPermissions permissions)`, which runs on every behaviour of the world, enabled or not. If you don't need the argument, `void OnWorldPermissionsChanged()` works too.

## FileStorage

`WasmScripting.FileStorage` reads and writes files that belong to this world on the player's computer. It works in world scripts only, and every call except `GetTotalCapacity()` throws until the player has granted file storage, with the message `File Storage API is currently not permitted.` [File Storage](../file-storage.md) covers names, quotas and errors.

| Member | What you get or what it does |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | The whole file. Throws if the file does not exist, so check `FileExists` first |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` bytes from `offset`, or an empty file when that range runs past the end |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Replaces the file with `bytes`, or creates it (see below) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Meant to write `bytes` at `offset` into an existing file. In the current game build `offset` 0 overwrites the start of the file and keeps the rest, and any `offset` above 0 appends `bytes` to the end of the whole file instead. Throws when the name has no file yet. To change bytes in the middle, read the file, change them and write it all back with `WriteFile(string, Span<byte>)` (see [File Storage](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Deletes the file |
| `static void RenameFile(string oldFileName, string newFileName)` | Renames it. Does nothing if the old file is missing, throws if the new name exists |
| `static bool FileExists(string fileName)` | Whether the file exists |
| `static string[] GetFiles()` | The names of the world's files |
| `static int GetFileSize(string fileName)` | The file's size on disk. For files your world wrote this includes a small header, so it is larger than the data |
| `static long GetTotalSize()` | Bytes the world's files take on disk |
| `static long GetTotalCapacity()` | The quota the player granted, in bytes |

In the current game build a name that has no file yet is only found when the player has also granted `FileStorageReadRawFiles`. Without it, `WriteFile` to a new name, `RenameFile` to a new name, and `ReadFile`, `GetFileSize` or `DeleteFile` on a missing name throw `ArgumentNullException`, so request `FileStorageReadRawFiles` together with `FileStorageApiAllowed` and check `FileExists` before you read. [File Storage](../file-storage.md) lists every difference.

`CVRFile` has `int Length` and `Bytes`. `Bytes` is a `Span<byte>` in the build and a `byte[]` in Unity, so use it as a span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), which compiles in both.

## CVRInput and the rest

`CVR.CVRInput` reads the local player's movement, look and buttons and lets a world script override them; it has its own page, [CVR Input](cvr-input.md). `CVR.CVRClone` and `CVR.CVRCamera` appear in some editions of the API but cannot be used in this build, see [Not Exposed](not-exposed.md#in-the-module-but-not-callable) and [CVR Cameras](cvr-camera.md).

## Related

[API Reference](index.md) explains the own-content rule and what failed calls do. [Type Reference](/wasm/api/types/) has a page per type with availability badges, and [Permissions](../permissions.md) goes deeper into access checks.
