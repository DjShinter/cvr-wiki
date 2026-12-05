---
title: Porterede UdonSharp-eksempler
description: "Seks korte UdonSharp-eksempler fra VRChat-dokumentationen og deres CVR WASM-versioner, fra en roterende terning til kommunikation mellem scriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Her finder du seks UdonSharp-eksempler, du typisk møder, når du lærer at skrive scripts til verdener i VRChat. Hvert eksempel står ved siden af sin CVR WASM-version med en kort forklaring på, hvad der er ændret.

## 1. Roterende terning

Terningen roterer om Y-aksen med 90° pr. sekund. Det er det letteste eksempel at portere, fordi kun basisklassen ændrer sig. Her er originalen i UdonSharp.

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

Sådan ser den ud i CVR WASM.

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

`UdonSharpBehaviour` bliver til `WasmBehaviour`. Klassen skal være `partial`, fordi bindingskoden genererer den anden del af klassen.

Kildekode i [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spillerindstillinger

Dette eksempel kan nu overføres næsten direkte. I VRChat bruger verdensscripts `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` og `SetGravityStrength` på `VRCPlayerApi`. I CVR får du adgang til den lokale spillers controller via `LocalPlayer.CharacterController`, som har `SetJumpImpulse`, `SetMaxWalkSpeed` og `SetOverrideGravity`. Der er ingen særskilt skrivemetode til løbehastighed. Porteringen nulstiller også controlleren i `OnDestroy`. Her er kaldene i UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Her er de nærmeste tilsvarende kald i CVR WASM.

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

`SetOverrideGravity` tager tilstanden for orientering efter tyngdekraften som en `int`. Værdierne i spillets `GravitySystem.PlayerAlignmentMode` er `Auto` (0), `Disabled` (1), `Instantly` (2) og `Custom` (3).

Kildekode i [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaktion

Når du klikker på et GameObject, deaktiveres det. Sådan gør du i UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Sådan gør du i CVR WASM.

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

CVR har ingen `Interact()`-metode at tilsidesætte. Tilføj CCK-komponenten `CVRInteractable` til objektet med en `OnInteractDown`-handling og en `MethodCall`-operation. Lad operationens UnityEvent kalde `OnInteracted`, som skal være `public` og have attributten `[ExternallyVisible]`. Siden om [omlægning af Unity-hændelser](../../unity-events-rewiring.md) forklarer, hvordan kald til faste hændelseslyttere når frem til WASM-gæsten.

Kildekode i [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportér spilleren

Et klik teleporterer den lokale spiller til en transform. Sådan gør du i UdonSharp.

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

Sådan gør du i CVR WASM.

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

`Networking.LocalPlayer.TeleportTo(...)` bliver til `LocalPlayer.CharacterController.TeleportTo(...)`. CVR har intet argument for orientering ved spawn. Du vælger, om bevægelsen skal interpoleres, om spilleren skal placeres på underlaget igen, og om den nuværende hastighed skal bevares. Knyt kaldet til en `CVRInteractable` på samme måde som i eksemplet om interaktion.

Kildekode i [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Hent spillere

Eksemplet viser alle spillere i instansen. Sådan gør du i UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Sådan gør du i CVR WASM.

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
| Kalderen allokerer et array med plads til det maksimale antal spillere | `Player.GetAllPlayers()` returnerer et nyt `Player[]` med præcis det nødvendige antal pladser |
| Egenskaben `.displayName` | Metoden `.GetUsername()` |
| Spring selv nullreferencer over | Der er ingen tomme pladser, men det koster næsten intet at kontrollere. |

Brug `Player.GetRemotePlayers()`, hvis du vil hente alle andre spillere end dig selv.

Kildekode i [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation mellem scriptkomponenter

Udon-eksemplet viser fire ting. Det læser et felt på en anden scriptkomponent, kalder en af dens metoder, sender en besked til alle og sender en besked til ejeren. I CVR vælger dit script selv den styrende spiller. I WASM bruger du almindelig C# til de første to, og du står stadig selv for netværksbeskederne.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkte adgang til feltet, fordi begge scriptkomponenter ligger i samme WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + en mærkebyte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen samler to scriptkomponenter (`CommsExample`, `AnotherExample`) i én fil. Begge abonnerer på `Networking.OnReceiveMessage` og vælger handling ud fra beskedens første byte, mærkebyten. `CommsExample.DoStuff()` sender `MSG_NETWORK_EVENT_STUFF` til alle. Når `NetworkEventStuff()` modtager beskeden, ændrer metoden `other.publicBoolean`, kalder `other.RunMethod()` og sender `MSG_DO_OWNER_STUFF` til den styrende spiller. I CVR er der ingen ejer pr. objekt, og `Networking.GetInstanceOwner()` returnerer ingen spiller i det aktuelle klientbuild. Derfor vælger `GetAuthority()` spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`, så alle klienter vælger den samme spiller. Siden om [netværk](/wasm/networking#authority-patterns) forklarer fremgangsmåden.

Det kræver flere linjer end Udon-versionen. Modulet har som standard ingen refleksion, så du vælger selv metoden ud fra beskedens mærkebyte i stedet for at slå et metodenavn op. Brug `BufferWriter` til at pakke beskeder og `BufferReader` til at læse dem.

Kildekode i [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
