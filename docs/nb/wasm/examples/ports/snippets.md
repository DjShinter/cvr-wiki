---
title: Porterte kodebiter fra UdonSharp
description: "Seks korte eksempler fra UdonSharp-dokumentasjonen for VRChat og porteringene til CVR WASM, fra en roterende kube til kommunikasjon mellom skriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Her ser du seks kodebiter du gjerne møter når du lærer å skrive verdensskript for VRChat. Hver UdonSharp-kodebit står ved siden av CVR WASM-versjonen, med en forklaring på hva som er endret.

## 1. Roter en kube

Kuben roterer 90 grader per sekund rundt Y-aksen. Dette er det enkleste eksemplet å portere, for du trenger bare å bytte basisklasse. Slik ser originalen ut i UdonSharp.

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

Slik ser den ut i CVR WASM.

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

Bytt ut `UdonSharpBehaviour` med `WasmBehaviour`. Klassen må være `partial` fordi bindingskoden genererer den andre delen av klassen.

Kildekode i [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spillerinnstillinger

Dette eksemplet kan nå porteres med få endringer. Verdensskript i VRChat bruker `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` og `SetGravityStrength` på `VRCPlayerApi`. I CVR bruker du `LocalPlayer.CharacterController` med `SetJumpImpulse`, `SetMaxWalkSpeed` og `SetOverrideGravity`. CVR har ingen egen setter for løpefart. Porteringen tilbakestiller også spillerkontrolleren i `OnDestroy`. Her er kallene i UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Dette er den nærmeste motparten i CVR WASM.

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

`SetOverrideGravity` tar modusen for innretting etter tyngdekraften som en `int`. Verdiene i spillets `GravitySystem.PlayerAlignmentMode` er `Auto` (0), `Disabled` (1), `Instantly` (2) og `Custom` (3).

Kildekode i [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Klikk på et objekt

Når du klikker på et GameObject, blir det deaktivert. Slik gjør du det i UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Slik gjør du det i CVR WASM.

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

CVR har ingen overstyring for `Interact()`. Legg CCK-komponenten `CVRInteractable` på objektet med en `OnInteractDown`-handling og en `MethodCall`-operasjon. Koble operasjonens UnityEvent til `OnInteracted`, som må være `public` og merket med `[ExternallyVisible]`. [Omkobling av Unity-hendelser](../../unity-events-rewiring.md) forklarer hvordan vedvarende kall når fram til WASM-gjesten.

Kildekode i [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleporter spilleren

Når du klikker, teleporteres den lokale spilleren til en Transform-komponent. Slik gjør du det i UdonSharp.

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

Slik gjør du det i CVR WASM.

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

Bytt ut `Networking.LocalPlayer.TeleportTo(...)` med `LocalPlayer.CharacterController.TeleportTo(...)`. CVR har ikke et argument for retningen spilleren skal vende etter teleporteringen. Du kan velge om bevegelsen skal interpoleres, om spilleren skal plasseres på bakken igjen, og om hastigheten skal beholdes. Koble kallet via en `CVRInteractable` som i eksemplet med klikk på et objekt.

Kildekode i [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Hent spillerne

Slik henter du alle spillerne i instansen med UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Slik gjør du det i CVR WASM.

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

Kallene har disse forskjellene.

| UdonSharp | CVR WASM |
| --- | --- |
| Koden som gjør kallet, oppretter en tabell med plass til maksimalt antall spillere | `Player.GetAllPlayers()` returnerer en ny `Player[]` med akkurat nok plasser |
| Egenskapen `.displayName` | Metoden `.GetUsername()` |
| Du hopper selv over tomme plasser | Ingen tomme plasser, men en sjekk for nullverdier koster lite |

Hvis du vil ha med alle unntatt deg selv, bruker du `Player.GetRemotePlayers()`.

Kildekode i [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikasjon mellom skriptkomponenter

Udon-eksemplet viser fire ting du kan gjøre. Du kan lese et felt på en annen skriptkomponent, kalle en metode på den, sende til alle eller sende til eieren. I CVR velger skriptet selv hvem som har autoritet. I WASM bruker du vanlig C# for de to første operasjonene og eksplisitte nettverksmeldinger for de to siste.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkte felttilgang, siden begge skriptkomponentene ligger i samme WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + én byte som meldingskode |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen legger to skriptkomponenter (`CommsExample`, `AnotherExample`) i samme fil. Begge lytter til `Networking.OnReceiveMessage` og velger hva de skal gjøre ut fra den første byten i meldingen. `CommsExample.DoStuff()` sender `MSG_NETWORK_EVENT_STUFF` til alle. Når meldingen kommer fram, endrer `NetworkEventStuff()` feltet `other.publicBoolean`, kaller `other.RunMethod()` og sender `MSG_DO_OWNER_STUFF` til spilleren med autoritet. CVR har ingen eier per objekt, og `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbygg. Derfor velger `GetAuthority()` spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Dermed velger alle klientene samme spiller ([Nettverk](/wasm/networking#authority-patterns) forklarer mønsteret).

Dette krever mer kode enn i Udon. Refleksjon er slått av som standard i modulen, så din egen kode må koble hver meldingskode til en metode. Bruk `BufferWriter` til å bygge meldingene og `BufferReader` til å lese dem.

Kildekode i [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
