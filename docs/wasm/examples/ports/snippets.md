---
title: UdonSharp snippet ports
description: "Six short UdonSharp examples from the VRChat docs ported to CVR WASM: spinning cube, player settings, interact, teleport, get-players, and cross-behaviour communication."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
---

TL;DR: Side-by-side conversions of the six UdonSharp snippets commonly used as "hello world" for VRChat world scripting. Each section shows the original, the CVR WASM port, and what changed.

## 1. Spinning cube

Rotate on Y at 90°/s. Trivial port: only the base class changes.

**UdonSharp:**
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

**CVR WASM:**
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

Changes: `UdonSharpBehaviour` → `WasmBehaviour`, class must be `partial` (the binder emits a partial half).

Source: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Player settings

This one now ports almost directly. VRChat world scripts tune `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` and `SetGravityStrength` on `VRCPlayerApi`. CVR exposes the local character controller as `LocalPlayer.CharacterController`, with `SetJumpImpulse`, `SetMaxWalkSpeed` and `SetOverrideGravity`. There is no separate run speed setter. The port also resets the controller in `OnDestroy`.

**UdonSharp (reference):**
```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

**CVR WASM (best-effort analogue):**
```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` takes the alignment mode as an `int`. The game's `GravitySystem.PlayerAlignmentMode` values are `Auto` (0), `Disabled` (1), `Instantly` (2) and `Custom` (3).

Source: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interact

Click a GameObject to deactivate it.

**UdonSharp:**
```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

**CVR WASM:**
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

CVR has no `Interact()` override. Add a CCK `CVRInteractable` to the object with an `OnInteractDown` action and a `MethodCall` operation whose UnityEvent targets `OnInteracted`. The method must be `public` and `[ExternallyVisible]`. See [Unity Events Rewiring](../../unity-events-rewiring.md) for how persistent calls reach the WASM guest.

Source: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleport player

Click to teleport the local player to a transform.

**UdonSharp:**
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

**CVR WASM:**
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

Changes: `Networking.LocalPlayer.TeleportTo(...)` becomes `LocalPlayer.CharacterController.TeleportTo(...)`. CVR has no spawn-orientation argument; instead you choose whether to interpolate, re-snap to the ground and keep the current velocity. Wire it through a `CVRInteractable` as in the Interact example.

Source: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Get players

Enumerate everyone in the instance.

**UdonSharp:**
```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

**CVR WASM:**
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

Changes:

| UdonSharp | CVR WASM |
| --- | --- |
| Caller allocates a ceiling-sized array | `Player.GetAllPlayers()` returns a fresh right-sized `Player[]` |
| `.displayName` property | `.GetUsername()` method |
| Manual null-skip | No empty slots, but a cheap guard does no harm |

`Player.GetRemotePlayers()` is also available if you want to skip yourself.

Source: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Cross-behaviour communication

The Udon example shows four idioms: reading another behaviour's field, calling its method, broadcasting to everyone, and targeting the owner. The WASM translations collapse the first two to plain C# and keep the network surface explicit.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (plain field access; both behaviours live in the same WASM module) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + a tag byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

The port wires two behaviours (`CommsExample`, `AnotherExample`) in one file, each subscribing to `Networking.OnReceiveMessage` and dispatching by a leading byte tag. `CommsExample.DoStuff()` broadcasts `MSG_NETWORK_EVENT_STUFF`; on receive, `NetworkEventStuff()` mutates `other.publicBoolean`, calls `other.RunMethod()`, and sends `MSG_DO_OWNER_STUFF` to the current instance owner.

This model looks more verbose than the Udon one, but it is necessary: the module has no reflection by default, so network dispatch maps a tag byte to a method in your own code instead of looking up names. Messages are built with `BufferWriter` and read with `BufferReader`.

Source: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
