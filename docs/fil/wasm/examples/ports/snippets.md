---
title: Mga port ng mga snippet ng UdonSharp
description: "Anim na maikling halimbawa ng UdonSharp mula sa dokumentasyon ng VRChat, kasama ang mga port sa CVR WASM mula sa pag-ikot ng cube hanggang sa komunikasyon ng mga behaviour."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Karaniwang unang nakikita sa pag-aaral ng pag-script para sa mga world ng VRChat ang anim na snippet na ito ng UdonSharp. Katabi ng bawat halimbawa ang port sa CVR WASM at ang paliwanag sa mga pagbabagong kailangan.

## 1. Pag-ikot ng cube [#1-spinning-cube]

Umiikot ang cube sa Y axis sa bilis na 90°/s. Sa anim na halimbawa, ito ang pinakamadaling i-port dahil base class lamang ang pinapalitan. Ganito ang orihinal na script sa UdonSharp.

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

Ganito ang bersiyon sa CVR WASM.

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

Palitan ang `UdonSharpBehaviour` ng `WasmBehaviour` at ideklarang `partial` ang class para maidugtong dito ang isa pang bahagi na binubuo ng binder.

Makikita ang source code sa [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Mga setting ng manlalaro [#2-player-settings]

Kaunti na lamang ang kailangang baguhin sa pag-port ng halimbawang ito. Sa mga world script ng VRChat, ginagamit ang `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` at `SetGravityStrength` sa `VRCPlayerApi` upang itakda ang galaw ng manlalaro. Sa CVR, makukuha ang character controller ng lokal na manlalaro sa `LocalPlayer.CharacterController`, na may `SetJumpImpulse`, `SetMaxWalkSpeed` at `SetOverrideGravity` pero walang hiwalay na setter para sa bilis ng pagtakbo. Nire-reset din ng port ang character controller sa `OnDestroy`. Makikita sa sumusunod na snippet ang mga tawag sa UdonSharp.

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

Ipinapasa sa `SetOverrideGravity` ang mode ng pag-ayon sa gravity bilang `int`. Sa laro, maaaring itakda ang `GravitySystem.PlayerAlignmentMode` sa mga value na `Auto` (0), `Disabled` (1), `Instantly` (2) o `Custom` (3).

Makikita ang source code sa [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaksiyon sa GameObject [#3-interact]

Nade-deactivate ang GameObject kapag na-click ito, gaya ng ipinapakita ng snippet na ito sa UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Ganito ang katumbas na script sa CVR WASM.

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

Dahil walang `Interact()` override sa CVR, idagdag sa GameObject ang `CVRInteractable` mula sa CCK na may action na `OnInteractDown` at operation na `MethodCall`. Itakda ang `OnInteracted` bilang target ng UnityEvent ng operation at tiyaking `public` ito at may `[ExternallyVisible]`. Inilalarawan sa [Pag-redirect ng mga Event ng Unity](../../unity-events-rewiring.md) kung paano naipapasa ang mga persistent call sa WASM guest.

Makikita ang source code sa [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Pag-teleport ng manlalaro [#4-teleport-player]

Sa isang click, nate-teleport ang lokal na manlalaro sa itinakdang transform, gaya ng nasa halimbawang ito sa UdonSharp.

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

Ito naman ang katumbas na script sa CVR WASM.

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

Sa pag-port, palitan ang `Networking.LocalPlayer.TeleportTo(...)` ng `LocalPlayer.CharacterController.TeleportTo(...)`. Walang argument para sa orientation sa pag-spawn sa CVR. Sa halip, itakda kung mag-i-interpolate sa paglipat, muling magse-snap sa lupa at pananatilihin ang kasalukuyang velocity. Ikabit ang tawag sa `CVRInteractable` gaya ng sa halimbawa ng interaksiyon sa GameObject.

Makikita ang source code sa [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Listahan ng mga manlalaro [#5-get-players]

Inililista ng snippet na ito ang lahat ng manlalaro sa instance. Ganito kinukuha ang listahan sa UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Ganito naman ito kinukuha sa CVR WASM.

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

Inihahambing sa talahanayan ang pagkuha at pagbasa sa listahan.

| UdonSharp | CVR WASM |
| --- | --- |
| Nag-a-allocate ang tumatawag ng array na may puwang para sa pinakamataas na bilang ng manlalaro. | Nagbabalik ang `Player.GetAllPlayers()` ng bagong `Player[]` na kasinlaki ng aktuwal na bilang ng manlalaro. |
| Binabasa ang property na `.displayName`. | Tinatawag ang method na `.GetUsername()`. |
| Kailangang laktawan sa code ang mga null na entry. | Walang bakanteng slot, pero maliit lamang ang overhead ng simpleng null check. |

Gamitin ang `Player.GetRemotePlayers()` kung mga manlalaro maliban sa lokal na manlalaro ang kailangan.

Makikita ang source code sa [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Komunikasyon ng mga behaviour [#6-cross-behaviour-communication]

Ipinapakita ng halimbawa sa Udon ang apat na paraan ng komunikasyon. Binabasa nito ang field ng ibang behaviour, tinatawag ang method nito, nagbo-broadcast sa lahat at nagpapadala sa may-ari (sa CVR, ang manlalarong pinipili ng script bilang may awtoridad). Sa WASM, sapat ang ordinaryong C# para sa unang dalawa, samantalang kailangan pa ring tahasang magpadala ng mensahe para sa huling dalawa.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direktang naa-access ang field dahil nasa iisang WASM module ang dalawang behaviour) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` na may tag na isang byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Magkasama sa iisang file ang dalawang behaviour ng port (`CommsExample`, `AnotherExample`). Parehong naka-subscribe ang mga ito sa `Networking.OnReceiveMessage` at ginagamit ang tag sa unang byte upang piliin ang tatawaging method. Nagbo-broadcast ang `CommsExample.DoStuff()` ng `MSG_NETWORK_EVENT_STUFF`. Kapag natanggap ang mensahe, binabago ng `NetworkEventStuff()` ang `other.publicBoolean`, tinatawag ang `other.RunMethod()` at ipinapadala ang `MSG_DO_OWNER_STUFF` sa manlalarong may awtoridad. Walang hiwalay na may-ari ang bawat object sa CVR, at walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Kaya pinipili ng `GetAuthority()` ang manlalarong may pinakamababang network ID sa listahang ibinabalik ng `Player.GetAllPlayers()` upang iisa ang mapili sa bawat client (inilalarawan ang paraang ito sa [Networking](/wasm/networking#authority-patterns)).

Kailangang mas mahaba ang code ng port kaysa sa bersiyon sa Udon dahil naka-disable bilang default ang reflection sa module. Sa pagtanggap ng mensahe, nasa code mismo ang pagtutugma ng tag na isang byte sa method na tatawagin, kaya walang hinahanap na method ayon sa pangalan. Buuin ang mensahe gamit ang `BufferWriter` at basahin ito gamit ang `BufferReader`.

Makikita ang source code sa [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
