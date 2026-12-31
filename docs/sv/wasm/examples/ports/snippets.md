---
title: Porterade kodexempel från UdonSharp
description: "Sex korta UdonSharp-exempel från VRChats dokumentation och deras motsvarigheter i CVR WASM, från kubrotation till kommunikation mellan skriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

De här sex UdonSharp-exemplen brukar vara de första som används för att lära sig skriva världsskript för VRChat. För varje exempel visas motsvarande kod i CVR WASM med en kommentar om ändringarna.

## 1. Roterande kub [#1-spinning-cube]

Kuben roterar kring Y-axeln med 90°/s. Exemplet är det enklaste att portera eftersom endast basklassen behöver ändras. Originalet i UdonSharp ser ut så här.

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

Versionen för CVR WASM ser ut så här.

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

`UdonSharpBehaviour` ersätts av `WasmBehaviour`, och klassen måste deklareras som `partial` eftersom CCK genererar den andra delen av klassen under byggprocessen.

Källkoden finns i [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spelarens rörelseinställningar [#2-player-settings]

Exemplet går numera att portera nästan direkt. Världsskript för VRChat ändrar rörelseinställningarna via `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` och `SetGravityStrength` på `VRCPlayerApi`. I CVR är styrningen av den lokala spelarfiguren tillgänglig via `LocalPlayer.CharacterController` med metoderna `SetJumpImpulse`, `SetMaxWalkSpeed` och `SetOverrideGravity`, men utan någon separat skrivmetod för löpfart. Porteringen återställer också rörelseinställningarna i `OnDestroy`. Anropen i UdonSharp ser ut så här.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Den närmaste motsvarigheten i CVR WASM är följande.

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

`SetOverrideGravity` tar läget för spelarens orientering efter gravitationen som en `int`. Värdet `0` motsvarar Auto, `1` Disabled, `2` Instantly och `3` Custom. Det sista argumentet anger rotationshastigheten i läget Custom. Rörelseinställningarna fungerar i både världs- och propskript. Anropa `LocalPlayer.CharacterController.Reset()` när spelmomentet avslutas så att spelaren återfår sin vanliga rörelseförmåga.

Källkoden finns i [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaktion [#3-interact]

Ett klick på ett GameObject inaktiverar objektet. I UdonSharp ser koden ut så här.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

I CVR WASM används följande kod.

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

CVR har ingen `Interact()`-metod att åsidosätta. Lägg i stället till CCK-komponenten `CVRInteractable` på objektet med åtgärden `OnInteractDown` och operationen `MethodCall`. Koppla operationens UnityEvent till `OnInteracted`, som måste vara `public` och märkt med `[ExternallyVisible]`. Sidan om [omkoppling av Unity-händelser](../../unity-events-rewiring.md) beskriver hur händelser i Inspector anropar skriptets metoder.

Källkoden finns i [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportering av spelaren [#4-teleport-player]

Ett klick teleporterar den lokala spelaren till en position som anges av en Transform. UdonSharp-versionen ser ut så här.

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

CVR WASM-versionen ser ut så här.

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

`Networking.LocalPlayer.TeleportTo(...)` ersätts av `LocalPlayer.CharacterController.TeleportTo(...)`. CVR saknar ett argument för spelarens orientering vid spawn. Argumenten styr i stället om förflyttningen ska interpoleras, om spelaren ska placeras på marken igen och om den aktuella hastigheten ska behållas. Koppla anropet via en `CVRInteractable` på samma sätt som i interaktionsexemplet.

Källkoden finns i [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spelarlista [#5-get-players]

Exemplet listar alla spelare i instansen. I UdonSharp ser koden ut så här.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

I CVR WASM hämtas listan enligt följande.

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

Versionerna skiljer sig åt på följande punkter.

| UdonSharp | CVR WASM |
| --- | --- |
| Anroparen allokerar en array med plats för det högsta antalet spelare | `Player.GetAllPlayers()` returnerar en ny `Player[]` med exakt det antal platser som behövs |
| Egenskapen `.displayName` | Metoden `.GetUsername()` |
| Nullvärden måste hoppas över manuellt | Inga tomma platser, men en enkel skyddskontroll kostar obetydligt |

Alla spelare utom den lokala hämtas med `Player.GetRemotePlayers()`.

Källkoden finns i [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation mellan skriptkomponenter [#6-cross-behaviour-communication]

Udon-exemplet visar fyra sätt att kommunicera. Skriptet läser en annan skriptkomponents fält, anropar dess metod, sänder ut meddelanden till alla eller riktar ett meddelande till ägaren (i CVR en spelare som skriptet tilldelar skrivrätt). I WASM räcker vanlig C# för de två första fallen, medan nätverksfallen fortfarande kräver uttryckliga anrop.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkt fältåtkomst eftersom båda skriptkomponenterna finns i samma WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` och en byte som anger meddelandetypen |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen innehåller två skriptkomponenter (`CommsExample`, `AnotherExample`) i en fil. Båda prenumererar på `Networking.OnReceiveMessage` och väljer metod utifrån meddelandets första byte, som anger meddelandetypen. `CommsExample.DoStuff()` sänder ut `MSG_NETWORK_EVENT_STUFF`. När meddelandet tas emot ändrar `NetworkEventStuff()` fältet `other.publicBoolean`, anropar `other.RunMethod()` och skickar `MSG_DO_OWNER_STUFF` till spelaren med skrivrätt. CVR har ingen ägare per objekt, och `Networking.GetInstanceOwner()` returnerar ingen faktisk spelare i den aktuella spelbuilden. Därför väljer `GetAuthority()` spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`, vilket ger samma spelare på varje klient. Mönstret beskrivs på sidan om [nätverk](/wasm/networking#authority-patterns).

Porteringen kräver mer kod än Udon-versionen. Modulen saknar som standard stöd för reflektion, så skriptet måste självt koppla den byte som anger meddelandetypen till en metod utan att göra uppslag på metodnamn. Meddelandena skapas med `BufferWriter` och läses med `BufferReader`.

Källkoden finns i [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Testning av kodexemplen [#testing-the-snippets]

Varje exempel är ett världsskript. Lägg det på ett GameObject i en testvärld, koppla den `CVR Interactable` eller de fält som behövs och använd Build & Test i CCK:s byggverktyg. Kubrotation, rörelseinställningar, interaktion och teleportering ger effekt direkt, och exemplet med spelarlistan skriver till spelloggen ([Spelloggar](/logs/)). För att testa nätverksdelen av kommunikationen mellan skriptkomponenter behövs en andra klient i samma instans. Ladda därför upp världen för det exemplet.
