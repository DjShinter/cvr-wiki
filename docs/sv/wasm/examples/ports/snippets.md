---
title: Porterade kodexempel från UdonSharp
description: "Sex korta UdonSharp-exempel från VRChat-dokumentationen och deras porteringar till CVR WASM, från en roterande kub till kommunikation mellan skriptkomponenter."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Här kan du jämföra de sex UdonSharp-exempel som många börjar med när de lär sig skriva världsskript för VRChat. Varje exempel visas bredvid sin CVR WASM-version, med en kort förklaring av vad som ändrats.

## 1. Roterande kub

Kuben roterar runt Y-axeln med 90°/s. Det här exemplet är enklast att portera eftersom bara basklassen byts ut. Så här ser originalet i UdonSharp ut.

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

Så här ser CVR WASM-versionen ut.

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

Byt `UdonSharpBehaviour` mot `WasmBehaviour` och deklarera klassen som `partial`. Bindningskoden genererar den andra delen av klassen.

Källan finns i [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spelarinställningar

Det här exemplet går nu att portera nästan direkt. I världsskript för VRChat använder du `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` och `SetGravityStrength` på `VRCPlayerApi`. I CVR styr du den lokala spelarfiguren via `LocalPlayer.CharacterController`, som har `SetJumpImpulse`, `SetMaxWalkSpeed` och `SetOverrideGravity`. Det finns ingen separat metod för att sätta löpfarten. Porteringen återställer också styrningen i `OnDestroy`. Så här ser anropen i UdonSharp ut.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Här är den närmaste motsvarigheten i CVR WASM.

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

`SetOverrideGravity` tar orienteringsläget som en `int`. Värdena i spelets `GravitySystem.PlayerAlignmentMode` är `Auto` (0), `Disabled` (1), `Instantly` (2) och `Custom` (3).

Källan finns i [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interagera

När du klickar på ett GameObject inaktiveras det. Så här gör du i UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Så här gör du i CVR WASM.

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

CVR har ingen `Interact()`-metod att åsidosätta. Lägg till CCK-komponenten `CVRInteractable` på objektet med en `OnInteractDown`-åtgärd och en `MethodCall`-operation. Operationens UnityEvent ska anropa `OnInteracted`, som måste vara `public` och märkt med `[ExternallyVisible]`. [Omkoppling av Unity-händelser](../../unity-events-rewiring.md) förklarar hur beständiga anrop når WASM-modulen.

Källan finns i [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportera spelaren

Ett klick teleporterar den lokala spelaren till en transformkomponent. Så här gör du i UdonSharp.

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

Så här gör du i CVR WASM.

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

Byt `Networking.LocalPlayer.TeleportTo(...)` mot `LocalPlayer.CharacterController.TeleportTo(...)`. CVR har inget argument för orientering vid spawn. Du väljer om förflyttningen ska interpoleras, om spelaren ska placeras på marken igen och om den aktuella hastigheten ska behållas. Koppla anropet genom en `CVRInteractable` på samma sätt som i exemplet Interagera.

Källan finns i [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Hämta spelare

Det här exemplet listar alla i instansen. Så här gör du i UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Så här gör du i CVR WASM.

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

Tabellen visar skillnaderna mellan anropen.

| UdonSharp | CVR WASM |
| --- | --- |
| Den anropande koden allokerar en array med plats för det maximala antalet spelare | `Player.GetAllPlayers()` ger en ny `Player[]` med exakt rätt antal platser |
| Egenskapen `.displayName` | Metoden `.GetUsername()` |
| Du hoppar själv över nullvärden | Arrayen har inga tomma platser, men en enkel skyddskontroll kostar lite |

Vill du hämta alla utom dig själv använder du `Player.GetRemotePlayers()`.

Källan finns i [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation mellan skriptkomponenter

Udon-exemplet visar fyra sätt att kommunicera. Du kan läsa ett fält på en annan skriptkomponent, anropa en metod på den, sända ut ett meddelande till alla eller skicka det till ägaren. I CVR väljer skriptet vilken spelare som får skrivrätt. I WASM sköter vanlig C# de två första fallen och du skickar fortfarande nätverksmeddelandena uttryckligen.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkt åtkomst till fältet eftersom båda skriptkomponenterna finns i samma WASM-modul) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + den byte som anger meddelandetypen |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Porteringen samlar två skriptkomponenter (`CommsExample`, `AnotherExample`) i samma fil. Båda prenumererar på `Networking.OnReceiveMessage` och väljer metod utifrån den första byten i meddelandet. `CommsExample.DoStuff()` sänder ut `MSG_NETWORK_EVENT_STUFF`. När meddelandet tas emot ändrar `NetworkEventStuff()` värdet i `other.publicBoolean`, anropar `other.RunMethod()` och skickar `MSG_DO_OWNER_STUFF` till spelaren med skrivrätt. CVR har ingen ägare per objekt och `Networking.GetInstanceOwner()` ger ingen faktisk spelare i det aktuella spelbygget. Därför väljer `GetAuthority()` spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`. Det blir samma spelare på alla klienter (se [Nätverk](/wasm/networking#authority-patterns)).

Det kräver mer kod än Udon-versionen. Reflektion är avstängd som standard i modulen, så när ett nätverksmeddelande kommer in väljer du metod i din egen kod utifrån den byte som anger meddelandetypen. Du bygger meddelanden med `BufferWriter` och läser dem med `BufferReader`.

Källan finns i [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
