---
title: "Prop Scripting Guide"
description: "What a CVR WASM prop script can and cannot do, who owns a prop and what the other copies do, what happens when the spawner leaves, and recipes for aiming, clicks, raycasts and syncing."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
---

A prop script runs on every client that has the prop loaded and lets its scripts run (by default the spawner and their friends), not only for the player who spawned it. It gets physics queries, `Camera.main`, the player's view point, `CVRInput` and `Networking`, and it may change objects inside its own prop. What trips most people up is input: `UnityEngine.Input` reads return `0` or `false` without an error, and the game never sends `OnMouse*` events to scripts. The pattern that works is to aim from `Camera.main` with a `GetViewPoint()` fallback, read clicks from `CVRInput.InteractRight` (left mouse button on desktop) and `CVRInput.GripRight` (right mouse button), and only handle input on the spawner's copy.

Everything on this page was checked against the current game build (public-scripting 2026-12-31, build 27800895) and CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86). Avatar scripts get the same set of calls as props, but the current game build gives them no owner, so in an avatar almost every Unity call throws (only `Debug.Log*`, `Object.ToString` and `Object.GetHashCode` work), and only the CVR getters, `Networking` and `WasmUtils.GetOwnerContext` run (see [Permissions](/wasm/permissions/)).

## Who owns a prop

`WasmUtils.GetOwnerContext()` tells each copy where it runs.

| Copy | `GetOwnerContext()` | What it may do |
| --- | --- | --- |
| The spawner's client | `CVRScriptOwnerContext.Self` | Everything below, plus calls that only the owner may make, such as `Prop.Destroy()`. |
| Every other client | `CVRScriptOwnerContext.Other` | The same reads and writes on its own copy of the prop. Owner-only calls throw `requires Self owner context, this script runs as Other`. |

Every copy runs `Start`, `Update` and the rest, and every copy can move or toggle the objects inside its own copy of the prop. Those changes stay on that client unless the game's own prop sync carries them or you send them with `Networking`. So read input, change shared state and send authoritative messages only on the spawner's copy, and let the other copies follow what it sends. `Prop.GetCurrentProp().GetSpawner()` returns the spawner as a `Player`, which is what the other copies compare a message's sender with.

The owner is fixed when a copy loads and never changes while it runs. That matters when the spawner leaves.

## When the spawner leaves

The game removes a player's props when the server tells it to. If a prop is still there after its spawner has left, its remaining copies keep running as `Other`: no copy becomes the owner, owner-gated code stops on every client, and `GetSpawner()` returns a player that compares equal to `null`. The copies still get `OnPlayerLeft` with the spawner, so this is the place to freeze the prop or hide controls that no longer do anything:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## What works in a prop

Reads are getters and read-only methods; they work on any object in the scene except prefab assets. Writes are setters and changing methods; they only work on objects inside your own prop, and on anything else they throw. A call listed as world only compiles and loads in a prop but does nothing: it returns `0`, `false`, an empty value, or an object that is not `null` but fails the first time you use it, without an exception or a log line. For every member with its own badge, see the per-type pages under [Type Reference](/wasm/api/types/).

| Type | Works in a prop | World only (does nothing in a prop) | Not available |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Every query: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` needs both colliders in your prop. Reading `gravity` and the other settings | Setting `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (missing from the CCK module, so the build fails to compile) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Each one is a separate call into the game | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, every getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` and the other conversions. Setters only on a camera inside your prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, command buffers | `CVR.CVRCamera` (see [CVR Cameras](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Reads on any scene object (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Writes inside your prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructors | Value and helper objects: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, plus `new PhysicMaterial(...)` and one texture constructor, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (pass `false` for `createUninitialized`, because the game refuses uninitialized textures) | `new Material(...)`, `new Mesh()`, every other `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. These return an object that is not `null` but is not a real object either | |
| `UnityEngine.Rigidbody` | Reads on any body in the scene, including `velocity`, `drag` and `angularDrag`, which the game maps to the Unity 6 `linearVelocity`, `linearDamping` and `angularDamping`. Writes and `AddForce` on bodies inside your prop | | `linearVelocity`, `linearDamping` and the other Unity 6 names (missing from the CCK module, so the build fails to compile) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` on any animator in the scene. `SetFloat`, `SetBool`, `SetTrigger` on animators inside your prop | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, every getter, and setters such as `volume`, `pitch`, `spatialBlend` and `spread` on sources inside your prop | Setting `priority` and `spatialize`. Reading both works | `SetSpatializerFloat` (returns `false` everywhere) |
| `UnityEngine.Input` | | Every member. Returns `0`, `false` or an empty string | |
| `CVR.CVRInput` | Every read: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. See the caveats on [CVR Input](/wasm/api/cvr-input/) | `Set*` methods change only your own copy | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` and `SetOriginRotation` throw `NotImplementedException` |
| `CVR.AvatarPoint` | All ten getters (see [CVR API](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` only on the spawner's client | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity events | `Start`, `Update`, `FixedUpdate`, triggers, collisions, `OnInputReady`, player and prop events | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` and the other `OnMouse*` events are never sent (see [Events](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Every member (see [World Permissions](world-permissions.md#props-and-avatars)) | |

The ray overloads work too. `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` and the origin plus direction forms both exist, and every query that takes `QueryTriggerInteraction` in Unity accepts it here and passes it on unchanged.

`Player.GetUserId()` is not in the table because it answers according to the world: it returns real user IDs only once the world you are in has been allowed them, and the all-zero ID otherwise.

## Aim from the player's view

`Camera.main` works in props and returns the game's main camera, which is the local player's view. The game aims its own desktop pointer with it, and on desktop its forward vector goes through the crosshair. The camera is not inside your prop, so you may read `transform.position` and `transform.forward`, but setting anything on it throws.

The fallback is `LocalPlayer.PlayerObject.GetViewPoint()`, a point on the avatar's head bone at the avatar's view position, so its forward vector turns with the head bone. Without a humanoid avatar the view point falls back to a spot 1.6 m above the player's root, facing the root's forward with no pitch at all. When the aim has to match the crosshair, use `Camera.main`.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Read clicks on desktop and in VR

On desktop the game's default bindings map the left mouse button to Interact and the right mouse button to Grab. Those feed `CVRInput.InteractRight` and `CVRInput.GripRight`, along with the `CVRButton.InteractRight` and `CVRButton.GripRight` bits. In VR the same fields come from the right controller's trigger and grip. Every script, props included, gets fresh `CVRInput` values once per input frame.

Detect presses yourself by comparing the current frame with the last one. In the current CCK module `WasPressedThisFrame` and `WasReleasedThisFrame` both return true on any change, so they cannot tell a press from a release (see [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)):

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` has no flag for "a menu is open" or "the user is typing". If you need to ignore clicks meant for a menu, put a `CVRParameterStream` inside the prop that writes `IsAnyMenuOpen`, `ChatBoxIsTyping` and `GrippedObjectRight` into an animator, and read them from the script with `Animator.GetFloat`. The same stream can also write `TriggerRightValue` and `GripRightValue`, which come from the same input as `CVRInput.InteractRight` and `CVRInput.GripRight`. The game does not clear these inputs while a menu is open, so a click on a menu also arrives in `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` does nothing in a prop and always returns `false`.

## Raycasting from a prop

This puts the pieces together. Only the spawner's copy handles input, the aim comes from the view, and every hit is checked before the script walks the hierarchy.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Write `UnityEngine.Object` in full, as above: the CCK's build adds `using System;` and a few other namespaces to every script, so a bare `Object` is ambiguous and the build fails.

The scope check is there for the edge cases. In the current game build every live object in the scene, players and the game's own objects included, reports `ExternalContent`, so reading its transform is allowed. A prefab asset reports `None` and every read on it throws. A collider destroyed after you got the hit still reports its old scope from `GetScopeContext`, and the next call on it throws (the log names a `NullReferenceException`). `o == null` is true for a destroyed object, which is why `Readable` checks that first. The check costs one call and stops a pick that lands on something unexpected from throwing in the middle of your input code. Writes still need `Self`, so check that bit before you move or toggle what you hit.

Some prop authors report access errors when touching the transform of a player or a game object hit by a raycast. The current game build does not produce that error for reads, so if you see one, check whether the call was a write. An object destroyed since the hit gives a `NullReferenceException` instead.

## Syncing state and late joiners

The game's own prop sync is separate from script networking and costs your script nothing. Before you rely on it to carry movement your script makes, check it with two clients; if other players must see where the prop is, you can also send the position yourself with `Networking`.

Anything else your script decides (a selection, a score, an order) stays on one client until you send it with `Networking.SendMessage`. Each spawned prop has its own budget of 8 KB/s sustained, 32 KB burst and a 256 KB queue, and its messages only reach the copies of that one spawned prop. Nothing is replayed: a client that loads the prop later receives nothing that was sent before, so have the late copy ask the spawner for the current state in `Start`, and on the spawner's copy accept requests and answer the sender. [Networking](networking.md#late-joiners) has a complete prop example, and the [Dice Roller](/wasm/examples/prop/dice-roller/) does the same in a larger script.

## Why a call silently does nothing

Work through the likely causes in order:

1. The call is world only, so it does nothing in a prop (`Input`, the `Physics.gravity` setter, the `AudioSource.priority` and `spatialize` setters, `Instantiate`, `new Material(...)`, `FileStorage`), or the game does not offer it at all (`AudioSource.SetSpatializerFloat`).
2. The event is never sent (`OnMouse*`).
3. The setter targets an object outside your prop. That throws rather than doing nothing, so look in `Player.log`.
4. The message was dropped by the network limits (`Networking.WillMessageBeDropped` tells you in advance).
5. The code runs on a copy where your owner check returns early, or the spawner has left and no copy is the owner any more.

For build-time causes, see [Troubleshooting](/wasm/troubleshooting/).

## Cost per frame

A prop script gets 2 to 50 ms per call from a 500 ms allowance that refills at 50 ms per second (see [Limits](/wasm/limits/)). Every Unity member you touch is a call into the game, each `RaycastHit` getter included, so read `hit.point` once into a local. `Physics.OverlapSphere`, `OverlapBox` and `OverlapCapsule` allocate a new array on every call and have no NonAlloc variant here, so run them on a timer rather than every frame when you can. If you need many hits per frame, `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` and `CapsuleCastNonAlloc` work.

Cache `Camera.main`, `LocalPlayer.PlayerObject` and the view point, but refresh them every second or two, because the main camera may change when the player switches between desktop and VR. [Performance](/wasm/performance/) has more.

## Testing a prop script

CCK test mode in the editor runs every script as its owner: `GetOwnerContext()` is always `Self` there, so the code for the other copies never runs. Test those parts in the game with the uploaded prop and a second client on another account in the same instance. That account has to be your friend, or its Scripts filter for props has to be set to Show, because with the default filter a stranger's client has no copy of your prop's script.

1. Spawn the prop on the first client and check that the second client's copy follows the spawner.
2. Spawn the prop before the second client joins, and check that the late copy asks for the state and gets it.
3. If your prop handles its spawner leaving, leave with the spawner while the second client still has the prop.

Log `WasmUtils.GetOwnerContext()` in `Start` with a tag, so each client's `Player.log` shows which copy it was.

## Related

[Prop Context Examples](/wasm/examples/prop/) has dos and don'ts with examples, [Bindings Surface](/wasm/api/bindings-surface/) lets you search every member, [Networking](networking.md) covers messages between the copies, and [AI-Assisted Authoring](/wasm/ai-assisted-authoring/) has a briefing for code assistants.
