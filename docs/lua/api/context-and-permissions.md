---
title: "Context & Permissions"
description: "Four-axis access control (Environment × Object × Owner × Scope) enforced by BaseScriptedWrapper on every property get/set and method call."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
---

Every generated Lua wrapper method runs `CheckIfCanAccess{Property,Method,Constructor}` before it touches the wrapped object, and those checks bitwise-AND the call's required mask against the live `CVRLuaContext` on four axes. Environment is whether the VM runs on the client or the server. Object is whether the script lives on an avatar, a prop, a world or the event whitelist. Owner is whether the local user is the wearer or spawner. Scope is whether the wrapped object belongs to the script's own content, to external content, or to something internal. If any axis masks to zero, the wrapper throws `ScriptRuntimeException` and names the failing axis in the message, so an access error always tells you which of the four rules you broke.

## The four axes

All four are `[Flags]` enums, so a single check can allow several values at once.

### Environment: where is the VM running?

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Next to it sits a parallel environment-flags enum. It gates what the script is *allowed* to subscribe to, as opposed to what it is actually doing right now:

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

In the current game build every `CVRLuaContextPolicy` is `allowOnClient: true, allowOnServer: false`, so scripts only run on the client. The server axis exists so that future server-only Lua logic can be layered in without re-shipping the wrappers.

### Object: what kind of content hosts the script?

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

The object context is set once, when `LuaScriptFactory.ForLuaBehaviour` inspects the root content while constructing the `CVRLuaContext`:

| Root content | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| world scene | `WORLD` |

The engine only asserts `EVENT_WHITELIST` while calling into a reserved event path. Regular wrapper methods mask with `ALL_BUT_EVENTS`, which excludes it.

### Owner: does the local user control the content?

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Content | Owner value |
| --- | --- |
| Avatar | `LOCAL` if and only if the local player wears the avatar. Mirrors the global `IsWornByMe`. |
| Prop | `LOCAL` if and only if the local player spawned it. Mirrors `IsSpawnedByMe`. |
| World | Always `LOCAL` in practice, because the local player is the only decider for world scripts. |

### Scope: what object is the call touching?

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

Scope is attached to the wrapper at the moment the host marshals an object into Lua. The Lua wrappers implement `IScriptedWrapper`, which carries a `ScopeContext`.

| Scope | Meaning |
| --- | --- |
| `SELF` | The wrapped `GameObject` or `Component` is a descendant of the script's root transform. This is the common case: `gameObject`, `transform`, anything you reach through `BoundObjects` and anything the wrapper creates on behalf of the script all start as `SELF`. |
| `EXTERNAL_CONTENT` | The wrapped reference came from outside the script root, for example a remote player's `Avatar`, another prop you found through `SpawnableAPI.AllSpawnables`, or a world helper API returning a foreign transform. |
| `INTERNAL` | Reserved for engine-internal wrappers the script should not touch at all. |
| `NONE` | The object is part of a prefab asset rather than a scene object. Only world scripts can bind prefabs. |
| `NOT_AVAILABLE` | Sentinel used on singleton-style API wrappers (`PlayerAPI`, `InstancesAPI` and the like) that have no meaningful scope of their own. When a wrapper carries `NOT_AVAILABLE`, the scope check is *skipped*, as the gate code below shows. |

## The `CheckIfCanAccess` gate

Every generated wrapper calls one of three helpers from its base class:

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

The two sibling methods, `CheckIfCanAccessProperty` and `CheckIfCanAccessConstructor`, work the same way. The only difference is that the property version adds an `isSet` flag so the error can say `get` or `set`.

The scope branch short-circuits when `ScopeContext` is `NOT_AVAILABLE`, which is why singleton API wrappers like `PlayerAPI` or `InstancesAPI` are callable regardless of scope.

## Context & policy

The per-VM state lives in `CVRLuaContext`:

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

The `Policy` is looked up from `CVRLuaContextPolicy.AVATAR`, `...PROP` or `...WORLD`:

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

Today all three policies are the same, and all of them are client-only. The enum-to-policy mapping lives in `CVRLuaContextTypeExtensions`:

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

An `EVENT_WHITELIST` context would fail the switch, since the policy only means something for the three content types.

## Worked examples

These examples all come from the game's `Camera` wrapper (`_LUAINSTANCE_ScriptedCamera`).

### Read a property: `Camera.allowHDR` (get)

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

This allows any VM, any content type (except during an event-whitelist callback) and any owner. Scope defaults to `ANY`, so you can read `allowHDR` even on a camera in external content that you just found through the scene graph.

### Write a property: `Camera.allowHDR` (set)

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

The first three axes are the same, but scope must now be `SELF`. You can read any camera's HDR flag, but you can only *change* a camera inside your own content root.

You will see this pattern of reading from anywhere and writing only to `SELF` across the entire `UnityEngine` module.

### Read a RenderTexture handle: `Camera.activeTexture`

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

Some getters are scope-gated as well. Reading `activeTexture` hands back a live handle, so the wrapper ties access to `SELF`. The new `_LUAINSTANCE_ScriptedRenderTexture` inherits its scope from `Context`.

## How a script is narrowed in each context

| The script is attached to... | `objContext` | Typical `ownerContext` | Notes |
| --- | --- | --- | --- |
| Your worn avatar | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` refers to you. Viseme and AAS wrappers gate writes to `SELF`. |
| A remote player's avatar | `AVATAR` | `OTHER` | `IsWornByMe == false`. Writes to your own player-level API (`SetFlight` and similar) fail the owner check. |
| A prop you spawned | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. You can change the prop's own transforms and materials (scope `SELF`), but you cannot push another player's prop around. |
| A prop spawned by someone else | `PROP` | `OTHER` | Reads are fine, but writes to the prop's scripted state fail owner checks. |
| A world root | `WORLD` | `LOCAL` | Always `LOCAL` for the local player, and the widest surface of the five. |

The host feeds all of these into `CVRLuaContext` when it constructs the VM and never changes them afterwards. Switching avatars restarts the VM entirely.

## Failure mode

`ScriptRuntimeException` is a plain MoonSharp exception, raised from the C# wrapper and delivered to Lua as a runtime error. CVR scripts don't get the error-handling functions (`pcall`, `xpcall`, `error`), so you cannot catch it. Check the context first instead, using `IsWornByMe`, `IsSpawnedByMe` or `RunningIn*`. The error is logged together with the script's stack.

The message names the failing axis, for example:

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Just before the throw, `Debug.Log(Context)` runs, so the full context tuple also lands in the player log.

## Rules of thumb

These patterns cover roughly 95% of the binder surface, though individual wrappers are free to be stricter.

| Call shape | Typical environment × object × owner × scope |
| --- | --- |
| Property getter on a Unity-side value (for example `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`: read anything in the scene. |
| Property setter on a Unity-side value (for example `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`: only change your own content. |
| Instance method that writes state (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Static helpers (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`: there is no `this` to scope-check. |
| World-only constructors (for example `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`: callable only from a world script. |
| Singleton APIs (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Scope is `NOT_AVAILABLE`, so the scope check is skipped entirely. Most of their members are `CLIENT` only. |

The principle is the same as in the WASM sandbox: observe freely, modify conservatively. You can read anything in the scene (raycast the world from an avatar, query a remote player's position, enumerate spawnables), but you may not write to external content.

When a wrapper call fails with `ScriptRuntimeException`, find the axis in the message and look it up here:

| Axis in the message | Meaning and fix |
| --- | --- |
| `environment context` | The call isn't allowed in `CLIENT` or `SERVER` right now. This only matters if a server runtime ever ships. |
| `object context` | The API is world-only (or avatar-only or prop-only). Move the logic to a script hosted by the right content type. |
| `owner context` | You don't own this content. Gate the call with an ownership check such as `if IsWornByMe then ...` or `if IsSpawnedByMe then ...`. |
| `scope context` | You touched something outside your own content root. Bring the reference inside your root (through `BoundObjects`, a child transform or the CCK editor), or use a read-only API instead. |

## Source

The model is defined by the game's `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` and the `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` and `CVRLuaScopeContext` enums. The checks themselves live in `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Related

The [Bindings Catalog](./bindings) lists every wrapped type by module, and [Security](../security) has higher-level guidance for authors. The sibling WASM runtime uses a three-axis version of the same model, without the environment split, described on the WASM [Permissions](/wasm/permissions) page.
