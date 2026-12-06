---
title: Kodexempel från UdonSharp i CVR WASM
description: "Sex korta exempel ur VRChats UdonSharp-dokumentation med motsvarigheter i CVR WASM, från kubrotation till kommunikation mellan skriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

De sex UdonSharp-exemplen hör till dem som brukar ingå när världsskript för VRChat introduceras. Varje exempel visas tillsammans med sin CVR WASM-portering och en kort kommentar om vad som ändras.

## 1. Roterande kub [#1-spinning-cube]

Kuben roterar kring Y-axeln med 90 grader per sekund. Det är det enklaste exemplet att portera eftersom det räcker att byta basklass. I UdonSharp ser koden ut så här.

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

I CVR WASM får exemplet följande form.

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

`UdonSharpBehaviour` byts ut mot `WasmBehaviour`, och klassen måste deklareras som `partial` eftersom bindningskoden genererar klassens andra del.

Källfilen är [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spelarens rörelseinställningar [#2-player-settings]

Rörelseinställningarna går numera att portera nästan direkt. Världsskript i VRChat använder metoderna `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` och `SetGravityStrength` i `VRCPlayerApi`. I CVR blir styrningen av den lokala spelarfiguren tillgänglig via `LocalPlayer.CharacterController`, där metoderna `SetJumpImpulse`, `SetMaxWalkSpeed` och `SetOverrideGravity` finns. CVR saknar en separat metod för att ställa in löpfarten, och porteringen återställer även spelarens rörelseinställningar i `OnDestroy`. I UdonSharp ser anropen ut så här.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

I CVR WASM motsvaras de närmast av följande anrop.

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

`SetOverrideGravity` tar läget för spelarens orientering efter gravitationen som en `int`. Lägena i spelets `GravitySystem.PlayerAlignmentMode` är `Auto` (0), `Disabled` (1), `Instantly` (2) och `Custom` (3).

Källfilen är [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaktion med spelobjekt [#3-interact]

När spelaren klickar på ett GameObject inaktiveras objektet. I UdonSharp hanteras klicket så här.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM-versionen hanterar klicket så här.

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

Eftersom CVR saknar en `Interact()`-metod att åsidosätta behövs CCK-komponenten `CVRInteractable` på objektet, med åtgärden `OnInteractDown` och operationen `MethodCall`. Operationens UnityEvent riktas till `OnInteracted`, som måste vara `public` och ha attributet `[ExternallyVisible]`. Sidan om [omkoppling av Unity-händelser](../../unity-events-rewiring.md) beskriver hur beständiga anrop når WASM-modulen.

Källfilen är [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportering av spelaren [#4-teleport-player]

När spelaren klickar teleporteras den lokala spelarfiguren till den plats som anges av en Transform. Så här ser anropet ut i UdonSharp.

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

I CVR WASM görs teleporteringen så här.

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

`Networking.LocalPlayer.TeleportTo(...)` ersätts av `LocalPlayer.CharacterController.TeleportTo(...)`. I CVR styr argumenten om förflyttningen ska interpoleras, om spelaren ska placeras på marken igen och om den aktuella hastigheten ska behållas. API:et saknar ett argument för orientering vid spawn. Anropet kopplas via en `CVRInteractable` på samma sätt som i exemplet om interaktion med spelobjekt.

Källfilen är [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spelarlista för instansen [#5-get-players]

Exemplet hämtar alla spelare i instansen. I UdonSharp ser koden ut så här.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM-versionen hämtar spelarlistan så här.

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

Varianterna skiljer sig åt i hur spelarlistan hämtas och läses.

| UdonSharp | CVR WASM |
| --- | --- |
| Anroparen allokerar en array som rymmer det högsta tillåtna antalet spelare | `Player.GetAllPlayers()` returnerar en ny `Player[]` med precis så många platser som behövs |
| Namnet läses från egenskapen `.displayName` | Namnet hämtas med metoden `.GetUsername()` |
| Koden måste själv hoppa över nullvärden | Arrayen saknar tomma platser, och en enkel skyddskontroll har försumbar kostnad |

En lista över alla andra spelare i instansen hämtas med `Player.GetRemotePlayers()`.

Källfilen är [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation mellan skriptkomponenter [#6-cross-behaviour-communication]

I Udon-exemplet kommunicerar skript på fyra sätt. De kan läsa ett fält på en annan skriptkomponent, anropa en av dess metoder, sända ut ett meddelande till alla eller skicka ett meddelande till ägaren. I CVR väljer skriptet vilken spelare som får motsvarande skrivrätt. I WASM räcker vanlig C# för fältåtkomst och metodanrop, medan nätverksmeddelandena fortfarande skickas med uttryckliga anrop.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (fältet nås direkt eftersom båda skriptkomponenterna ingår i samma WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` med en byte som anger meddelandetypen |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen samlar skriptkomponenterna `CommsExample` och `AnotherExample` i samma fil. Båda prenumererar på `Networking.OnReceiveMessage` och väljer metod utifrån meddelandets första byte, som anger meddelandetypen. När `CommsExample.DoStuff()` har sänt ut `MSG_NETWORK_EVENT_STUFF` tar `NetworkEventStuff()` hand om det inkommande meddelandet genom att ändra `other.publicBoolean`, anropa `other.RunMethod()` och skicka `MSG_DO_OWNER_STUFF` till spelaren med skrivrätt. CVR har ingen ägare per objekt, och i den aktuella spelbuilden returnerar `Networking.GetInstanceOwner()` ingen faktisk spelare. Därför väljer `GetAuthority()` spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`, så att alla klienter kommer fram till samma spelare. Mönstret beskrivs på sidan om [nätverk](/wasm/networking#authority-patterns).

Lösningen kräver mer kod än Udon-versionen. Eftersom reflektion är avstängd som standard i modulen måste skriptet självt koppla den byte som anger meddelandetypen till rätt metod, utan uppslag på metodnamn. Skriptet packar meddelandena med `BufferWriter` och läser dem med `BufferReader`.

Källfilen är [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
