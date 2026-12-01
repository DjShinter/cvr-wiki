---
title: Permissions and Access Control
description: How CVR limits what a WASM script can reach, through the world or prop linker, owner context, scope context and per-binding access checks.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
---

TL;DR: Access is controlled in two layers. The content type picks the linker, so world-only APIs simply do not exist for props and avatars. Inside each binding, `WasmAccessManager.CheckAccess` then compares the script's owner context and the target object's scope against masks hard-coded in that binding, and throws `WasmAccessDeniedException` on a mismatch.

## Layer 1: the linker

Since CCK 4.0.2 Preview.3 there is no runtime object-context check. Worlds are instantiated against the world linker, props and avatars against the prop linker (see [Architecture](architecture.md#two-linkers-world-and-prop)). A world-only function such as `Object.Instantiate`, `FileStorage.WriteFile` or `RenderSettings.fog = ...` is not defined in the prop linker at all. Its import is filled with an empty stub at load, so the call returns a default value without an exception.

| Content | Linker | Gets world-only APIs |
| --- | --- | --- |
| World | World linker | Yes |
| Prop | Prop linker | No |
| Avatar | Prop linker | No |

You can branch at compile time with the `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` and `CVR_SCRIPTING_CONTEXT_AVATAR` defines (see [Authoring](authoring.md#compile-defines)).

## Layer 2: the script context

`CVRScriptContext` classifies the VM from the root's `ICleanableContent` component:

| Root component | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` spawned by the local player | `Prop` | `Self` |
| `CVRSpawnable` spawned by someone else | `Prop` | `Other` |
| anything else, including `CVRAvatar` | `None` | `None` |

The enums (`CVRScriptObjectContext` and siblings; CCK copies in `WasmScripting.CVRScriptObjectContext`):

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` is no longer a value of `CVRScriptObjectContext`. The object context is still used to pick the compute budget (see [Limits](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
Because an avatar root resolves to owner `None`, every binding that calls `CheckAccess` fails for avatar scripts in game build public-scripting 2026-11-28 (build 27001621): no owner mask matches `None`, not even `Any`. Avatar scripts can still call bindings that skip the check (most CVR getters such as `Player.GetAllPlayers`, `Avatar.GetWearer`, the networking calls), but generated Unity bindings, including plain getters like `Transform.position`, throw `WasmAccessDeniedException`. In the CCK editor test mode the context is always `Self` / `Any`, so this does not show up until you test in the client.
:::

## Scope of a target object

When the host wraps an object into a handle, `WasmAccessManager.GetWrappedObjectScope` records its scope:

1. Part of a prefab asset: `None`. Nothing accepts it.
2. A CVR internal object (`ContentTools.IsInternalObject`): `ExternalContent`.
3. Prop VM and the object is a child of the prop root: `Self`.
4. World VM and the object is in the world scene (not `DontDestroyOnLoad`): `Self`.
5. Everything else, such as other players, avatars and props: `ExternalContent`.

The behaviour handles passed into your script are always wrapped as `Self`. `GameInternal` exists in the enum and in error messages, but no code path in this build assigns it.

You can ask for a scope from script with `WasmUtils.GetScopeContext(obj)`, and for your own owner context with `WasmUtils.GetOwnerContext()`.

## CheckAccess

Class: `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

It throws when `scopeContextMask & targetScopeContext` is zero, then when `ownerContextMask & OwnerContext` is zero. The messages read:

- `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`
- `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Bindings call it through `WasmBindingUtils.CheckAccess`. The exception is caught in the binding and forwarded to the guest by `WasmBindingUtils.RaiseException`, so you can `try`/`catch` it. The host also logs every forwarded exception as an error.

## Worked examples

### Transform.position

`TransformLinks`:

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

You can read the position of any transform you can get a handle to, except prefab assets. You can only move transforms inside your own content.

### Prop.Destroy

`PropBindings` requires owner `Self` and any scope. World scripts (owner `Any`) and props running on their spawner's client may call it; the same prop running on other clients may not.

### LocalPlayer.Respawn

`LocalPlayerBindings` checks `(Any, Any, Any)`. The function is in both linkers, so world and prop scripts can respawn the local player.

## Rules of thumb

These hold for most generated bindings; individual bindings can differ.

| Call kind | Owner | Scope |
| --- | --- | --- |
| Instance getters | `Any` | `Self` or `ExternalContent` |
| Instance setters and mutating methods | `Any` | `Self` |
| Parameters that are wrapped objects | `Any` | usually checked against the same mask as the target |
| Static helpers on value types (`Vector3`, `Mathf`, `Quaternion`) | none | none, they run inside the guest |
| CVR getters (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | mostly no check | mostly no check |
| CVR mutators (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` for `Prop.Destroy` | `Any`, or the target's scope |

Read freely, write only inside your own content. When a call fails, the symptom tells you which check stopped it:

| Symptom | Cause and fix |
| --- | --- |
| "requires Self scope" | You touched an object outside your content root. Reference a child of your own root instead. |
| "requires Self owner context" | The call only works on the client that owns the content. Check `WasmUtils.GetOwnerContext()` first. |
| No exception but nothing happens | The function is world-only and you are in a prop or avatar. |

## Source

| Type | Role |
| --- | --- |
| `CVRScriptContext` | Object and owner context from the root component. |
| `WasmAccessManager` | Handle table, `GetWrappedObjectScope`, `CheckAccess`. |
| `WasmBindingUtils` | `CheckAccess` wrapper, `RaiseException`, scope and owner names. |
| `WasmAccessDeniedException` | The exception type. |
| `WasmScripting.CVRScriptContext` | The CCK copy, including the editor-only `Self` / `Any` fallback. |

## Related

[World Permissions](world-permissions.md) covers the user-approved capabilities on top of these checks, [Architecture](architecture.md) covers the linker split, and [CVR Host Functions](api/cvr-bindings.md) lists the per-function masks.
