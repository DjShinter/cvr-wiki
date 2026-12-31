---
title: UdonSharp-eksempler portert til CVR WASM
description: "Seks korte UdonSharp-eksempler fra VRChat-dokumentasjonen med porteringer til CVR WASM, fra en roterende kube til kommunikasjon mellom skriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Dette er seks kodebiter i UdonSharp som mange møter når de begynner å skrive verdensskript for VRChat. Hver kodebit vises sammen med porteringen til CVR WASM og en forklaring på endringene.

## 1. Roterende kube [#1-spinning-cube]

Kuben roterer 90° per sekund rundt Y-aksen. Dette er den enkleste porteringen, siden bare basisklassen endres. Originalen i UdonSharp ser slik ut.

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

Versjonen i CVR WASM ser slik ut.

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

Bytt fra `UdonSharpBehaviour` til `WasmBehaviour` og deklarer klassen som `partial`, fordi CCK genererer den andre delen av klassen under bygging.

Kildekode: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Innstillinger for spillerbevegelse [#2-player-settings]

Dette eksemplet kan nå porteres med svært få endringer. Verdensskript i VRChat bruker `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` og `SetGravityStrength` på `VRCPlayerApi`. CVR gir tilgang til den lokale spillerkontrolleren gjennom `LocalPlayer.CharacterController`, med metodene `SetJumpImpulse`, `SetMaxWalkSpeed` og `SetOverrideGravity`. Det finnes ingen egen metode for å angi løpefart. Porteringen tilbakestiller dessuten kontrolleren i `OnDestroy`. Til sammenligning ser kallene i UdonSharp slik ut.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Det nærmeste motstykket i CVR WASM ser slik ut.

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

`SetOverrideGravity` tar modusen for innretting etter tyngdekraften som en `int`. `0` er Auto, `1` er Disabled, `2` er Instantly og `3` er Custom. Det siste argumentet angir innrettingshastigheten for Custom. Disse spillerinnstillingene fungerer i verdensskript og propskript. Kall `LocalPlayer.CharacterController.Reset()` når spillet er over, slik at spilleren får tilbake normal forflytning.

Kildekode: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Deaktivering av objekt ved klikk [#3-interact]

Når spilleren klikker på et GameObject, deaktiveres det. I UdonSharp ser koden slik ut.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

I CVR WASM ser den slik ut.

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

CVR har ingen overstyring av `Interact()`. Legg til en `CVRInteractable` fra CCK på objektet med en `OnInteractDown`-handling og en `MethodCall`-operasjon. Koble operasjonens UnityEvent til `OnInteracted`, som må være `public` og merket med `[ExternallyVisible]`. [Omkobling av Unity-hendelser](../../unity-events-rewiring.md) forklarer hvordan hendelser fra Inspector kaller metodene dine.

Kildekode: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportering av spiller [#4-teleport-player]

Et klikk teleporterer den lokale spilleren til målet som en Transform-komponent angir. I UdonSharp ser koden slik ut.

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

I CVR WASM ser den slik ut.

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

`Networking.LocalPlayer.TeleportTo(...)` erstattes med `LocalPlayer.CharacterController.TeleportTo(...)`. CVR har ikke et argument for retningen ved plassering. Du kan velge om teleporteringen skal interpoleres, om spilleren skal plasseres på bakken igjen, og om gjeldende hastighet skal beholdes. Koble kallet via en `CVRInteractable` på samme måte som i klikkeksemplet.

Kildekode: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spillerliste [#5-get-players]

Eksemplet lister opp alle i instansen. I UdonSharp ser koden slik ut.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

I CVR WASM ser den slik ut.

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

Variantene har følgende forskjeller.

| UdonSharp | CVR WASM |
| --- | --- |
| Den som utfører kallet, oppretter en tabell med plass til maksimalt antall spillere | `Player.GetAllPlayers()` returnerer en ny `Player[]` med akkurat nok plass |
| Egenskapen `.displayName` | Metoden `.GetUsername()` |
| Skriptet må selv hoppe over nullverdier | Ingen tomme plasser, men det koster lite å sjekke |

Bruk `Player.GetRemotePlayers()` hvis du vil hente alle unntatt den lokale spilleren.

Kildekode: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikasjon mellom skriptkomponenter [#6-cross-behaviour-communication]

Udon-eksemplet viser fire fremgangsmåter for å lese et felt på en annen skriptkomponent, kalle metoden dens, sende til alle og sende til eieren (i CVR velger skriptet selv hvem som har styringsrett). I WASM blir de to første vanlig C#, mens nettverksmeldingene fortsatt må sendes eksplisitt.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkte felttilgang fordi begge skriptkomponentene ligger i samme WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` med en meldingskode på én byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen samler to skriptkomponenter (`CommsExample`, `AnotherExample`) i én fil. Begge abonnerer på `Networking.OnReceiveMessage` og velger metode ut fra meldingskoden i første byte. `CommsExample.DoStuff()` sender `MSG_NETWORK_EVENT_STUFF` til alle. Ved mottak endrer `NetworkEventStuff()` feltet `other.publicBoolean`, kaller `other.RunMethod()` og sender `MSG_DO_OWNER_STUFF` til spilleren med styringsrett. CVR har ingen eier per objekt, og `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbuild. Derfor velger `GetAuthority()` spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`, slik at alle klientene velger samme spiller (se [Nettverk](/wasm/networking#authority-patterns) for en forklaring).

Det trengs mer kode enn i Udon-versjonen. Modulen har som standard ingen refleksjon, så din egen kode må knytte en meldingskode på én byte til en metode for å behandle nettverksmeldinger uten navneoppslag. Skriptet setter sammen meldingene med `BufferWriter` og leser dem med `BufferReader`.

Kildekode: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Testing av kodebitene [#testing-the-snippets]

Hver kodebit er et verdensskript. Legg skriptet til på et GameObject i en testverden, koble til `CVR Interactable` eller feltene det trenger, og bruk Build & Test i CCKs byggepanel. Eksemplene med roterende kube, spillerinnstillinger, deaktivering og teleportering viser virkningen med en gang, mens eksemplet med spillerlisten skriver til spilloggen ([Spillogger](/logs/)). Nettverksdelen av eksemplet på kommunikasjon mellom skriptkomponenter krever en ekstra klient i samme instans. Last opp verdenen for å teste dette eksemplet.
