---
title: UdonSharp-eksempler til CVR WASM
description: "Seks korte eksempler fra VRChats UdonSharp-dokumentation med deres CVR WASM-versioner, fra en roterende terning til kommunikation mellem scriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

De seks korte UdonSharp-eksempler hører til dem, man typisk møder først, når man lærer at skrive scripts til verdener i VRChat. Hvert eksempel vises sammen med den tilsvarende CVR WASM-version og en kort forklaring på ændringerne.

## 1. Rotation af en terning [#1-spinning-cube]

Terningen roterer 90° pr. sekund om Y-aksen. Det er det enkleste eksempel at portere, fordi det kun kræver en anden basisklasse. Her er UdonSharp-versionen.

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

I CVR WASM har koden denne form.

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

Basisklassen skifter fra `UdonSharpBehaviour` til `WasmBehaviour`, og bindingskoden genererer en del af klassens definition. Derfor skal klassen erklæres som `partial`.

Det komplette script findes i [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spillerens bevægelsesindstillinger [#2-player-settings]

Eksemplet kan nu porteres næsten direkte. Verdensscripts i VRChat justerer spillerens bevægelse via `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` og `SetGravityStrength` på `VRCPlayerApi`. I CVR ligger den lokale spillers controller på `LocalPlayer.CharacterController`, som tilbyder `SetJumpImpulse`, `SetMaxWalkSpeed` og `SetOverrideGravity`, dog uden en særskilt skrivemetode til løbehastigheden. Porteringen nulstiller også controlleren i `OnDestroy`. Kaldene i UdonSharp ser sådan ud.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

De nærmeste tilsvarende kald i CVR WASM ser sådan ud.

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

`SetOverrideGravity` tager en `int`, der angiver, hvordan spilleren orienteres efter tyngdekraften. Spillets `GravitySystem.PlayerAlignmentMode` har værdierne `Auto` (0), `Disabled` (1), `Instantly` (2) og `Custom` (3).

Det komplette script findes i [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Deaktivering ved klik [#3-interact]

Et klik på et GameObject deaktiverer objektet. I UdonSharp ser koden sådan ud.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM-versionen bruger følgende kode.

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

Da CVR ikke har en `Interact()`-metode, som scriptet kan tilsidesætte, skal objektet have CCK-komponenten `CVRInteractable`. Tilføj en `OnInteractDown`-handling med en `MethodCall`-operation, og sæt operationens UnityEvent til at kalde `OnInteracted`, som skal være `public` og have attributten `[ExternallyVisible]`. Siden om [omlægning af Unity-hændelser](../../unity-events-rewiring.md) forklarer, hvordan kald til faste hændelseslyttere når frem til WASM-gæsten.

Det komplette script findes i [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportering af spilleren [#4-teleport-player]

Når spilleren klikker, teleporterer scriptet den lokale spiller til en transform. UdonSharp-versionen ser sådan ud.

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

I CVR WASM foregår teleporteringen sådan.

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

I porteringen bliver `Networking.LocalPlayer.TeleportTo(...)` til `LocalPlayer.CharacterController.TeleportTo(...)`. CVR tager ikke et argument for orienteringen ved spawn, men lader dig vælge, om bevægelsen skal interpoleres, om spilleren skal placeres på underlaget igen, og om den aktuelle hastighed skal bevares. Knyt kaldet til en `CVRInteractable` på samme måde som i eksemplet med deaktivering ved klik.

Det komplette script findes i [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spillerliste for instansen [#5-get-players]

Scriptet viser alle spillere i instansen. I UdonSharp ser koden sådan ud.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM-versionen henter listen sådan.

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

Porteringen ændrer både, hvordan scriptet henter spillerne, og hvordan det læser deres navne.

| UdonSharp | CVR WASM |
| --- | --- |
| Den kaldende kode allokerer et array med plads til det maksimale antal spillere. | `Player.GetAllPlayers()` returnerer et nyt `Player[]` med præcis så mange pladser, som der er spillere. |
| Navnet læses fra egenskaben `.displayName`. | Navnet hentes med metoden `.GetUsername()`. |
| Den kaldende kode springer selv nullreferencer over. | Arrayet har ingen tomme pladser, men en ekstra kontrol koster meget lidt. |

Brug `Player.GetRemotePlayers()` for at hente alle spillere undtagen den lokale.

Det komplette script findes i [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation mellem scriptkomponenter [#6-cross-behaviour-communication]

Udon-eksemplet læser et felt på en anden scriptkomponent og kalder en af dens metoder. Det viser også, hvordan scriptet sender en besked til alle eller kun til ejeren. I CVR vælger scriptet selv den styrende spiller, som får den målrettede besked. De to første handlinger bruger almindelig C# i WASM, mens scriptet stadig skal sende netværksbeskederne eksplicit.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (feltet er direkte tilgængeligt, fordi begge scriptkomponenter ligger i samme WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` med en mærkebyte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen placerer de to scriptkomponenter, `CommsExample` og `AnotherExample`, i samme fil. De abonnerer begge på `Networking.OnReceiveMessage` og bruger mærkebyten først i beskeden til at vælge, hvilken metode der skal køre. `CommsExample.DoStuff()` sender `MSG_NETWORK_EVENT_STUFF` til alle, og ved modtagelsen ændrer `NetworkEventStuff()` feltet `other.publicBoolean`, kalder `other.RunMethod()` og sender `MSG_DO_OWNER_STUFF` til den styrende spiller. Da CVR ikke har ejere for de enkelte objekter, og `Networking.GetInstanceOwner()` ikke returnerer en egentlig spiller i det aktuelle klientbuild, vælger `GetAuthority()` spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`. Det giver samme valg på alle klienter. Fremgangsmåden er beskrevet på siden om [netværk](/wasm/networking#authority-patterns).

Porteringen kræver mere kode end Udon-versionen. Da WASM-modulet som standard kører uden refleksion, skal koden selv knytte hver mærkebyte til den rigtige metode, så modtageren kan vælge metode uden at slå navnet op. Scriptet pakker beskederne med `BufferWriter` og læser dem med `BufferReader`.

Det komplette script findes i [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
