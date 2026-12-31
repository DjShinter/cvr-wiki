---
title: UdonSharp-eksempler til CVR WASM
description: "Seks korte UdonSharp-eksempler fra VRChats dokumentation og deres CVR WASM-versioner, fra en roterende terning til kommunikation mellem scriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Her er de seks korte UdonSharp-eksempler, som man typisk møder først, når man lærer at skrive scripts til verdener i VRChat. Hvert eksempel vises sammen med sin CVR WASM-version og en kort forklaring på ændringerne.

## 1. Rotation af en terning [#1-spinning-cube]

Terningen roterer 90° pr. sekund om Y-aksen. Det er det enkleste eksempel at portere, fordi det kun kræver en ændring af basisklassen. Originalen i UdonSharp ser sådan ud.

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

CVR WASM-versionen ser sådan ud.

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

`UdonSharpBehaviour` erstattes af `WasmBehaviour`, og klassen skal erklæres som `partial`, fordi CCK genererer den anden del af klassen under build.

Kildekode findes i [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spillerens bevægelsesindstillinger [#2-player-settings]

Dette eksempel kan nu porteres næsten direkte. Verdensscripts i VRChat justerer spillerens bevægelse med `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` og `SetGravityStrength` på `VRCPlayerApi`. I CVR er den lokale spillers controller tilgængelig via `LocalPlayer.CharacterController`, som tilbyder `SetJumpImpulse`, `SetMaxWalkSpeed` og `SetOverrideGravity`, dog uden en særskilt skrivemetode til løbehastigheden. Porteringen nulstiller også controlleren i `OnDestroy`. Her er kaldene i UdonSharp til sammenligning.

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

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` tager orienteringstilstanden som en `int`. `0` svarer til Auto, `1` til Disabled, `2` til Instantly og `3` til Custom. Det sidste argument angiver den orienteringshastighed, som Custom bruger. Disse spillerindstillinger virker i både verdensscripts og propscripts. Kald `LocalPlayer.CharacterController.Reset()`, når spilforløbet slutter, så spilleren får sin normale bevægelse tilbage.

Kildekode findes i [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Deaktivering ved klik [#3-interact]

Et klik på et GameObject deaktiverer objektet. I UdonSharp ser koden sådan ud.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

I CVR WASM ser koden sådan ud.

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

CVR giver ikke mulighed for at tilsidesætte `Interact()`. Tilføj i stedet CCK-komponenten `CVRInteractable` til objektet med en `OnInteractDown`-handling og en `MethodCall`-operation, hvis UnityEvent kalder `OnInteracted`. Metoden skal være `public` og have attributten `[ExternallyVisible]`. Siden om [omlægning af Unity-hændelser](../../unity-events-rewiring.md) forklarer, hvordan hændelser fra Inspector når frem til dine metoder.

Kildekode findes i [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportering af spilleren [#4-teleport-player]

Ved klik teleporteres den lokale spiller til en transform. I UdonSharp ser koden sådan ud.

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

I CVR WASM ser koden sådan ud.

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

`Networking.LocalPlayer.TeleportTo(...)` bliver til `LocalPlayer.CharacterController.TeleportTo(...)`. CVR har intet argument for orienteringen ved spawn. Du kan i stedet vælge, om bevægelsen skal interpoleres, om spilleren skal placeres på underlaget igen, og om den aktuelle hastighed skal bevares. Tilknyt kaldet via en `CVRInteractable` på samme måde som i eksemplet med deaktivering ved klik.

Kildekode findes i [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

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

I CVR WASM ser koden sådan ud.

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

Forskellene fremgår af tabellen.

| UdonSharp | CVR WASM |
| --- | --- |
| Den kaldende kode allokerer et array med plads til det maksimale antal spillere | `Player.GetAllPlayers()` returnerer et nyt `Player[]` med præcis så mange pladser, som der er spillere |
| Egenskaben `.displayName` | Metoden `.GetUsername()` |
| Scriptet springer selv nullreferencer over | Arrayet har ingen tomme pladser, men en ekstra kontrol koster meget lidt |

Brug `Player.GetRemotePlayers()` for at hente alle spillere undtagen den lokale.

Kildekode findes i [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation mellem scriptkomponenter [#6-cross-behaviour-communication]

Udon-eksemplet demonstrerer fire fremgangsmåder, nemlig læsning af et felt på en anden scriptkomponent, kald til en af dens metoder, afsendelse til alle og afsendelse til ejeren (i CVR en styrende spiller, som scriptet vælger). I WASM bruger de to første almindelig C#, mens netværksbeskeder stadig sendes eksplicit.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkte feltadgang, fordi begge scriptkomponenter ligger i samme WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + en mærkebyte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen placerer to scriptkomponenter (`CommsExample`, `AnotherExample`) i samme fil. Begge abonnerer på `Networking.OnReceiveMessage` og vælger metode ud fra en mærkebyte først i beskeden. `CommsExample.DoStuff()` sender `MSG_NETWORK_EVENT_STUFF` til alle, og ved modtagelsen ændrer `NetworkEventStuff()` feltet `other.publicBoolean`, kalder `other.RunMethod()` og sender `MSG_DO_OWNER_STUFF` til den styrende spiller. CVR har ingen ejere for de enkelte objekter, og `Networking.GetInstanceOwner()` returnerer ingen egentlig spiller i det aktuelle klientbuild. Derfor vælger `GetAuthority()` spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`, hvilket giver samme spiller på alle klienter (se fremgangsmåden under [netværk](/wasm/networking#authority-patterns)).

Porteringen kræver nødvendigvis mere kode end Udon-versionen. Modulet har som standard ingen refleksion, så scriptets egen kode skal knytte en mærkebyte til en metode, som modtageren kalder uden navneopslag. Scriptet skriver beskeder med `BufferWriter` og læser dem med `BufferReader`.

Kildekode findes i [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Afprøvning af eksemplerne [#testing-the-snippets]

Hvert eksempel er et verdensscript. Placér det på et GameObject i en testverden, tilknyt den nødvendige `CVR Interactable`-komponent eller de påkrævede felter, og brug Build & Test i CCK's buildpanel. Eksemplerne med den roterende terning, spillerindstillingerne, deaktivering ved klik og teleportering viser virkningen med det samme, mens spillerlisten skrives til spillets log (se [spillets log](/logs/)). Netværksdelen af kommunikationen mellem scriptkomponenter kan kun afprøves med en anden klient i samme instans, så upload verdenen til det eksempel.
