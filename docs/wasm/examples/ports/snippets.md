---
title: UdonSharp snippet ports
description: "Six short UdonSharp examples from the VRChat docs and their CVR WASM ports, from a spinning cube to cross-behaviour communication."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
---

These are the six UdonSharp snippets people usually meet first when they learn VRChat world scripting, each shown next to its CVR WASM port with a note on what changed.

## 1. Spinning cube

The cube rotates on Y at 90°/s. This is the easiest port of the set, since only the base class changes. The UdonSharp original:

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

The CVR WASM version:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

`UdonSharpBehaviour` becomes `WasmBehaviour`, and the class must be `partial` because the CCK generates the other half of the class when it builds.

Source: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Player settings

This one now ports almost directly. VRChat world scripts tune `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` and `SetGravityStrength` on `VRCPlayerApi`. CVR exposes the local character controller as `LocalPlayer.CharacterController`, with `SetJumpImpulse`, `SetMaxWalkSpeed` and `SetOverrideGravity`, but no separate run speed setter. The port also resets the controller in `OnDestroy`. For reference, the UdonSharp calls:

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

The closest CVR WASM equivalent:

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` takes the alignment mode as an `int`: `0` is Auto, `1` Disabled, `2` Instantly and `3` Custom, and the last argument is the alignment speed used by Custom. These player settings work in world and prop scripts; call `LocalPlayer.CharacterController.Reset()` when your gameplay ends so the player gets their normal movement back.

Source: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interact

Clicking a GameObject deactivates it. In UdonSharp:

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

In CVR WASM:

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

CVR has no `Interact()` override. Instead, add a CCK `CVRInteractable` to the object with an `OnInteractDown` action and a `MethodCall` operation whose UnityEvent targets `OnInteracted`, which must be `public` and `[ExternallyVisible]`. [Unity Events Rewiring](../../unity-events-rewiring.md) explains how inspector events reach your methods.

Source: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleport player

A click teleports the local player to a transform. In UdonSharp:

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

In CVR WASM:

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

`Networking.LocalPlayer.TeleportTo(...)` becomes `LocalPlayer.CharacterController.TeleportTo(...)`. CVR has no spawn-orientation argument. Instead you choose whether to interpolate, re-snap to the ground and keep the current velocity. Wire it through a `CVRInteractable` the same way as in the Interact example.

Source: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Get players

This lists everyone in the instance. In UdonSharp:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

In CVR WASM:

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

The differences:

| UdonSharp | CVR WASM |
| --- | --- |
| Caller allocates a ceiling-sized array | `Player.GetAllPlayers()` returns a fresh right-sized `Player[]` |
| `.displayName` property | `.GetUsername()` method |
| Manual null-skip | No empty slots, but a cheap guard does no harm |

If you want everyone except yourself, use `Player.GetRemotePlayers()`.

Source: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Cross-behaviour communication

The Udon example shows four idioms: reading another behaviour's field, calling its method, broadcasting to everyone and targeting the owner (in CVR, an authority your script picks). In WASM the first two become plain C#, and the network ones stay explicit.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (plain field access; both behaviours live in the same WASM module) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + a tag byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

The port puts two behaviours (`CommsExample`, `AnotherExample`) in one file. Each subscribes to `Networking.OnReceiveMessage` and dispatches on a leading byte tag. `CommsExample.DoStuff()` broadcasts `MSG_NETWORK_EVENT_STUFF`, and on receive `NetworkEventStuff()` changes `other.publicBoolean`, calls `other.RunMethod()` and sends `MSG_DO_OWNER_STUFF` to the authority. CVR has no per-object owner, and `Networking.GetInstanceOwner()` returns no real player in the current game build, so `GetAuthority()` picks the player with the lowest network id from `Player.GetAllPlayers()`, which is the same player on every client ([Networking](/wasm/networking#authority-patterns) explains the pattern).

This is more verbose than the Udon version, but there is no way around it. The module has no reflection by default, so instead of looking up names, network dispatch maps a tag byte to a method in your own code. Messages are built with `BufferWriter` and read with `BufferReader`.

Source: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Testing the snippets

Each snippet is a world script. Put it on a GameObject in a test world, wire the `CVR Interactable` or fields it needs, and use Build & Test in the CCK's builder. The spinning cube, player settings, interact and teleport snippets show their effect straight away, and the get players snippet writes to the game log ([Game Logs](/logs/)). The cross-behaviour snippet only shows its network half with a second client in the same instance, so upload the world for that one.
