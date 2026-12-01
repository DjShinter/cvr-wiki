---
title: "Prop Scripting Guide"
description: "What a WASM prop script can call, member by member, and short recipes for aiming from the player's view, reading clicks, raycasting safely, owner-only logic, syncing and cost."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
---

TL;DR: Prop scripts link against the prop linker. Physics queries, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` and `Networking` all work in a prop. `UnityEngine.Input` and the `OnMouse*` events do not: `Input` reads return `0` or `false` without an error, and the game never sends mouse events to scripts. Aim from `Camera.main` with a `GetViewPoint()` fallback, read clicks from `CVRInput.InteractRight` (left mouse button on desktop) and `CVRInput.GripRight` (right mouse button), and gate input handling on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Everything on this page was checked against the current game build (public-scripting 2026-11-28 (build 27001621)) and CCK 4.0.2 Preview.3-Wasm.44 (WASM module 0.0.86). Avatar scripts link against the same prop linker, so the world-only column applies to them too, but almost nothing in the "works" column runs in an avatar: the current game build gives avatar scripts no owner context, so every member with an access check throws there. That includes every Unity member except `Debug.Log*`, `Object.ToString` and `Object.GetHashCode`. Only the unchecked CVR getters, `Networking` and `WasmUtils.GetOwnerContext` run in avatars; see the avatar owner caveat on [Permissions](/wasm/permissions/).

## What "does nothing" means

`WasmScripting.BindingManager.BindProp` registers the prop surface. Any import the prop linker does not define is filled in by `WasmScripting.WasmVM` with an empty stub before the module starts. A stub returns a zeroed result: `0`, `false`, a zero vector, an empty string, or for an object-returning call the raw handle `0`. The guest treats only handle `-1` as `null`, so an object returned by a stub is not `null` and fails on first use. No exception is raised by the stub itself and nothing is logged, so a world-only call in a prop looks like a call that always returns "nothing happened".

A member that is bound but rejected by its access check is different: it throws `WasmAccessDeniedException` inside your script and the host logs the error to `Player.log`. See [Errors and Debugging](/wasm/errors-and-debugging/).

## Capability matrix for props

"Reads" means getters and read-only methods, which accept any object in the scene except prefab assets (scope `Self` or `ExternalContent`). "Writes" means setters and mutating methods, which only accept objects inside your own prop (scope `Self`). The per-type pages under [Type Reference](/wasm/api/types/) have every member with its own badge.

| Type | Works in a prop | World-only (stubbed in a prop) | Not bound anywhere |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Every query: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` needs both colliders in your prop. Reading `gravity` and the other settings | Setting `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (missing from the CCK module, so the build fails to compile) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Each is a host call | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, every getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` and the other conversions. Setters only on a camera inside your prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, command buffers | `CVR.CVRCamera` (see [CVR Cameras](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Reads on any scene object (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Writes inside your prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructors | Value and helper objects: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new PhysicMaterial(...)`, `new NavMeshPath()`. One `Texture2D` overload: the eight argument form ending in `mipmapLimitGroupName` | `new Material(...)`, `new Mesh()`, every other `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. A stubbed constructor returns an object with handle `0` that is not null but is not a real object | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` on any animator in the scene. `SetFloat`, `SetBool`, `SetTrigger` on animators inside your prop | | |
| `UnityEngine.Input` | | Every member. Returns `0`, `false` or an empty string | |
| `CVR.CVRInput` | Every read: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. See the caveats on [CVR Input](/wasm/api/cvr-input/) | `Set*` methods change only your own copy | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` and `SetOriginRotation` are bound but throw `NotImplementedException` |
| `CVR.AvatarPoint` | All ten getters (see [CVR Host Functions](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` only on the spawner's client | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity events | `Start`, `Update`, `FixedUpdate`, triggers, collisions, `OnInputReady`, player and prop events | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` and the other `OnMouse*` events are never sent (see [Events](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Every member | |

Ray overloads work: `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` and the origin plus direction forms both exist, and `Ray` and `RaycastHit` are plain structs copied through linear memory. `QueryTriggerInteraction` is accepted by every query that takes it in Unity, and is passed through unchanged.

## Aim from the player's view

`Camera.main` is bound for props and returns the game's main camera, which is the local player's view: the game itself aims its own desktop pointer with `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`). On desktop its forward vector goes through the crosshair. The camera is not inside your prop, so its scope is `ExternalContent`: you may read `transform.position` and `transform.forward`, but setting anything on it throws.

`LocalPlayer.PlayerObject.GetViewPoint()` is the fallback. The view point is a transform parented to the avatar's head bone at the avatar's view position, so its forward vector turns with the head bone. Whether the head bone pitch matches the desktop camera pitch exactly depends on the avatar and IK, and is unconfirmed. Without a humanoid avatar it falls back to a point 1.6 m above the player's root facing the root's forward, with no pitch at all. Use `Camera.main` when the aim must match the crosshair.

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

On desktop the game's default bindings map the left mouse button to Interact and the right mouse button to Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, actions from `DesktopControls`). Those feed `CVRInput.InteractRight` and `CVRInput.GripRight`, and the `CVRButton.InteractRight` and `CVRButton.GripRight` bits. In VR the same fields come from the right controller's trigger and grip. `CVRInput` is written into every VM, props included, once per input frame.

Detect a press yourself from the current and last frame, because `WasPressedThisFrame` and `WasReleasedThisFrame` both return true on any change in the current CCK module (see [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)):

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` has no flag for "a menu is open" or "the user is typing". If you need to ignore clicks meant for a menu, a `CVRParameterStream` inside the prop can write `IsAnyMenuOpen`, `ChatBoxIsTyping` and `GrippedObjectRight` into an animator that the script reads with `Animator.GetFloat`. The same stream can write `TriggerRightValue` and `GripRightValue`, which the game reads from the same input manager fields as `CVRInput.InteractRight` and `CVRInput.GripRight`. Whether the game already zeroes these inputs while a menu has focus is unconfirmed.

`UnityEngine.Input.GetMouseButton` does nothing in a prop: the prop linker binds no `Input` members, so it always returns `false`.

## Raycasting from a prop

Put the pieces together like this. Only the spawner's copy handles input, the aim comes from the view, and every hit is checked before the script walks the hierarchy.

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Why the scope check: in the current game build every live scene object, including players and the game's own objects tagged `ABI_INTERNAL_OBJECT`, is given scope `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), so reading its transform is allowed. A handle with scope `None` (a prefab asset) is rejected by every read. A collider that was destroyed after you got the hit makes the next call on it throw `WasmInvalidHandleException`, and `GetScopeContext` returns `None` for it. The check costs one host call and keeps a pick that lands on something unexpected from throwing in the middle of your input code. Writes still need scope `Self`, so check that bit before you move or toggle what you hit.

The game's scope enum also declares `GameInternal` (value 4), but no code path in the current game build assigns it, and the CCK module's copy of the enum does not name it. Some prop authors report access errors when touching the transform of a player or a game object hit by a raycast. The current game build does not produce that error for reads, so if you see one, check whether the call was a write, or whether the object had been destroyed.

## Owner-only logic

A prop script runs on every client that has the prop loaded. `WasmUtils.GetOwnerContext()` returns `CVRScriptOwnerContext.Self` on the spawner's client and `Other` everywhere else. Read input, move the prop and send authoritative messages only when it is `Self`. `Prop.Destroy()` is rejected on `Other` clients. See [Permissions](/wasm/permissions/).

## Syncing state and late joiners

The game's own prop sync is separate from script networking and costs your script nothing. Whether a root that only your script moves is picked up by it is unconfirmed in code: authors report that it is when the prop also runs a `CVRParameterStream` on the spawner, so test it in an instance before relying on it. Anything else your script decides (a selection, a score, an order) is local until you send it with `Networking.SendMessage`. Each prop VM has its own budget of 8 KB/s sustained, 32 KB burst and a 256 KB queue, and the host keeps no history, so a client that loads the prop later receives nothing that was sent before. Have a late copy ask the spawner for the current state in `Start`, as the [Dice Roller](/wasm/examples/prop/dice-roller/) example does. Details and the silent drop rules are on [Networking](/wasm/networking/#props).

## Why a call silently does nothing

Check these in order. The call is world-only, so the prop linker stubs it (`Input`, `Physics.gravity` setter, `Instantiate`, `new Material(...)`, `FileStorage`). The event is never sent (`OnMouse*`). The setter targets an object outside your prop, which throws rather than doing nothing, so look in `Player.log`. The message was dropped by the network budget (`Networking.WillMessageBeDropped` tells you in advance). The code runs on a viewer's copy, where your owner gate returns early. [Troubleshooting](/wasm/troubleshooting/) covers build-time causes.

## Cost per frame

A prop VM gets 2 to 50 ms per call from a 500 ms bucket that refills at 50 ms per second (see [Limits](/wasm/limits/)). Every Unity member is a host call, including each `RaycastHit` getter, so read `hit.point` once into a local. `Physics.OverlapSphere`, `OverlapBox` and `OverlapCapsule` allocate a new array each call and there is no NonAlloc variant for overlaps, so run them on a timer rather than every frame when you can. `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` and `CapsuleCastNonAlloc` are bound if you need many hits per frame. Cache `Camera.main`, `LocalPlayer.PlayerObject` and the view point, and refresh them every second or two, because the main camera may change when the player switches between desktop and VR. [Performance](/wasm/performance/) has the full cost model.

## Related

[Prop Context Examples](/wasm/examples/prop/) lists dos and don'ts, [Bindings Surface](/wasm/api/bindings-surface/) searches every member, and [AI-Assisted Authoring](/wasm/ai-assisted-authoring/) has a briefing for code assistants.
