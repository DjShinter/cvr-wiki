---
title: API Conventions
description: Naming and call-style conventions across the CVR WASM script surface, including known in-flight refactors.
tags: [wasm, api, conventions]
---

TL;DR: **CVR-provided APIs use explicit `Get*()` / `Set*()` methods** (signalling the interop marshalling cost); **UnityEngine and library APIs keep idiomatic property access**. The surface is still shifting, so expect periodic breaking changes during closed testing, and read this page when an API that used to be a property is now a method.

## Author-facing surface as of CCK 4.0.2 Preview.3-Wasm.44

### Methods, not properties, on CVR types

Anything that returns a wrapped host object or crosses the VM boundary is a method:

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

Why methods? Each call marshals across the host-guest boundary. Using methods rather than properties signals that work is being done, and prevents the common pitfall of reading `player.Username` in a tight loop without realising it's a host round-trip.

### Legacy properties that remain

Not every CVR type has been migrated yet. `CVR.Portal` still exposes a few properties:

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` also still exposes `Name` and `ContentId` as properties. These may move to `Get*()` methods in a future preview. In game build public-scripting 2026-11-28 (build 27001621) all three `World` host functions throw `NotImplementedException`.

### UnityEngine / TMPro: unchanged

Properties are idiomatic Unity. These stay:

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.velocity        // property
display.text              // property on TextMeshProUGUI
```

Setters on scope-sensitive Unity properties are scope-gated by the binder (writes typically require `CVRScriptScopeContext.Self`). See [Permissions → Rules of thumb](permissions.md#rules-of-thumb).

## Static types in `WasmScripting`

Helper subsystems are static classes in the `WasmScripting` namespace (the CCK stubs, compiled into `Assembly-CSharp.dll`):

| Type | Members |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()`, `Ping` (property), `GetServerStartTime()`, `GetServerUptime()`, `OnReceiveMessage` delegate. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. No `CanUseFileStorage` / `RequestUseFileStorage` helpers; call `WorldPermissions.Request` directly. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, `CurrentPermissions` static property. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (no host import; answered inside the guest module), `GetScopeContext(UnityEngine.Object)` and `GetOwnerContext()` (both cross to the host). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Binary packing for network messages. See [BufferReader and BufferWriter](api/buffer-reader-writer.md). |

Static types in the `CVR` namespace:

| Type | Members |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Movement, gravity, jumping, teleport and velocity of the local player. Movement calls such as `TeleportTo`, `SetPosition` and `SetVelocity` live here now. See [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. World-only. |
| `CVR.CVRInput` | Input values and overrides. See [CVRInput](api/cvr-input.md). |

## Lists and arrays are copies

A bound property or method that returns a list or an array, such as `Dropdown.options`, `Mesh.vertices` or `Renderer.materials`, hands your script a new copy every time. Changing that copy (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) changes nothing in the game. Read the value into a variable, change it, then assign it back (`renderer.materials = mats;`), or use the type's own method for the change (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Objects inside the list, such as one `Dropdown.OptionData`, are live handles, so editing one of those in place does work.

## Known removed surface

**`Username` is not gated by `AccessUserIdentity`.** Only `GetUserId()` requires that world permission.

**`BufferReaderWriter` is gone.** Use `BufferWriter` to write and `BufferReader` to read.

**`LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` and similar** moved to `LocalPlayer.CharacterController`.

## How to tell if a surface has moved

If a call that used to compile now fails with `error CS1061: 'Player' does not contain a definition for 'Username'`:

1. Check this page for the migrated name (`GetUsername()`).
2. Check the CCK stubs (`CVR.Player`, `WasmScripting.Networking` and the other stub classes in `Assembly-CSharp.dll`). They are the source of truth for what the guest sees.
3. If still unclear, look up the host import in the game's CVR binder classes (`PlayerBindings`, `PropBindings`, ...). Import names follow the guest API: `player.GetUsername()` is `Player_fn_GetUsername_1`.

## Related

[CVR Host Functions](api/cvr-bindings.md) lists the raw binder names (what the WASM module imports). [Authoring](authoring.md) covers the general workflow, and [Permissions](permissions.md) explains why a property read might throw.
