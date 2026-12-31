---
title: Mga port ng mga snippet ng UdonSharp
description: "Anim na maikling halimbawa ng UdonSharp mula sa dokumentasyon ng VRChat at mga port nito sa CVR WASM, mula sa umiikot na cube hanggang sa komunikasyon ng mga behaviour."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Ito ang anim na snippet ng UdonSharp na karaniwang unang nakikita sa pag-aaral ng pag-script para sa mga world ng VRChat. May katabing port sa CVR WASM ang bawat isa, kasama ang paliwanag sa mga pagkakaiba.

## 1. Pag-ikot ng cube [#1-spinning-cube]

Umiikot ang cube sa Y axis sa bilis na 90°/s. Ito ang pinakamadaling i-port sa mga halimbawa dahil base class lamang ang nagbabago. Narito ang orihinal sa UdonSharp.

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

Narito ang bersiyon sa CVR WASM.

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

Ang `UdonSharpBehaviour` ay nagiging `WasmBehaviour`, at kailangang `partial` ang class dahil binubuo ng CCK ang kabilang bahagi ng class sa pag-build.

Pinagmulan: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Mga setting ng manlalaro [#2-player-settings]

Halos direktang maipo-port na ang halimbawang ito. Ginagamit ng mga world script ng VRChat ang `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` at `SetGravityStrength` sa `VRCPlayerApi` para isaayos ang galaw ng manlalaro. Sa CVR, magagamit ang character controller ng lokal na manlalaro bilang `LocalPlayer.CharacterController`, na may `SetJumpImpulse`, `SetMaxWalkSpeed` at `SetOverrideGravity` ngunit walang hiwalay na setter para sa bilis ng pagtakbo. Nire-reset din ng port ang controller sa `OnDestroy`. Bilang reperensiya, narito ang mga tawag sa UdonSharp.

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

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

Tumatanggap ang `SetOverrideGravity` ng mode ng pag-ayon sa gravity bilang `int`. Ang `0` ay Auto, ang `1` ay Disabled, ang `2` ay Instantly at ang `3` ay Custom. Ang huling argument ang bilis ng pag-ayon sa gravity na ginagamit ng Custom. Gumagana ang mga setting na ito sa mga script ng world at prop. Tawagin ang `LocalPlayer.CharacterController.Reset()` kapag tapos na ang gameplay upang maibalik ang normal na paggalaw ng manlalaro.

Pinagmulan: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaksiyon sa GameObject [#3-interact]

Nade-deactivate ang GameObject kapag na-click. Ganito sa UdonSharp.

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

Walang override na `Interact()` sa CVR. Idagdag sa object ang `CVRInteractable` ng CCK na may action na `OnInteractDown` at operation na `MethodCall`. Itakda ang UnityEvent ng operation sa `OnInteracted`, na kailangang `public` at may `[ExternallyVisible]`. Ipinaliliwanag sa [Pag-redirect ng mga UnityEvent](../../unity-events-rewiring.md) kung paano tinatawag ng mga event sa Inspector ang mga method.

Pinagmulan: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Pag-teleport ng manlalaro [#4-teleport-player]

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

Pinapalitan ang `Networking.LocalPlayer.TeleportTo(...)` ng `LocalPlayer.CharacterController.TeleportTo(...)`. Walang argument para sa orientation sa pag-spawn sa CVR. Sa halip, piliin kung mag-i-interpolate, muling magse-snap sa lupa at magpapanatili ng kasalukuyang velocity. Iugnay ang tawag sa `CVRInteractable` gaya ng sa halimbawa ng interaksiyon.

Pinagmulan: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Listahan ng mga manlalaro [#5-get-players]

Inililista nito ang lahat ng nasa instance. Ganito sa UdonSharp.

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

Narito ang mga pagkakaiba.

| UdonSharp | CVR WASM |
| --- | --- |
| Nag-a-allocate ang tumatawag ng array na may puwang para sa maximum na bilang | Nagbabalik ang `Player.GetAllPlayers()` ng bagong `Player[]` na eksakto sa aktuwal na bilang |
| Property na `.displayName` | Method na `.GetUsername()` |
| Kailangang laktawan sa code ang mga null na entry | Walang bakanteng slot, ngunit maliit lang ang overhead ng simpleng pagsusuri |

Gamitin ang `Player.GetRemotePlayers()` para makuha ang lahat maliban sa lokal na manlalaro.

Pinagmulan: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Komunikasyon ng mga behaviour [#6-cross-behaviour-communication]

Ipinapakita ng halimbawa sa Udon ang apat na paraan ng komunikasyon. May pagbasa sa field ng ibang behaviour, pagtawag sa method nito, pag-broadcast sa lahat at pagpapadala sa may-ari (sa CVR, isang manlalarong pinipili ng script bilang may awtoridad). Sa WASM, ordinaryong C# ang ginagamit sa unang dalawa at tahasan pa ring ipinapadala ang mga mensahe sa network para sa huling dalawa.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direktang access sa field dahil nasa iisang WASM module ang dalawang behaviour) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + isang byte na tag |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Nasa iisang file ang dalawang behaviour ng port (`CommsExample`, `AnotherExample`). Parehong nag-subscribe ang mga ito sa `Networking.OnReceiveMessage` at nagdi-dispatch ayon sa tag na nasa unang byte. Nagbo-broadcast ang `CommsExample.DoStuff()` ng `MSG_NETWORK_EVENT_STUFF`. Kapag natanggap ito, binabago ng `NetworkEventStuff()` ang `other.publicBoolean`, tinatawag ang `other.RunMethod()` at ipinapadala ang `MSG_DO_OWNER_STUFF` sa manlalarong may awtoridad. Walang indibidwal na may-ari ang bawat object sa CVR, at walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Kaya pinipili ng `GetAuthority()` mula sa `Player.GetAllPlayers()` ang manlalarong may pinakamababang network ID, na pareho sa bawat client (ipinaliliwanag ang paraang ito sa [Networking](/wasm/networking#authority-patterns)).

Kailangang mas mahaba ang code kaysa sa bersiyon sa Udon. Walang reflection ang module bilang default, kaya sa pagpapasa ng mensahe sa kaukulang method, itinutugma ng sariling code ang tag na isang byte sa method sa halip na maghanap batay sa pangalan. Binubuo ang mga mensahe gamit ang `BufferWriter` at binabasa gamit ang `BufferReader`.

Pinagmulan: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Pagsubok sa mga snippet [#testing-the-snippets]

World script ang bawat snippet. Ilagay ito sa GameObject sa isang test world, iugnay ang `CVR Interactable` o mga field na kailangan nito at gamitin ang Build & Test sa builder ng CCK. Makikita kaagad ang epekto ng mga snippet para sa pag-ikot ng cube, mga setting ng manlalaro, interaksiyon at pag-teleport, samantalang sa log ng laro nagsusulat ang snippet para sa listahan ng mga manlalaro ([Mga log ng laro](/logs/)). Makikita lamang ang bahagi ng komunikasyon ng mga behaviour na gumagamit ng networking kung may pangalawang client sa parehong instance, kaya i-upload ang world para sa halimbawang iyon.
