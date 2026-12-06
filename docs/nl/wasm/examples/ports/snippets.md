---
title: UdonSharp-voorbeelden in CVR WASM
description: "Zes korte voorbeelden uit de VRChat-documentatie naast hun CVR WASM-ports, van een draaiende kubus tot communicatie tussen scriptinstanties."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Deze zes UdonSharp-codefragmenten behoren tot de eerste voorbeelden die makers doorgaans tegenkomen wanneer ze scripts leren schrijven voor VRChat-werelden. Naast elk fragment staat de CVR WASM-port met een toelichting op de wijzigingen.

## 1. Draaiende kubus [#1-spinning-cube]

In het oorspronkelijke UdonSharp-voorbeeld draait de kubus met 90 graden per seconde om de Y-as. Omdat alleen de basisklasse verandert, is dit het eenvoudigste codefragment om over te zetten.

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

CVR WASM-versie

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

Vervang `UdonSharpBehaviour` door `WasmBehaviour` en declareer de klasse als `partial`, omdat de bindingklasse de rest van de klassedefinitie genereert.

Het volledige voorbeeld staat in [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spelerinstellingen [#2-player-settings]

Dit voorbeeld is nu vrijwel rechtstreeks over te zetten. Wereldscripts in VRChat regelen de sprongimpuls, loop- en rensnelheid en zwaartekracht via de methoden `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` en `SetGravityStrength` van `VRCPlayerApi`. CVR stelt de controller van de lokale speler beschikbaar via `LocalPlayer.CharacterController`, met `SetJumpImpulse`, `SetMaxWalkSpeed` en `SetOverrideGravity`. Een aparte setter voor de rensnelheid ontbreekt. De port herstelt bovendien de standaardinstellingen van de controller in `OnDestroy`. Hieronder staan de UdonSharp-aanroepen ter vergelijking.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

In CVR WASM komen de volgende aanroepen het dichtst bij die uit UdonSharp.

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

Geef aan `SetOverrideGravity` de uitlijningsmodus door als `int`. In het spel kent `GravitySystem.PlayerAlignmentMode` de waarden `Auto` (0), `Disabled` (1), `Instantly` (2) en `Custom` (3).

Het volledige voorbeeld staat in [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interactie [#3-interact]

In de UdonSharp-versie schakelt het GameObject zichzelf uit zodra een speler erop klikt.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM-versie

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

Omdat CVR geen override voor `Interact()` heeft, loopt de aanroep via de component `CVRInteractable` uit de CCK. Voeg die component toe aan het object en stel een `OnInteractDown`-actie in met een `MethodCall`-bewerking waarvan de UnityEvent de methode `OnInteracted` aanroept. Voor die aanroep moet de methode `public` zijn en het attribuut `[ExternallyVisible]` hebben. Hoe opgeslagen aanroepen de WASM-gastmodule bereiken, staat beschreven in [Omleiding van UnityEvent-aanroepen](../../unity-events-rewiring.md).

Het volledige voorbeeld staat in [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportatie van de lokale speler [#4-teleport-player]

Bij een klik gebruikt de UdonSharp-versie de positie en rotatie van een Transform om de lokale speler te teleporteren.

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

CVR WASM-versie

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

Vervang `Networking.LocalPlayer.TeleportTo(...)` door `LocalPlayer.CharacterController.TeleportTo(...)`. De CVR-aanroep heeft geen argument voor de oriëntatie bij het spawnen. Stel afzonderlijk in of de verplaatsing wordt geïnterpoleerd, of de speler opnieuw op de grond wordt geplaatst en of de huidige snelheid behouden blijft. Koppel de aanroep via een `CVRInteractable`, zoals bij het voorbeeld over interactie.

Het volledige voorbeeld staat in [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spelerslijst [#5-get-players]

Dit UdonSharp-voorbeeld schrijft de namen van alle spelers in de instantie naar het logbestand.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM-versie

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

De verschillen zitten in de grootte van de array, het uitlezen van de spelersnaam en de controle op lege posities.

| UdonSharp | CVR WASM |
| --- | --- |
| De aanroepende code maakt een array aan die groot genoeg is voor het maximale aantal spelers | `Player.GetAllPlayers()` geeft een nieuwe `Player[]` terug die precies groot genoeg is |
| De naam staat in de eigenschap `.displayName` | De methode `.GetUsername()` geeft de naam terug |
| De code slaat zelf lege posities over | De array bevat geen lege posities, al kost een extra controle weinig |

Gebruik `Player.GetRemotePlayers()` om alleen de andere spelers in de instantie op te vragen.

Het volledige voorbeeld staat in [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Communicatie tussen scriptinstanties [#6-cross-behaviour-communication]

Het Udon-voorbeeld laat zien hoe een scriptinstantie een veld van een andere instantie uitleest, een methode ervan aanroept en berichten stuurt naar alle spelers of naar de eigenaar. In CVR kiest het script zelf welke speler de toestand bepaalt. In WASM leest het script het veld rechtstreeks uit en roept het de methode gewoon via C# aan. Voor de twee netwerkvarianten roept het script nog steeds zelf de verzendfunctie aan.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (het veld is rechtstreeks toegankelijk doordat beide scriptinstanties in dezelfde WASM-module draaien) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` met een tag van één byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

De port definieert de twee scripts (`CommsExample`, `AnotherExample`) in hetzelfde bestand. Beide abonneren zich op `Networking.OnReceiveMessage` en kiezen de afhandelingsfunctie aan de hand van de tag in de eerste byte. `CommsExample.DoStuff()` stuurt `MSG_NETWORK_EVENT_STUFF` naar iedereen. Bij ontvangst wijzigt de afhandelingsfunctie `NetworkEventStuff()` het veld `other.publicBoolean`, roept `other.RunMethod()` aan en stuurt `MSG_DO_OWNER_STUFF` naar de speler die de toestand bepaalt. Omdat CVR geen eigenaar per object kent en `Networking.GetInstanceOwner()` in de huidige build geen concrete speler teruggeeft, kiest `GetAuthority()` uit `Player.GetAllPlayers()` de speler met het laagste netwerk-ID. Zo wijst elke client dezelfde speler aan. Die werkwijze staat beschreven in [Netwerkcommunicatie](/wasm/networking#authority-patterns).

De port vergt onvermijdelijk meer code dan de Udon-versie. Omdat de module standaard geen reflectie ondersteunt, kan de afhandeling methoden niet op naam opzoeken en moet de code zelf de tag van één byte aan de juiste methode koppelen. De port bouwt berichten op met `BufferWriter` en leest ze uit met `BufferReader`.

Het volledige voorbeeld staat in [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
