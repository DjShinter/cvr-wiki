---
title: World Settings
description: "CVR.WorldSettings: toggle prop and remote player visibility for the local user from a world script."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
---

TL;DR: `CVR.WorldSettings` has two working methods, `SetPropVisibility(bool)` and `SetPlayerVisibility(bool)`. Both change what the local user sees and can do. They are bound only for world scripts. In a prop or avatar script the imports are stubbed and the calls do nothing.

## Shape

Source: `CVR.WorldSettings`.

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

The stub also contains `SetPropUsability`, `SetPenVisibility` and `SetPenUsability`, but they are commented out and have no host binding. You can't call them.

## Host bindings

| Import (module `CVR`) | Owner | Scope | Game call |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registers `WorldSettingsBindings`, and `BindProp` does not. See [API Reference](index.md#world-linker-versus-prop-linker).

## Prop visibility

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

From the stub's documentation: while prop visibility is off, the local user can't spawn props and doesn't see props spawned by others. Spawned props are disabled but stay loaded, and prop download and instantiation pause.

This is local to each client. Because the world script runs on every client, calling it unconditionally applies it to everyone in the instance, each on their own machine.

## Player visibility

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

From the stub's documentation: while player visibility is off, the local user doesn't see other users and can't communicate by voice. Other users can still see the local user. Props and pens are not affected.

## Notes

Neither setting has a getter or a change event. Track the state you set in your own fields.

`WorldLoader` sets both back to visible when the world unloads, so a setting can't leak into the next world. Within your world it stays until you change it, so set visibility back to `true` when your scripted moment ends.

## Source

| Type | Role |
|------|------|
| `CVR.WorldSettings` | C# API and the commented-out methods. |
| `WasmScripting.WorldSettingsBindings` | CCK host binding. |
| `WorldSettingsBindings` | Game host binding. |

## Related

See [CVR Host Functions](cvr-bindings.md) and [Permissions](../permissions.md).
