---
title: API Conventions
description: How the ChilloutVR WASM API is shaped, Get and Set methods on CVR types, properties on Unity types, the namespaces to import, lists that are copies, and which parts of the API have moved.
tags: [wasm, api, conventions]
---

The CVR types in the WASM API use `Get` and `Set` methods, while Unity types keep the properties you know from Unity. This page explains those shapes, which namespaces to import, a few behaviours that surprise people coming from normal Unity code, and the names that have changed in recent CCK releases. The API still changes during closed testing, so check here when a call that used to compile stops compiling.

## Methods on CVR types

Almost everything on the CVR types (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` and the rest) that returns game data is a method, so it is visible in your code that each call asks the game for an answer. Read a value once per frame and keep it in a local variable instead of calling the same getter in a loop.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

It works in world and prop scripts. In an avatar script `GetUsername()` and `root.position` throw (see [Avatar scripts](permissions.md#avatar-scripts)).

A few properties remain. `LocalPlayer.PlayerObject` and `Networking.Ping` are properties that ask the game on every read. `Portal` still has `Spawner`, `RootObject` and `RootTransform` as properties next to its `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` and `IsAnchored()` methods. `World` has `World.GetCurrentWorld()` with the properties `Name` and `ContentId`, but in the current game build all three fail in world scripts: the game throws `NotImplementedException`, which reaches your script as a `WasmRemoteException` with the message `The method or operation is not implemented.`

## Properties on Unity types

Bound Unity types keep their properties and methods: `transform.position`, `rigidbody.mass`, `light.color`, `text.text` on a `TextMeshProUGUI`. Each access is still a call into the game, and setters only work on objects inside your own content (see [What a Script Can Touch](permissions.md#reading-and-changing)). Not every Unity member is bound; check the [Type Reference](/wasm/api/types/) before you rely on one.

Value types such as `Vector3`, `Quaternion`, `Color`, `Matrix4x4` and `Mathf` run entirely inside your module, so math on them costs no call into the game.

## Namespaces to import

Start every script with both `using CVR;` and `using WasmScripting;`, and refer to the API types without a namespace prefix. Some types sit in a different namespace in the Unity editor than in the module, `Networking` and `SendType` for example, so a fully qualified name that works in one place fails to compile in the other.

| Type | What it is for |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` and the same with a `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` and the `OnReceiveMessage` delegate. In the current game build `GetServerStartTime()` returns 0, so `GetServerUptime()` is simply the current Unix time in milliseconds, and `GetInstanceOwner()` returns no real player. See [Networking](networking.md). |
| `BufferWriter`, `BufferReader` | Packing and unpacking network messages. See [BufferReader and BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. World scripts only, after the player allows it. See [File Storage](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` and `CurrentPermissions`. World scripts only. See [World Permissions](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. World scripts only. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)`, and `GetObjectContext()`, which returns the content type you built for without asking the game. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Movement, gravity, jumping, teleporting and velocity of the local player. See [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | The local player's input, and input overrides in worlds. See [CVR Input](api/cvr-input.md). |

`Avatar` exists both as `CVR.Avatar` and as `UnityEngine.Avatar`, so with both namespaces imported a plain `Avatar` does not compile (`CS0104`). Add `using Avatar = CVR.Avatar;` as in the example above.

## Lists and arrays are copies

A bound member that returns a list or an array, such as `Dropdown.options`, `Mesh.vertices` or `Renderer.materials`, hands your script a new copy every time. Changing that copy, as in `dropdown.options.Add(...)` or `mesh.vertices[0] = ...`, changes nothing in the game. Read the value into a variable, change it and assign it back (`renderer.materials = mats;`), or use the type's own method for the change (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). The objects inside such a list are different: an element like a `Dropdown.OptionData` is a live reference, so editing it in place does work.

## Calls that compile but do nothing

`Debug.DrawLine` and `Debug.DrawRay` compile and draw nothing. World-only calls compile in prop and avatar scripts and return defaults there (see [How Scripts Run](architecture.md#what-only-world-scripts-can-call)). Some members are declared in the CCK WASM module but not bound by the game, such as everything on `CVR.CVRClone`; [Not Exposed](api/not-exposed.md) lists them.

## Names that have moved

`BufferReaderWriter` is gone: use `BufferWriter` to write and `BufferReader` to read. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` and the other movement calls moved to `LocalPlayer.CharacterController`. Player data that used to be properties, such as `player.Username`, are now methods such as `player.GetUsername()`.

The username needs no permission. Only `GetUserId()` depends on the world permission `AccessUserIdentity`, and without it returns an all-zero id.

When a call that used to compile fails with an error like `error CS1061: 'Player' does not contain a definition for 'Username'`, look for the method form of the name first (`GetUsername()`), then check the type's page in the [Type Reference](/wasm/api/types/) or paste the script into the [Script Validator](validator.mdx), which lists the members that exist and suggests the closest one.

## Related

[CVR API](api/cvr-bindings.md) lists every CVR call and its rules, [Authoring](authoring.md) the rules for script classes, and [What a Script Can Touch](permissions.md) why a call might throw.
