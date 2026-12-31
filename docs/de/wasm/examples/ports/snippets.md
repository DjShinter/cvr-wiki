---
title: Portierungen von UdonSharp-Beispielen
description: "Sechs kurze UdonSharp-Beispiele der VRChat-Dokumentation und ihre CVR-WASM-Portierungen, vom rotierenden Würfel bis zur Kommunikation zwischen Behaviours."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Diese sechs UdonSharp-Beispiele gehören zu den Grundlagen des Skriptings für VRChat-Welten. Zu jedem Beispiel folgt die entsprechende Portierung für CVR WASM mit einer Erläuterung der Änderungen.

## 1. Rotierender Würfel [#1-spinning-cube]

Der Würfel dreht sich mit 90° pro Sekunde um die Y-Achse. Die Portierung erfordert lediglich einen Wechsel der Basisklasse und ist damit die unkomplizierteste der sechs Umsetzungen. Das Original in UdonSharp sieht folgendermaßen aus.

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

Die Fassung für CVR WASM lautet wie folgt.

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

An die Stelle von `UdonSharpBehaviour` tritt `WasmBehaviour`. Die Klasse muss als `partial` deklariert werden, da das CCK beim Build den zweiten Teil der Klassendefinition generiert.

Quellcode [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Spielereinstellungen [#2-player-settings]

Dieses Beispiel lässt sich inzwischen nahezu unverändert übertragen. Weltskripte in VRChat steuern Sprungimpuls, Geh- und Laufgeschwindigkeit sowie Schwerkraft über `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` und `SetGravityStrength` an `VRCPlayerApi`. CVR stellt unter `LocalPlayer.CharacterController` den lokalen Spielercontroller mit `SetJumpImpulse`, `SetMaxWalkSpeed` und `SetOverrideGravity` bereit. Es gibt dort keinen separaten Setter für die Laufgeschwindigkeit. Die Portierung setzt den Controller außerdem in `OnDestroy` zurück. Zum Vergleich folgen die Aufrufe in UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Die entsprechende Umsetzung mit den verfügbaren Funktionen von CVR WASM lautet wie folgt.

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

`SetOverrideGravity` erwartet den Ausrichtungsmodus als `int`. `0` steht für Auto, `1` für Disabled, `2` für Instantly und `3` für Custom. Das letzte Argument bestimmt die Ausrichtungsgeschwindigkeit im Modus Custom. Diese Spielereinstellungen funktionieren in Welt- und Prop-Skripten. Am Ende des Spielablaufs stellt ein Aufruf von `LocalPlayer.CharacterController.Reset()` die normale Bewegungssteuerung des Spielers wieder her.

Quellcode [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaktion [#3-interact]

Ein Klick auf das GameObject deaktiviert es. In UdonSharp sieht das so aus.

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

CVR stellt kein Override für `Interact()` bereit. Dazu wird dem Objekt die CCK-Komponente `CVRInteractable` mit einer Aktion vom Typ `OnInteractDown` und der Operation `MethodCall` hinzugefügt. Das UnityEvent der Operation verweist auf `OnInteracted`. Diese Methode muss als `public` deklariert und mit `[ExternallyVisible]` versehen sein. Unter [Skriptaufrufe über Unity-Ereignisse](../../unity-events-rewiring.md) ist beschrieben, wie Ereignisse aus dem Inspector Skriptmethoden aufrufen.

Quellcode [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teleportation des Spielers [#4-teleport-player]

Per Klick wird der lokale Spieler zu einem Transform teleportiert. In UdonSharp sieht das so aus.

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

In CVR WASM wird dafür der folgende Code verwendet.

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

`Networking.LocalPlayer.TeleportTo(...)` wird durch `LocalPlayer.CharacterController.TeleportTo(...)` ersetzt. CVR bietet kein Argument für die Ausrichtung beim Spawn. Dafür lässt sich festlegen, ob die Bewegung interpoliert, der Spieler erneut auf den Boden gesetzt und die aktuelle Geschwindigkeit beibehalten werden soll. Der Aufruf wird wie im Interaktionsbeispiel über ein `CVRInteractable` eingerichtet.

Quellcode [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Spielerliste abfragen [#5-get-players]

Das Beispiel listet alle Spieler in der Instanz auf. In UdonSharp sieht das so aus.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

In CVR WASM lautet die Abfrage wie folgt.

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

Die beiden Varianten unterscheiden sich in folgenden Punkten.

| UdonSharp | CVR WASM |
| --- | --- |
| Der Aufrufer legt ein Array in der Größe der maximalen Spielerzahl an. | `Player.GetAllPlayers()` liefert ein neues `Player[]` mit der passenden Länge. |
| Eigenschaft `.displayName` | Methode `.GetUsername()` |
| Leere Einträge explizit überspringen | Es gibt keine leeren Einträge, eine kurze Prüfung auf null verursacht aber kaum Aufwand. |

Mit `Player.GetRemotePlayers()` lassen sich alle Spieler außer dem lokalen Spieler abfragen.

Quellcode [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Kommunikation zwischen Behaviours [#6-cross-behaviour-communication]

Das Udon-Beispiel veranschaulicht vier Fälle: das Lesen eines Felds und den Methodenaufruf an einem anderen Behaviour sowie den Versand einer Nachricht an alle Spieler oder gezielt an den Besitzer (in CVR bestimmt das Skript den zuständigen Spieler). In WASM lassen sich die ersten beiden Fälle mit regulärem C# umsetzen, während die Netzwerkkommunikation explizite Aufrufe erfordert.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (direkter Feldzugriff, da beide Behaviours im selben WASM-Modul liegen) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` mit einem Tag-Byte |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Die Portierung fasst zwei Behaviours (`CommsExample`, `AnotherExample`) in einer Datei zusammen. Beide abonnieren `Networking.OnReceiveMessage` und wählen anhand des Tag-Bytes am Anfang der Nachricht die zugehörige Methode aus. `CommsExample.DoStuff()` sendet `MSG_NETWORK_EVENT_STUFF` an alle Clients. Beim Empfang ändert `NetworkEventStuff()` das Feld `other.publicBoolean`, ruft `other.RunMethod()` auf und sendet `MSG_DO_OWNER_STUFF` an den zuständigen Spieler. Da CVR keine Besitzer pro Objekt kennt und `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler zurückgibt, ermittelt `GetAuthority()` mit `Player.GetAllPlayers()` den Spieler mit der niedrigsten Netzwerk-ID. Damit ergibt sich auf allen Clients dieselbe Zuständigkeit (siehe [Netzwerk](/wasm/networking#authority-patterns)).

Der höhere Codeumfang gegenüber Udon ist erforderlich, weil Reflection im Modul standardmäßig nicht verfügbar ist. Beim Empfang wird daher im eigenen Code anhand des Tag-Bytes die Methode ausgewählt, ohne ihren Namen nachschlagen zu müssen. Nachrichten werden mit `BufferWriter` erstellt und mit `BufferReader` gelesen.

Quellcode [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Funktionstest der Beispiele [#testing-the-snippets]

Jedes Beispiel ist ein Weltskript. Für einen Test wird das Skript einem GameObject in einer Testwelt hinzugefügt, das benötigte `CVR Interactable` bzw. die benötigten Felder werden eingerichtet und im CCK-Builder wird Build & Test ausgewählt. Die Beispiele für den rotierenden Würfel, die Spielereinstellungen, Interaktion und Teleportation zeigen ihre Wirkung unmittelbar. Das Beispiel zur Spielerliste schreibt die Ausgabe ins Spiellog (siehe [Spiellogs](/logs/)). Die Netzwerkkommunikation zwischen Behaviours lässt sich erst mit einem zweiten Client in derselben Instanz beobachten. Für diesen Test muss die Welt hochgeladen werden.
