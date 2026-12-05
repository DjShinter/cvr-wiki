---
title: Mga Port ng UdonSharp Snippet
description: "Anim na maikling halimbawa ng UdonSharp mula sa dokumentasyon ng VRChat at ang mga port nito sa CVR WASM, mula sa umiikot na cube hanggang sa komunikasyon ng mga behaviour."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Ito ang anim na UdonSharp snippet na karaniwang unang nakikita kapag nag-aaral ka ng pag-script para sa mga world ng VRChat. Katabi ng bawat snippet ang port nito sa CVR WASM at maikling paliwanag kung ano ang nagbago.

## 1. Umiikot na cube

Umiikot ang cube sa Y axis nang 90°/s. Ito ang pinakamadaling i-port sa anim dahil base class lang ang pinapalitan. Ganito ang orihinal sa UdonSharp.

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

Ganito ang bersyon sa CVR WASM.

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

Palitan ang `UdonSharpBehaviour` ng `WasmBehaviour`. Kailangang `partial` ang class dahil ang binder ang bumubuo sa kabilang bahagi nito.

Nasa [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs) ang source code.

## 2. Mga setting ng manlalaro

Halos direkta na itong naipo-port. Sa VRChat world script, ina-adjust ang galaw gamit ang `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` at `SetGravityStrength` sa `VRCPlayerApi`. Sa CVR, nasa `LocalPlayer.CharacterController` ang character controller ng lokal na manlalaro. Mayroon itong `SetJumpImpulse`, `SetMaxWalkSpeed` at `SetOverrideGravity`, at walang hiwalay na setter para sa bilis ng pagtakbo. Nire-reset din ng port ang controller sa `OnDestroy`. Narito ang mga tawag sa UdonSharp bilang reperensiya.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Ito ang pinakamalapit na katumbas sa CVR WASM.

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

Tumatanggap ang `SetOverrideGravity` ng alignment mode bilang `int`. Ang mga value ng `GravitySystem.PlayerAlignmentMode` sa laro ay `Auto` (0), `Disabled` (1), `Instantly` (2) at `Custom` (3).

Nasa [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs) ang source code.

## 3. Interaksiyon sa object

Kapag na-click ang GameObject, nade-deactivate ito. Ganito sa UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Ganito sa CVR WASM.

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

Walang `Interact()` override sa CVR. Magdagdag ng `CVRInteractable` mula sa CCK sa object na may action na `OnInteractDown` at operation na `MethodCall`. Ituro ang UnityEvent ng operation sa `OnInteracted`, na dapat `public` at `[ExternallyVisible]`. Ipinaliliwanag ng [Pag-redirect ng mga Event ng Unity](../../unity-events-rewiring.md) kung paano nakakarating sa WASM guest ang mga persistent call.

Nasa [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs) ang source code.

## 4. Pag-teleport ng manlalaro

Sa isang click, nate-teleport ang lokal na manlalaro sa isang transform. Ganito sa UdonSharp.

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

Ganito sa CVR WASM.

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

Palitan ang `Networking.LocalPlayer.TeleportTo(...)` ng `LocalPlayer.CharacterController.TeleportTo(...)`. Walang argument para sa orientation sa pag-spawn sa CVR. Puwede mong piliin kung mag-i-interpolate, magse-snap ulit sa lupa at pananatilihin ang kasalukuyang velocity. Ikabit ito sa `CVRInteractable` gaya ng ginawa sa halimbawa ng interaksiyon sa object.

Nasa [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs) ang source code.

## 5. Pagkuha ng listahan ng mga manlalaro

Nililista nito ang lahat ng nasa instance. Ganito sa UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Ganito sa CVR WASM.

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

Makikita sa table ang mga pagkakaiba.

| UdonSharp | CVR WASM |
| --- | --- |
| Naglalaan ang tumatawag ng array na kasinlaki ng maximum na bilang | Nagbabalik ang `Player.GetAllPlayers()` ng bagong `Player[]` na eksakto ang laki |
| Property na `.displayName` | Method na `.GetUsername()` |
| Manwal na nilalaktawan ang null | Walang slot na walang laman. Puwede pa ring maglagay ng simpleng guard. |

Kung gusto mong makuha ang lahat maliban sa sarili mo, gamitin ang `Player.GetRemotePlayers()`.

Nasa [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs) ang source code.

## 6. Komunikasyon ng mga behaviour

Apat ang ipinapakita sa halimbawa ng Udon. Puwede mong basahin ang field ng ibang behaviour, tawagin ang method nito, mag-broadcast sa lahat, o magpadala sa may-ari (sa CVR, manlalarong pinili ng script mo bilang awtoridad). Karaniwang C# lang ang unang dalawa sa WASM, at tahasan pa ring ginagawa ang mga tawag sa network.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direktang access sa field dahil nasa iisang WASM module ang dalawang behaviour) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` at isang tag na isang byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Nasa iisang file ang dalawang behaviour ng port (`CommsExample`, `AnotherExample`). Pareho silang nag-subscribe sa `Networking.OnReceiveMessage` at nagdi-dispatch batay sa tag na nasa unang byte. Nagbo-broadcast ang `CommsExample.DoStuff()` ng `MSG_NETWORK_EVENT_STUFF`. Sa pagtanggap nito, binabago ng `NetworkEventStuff()` ang `other.publicBoolean`, tinatawag ang `other.RunMethod()` at ipinapadala ang `MSG_DO_OWNER_STUFF` sa awtoridad. Walang may-ari ang bawat object sa CVR at walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Kaya pinipili ng `GetAuthority()` ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Iisang manlalaro ang napipili sa lahat ng client (ipinapaliwanag ang paraang ito sa [Networking](/wasm/networking#authority-patterns)).

Mas mahaba ang code kaysa sa bersyon sa Udon dahil kailangang itugma sa method ang bawat tag sa sarili mong code. Naka-disable ang reflection sa module bilang default, kaya tag na isang byte ang basehan ng pag-dispatch sa network. Buuin ang mga mensahe gamit ang `BufferWriter` at basahin ang mga ito gamit ang `BufferReader`.

Nasa [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs) ang source code.
