---
title: API Conventions
description: Why CVR types use Get and Set methods while Unity types keep properties, and which parts of the WASM API have moved.
tags: [wasm, api, conventions]
---

The APIs CVR provides use explicit `Get*()` and `Set*()` methods, as a hint that every call pays an interop marshalling cost, while UnityEngine and library APIs keep their usual property access. The surface still shifts during closed testing and breaking changes come along every so often. If an API you used as a property is suddenly a method, this page is where to check.

## Author-facing surface as of CCK 4.0.2 Preview.3-Wasm.44

### Methods, not properties, on CVR types

Anything that returns a wrapped host object or crosses the VM boundary is a method.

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

The reason is that each call marshals across the host-guest boundary. A method call looks like work in a way a property read does not, which keeps people from reading `player.Username` in a tight loop without realising every read is a host round-trip.

### Legacy properties that remain

Not every CVR type has been migrated yet, and `CVR.Portal` still exposes a few properties.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` also still has `Name` and `ContentId` as properties, and they may become `Get*()` methods in a future preview. In game build public-scripting 2026-11-28 (build 27001621) all three `World` host functions throw `NotImplementedException` anyway.

### UnityEngine / TMPro: unchanged

Unity code uses properties, and the bindings keep them as they are.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

The binder gates setters on scope-sensitive Unity properties, and a write usually needs `CVRScriptScopeContext.Self`. The [rules of thumb in Permissions](permissions.md#rules-of-thumb) explain the details.

## Static types in `WasmScripting`

The helper subsystems are static classes in the `WasmScripting` namespace. They are CCK stubs and compile into `Assembly-CSharp.dll`.

| Type | Members |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (a placeholder that returns no real player in the current game build, see [Networking](networking.md#authority-patterns)), `Ping` (property), `GetServerStartTime()`, `GetServerUptime()`, `OnReceiveMessage` delegate. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. No `CanUseFileStorage` / `RequestUseFileStorage` helpers; call `WorldPermissions.Request` directly. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, `CurrentPermissions` static property. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (no host import; answered inside the guest module), `GetScopeContext(UnityEngine.Object)` and `GetOwnerContext()` (both cross to the host). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Binary packing for network messages. See [BufferReader and BufferWriter](api/buffer-reader-writer.md). |

The `CVR` namespace has its own static types.

| Type | Members |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Movement, gravity, jumping, teleport and velocity of the local player. Movement calls such as `TeleportTo`, `SetPosition` and `SetVelocity` live here now. See [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. World-only. |
| `CVR.CVRInput` | Input values and overrides. See [CVRInput](api/cvr-input.md). |

## Lists and arrays are copies

A bound property or method that returns a list or an array, such as `Dropdown.options`, `Mesh.vertices` or `Renderer.materials`, hands your script a new copy every time. Changing that copy (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) changes nothing in the game, and this catches a lot of people coming from normal Unity code. Read the value into a variable, change it and assign it back (`renderer.materials = mats;`), or use the type's own method for the change (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). The objects inside the list are a different story: one `Dropdown.OptionData` is a live handle, so editing it in place does work.

## Known removed surface

`BufferReaderWriter` is gone. Use `BufferWriter` to write and `BufferReader` to read. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` and the similar movement calls moved to `LocalPlayer.CharacterController`.

The username is not gated by `AccessUserIdentity`. Only `GetUserId()` needs that world permission.

## How to tell if a surface has moved

When a call that used to compile now fails with `error CS1061: 'Player' does not contain a definition for 'Username'`, work through these in order.

1. Check this page for the migrated name (`GetUsername()`).
2. Check the CCK stubs (`CVR.Player`, `WasmScripting.Networking` and the other stub classes in `Assembly-CSharp.dll`), which are the source of truth for what the guest sees.
3. If it is still unclear, look up the host import in the game's CVR binder classes (`PlayerBindings`, `PropBindings`, ...). Import names follow the guest API, so `player.GetUsername()` is `Player_fn_GetUsername_1`.

## Related

[CVR Host Functions](api/cvr-bindings.md) lists the raw binder names that the WASM module imports, [Authoring](authoring.md) walks through the general workflow, and [Permissions](permissions.md) explains why a property read might throw.
