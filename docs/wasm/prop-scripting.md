---
title: "Prop Scripting Guide"
description: "What a CVR WASM prop script can and cannot call, with recipes for aiming from the player's view, reading clicks, raycasting, owner-only logic and syncing."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
---

Prop scripts link against the prop linker, which gives them physics queries, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` and `Networking`. What trips most people up is input: `UnityEngine.Input` reads return `0` or `false` without an error, and the game never sends the `OnMouse*` events to scripts. The working pattern is to aim from `Camera.main` with a `GetViewPoint()` fallback, read clicks from `CVRInput.InteractRight` (left mouse button on desktop) and `CVRInput.GripRight` (right mouse button), and only handle input when `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Everything on this page was checked against the current game build (public-scripting 2026-12-20, build 27542724) and CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86). Avatar scripts link against the same prop linker, so the world-only column applies to them too. Almost nothing in the "works" column runs in an avatar, though, because the current game build gives avatar scripts no owner context and every member with an access check throws there. That covers every Unity member except `Debug.Log*`, `Object.ToString` and `Object.GetHashCode`. In avatars, only the unchecked CVR getters, `Networking` and `WasmUtils.GetOwnerContext` run (see the avatar owner caveat on [Permissions](/wasm/permissions/)).

## What "does nothing" means

`WasmScripting.BindingManager.BindProp` registers the prop surface. Before the module starts, `WasmScripting.WasmVM` fills every import the prop linker does not define with an empty stub that returns a zeroed result: `0`, `false`, a zero vector, an empty string, or the raw handle `0` for a call that returns an object. The guest treats only handle `-1` as `null`, so an object returned by a stub is not `null` and fails the first time you use it. The stub itself raises no exception and logs nothing, which is why a world-only call in a prop looks like a call where nothing happened.

A member that is bound but rejected by its access check behaves differently. It throws `WasmAccessDeniedException` inside your script and the host logs the error to `Player.log` (see [Errors and Debugging](/wasm/errors-and-debugging/)).

## Capability matrix for props

In the table, reads are getters and read-only methods, which accept any object in the scene except prefab assets (scope `Self` or `ExternalContent`). Writes are setters and mutating methods, which only accept objects inside your own prop (scope `Self`). For every member with its own badge, see the per-type pages under [Type Reference](/wasm/api/types/).

| Type | Works in a prop | World-only (stubbed in a prop) | Not bound anywhere |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Every query: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` needs both colliders in your prop. Reading `gravity` and the other settings | Setting `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (missing from the CCK module, so the build fails to compile) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Each is a host call | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, every getter, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` and the other conversions. Setters only on a camera inside your prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, command buffers | `CVR.CVRCamera` (see [CVR Cameras](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Reads on any scene object (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Writes inside your prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructors | Value and helper objects: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, plus `new PhysicMaterial(...)` and the eight-argument `new Texture2D(...)` overload through the game's Unity 2022 compatibility imports | `new Material(...)`, `new Mesh()`, every other `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. A stubbed constructor returns an object with handle `0` that is not null but is not a real object | |
| `UnityEngine.Rigidbody` | Reads on any body in the scene, including `velocity`, `drag` and `angularDrag`, which the game passes to the Unity 6 `linearVelocity`, `linearDamping` and `angularDamping`. Writes and `AddForce` on bodies inside your prop | | `linearVelocity`, `linearDamping` and the other Unity 6 names (missing from the CCK module, so the build fails to compile) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` on any animator in the scene. `SetFloat`, `SetBool`, `SetTrigger` on animators inside your prop | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, every getter, and setters such as `volume`, `pitch`, `spatialBlend` and `spread` on sources inside your prop | Setting `priority` and `spatialize`. Reading both works | `SetSpatializerFloat` (the game no longer binds it, so it returns `false` everywhere) |
| `UnityEngine.Input` | | Every member. Returns `0`, `false` or an empty string | |
| `CVR.CVRInput` | Every read: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. See the caveats on [CVR Input](/wasm/api/cvr-input/) | `Set*` methods change only your own copy | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` and `SetOriginRotation` are bound but throw `NotImplementedException` |
| `CVR.AvatarPoint` | All ten getters (see [CVR Host Functions](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` only on the spawner's client | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity events | `Start`, `Update`, `FixedUpdate`, triggers, collisions, `OnInputReady`, player and prop events | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` and the other `OnMouse*` events are never sent (see [Events](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Every member | |

The ray overloads work too. `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` and the origin plus direction forms both exist, and `Ray` and `RaycastHit` are plain structs copied through linear memory. Every query that takes `QueryTriggerInteraction` in Unity accepts it here and passes it through unchanged.

## Aim from the player's view

`Camera.main` is bound for props and returns the game's main camera, which is the local player's view. The game aims its own desktop pointer with `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`), and on desktop the camera's forward vector goes through the crosshair. Because the camera is not inside your prop its scope is `ExternalContent`, so you may read `transform.position` and `transform.forward` but setting anything on it throws.

The fallback is `LocalPlayer.PlayerObject.GetViewPoint()`, a transform parented to the avatar's head bone at the avatar's view position, so its forward vector turns with the head bone. Whether the head bone pitch matches the desktop camera pitch exactly depends on the avatar and IK, and is unconfirmed. Without a humanoid avatar the view point falls back to a spot 1.6 m above the player's root, facing the root's forward with no pitch at all. When the aim has to match the crosshair, use `Camera.main`.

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

On desktop the game's default bindings map the left mouse button to Interact and the right mouse button to Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, with the actions from `DesktopControls`). Those feed `CVRInput.InteractRight` and `CVRInput.GripRight`, along with the `CVRButton.InteractRight` and `CVRButton.GripRight` bits. In VR the same fields come from the right controller's trigger and grip. `CVRInput` is written into every VM, props included, once per input frame.

Detect presses yourself by comparing the current frame with the last one. In the current CCK module `WasPressedThisFrame` and `WasReleasedThisFrame` both return true on any change, so they cannot tell a press from a release (see [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)):

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` has no flag for "a menu is open" or "the user is typing". If you need to ignore clicks meant for a menu, put a `CVRParameterStream` inside the prop that writes `IsAnyMenuOpen`, `ChatBoxIsTyping` and `GrippedObjectRight` into an animator, and read them from the script with `Animator.GetFloat`. The same stream can also write `TriggerRightValue` and `GripRightValue`, which the game reads from the same input manager fields as `CVRInput.InteractRight` and `CVRInput.GripRight`. Whether the game already zeroes these inputs while a menu has focus is unconfirmed.

`UnityEngine.Input.GetMouseButton` does nothing in a prop. The prop linker binds no `Input` members, so it always returns `false`.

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

The scope check is there for the edge cases. In the current game build every live scene object, including players and the game's own objects tagged `ABI_INTERNAL_OBJECT`, gets scope `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), so reading its transform is allowed. A handle with scope `None` (a prefab asset) is rejected by every read. A collider destroyed after you got the hit makes the next call on it throw `WasmInvalidHandleException`, and `GetScopeContext` returns `None` for it. The check costs one host call and stops a pick that lands on something unexpected from throwing in the middle of your input code. Writes still need scope `Self`, so check that bit before you move or toggle what you hit.

The game's scope enum also declares `GameInternal` (value 4), but no code path in the current game build assigns it, and the CCK module's copy of the enum does not name it. Some prop authors report access errors when touching the transform of a player or a game object hit by a raycast. The current game build does not produce that error for reads, so if you see one, check whether the call was a write or whether the object had already been destroyed.

## Owner-only logic

A prop script runs on every client that has the prop loaded. `WasmUtils.GetOwnerContext()` returns `CVRScriptOwnerContext.Self` on the spawner's client and `Other` everywhere else, so read input, move the prop and send authoritative messages only when it is `Self`. `Prop.Destroy()` is rejected on `Other` clients anyway. [Permissions](/wasm/permissions/) has the full set of checks.

## Syncing state and late joiners

The game's own prop sync is separate from script networking and costs your script nothing. Whether it picks up a root that only your script moves is unconfirmed in code. Authors report that it does when the prop also runs a `CVRParameterStream` on the spawner, so test it in an instance before you rely on it.

Anything else your script decides (a selection, a score, an order) stays local until you send it with `Networking.SendMessage`. Each prop VM has its own budget of 8 KB/s sustained, 32 KB burst and a 256 KB queue. The host keeps no history, so a client that loads the prop later receives nothing that was sent before; have the late copy ask the spawner for the current state in `Start`, as the [Dice Roller](/wasm/examples/prop/dice-roller/) example does. The details and the silent drop rules are on [Networking](/wasm/networking/#props).

## Why a call silently does nothing

Work through the likely causes in order:

1. The call is world-only, so the prop linker stubs it (`Input`, `Physics.gravity` setter, `AudioSource.priority` and `spatialize` setters, `Instantiate`, `new Material(...)`, `FileStorage`), or the game no longer binds it at all (`AudioSource.SetSpatializerFloat`).
2. The event is never sent (`OnMouse*`).
3. The setter targets an object outside your prop. That throws rather than doing nothing, so look in `Player.log`.
4. The message was dropped by the network budget (`Networking.WillMessageBeDropped` tells you in advance).
5. The code runs on a viewer's copy, where your owner gate returns early.

For build-time causes, see [Troubleshooting](/wasm/troubleshooting/).

## Cost per frame

A prop VM gets 2 to 50 ms per call from a 500 ms bucket that refills at 50 ms per second (see [Limits](/wasm/limits/)). Every Unity member is a host call, each `RaycastHit` getter included, so read `hit.point` once into a local. `Physics.OverlapSphere`, `OverlapBox` and `OverlapCapsule` allocate a new array on every call and there is no NonAlloc variant for overlaps, so run them on a timer rather than every frame when you can. If you need many hits per frame, `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` and `CapsuleCastNonAlloc` are bound.

Cache `Camera.main`, `LocalPlayer.PlayerObject` and the view point, but refresh them every second or two, because the main camera may change when the player switches between desktop and VR. [Performance](/wasm/performance/) has the full cost model.

## Related

[Prop Context Examples](/wasm/examples/prop/) has dos and don'ts with examples, [Bindings Surface](/wasm/api/bindings-surface/) lets you search every member, and [AI-Assisted Authoring](/wasm/ai-assisted-authoring/) has a briefing for code assistants.
