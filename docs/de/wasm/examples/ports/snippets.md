---
title: Portierte UdonSharp-Codebeispiele
description: "Sechs kurze UdonSharp-Beispiele aus der VRChat-Dokumentation und ihre Portierungen für CVR WASM, vom rotierenden Würfel bis zur Kommunikation zwischen Behaviours."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Diese sechs kurzen UdonSharp-Beispiele begegnen dir oft beim Einstieg ins Skripting für VRChat-Welten. Zu jedem Beispiel siehst du die Portierung für CVR WASM und erfährst, was sich dabei ändert.

## 1. Rotierender Würfel

Der Würfel dreht sich mit 90° pro Sekunde um die Y-Achse. Dieses Beispiel lässt sich am einfachsten portieren, weil sich nur die Basisklasse ändert. So sieht das Original in UdonSharp aus.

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

So sieht die Version für CVR WASM aus.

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

Aus `UdonSharpBehaviour` wird `WasmBehaviour`. Deklariere die Klasse als `partial`, weil der Binder den zweiten Teil der Klasse generiert.

Den Quellcode findest du in [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spielereinstellungen

Dieses Beispiel lässt sich inzwischen fast direkt übernehmen. In VRChat stellen Weltskripte Sprungimpuls, Geh- und Laufgeschwindigkeit sowie Schwerkraft mit `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` und `SetGravityStrength` auf `VRCPlayerApi` ein. In CVR greifst du über `LocalPlayer.CharacterController` auf den lokalen Spielercontroller zu. Dort gibt es `SetJumpImpulse`, `SetMaxWalkSpeed` und `SetOverrideGravity`. Einen eigenen Setter für die Laufgeschwindigkeit gibt es nicht. Die Portierung setzt den Spielercontroller außerdem in `OnDestroy` zurück. Zum Vergleich siehst du hier die UdonSharp-Aufrufe.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

So setzt du dieselben Einstellungen in CVR WASM so weit wie möglich um.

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

`SetOverrideGravity` erwartet den Ausrichtungsmodus als `int`. Im Spiel sind für `GravitySystem.PlayerAlignmentMode` die Werte `Auto` (0), `Disabled` (1), `Instantly` (2) und `Custom` (3) definiert.

Den Quellcode findest du in [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaktion

Ein Klick auf ein GameObject deaktiviert es. So geht das in UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

So geht es in CVR WASM.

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

In CVR gibt es keinen Override für `Interact()`. Füge dem Objekt die CCK-Komponente `CVRInteractable` mit der Aktion `OnInteractDown` und der Operation `MethodCall` hinzu. Wähle `OnInteracted` als Ziel des UnityEvents und deklariere die Methode als `public` und `[ExternallyVisible]`. Unter [Umleitung von Unity-Ereignissen](../../unity-events-rewiring.md) erfährst du, wie persistente Aufrufe den WASM-Gast erreichen.

Den Quellcode findest du in [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Spieler teleportieren

Ein Klick teleportiert den lokalen Spieler zu einem Transform. So geht das in UdonSharp.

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

So geht es in CVR WASM.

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

Aus `Networking.LocalPlayer.TeleportTo(...)` wird `LocalPlayer.CharacterController.TeleportTo(...)`. In CVR gibt es kein Argument für die Ausrichtung beim Spawn. Du legst fest, ob der Aufruf die Bewegung interpoliert, den Spieler wieder auf den Boden setzt und die aktuelle Geschwindigkeit beibehält. Verbinde den Aufruf wie im Interaktionsbeispiel über ein `CVRInteractable`.

Den Quellcode findest du in [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spieler abfragen

Dieses Beispiel listet alle Spieler in der Instanz auf. So geht das in UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

So geht es in CVR WASM.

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

Die Aufrufe unterscheiden sich in diesen Punkten.

| UdonSharp | CVR WASM |
| --- | --- |
| Der Aufrufer legt ein Array für die maximale Spielerzahl an. | `Player.GetAllPlayers()` liefert ein neues `Player[]`, das genau zur Spielerzahl passt. |
| Eigenschaft `.displayName` | Methode `.GetUsername()` |
| Leere Einträge von Hand überspringen | Das Array hat keine leeren Einträge. Eine kurze Prüfung auf null ist trotzdem möglich. |

Wenn du alle außer dir selbst abfragen willst, verwende `Player.GetRemotePlayers()`.

Den Quellcode findest du in [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation zwischen Behaviours

Das Udon-Beispiel zeigt vier Fälle. Es liest das Feld eines anderen Behaviours, ruft dessen Methode auf, sendet an alle und sendet gezielt an den Besitzer. In CVR bestimmt dein Skript, welcher Spieler für den letzten Fall zuständig ist. Die beiden ersten Fälle sind in WASM gewöhnliche C#-Zugriffe. Nachrichten über das Netzwerk sendest du weiterhin ausdrücklich.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkter Feldzugriff, da beide Behaviours im selben WASM-Modul liegen) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` und ein Tag-Byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Die Portierung legt zwei Behaviours (`CommsExample`, `AnotherExample`) in derselben Datei ab. Beide abonnieren `Networking.OnReceiveMessage` und wählen anhand des ersten Bytes die passende Methode. `CommsExample.DoStuff()` sendet `MSG_NETWORK_EVENT_STUFF` an alle. Beim Empfang ändert `NetworkEventStuff()` den Wert von `other.publicBoolean`, ruft `other.RunMethod()` auf und sendet `MSG_DO_OWNER_STUFF` an den zuständigen Spieler. CVR kennt keinen Besitzer pro Objekt, und `Networking.GetInstanceOwner()` liefert im aktuellen Spielbuild keinen echten Spieler. Deshalb wählt `GetAuthority()` aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID. So fällt die Wahl auf jedem Client gleich aus. Unter [Netzwerk](/wasm/networking#authority-patterns) findest du das Verfahren im Detail.

Die WASM-Version braucht dafür mehr Code. Reflection ist im Modul standardmäßig deaktiviert. Deshalb sucht dein Code keine Methoden nach Namen, sondern ordnet jedem Tag-Byte selbst eine Methode zu. Mit `BufferWriter` baust du die Nachrichten auf, und mit `BufferReader` liest du sie wieder aus.

Den Quellcode findest du in [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
