---
title: World Settings
description: "CVR.WorldSettings lets a world script hide props or remote players for the local user."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
---

`CVR.WorldSettings` lets a world script hide props or other players for the local user, for example during a scripted moment. It has two working methods, `SetPropVisibility(bool)` and `SetPlayerVisibility(bool)`, and both change what the local user sees and can do. They are bound only for world scripts; in a prop or avatar script the imports are stubbed and the calls do nothing.

## Shape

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

The stub also contains `SetPropUsability`, `SetPenVisibility` and `SetPenUsability`, but they are commented out and have no host binding, so you can't call them.

## Host bindings

| Import (module `CVR`) | Owner | Scope | Game call |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registers `WorldSettingsBindings` and `BindProp` does not, which is why only world scripts get them. See [API Reference](index.md#world-linker-versus-prop-linker).

## Prop visibility

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

According to the stub's documentation, while prop visibility is off the local user can't spawn props and doesn't see props spawned by others. Spawned props are disabled but stay loaded, and prop download and instantiation pause.

The setting is local to each client. The world script runs on every client, though, so calling it unconditionally applies it to everyone in the instance, each on their own machine.

## Player visibility

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

According to the stub's documentation, while player visibility is off the local user doesn't see other users and can't communicate by voice. Other users can still see the local user, and props and pens are not affected.

## Notes

Neither setting has a getter or a change event, so keep track of what you set in your own fields.

`WorldLoader` sets both back to visible when the world unloads, so a setting can't leak into the next world. Inside your world, though, it stays until you change it, so remember to set visibility back to `true` when your scripted moment ends.

## Source

| Type | Role |
| --- | --- |
| `CVR.WorldSettings` | C# API and the commented-out methods. |
| `WasmScripting.WorldSettingsBindings` | CCK host binding. |
| `WorldSettingsBindings` | Game host binding. |

## Related

See [CVR Host Functions](cvr-bindings.md) and [Permissions](../permissions.md).
