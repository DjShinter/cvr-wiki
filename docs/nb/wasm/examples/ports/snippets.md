---
title: UdonSharp-eksempler portert til CVR WASM
description: "Seks korte eksempler fra VRChat-dokumentasjonen med tilsvarende kode i CVR WASM, fra en roterende kube til kommunikasjon mellom skriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Dette er seks korte UdonSharp-eksempler som mange møter tidlig når de lærer å skrive verdensskript for VRChat. Hvert eksempel står ved siden av sin portering til CVR WASM, med en forklaring på hva som er endret.

## 1. Roterende kube [#1-spinning-cube]

Kuben roterer 90 grader per sekund rundt Y-aksen. Dette er den enkleste porteringen, siden kuben roterer på samme måte og det er nok å bytte basisklasse. Originalen er skrevet i UdonSharp.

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

Den porterte koden ser slik ut i CVR WASM.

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

Bytt basisklasse fra `UdonSharpBehaviour` til `WasmBehaviour` og deklarer klassen som `partial`, slik at bindingskoden kan generere den andre delen av klassen.

Hele skriptet ligger i [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Innstillinger for spillerbevegelse [#2-player-settings]

Innstillingene kan nå overføres med få endringer. I VRChat justerer verdensskript spillerbevegelsen med `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` og `SetGravityStrength` på `VRCPlayerApi`. CVR gir tilgang til den lokale spillerkontrolleren via `LocalPlayer.CharacterController`, med metodene `SetJumpImpulse`, `SetMaxWalkSpeed` og `SetOverrideGravity`. Kontrolleren har ingen egen metode for løpefart, og porteringen tilbakestiller den i `OnDestroy`. Til sammenligning ser metodekallene i UdonSharp slik ut.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Det nærmeste motstykket i CVR WASM bruker disse kallene.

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

`SetOverrideGravity` tar modusen for innretting etter tyngdekraften som et argument av typen `int`. Spillets `GravitySystem.PlayerAlignmentMode` har verdiene `Auto` (0), `Disabled` (1), `Instantly` (2) og `Custom` (3).

Hele skriptet ligger i [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Deaktivering av et objekt med et klikk [#3-interact]

Et klikk på et GameObject deaktiverer objektet. I UdonSharp ser koden slik ut.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

I CVR WASM håndterer denne metoden klikket.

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

CVR har ingen metodeoverstyring for `Interact()`. Legg derfor til CVR Interactable (`CVRInteractable`) på objektet, og velg utløseren On Interact Down (`OnInteractDown`) og operasjonen Method Call (`MethodCall`). Koble operasjonens UnityEvent til `OnInteracted`, som må være `public` og merket med `[ExternallyVisible]`. Se [Omkobling av Unity-hendelser](../../unity-events-rewiring.md) for hvordan vedvarende kall når WASM-gjesten.

Hele skriptet ligger i [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportering av den lokale spilleren [#4-teleport-player]

Et klikk teleporterer den lokale spilleren til målet som Transform-komponenten angir. I UdonSharp ser koden slik ut.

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

CVR WASM-versjonen bruker denne metoden til å teleportere spilleren.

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

Kallet til `Networking.LocalPlayer.TeleportTo(...)` tilsvarer `LocalPlayer.CharacterController.TeleportTo(...)` i CVR. CVR har ikke noe argument for retningen spilleren skal vende etter teleporteringen. Argumentene lar deg velge om bevegelsen skal interpoleres, om spilleren skal plasseres på bakken igjen, og om hastigheten skal beholdes. Koble kallet via en `CVRInteractable`-komponent som i klikkeksemplet.

Hele skriptet ligger i [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spillerliste for instansen [#5-get-players]

Eksemplet lister opp alle spillerne i instansen. I UdonSharp ser koden slik ut.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

I CVR WASM kan skriptet hente og gå gjennom listen slik.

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

Tabellen viser hvordan variantene skiller seg i behandlingen av spillertabellen og i måten de henter spillernavn på.

| UdonSharp | CVR WASM |
| --- | --- |
| Den som gjør kallet, oppretter en tabell med plass til maksimalt antall spillere | `Player.GetAllPlayers()` returnerer en ny `Player[]` med én plass per spiller |
| Navn fra egenskapen `.displayName` | Navn fra metoden `.GetUsername()` |
| Skriptet må hoppe over tomme plasser | Tabellen har ingen tomme plasser, og en sjekk for nullverdier koster lite |

Bruk `Player.GetRemotePlayers()` for å hente alle spillerne på de andre klientene.

Hele skriptet ligger i [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikasjon mellom skriptkomponenter [#6-cross-behaviour-communication]

Udon-eksemplet viser hvordan et skript leser et felt på en annen skriptkomponent, kaller en av metodene dens, sender en melding til alle og sender en melding til eieren. I CVR velger skriptet selv hvilken spiller som skal ha styringsrett. I WASM er felttilgangen og metodekallet vanlig C#, mens skriptet fortsatt må sende nettverksmeldingene eksplisitt.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (skriptet kan lese og skrive feltet direkte fordi begge komponentene kjører i samme WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` med en meldingskode på én byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen samler skriptkomponentene `CommsExample` og `AnotherExample` i én fil. Begge abonnerer på `Networking.OnReceiveMessage` og bruker den første byten som meldingskode for å velge riktig metode. `CommsExample.DoStuff()` sender `MSG_NETWORK_EVENT_STUFF` til alle. Ved mottak endrer `NetworkEventStuff()` feltet `other.publicBoolean`, kaller `other.RunMethod()` og sender `MSG_DO_OWNER_STUFF` til spilleren med styringsrett. CVR har ingen eier per objekt, og i gjeldende spillbuild gir `Networking.GetInstanceOwner()` ingen gyldig spiller. Derfor henter `GetAuthority()` spillerne med `Player.GetAllPlayers()` og velger den med lavest nettverks-ID, slik at alle klientene velger samme spiller. Fremgangsmåten er beskrevet under [Nettverk](/wasm/networking#authority-patterns).

Porteringen krever mer kode enn Udon-versjonen, siden refleksjon er slått av som standard i modulen. Derfor må skriptet selv knytte den enkelte meldingskoden på én byte til en metode, slik at den kan kalles uten navneoppslag. Skriptet setter sammen meldingene med `BufferWriter` og leser dem med `BufferReader`.

Hele skriptet ligger i [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
