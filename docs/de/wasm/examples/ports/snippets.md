---
title: Portierungen von UdonSharp-Beispielen
description: "Sechs kurze UdonSharp-Beispiele aus der VRChat-Dokumentation mit ihren Portierungen für CVR WASM, vom rotierenden Würfel bis zur Kommunikation zwischen Behaviours."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Diese sechs UdonSharp-Beispiele sind typisch für den Einstieg in das Skripting für VRChat-Welten. Neben jedem Original steht die Portierung für CVR WASM mit einer kurzen Erläuterung der Änderungen.

## 1. Rotierender Würfel [#1-spinning-cube]

Der Würfel dreht sich mit 90° pro Sekunde um die Y-Achse. Von den sechs Beispielen lässt sich dieses am leichtesten portieren, da sich nur die Basisklasse ändert. Der folgende Code zeigt das Original in UdonSharp.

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

In CVR WASM sieht die Klasse so aus.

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

Die Portierung ersetzt `UdonSharpBehaviour` durch `WasmBehaviour`. Die Klasse muss als `partial` deklariert sein, weil der Binder den zweiten Teil der Definition generiert.

Der Quellcode steht in [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spielereinstellungen [#2-player-settings]

Das Beispiel lässt sich inzwischen nahezu unverändert portieren. In VRChat stellen Weltskripte Sprungimpuls, Geh- und Laufgeschwindigkeit sowie Schwerkraft mit `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` und `SetGravityStrength` über die API `VRCPlayerApi` ein. In CVR sind am lokalen Spielercontroller (`LocalPlayer.CharacterController`) die Methoden `SetJumpImpulse`, `SetMaxWalkSpeed` und `SetOverrideGravity` verfügbar. Einen eigenen Setter für die Laufgeschwindigkeit gibt es dort nicht. Die Portierung setzt den Spielercontroller außerdem in `OnDestroy` zurück. Zum Vergleich folgen die Aufrufe aus dem UdonSharp-Beispiel.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Die entsprechende Umsetzung in CVR WASM deckt die dort verfügbaren Einstellungen ab.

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

Der Aufruf von `SetOverrideGravity` erwartet den Ausrichtungsmodus als `int`. Im Spiel sind für `GravitySystem.PlayerAlignmentMode` die Werte `Auto` (0), `Disabled` (1), `Instantly` (2) und `Custom` (3) definiert.
 75 Der Quellcode steht in [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaktion [#3-interact]

Das Beispiel aus UdonSharp deaktiviert ein GameObject, sobald es angeklickt wird.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

In CVR WASM übernimmt die folgende Methode die Deaktivierung.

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

Da CVR kein Override für `Interact()` bereitstellt, erhält das GameObject die CCK-Komponente CVR Interactable (Typ `CVRInteractable`) mit dem Trigger On Interact Down (`OnInteractDown`) und der Operation Method Call (`MethodCall`). Das UnityEvent ruft `OnInteracted` auf. Damit die Methode als Ziel zulässig ist, muss sie `public` sein und das Attribut `[ExternallyVisible]` tragen. Die Seite zur [Umleitung von Unity-Ereignissen](../../unity-events-rewiring.md) erläutert, wie persistente Aufrufe den WASM-Gast erreichen.

Der Quellcode steht in [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportation des Spielers [#4-teleport-player]

Im UdonSharp-Beispiel wird der lokale Spieler per Klick zu einem Transform teleportiert.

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

Die Portierung für CVR WASM verwendet dafür den lokalen Spielercontroller.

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

An die Stelle von `Networking.LocalPlayer.TeleportTo(...)` tritt `LocalPlayer.CharacterController.TeleportTo(...)`. CVR kennt kein Argument für die Ausrichtung beim Spawn, bietet aber Einstellungen dafür, ob die Bewegung interpoliert, der Spieler wieder auf den Boden gesetzt und die aktuelle Geschwindigkeit beibehalten wird. Die Anbindung erfolgt wie im Interaktionsbeispiel über das CVR Interactable (Typ `CVRInteractable`).

Der Quellcode steht in [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Abfrage der Spielerliste [#5-get-players]

Die Abfrage in UdonSharp erfasst alle Spieler in der Instanz.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

In CVR WASM genügt dafür der folgende Aufruf mit anschließender Ausgabe.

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

Die folgende Tabelle stellt die beiden Varianten gegenüber.

| UdonSharp | CVR WASM |
| --- | --- |
| Der Aufrufer legt ein Array in der Größe der maximalen Spielerzahl an. | `Player.GetAllPlayers()` liefert ein neues `Player[]`, dessen Länge der aktuellen Spielerzahl entspricht. |
| Eigenschaft `.displayName` | Methode `.GetUsername()` |
| Leere Einträge explizit überspringen | Das Array enthält keine leeren Einträge. Eine kurze Prüfung auf null ist dennoch unproblematisch. |

Für eine Liste ohne den lokalen Spieler eignet sich `Player.GetRemotePlayers()`.

Der Quellcode steht in [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation zwischen Behaviours [#6-cross-behaviour-communication]

Das Udon-Beispiel zeigt, wie sich das Feld eines anderen Behaviours lesen und dessen Methode aufrufen lässt und wie eine Nachricht an alle oder nur an den Besitzer geht. In CVR bestimmt das Skript, welcher Spieler im letzten Fall zuständig ist. Für die ersten beiden Fälle genügen in WASM reguläre C#-Zugriffe, während der Versand von Netzwerknachrichten weiterhin einen eigenen Aufruf erfordert.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkter Feldzugriff, da beide Behaviours zum selben WASM-Modul gehören) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` mit einem Tag-Byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

In der Portierung stehen die beiden Behaviours (`CommsExample`, `AnotherExample`) in derselben Datei. Beide abonnieren `Networking.OnReceiveMessage` und wählen anhand des Tag-Bytes am Anfang der Nachricht die passende Methode. `CommsExample.DoStuff()` sendet `MSG_NETWORK_EVENT_STUFF` an alle. Beim Empfang ändert `NetworkEventStuff()` das Feld `other.publicBoolean`, ruft `other.RunMethod()` auf und sendet `MSG_DO_OWNER_STUFF` an den zuständigen Spieler. Da CVR keinen Besitzer pro Objekt kennt und `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler zurückgibt, wählt `GetAuthority()` aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID. Damit kommen alle Clients zur selben Wahl. Das Verfahren ist unter [Netzwerk](/wasm/networking#authority-patterns) beschrieben.

Der zusätzliche Code ist erforderlich, weil Reflection im WASM-Modul standardmäßig deaktiviert ist. Das Skript ordnet dem Tag-Byte daher direkt die aufzurufende Methode zu, ohne nach deren Namen zu suchen. Zum Schreiben der Nachrichten dient `BufferWriter`, zum Lesen `BufferReader`.

Der Quellcode steht in [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
