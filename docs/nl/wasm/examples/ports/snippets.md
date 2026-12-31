---
title: Ports van UdonSharp-codefragmenten
description: "Zes korte UdonSharp-voorbeelden uit de VRChat-documentatie met hun CVR WASM-ports, van een draaiende kubus tot communicatie tussen scriptinstanties."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Dit zijn de zes UdonSharp-codefragmenten waarmee veel makers voor het eerst kennismaken bij het schrijven van wereldscripts voor VRChat. Bij elk voorbeeld staat de CVR WASM-port met uitleg over de aanpassingen.

## 1. Draaiende kubus [#1-spinning-cube]

De kubus draait rond de Y-as met 90°/s. Dit is de eenvoudigste port uit de reeks, omdat alleen de basisklasse verandert. Het origineel in UdonSharp:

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

De CVR WASM-versie:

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

`UdonSharpBehaviour` wordt `WasmBehaviour`. De klasse moet `partial` zijn, omdat de CCK tijdens het bouwen de rest van de klasse genereert.

Broncode: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spelerinstellingen [#2-player-settings]

Dit voorbeeld is inmiddels vrijwel rechtstreeks over te zetten. Wereldscripts in VRChat stellen `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` en `SetGravityStrength` in via `VRCPlayerApi`. CVR biedt toegang tot de Character Controller van de lokale speler via `LocalPlayer.CharacterController`, met de methoden `SetJumpImpulse`, `SetMaxWalkSpeed` en `SetOverrideGravity`. Er is geen afzonderlijke setter voor de rensnelheid. De port herstelt de controller ook in `OnDestroy`. Ter vergelijking, de UdonSharp-aanroepen:

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Het meest vergelijkbare voorbeeld in CVR WASM:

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

`SetOverrideGravity` verwacht de uitlijningsmodus als een `int`: `0` voor Auto, `1` voor Disabled, `2` voor Instantly en `3` voor Custom. Het laatste argument is de uitlijningssnelheid voor Custom. Deze spelerinstellingen werken in wereldscripts en propscripts. Roep `LocalPlayer.CharacterController.Reset()` aan zodra het spelonderdeel eindigt, zodat de speler weer normaal kan bewegen.

Broncode: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interactie [#3-interact]

Een klik op een GameObject schakelt het uit. In UdonSharp:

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

CVR heeft geen `Interact()`-override. Voeg aan het object een CCK-component `CVRInteractable` toe met een `OnInteractDown`-actie en een `MethodCall`-bewerking waarvan de UnityEvent naar `OnInteracted` verwijst. Die methode moet `public` zijn en het attribuut `[ExternallyVisible]` hebben. [Omleiding van UnityEvent-aanroepen](../../unity-events-rewiring.md) legt uit hoe gebeurtenissen uit de Inspector de methoden bereiken.

Broncode: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Speler teleporteren [#4-teleport-player]

Een klik teleporteert de lokale speler naar een Transform. In UdonSharp:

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

`Networking.LocalPlayer.TeleportTo(...)` wordt `LocalPlayer.CharacterController.TeleportTo(...)`. CVR heeft geen argument voor de spawnoriëntatie. Wel zijn er instellingen voor interpolatie, het opnieuw aansluiten op de grond en het behouden van de huidige snelheid. Gebruik voor de koppeling een `CVRInteractable`, zoals in het voorbeeld over interactie.

Broncode: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spelers ophalen [#5-get-players]

Dit voorbeeld geeft een lijst van alle spelers in de instantie. In UdonSharp:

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

De verschillen:

| UdonSharp | CVR WASM |
| --- | --- |
| De aanroepende code reserveert een array op maximale grootte | `Player.GetAllPlayers()` geeft een nieuwe `Player[]` met de juiste grootte terug |
| Eigenschap `.displayName` | Methode `.GetUsername()` |
| Lege elementen zelf overslaan | Geen lege elementen, maar een eenvoudige controle kan geen kwaad |

Gebruik `Player.GetRemotePlayers()` voor alle spelers behalve de lokale speler.

Broncode: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Communicatie tussen scriptinstanties [#6-cross-behaviour-communication]

Het Udon-voorbeeld laat vier werkwijzen zien: een veld van een andere scriptinstantie uitlezen, een methode ervan aanroepen, naar iedereen uitzenden en de eigenaar als ontvanger kiezen (in CVR een speler die het script zeggenschap toekent). In WASM kunnen de eerste twee met gewone C#-code, terwijl de netwerkcommunicatie expliciet blijft.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (rechtstreekse veldtoegang, beide scriptinstanties bevinden zich in dezelfde WASM-module) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + een tagbyte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

De port bevat twee scriptinstanties (`CommsExample`, `AnotherExample`) in één bestand. Beide abonneren zich op `Networking.OnReceiveMessage` en kiezen de afhandeling aan de hand van de eerste byte, die als tag dient. `CommsExample.DoStuff()` stuurt `MSG_NETWORK_EVENT_STUFF` naar iedereen. Bij ontvangst wijzigt `NetworkEventStuff()` de waarde van `other.publicBoolean`, roept het `other.RunMethod()` aan en verstuurt het `MSG_DO_OWNER_STUFF` naar de speler die de toestand bepaalt. CVR kent geen eigenaar per object en `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. Daarom kiest `GetAuthority()` de speler met het laagste netwerk-ID uit `Player.GetAllPlayers()`. Dat is op elke client dezelfde speler ([Netwerkcommunicatie](/wasm/networking#authority-patterns) beschrijft deze werkwijze).

De WASM-versie vereist hierdoor meer code dan de Udon-versie. De module beschikt standaard niet over reflectie, dus de eigen code moet een tagbyte aan een methode koppelen in plaats van een methode op naam op te zoeken. Het script bouwt de berichten op met `BufferWriter` en leest ze uit met `BufferReader`.

Broncode: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Test van de codefragmenten [#testing-the-snippets]

Elk voorbeeld is een wereldscript. Plaats het op een GameObject in een testwereld, configureer de benodigde `CVR Interactable` of velden en gebruik Build & Test in de builder van de CCK. Het effect van de draaiende kubus, de spelerinstellingen, de interactie en het teleporteren is meteen zichtbaar. Het voorbeeld dat spelers ophaalt schrijft naar het logbestand van het spel ([Logbestanden van het spel](/logs/)). Bij het voorbeeld over communicatie tussen scriptinstanties is een tweede client in dezelfde instantie nodig om de netwerkcommunicatie te zien. Upload voor die test de wereld.
