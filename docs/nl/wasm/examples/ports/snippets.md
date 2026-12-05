---
title: Overgezette UdonSharp-codefragmenten
description: "Zes korte UdonSharp-voorbeelden uit de VRChat-documentatie met hun CVR WASM-ports, van een draaiende kubus tot communicatie tussen behaviours."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Deze zes UdonSharp-codefragmenten kom je meestal als eerste tegen als je scripts leert schrijven voor VRChat-werelden. Bij elk fragment zie je de CVR WASM-port en wat er is aangepast.

## 1. Draaiende kubus

De kubus draait om de Y-as met 90 graden per seconde. Dit is het eenvoudigste voorbeeld om over te zetten, want alleen de basisklasse verandert. Zo ziet het origineel in UdonSharp eruit.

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

Zo ziet de CVR WASM-versie eruit.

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

`UdonSharpBehaviour` wordt `WasmBehaviour`. Declareer de klasse als `partial`, want de bindingklasse genereert het andere deel.

De broncode staat in [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spelerinstellingen

Dit voorbeeld kun je nu bijna rechtstreeks overzetten. Wereldscripts in VRChat stellen de speler in via `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` en `SetGravityStrength` op `VRCPlayerApi`. In CVR gebruik je `LocalPlayer.CharacterController`, met `SetJumpImpulse`, `SetMaxWalkSpeed` en `SetOverrideGravity`. Er is geen aparte setter voor de rensnelheid. De port zet de controller in `OnDestroy` ook terug naar de standaardinstellingen. Dit zijn de aanroepen in UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Dit komt er in CVR WASM het dichtst bij.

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

`SetOverrideGravity` verwacht de uitlijningsmodus als `int`. De waarden van `GravitySystem.PlayerAlignmentMode` in het spel zijn `Auto` (0), `Disabled` (1), `Instantly` (2) en `Custom` (3).

De broncode staat in [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interactie

Als je op een GameObject klikt, wordt het gedeactiveerd. In UdonSharp gaat dat zo.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

In CVR WASM gaat dat zo.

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

CVR heeft geen override voor `Interact()`. Voeg aan het object een `CVRInteractable` uit de CCK toe met een `OnInteractDown`-actie en een `MethodCall`-bewerking. Laat de UnityEvent `OnInteracted` aanroepen. Die methode moet `public` zijn en `[ExternallyVisible]` hebben. In [Unity-gebeurtenissen omleiden](../../unity-events-rewiring.md) lees je hoe opgeslagen aanroepen de WASM-gastmodule bereiken.

De broncode staat in [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Speler teleporteren

Met een klik teleporteer je de lokale speler naar een transform. In UdonSharp gaat dat zo.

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

In CVR WASM gaat dat zo.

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

`Networking.LocalPlayer.TeleportTo(...)` wordt `LocalPlayer.CharacterController.TeleportTo(...)`. CVR heeft geen argument voor de oriëntatie bij het spawnen. Je kiest of je interpoleert, de speler weer op de grond zet en de huidige snelheid behoudt. Koppel de aanroep via een `CVRInteractable`, net als in het voorbeeld over interactie.

De broncode staat in [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spelers opvragen

Dit voorbeeld geeft een lijst van alle spelers in de instantie. In UdonSharp gaat dat zo.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

In CVR WASM gaat dat zo.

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

Bij het opvragen en verwerken van de lijst zijn er drie verschillen.

| UdonSharp | CVR WASM |
| --- | --- |
| De aanroeper maakt een array met ruimte voor het maximale aantal spelers | `Player.GetAllPlayers()` geeft een nieuwe `Player[]` terug met precies genoeg plaatsen |
| Eigenschap `.displayName` | Methode `.GetUsername()` |
| Lege plaatsen zelf overslaan | Er zijn geen lege plaatsen. Een extra controle kost weinig |

Wil je alleen de andere spelers opvragen, gebruik dan `Player.GetRemotePlayers()`.

De broncode staat in [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Communicatie tussen behaviours

Het Udon-voorbeeld laat vier handelingen zien. Je leest een veld van een ander behaviour, roept een methode ervan aan, verstuurt een bericht naar iedereen en stuurt iets naar de eigenaar (in CVR een beheerder die je script kiest). In WASM gebruik je voor de eerste twee gewoon C#. De netwerkberichten verstuur je zelf.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (rechtstreekse toegang tot het veld, want beide behaviours zitten in dezelfde WASM-module) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + één byte voor de tag |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

De port zet twee behaviours (`CommsExample`, `AnotherExample`) in één bestand. Beide luisteren naar `Networking.OnReceiveMessage` en bepalen aan de hand van de eerste byte hoe ze het bericht afhandelen. `CommsExample.DoStuff()` stuurt `MSG_NETWORK_EVENT_STUFF` naar iedereen. Bij ontvangst wijzigt `NetworkEventStuff()` het veld `other.publicBoolean`, roept het `other.RunMethod()` aan en stuurt het `MSG_DO_OWNER_STUFF` naar de beheerder. CVR heeft geen eigenaar per object en `Networking.GetInstanceOwner()` geeft in de huidige build geen echte speler terug. Daarom kiest `GetAuthority()` uit `Player.GetAllPlayers()` de speler met het laagste netwerk-ID. Elke client komt zo bij dezelfde speler uit. In [Netwerkcommunicatie](/wasm/networking#authority-patterns) lees je hoe die aanpak werkt.

De port heeft meer code nodig dan de Udon-versie. De module heeft standaard geen reflectie, dus koppel je in je eigen code elke tag aan een methode. Bouw berichten op met `BufferWriter` en lees ze uit met `BufferReader`.

De broncode staat in [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
