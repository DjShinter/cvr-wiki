---
title: UdonSharp und CVR WASM im Vergleich
description: "Referenz für VRChat-Creator, die UdonSharp-Skripte auf CVR WASM portieren. Sie zeigt, wie sich Basisklassen, Ereignisse, Netzwerk, Besitz und Eingaben übertragen lassen."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Wenn du aus VRChat kommst, kannst du vieles von dem weiterverwenden, was du über UdonSharp weißt. UdonSharp kompiliert eine eingeschränkte Teilmenge von C# zu Udon-Bytecode für VRChat. CVR WASM unterstützt mehr C#-Sprachfunktionen, kompiliert den Code mit NativeAOT zu WebAssembly und führt ihn in Wasmtime aus. In beiden Fällen leitest du dein Skript von einer Behaviour-Basisklasse ab. Beide bieten eine API nach Art von `Player`, Ereignisse für Spieler, Props und Welten sowie Nachrichten übers Netzwerk.

Zwei Unterschiede sind beim Portieren besonders wichtig. Udon synchronisiert Felder für dich. In WASM verschickst du für jeden gemeinsamen Zustand selbst Nachrichten. WASM unterstützt außerdem Generics, LINQ, Vererbung, try/catch und binäre Serialisierung. In Udon stehen dir diese Sprachmittel in dieser Form nicht zur Verfügung. Die Tabellen zeigen dir die Entsprechungen, damit du dein Skript Stück für Stück portieren kannst.

Der Vergleich basiert auf UdonSharp (https://github.com/vrchat-community/UdonSharp) und auf den Stub-Klassen `CVR` und `WasmScripting` (`Assembly-CSharp.dll`) aus dem CCK-WASM-Paket.

## Architektur im Überblick

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (erfordert `partial`) |
| Laufzeitumgebung | Eigene, stapelbasierte Udon-VM | Wasmtime 34 mit Epochenunterbrechung |
| Sprachumfang | Teilmenge von C#. Keine Generics, größtenteils keine Delegates, kein LINQ und kein try/catch | Vollständiges C# über NativeAOT (Generics, LINQ, try/catch und async auf einem Thread) |
| Ausgabe nach dem Kompilieren | Udon-Assembly in einem `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Skriptanzahl pro Objekt | Ein `UdonSharpBehaviour` pro Komponente | Eine VM pro Wurzelobjekt (Avatar, Prop oder Welt), die sich mehrere Behaviours teilen |
| Reflection | Über vom Compiler erzeugte Stubs nachgebildet | Standardmäßig deaktiviert (`<IlcDisableReflection>true</IlcDisableReflection>`), pro Projekt aktivierbar |
| Threads | Ein Thread | Ein Thread (WASM-Threads sind deaktiviert) |

Mehr zu CVR findest du unter [Architektur](architecture.md), [Laufzeitzyklus](runtime-lifecycle.md) und [Ein WASM-Skript schreiben](authoring.md).

## Basisklassen im Vergleich

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Leicht zu vergessen ist `partial`. Unterklassen von `WasmBehaviour` brauchen es, weil der Quellcodegenerator einen weiteren Teil der Klasse mit dem Code für die Serialisierung erzeugt (siehe [Ein WASM-Skript schreiben](authoring.md#create-a-behaviour)).

## Konzepte

| Konzept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokaler Spieler | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andere Spieler | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Anzeigename des Spielers | `player.displayName` | `player.GetUsername()` |
| Dauerhafte Benutzer-ID | `player.userId` (für die öffentliche Nutzung veraltet, über Sitzungen hinweg nicht stabil) | `player.GetUserId()`, erfordert die Weltberechtigung `AccessUserIdentity` |
| Netzwerk-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Welt / Szene | `VRC.SDKBase.Utilities.IsValid(...)` | Aus einem Weltskript gilt für die Szene immer der Geltungsbereich „Self“. Getter für die Welt findest du in `CVR.World`. |
| Ist der Spieler der Besitzer? | `Networking.IsOwner(gameObject)` oder `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Einzelne GameObjects haben keinen Besitzer. In einer Welt ermittelt jeder Client denselben zuständigen Spieler anhand der niedrigsten Netzwerk-ID (siehe [Zuständigkeit für den gemeinsamen Zustand](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` liefert im aktuellen Spielbuild keinen echten Spieler. In einem Prop prüfst du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (der Spieler, der das Prop gespawnt hat). |
| Besitz übertragen | `Networking.SetOwner(player, gameObject)` | Keine eingebaute Entsprechung. Wenn die niedrigste Netzwerk-ID über die Zuständigkeit entscheidet, wechselt sie in `OnPlayerLeft` automatisch, sobald der zuständige Spieler die Instanz verlässt. |
| Log | `Debug.Log(...)` | `Debug.Log(...)` (manuell gebunden durch `WasmScripting.Bindings.Manual.DebugLinks`) |

Die vollständige Spieler-API findest du unter [Player in den CVR-Hostfunktionen](api/cvr-bindings.md#player). Die Regeln für Besitzer und Geltungsbereich stehen unter [Berechtigungen](permissions.md).

## Ereignisrückrufe

| UdonSharp-Ereignis | Entsprechung in CVR WASM | Hinweise |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Dieselben Namen | In WASM gibt es außerdem `PostUpdate`, `PostLateUpdate` und `PostFixedUpdate`. Sie laufen nach den Systemen von Unity und CVR (siehe [Ausführungsreihenfolge](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Dieselben Namen | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Anderer Parametertyp |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Achte auf die Endung `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR übergibt nur den Spieler. Welcher Trigger ausgelöst hat, erfährst du so nicht. Verwende für Ereignisse pro Trigger die Unity-Methode `OnTriggerEnter(Collider)` (siehe [Spielerereignisse](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Identisch | Unity-Physikereignis mit identischem Verhalten |
| `OnCollisionEnter(Collision)` | Identisch | |
| `OnPickup`, `OnDrop` (VRCPickup) | Keine direkte Entsprechung | CVR verbindet Interaktionen über `CVRPointer` oder `CVRInteractable` mit persistenten UnityEvents. |
| `OnPreSerialization`, `OnDeserialization` | Keine Entsprechung | Udon synchronisiert automatisch. In CVR sendest und empfängst du Nachrichten ausdrücklich über `Networking.SendMessage` und `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` ist vorhanden, aber `Networking.GetInstanceOwner()` liefert im aktuellen Spielbuild keinen echten Spieler. Lege den zuständigen Spieler anhand der niedrigsten Netzwerk-ID fest und übergib die Zuständigkeit in `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: Frage in `Update` den Wert von `CVRInput.GetButtonDown(CVRButton.Jump)` ab oder registriere einen Handler für `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Keine direkte Entsprechung | Lies `LocalPlayer.PlayerObject.GetCurrentHeight()` und vergleiche den Wert selbst mit dem vorherigen. |
| `OnStationEntered(VRCPlayerApi)` | Keine direkte Entsprechung | CVR verwendet Sitzkomponenten und hat keine eingebaute Station-API. |
| `VRCPlayerApi.IsUserInVR()` | Keine direkte Bindung. `LocalPlayer.GetPlaySpaceOffset()` liefert einen Anhaltspunkt. `PlayerSetup.GetPlayerPlaySpaceOffset` gibt bei `isUsingVr == false` den Wert `Vector3.zero` zurück. Am Desktop bekommst du also immer den Nullvektor. In VR weicht der Wert davon ab, sobald sich der Spieler im VR-Spielbereich bewegt. Steht ein VR-Spieler regungslos genau im Tracking-Mittelpunkt, bekommst du ebenfalls den Nullvektor. |

Die vollständige Übersicht der CVR-Ereignisse findest du unter [Ereignisse](events.md).

## Netzwerk

Bei der Synchronisierung übers Netzwerk unterscheiden sich Udon und CVR am stärksten.

### So synchronisiert Udon Zustandsdaten

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon kümmert sich um das Übertragungsformat, den Zeitpunkt der Serialisierung und die Synchronisierung für später beitretende Spieler. In CVR schreibst du diesen Teil selbst.

### So synchronisiert CVR Zustandsdaten

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

Du legst das Protokoll fest, wählst den SendType und prüfst, ob der Absender der zuständige Spieler ist. Das CVR-Team sieht darin einen Vorteil, weil der Bandbreitenbedarf planbar bleibt und das Spiel keine zusätzlichen Daten im Hintergrund überträgt. Dafür brauchst du mehr eigenen Code. Das Beispiel [Vernetzter Klickzähler](examples/06-networked-counter.md) zeigt die vollständige Umsetzung. Unter [BufferReader und BufferWriter](api/buffer-reader-writer.md) steht, wie du Daten verpackst. Unter [Netzwerk](networking.md) findest du die Limits und die Regeln dafür, wann Nachrichten verworfen werden.

### Besitzmodell

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Geltungsbereich | Pro `GameObject` | Kein eingebauter Besitz pro Objekt. Dein Skript wählt einen zuständigen Spieler für die ganze Instanz. |
| Besitz übernehmen | `Networking.SetOwner(player, gameObject)` | Keine direkte Übernahme. Zuständig ist der Spieler mit der niedrigsten Netzwerk-ID. |
| Besitz abgeben | Automatisch beim Trennen der Verbindung | Automatisch beim Trennen der Verbindung. In `OnPlayerLeft` übernimmt der Spieler mit der danach niedrigsten Netzwerk-ID. |
| Besitz abfragen | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Eigene Hilfsfunktionen `GetAuthority()` und `IsAuthority()` auf Basis von `Player.GetAllPlayers()` |
| Ereignis beim Wechsel der Zuständigkeit | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Übergib den Spieler, der die Instanz verlässt, damit ihn die Auswahl überspringt. |

CVR hat einen Instanzbesitzer, aber im aktuellen Spielbuild kannst du ihn über die Skript-API nicht abfragen. `Networking.GetInstanceOwner()` ist ein Platzhalter, der keinen echten Spieler zurückgibt. `OnInstanceOwnerChange` wird nur bei einem Wechsel ausgelöst. Beides eignet sich daher nicht, um die Zuständigkeit festzulegen. Unter [Zuständigkeit für den gemeinsamen Zustand](networking.md#authority-patterns) findest du die Hilfsfunktion, die stattdessen die niedrigste Netzwerk-ID verwendet. Netzwerk-IDs sind auf allen Clients gleich. Die Reihenfolge in `Player.GetAllPlayers()` kann dagegen abweichen. Vergib Rollen deshalb nie nach der Listenposition.

Ob dir ein Prop gehört, prüfst du mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Ist die Bedingung erfüllt, hast du das Prop gespawnt. Bei Avatarskripten setzt der aktuelle Client den Besitzerkontext auf `None` (siehe [Berechtigungen](permissions.md)).

### Eigene Ereignisse zwischen Clients

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Wenn die Nachricht nur an den zuständigen Spieler gehen soll, ermittle ihn mit deiner Hilfsfunktion `GetAuthority()` und übergib `new short[] { owner.GetNetworkId() }` als `playerIds`.

## Eingabe

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (läuft in U#, ist in VRC aber eingeschränkt) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC-Eingabeereignisse (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lies `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` und weitere Werte in `Update`. |
| Eingabe über `UdonInputEventArgs.floatValue` setzen | Schreibe mit `CVRInput.SetMovement(...)`. Das wirkt sich nur in Weltskripten aus. |

Unter [CVR-Eingabe](api/cvr-input.md) steht, wie die beiden Speicherpuffer zusammenspielen und welche Skripte Eingaben schreiben dürfen.

## Speicherung

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Dauerhafter Spielstand pro Welt | Keine eingebaute Lösung. Als Umweg dienen URL/VRCString und externe Dienste. | `WasmScripting.FileStorage`: nur für Welten, mit Speicherkontingent pro Welt und verschlüsselter Ablage auf dem Datenträger |
| Dauerhafte Speicherung pro Spieler | Keine eingebaute Lösung | Wie oben. Teile die Daten in deiner Speicherdatei anhand von `Player.GetUserId()` nach Spielern auf. |
| Zustand während der Sitzung | Felder mit `[UdonSynced]` | `[WasmSerialized]` an privaten Feldern und `Networking.SendMessage` zur Synchronisierung zwischen Clients |

Wenn du Daten innerhalb einer Welt dauerhaft speichern willst, ist der CVR-Dateispeicher dafür direkt nutzbar. Siehe [Dateispeicher](file-storage.md) und die Beispiele für ein [Idle-Spiel](examples/world/idle.md) und ein [Rollenspiel](examples/world/rpg.md).

## HTTP und externe Ein- und Ausgabe

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webanfragen | `VRCImageDownloader` / `VRCStringDownloader`, mit Einschränkungen und nur für freigegebene Domains | Dieser Spielbuild bietet keine HTTP-Hostfunktion. Die Weltberechtigungen `HttpApiAllowed` und `HttpAllowedDomains` werden bereits gespeichert. Siehe [Weltberechtigungen](world-permissions.md). |
| Texturen von einer URL laden | `VRCImageDownloader.DownloadImage` | Noch nicht möglich. Liefere die Texturen mit der Welt aus. |
| Raw Sockets | Nicht möglich | Nicht möglich |

## Sprachfunktionen

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Teilweise. Nur eingebaute generische Typen, keine eigenen. | Vollständig unterstützt (über NativeAOT) |
| LINQ | Nicht unterstützt | Vollständig unterstützt |
| `try` / `catch` / `finally` | Eingeschränkt oder deaktiviert | Vollständig unterstützt. Ausnahmen werden über die WASM-Grenze an den Host zurückgegeben. |
| `async` / `await` | Nicht unterstützt | Auf C#-Ebene unterstützt, aber nur auf einem Thread. Fortsetzungen laufen im selben Aufruf. |
| Eigene Klassen, die keine Behaviours sind | Mit `[System.Serializable]` und unter bestimmten Voraussetzungen | Mit `[WasmSerialized]` an der Klasse. Für Felder gelten die üblichen Regeln der Serialisierung. |
| Schnittstellen | Nicht unterstützt | Unterstützt |
| Vererbung | Nur direkte Unterklassen von `UdonSharpBehaviour`, keine abstrakten Zwischenklassen | Beliebige Vererbungsketten, auch mit abstrakten Zwischenklassen |
| `struct` | Teilweise unterstützt | Vollständig unterstützt, einschließlich readonly structs und record structs |
| Delegates / `Action` / `Func` | Nicht unterstützt | Unterstützt |
| Unsafe-Code / Pointer | Nicht unterstützt | Nicht unterstützt. WASM blockiert den Zugriff über rohe Pointer. |
| Reflection | Nur für `GetProgramVariable` und `SendCustomEvent` nachgebildet | Standardmäßig deaktiviert (`IlcDisableReflection=true`), pro Projekt aktivierbar |
| `Span<T>` / `ReadOnlySpan<T>` | Nicht unterstützt | Vollständig unterstützt und in der gesamten Sandbox im Einsatz |

Wenn du in UdonSharp an eine Sprachgrenze stößt, funktioniert die normale C#-Variante meist in WASM. Umgekehrt kommt das seltener vor.

## Attribute

| UdonSharp-Attribut | Entsprechung in CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Keine Entsprechung. Synchronisiere selbst über Netzwerknachrichten. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Entfällt |
| `[FieldChangeCallback("PropertyName")]` | Kapsle das Feld selbst in einer Eigenschaft und führe die Zusatzlogik in deren Setter aus. |
| `[RecursiveMethod]` | Überflüssig, weil WASM normale Rekursion unterstützt. |
| `[SerializeField]` | Funktioniert wie in Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Unterstützt. Die Attribute werden aus dem WASM-Modul entfernt, wenn `UNITY_EDITOR_ATTRIBUTES` in den Präprozessorsymbolen des Projekts fehlt. Siehe [Verfügbare Attribute](api/available-attributes.md). |
| `[ExternallyVisible]` | Pflicht für jede Methode, die der Host über ihren Namen aufruft, etwa für persistente UnityEvent-Listener (Button.onClick usw.), `CVRInteractable` und Animationsereignisse. Fehlt das Attribut, bleibt der Aufruf ohne Wirkung und ohne Fehlermeldung. Bei Lebenszyklusereignissen (`Start`, `Update`, ...) und Spielereignissen (`OnPlayerJoined`, `OnPlayerLeft`, ...) ist es überflüssig. Der Host findet sie anhand der Enum-Namen. Siehe [Umleitung von Unity-Ereignissen](unity-events-rewiring.md#externallyvisible-is-required). |

## Häufige Muster beim Portieren

### Zähler mit manueller Synchronisierung

Udon:

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR (zuständig ist der Spieler mit der niedrigsten Netzwerk-ID):

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

Im Beispiel [Vernetzter Klickzähler](examples/06-networked-counter.md) findest du die vollständige CVR-Version zum Vergleichen.

### Spielstandsanzeige mit Spielerliste

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` funktioniert in Welten, Props und Avataren. Wenn du die Liste vorhältst, aktualisiere sie bei den Spielereignissen `OnPlayerJoined` und `OnPlayerLeft`. So musst du sie nicht laufend abfragen.

### Station und Sitz

Udon hat eingebaute Stationen (`VRCStation`). In CVR verwendest du die Sitzkomponenten des CCK (`CVRSeat`) und verbindest sie über UnityEvents mit einem `WasmBehaviour`. Die Sitzkomponente übernimmt das Hinsetzen. Dein WASM-Skript reagiert nur auf das UnityEvent.

## Was sich nur mit Anpassungen portieren lässt

| Udon-Funktion | Umsetzung in CVR |
| --- | --- |
| Glättung bei der Synchronisierung in Udon | `[UdonSynced(UdonSyncMode.Linear)]` und `Smooth` interpolieren synchronisierte Float-Werte. In CVR interpolierst du selbst anhand der lokalen Zeit und der empfangenen Zustandsdaten. |
| Interaktionssystem von VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR verwendet die CCK-Komponenten `CVRPointer` und `CVRInteractable`, die du über persistente UnityEvents verknüpfst. |
| Stationen | CVR hat keine eingebauten Stationen. Verwende die Sitzkomponenten des CCK. |
| Quest-Kompatibilität in VRChat | WASM-Skripte werden auf allen Plattformen identisch ausgeliefert. Es gibt keine plattformspezifischen Varianten. |
| Inhalte von URLs laden | CVR hat schon die Flags für die Weltberechtigungen, aber noch keine HTTP-Bindung. Liefere Inhalte, die du bisher heruntergeladen hast, vorerst mit der Welt aus. |
| `OnPlayerHeldItemPickupDrop` | Keine Entsprechung. |

## Was CVR zusätzlich bietet

| Funktion | Was du damit machen kannst |
| --- | --- |
| `FileStorage` | Spielstände pro Welt dauerhaft speichern. |
| Größerer C#-Sprachumfang | Generics, LINQ, async und try/catch ohne Einschränkungen verwenden. |
| Ereignisse für einzelne Ausführungsphasen | Mit `PostUpdate`, `PostLateUpdate` und `PostFixedUpdate` Code nach allen Systemen von Unity und CVR ausführen. |
| `BufferWriter` / `BufferReader` | Netzwerknachrichten kompakt binär verpacken. |
| `WorldPermissions`-API | Spieler um Freigaben für Benutzeridentität, HTTP und Speicherkontingent bitten. |
| `CVRInput` mit Schreibzugriff (nur für Weltskripte) | Die Eingabe des lokalen Spielers per Skript steuern. |
| Eine VM pro Wurzelobjekt | Hunderte Behaviours in einer Welt koordinieren und Zustand teilen, ohne für jede Komponente eine eigene VM zu brauchen. |
| Serialisierung per Quellcodegenerator | Kompakter serialisieren als mit Udons Reflection-basierter Synchronisierung. |

## Lässt sich die Portierung automatisieren?

Ein automatischer Codeübersetzer von UdonSharp nach WASM ist kaum praktikabel, weil sich die Laufzeitumgebungen grundlegend unterscheiden. Für den Besitz pro GameObject in Udon gibt es in WASM keine direkte Entsprechung. Je nach Skript kannst du den Spieler mit der niedrigsten Netzwerk-ID oder den Spieler, der das Prop gespawnt hat, zum zuständigen Spieler machen oder die Zuständigkeit per Peer-to-Peer verteilen. Für jedes Feld mit `[UdonSynced]` musst du außerdem festlegen, wie oft du sendest, ob du Änderungen oder ganze Snapshots überträgst und wie du später beitretende Spieler auf denselben Stand bringst. Das kann ein Übersetzer nicht aus dem Code ableiten. Die umgekehrte Richtung kann ebenfalls scheitern, sobald der WASM-Code Generics, LINQ oder try/catch verwendet, weil diese Funktionen in Udon deaktiviert sind.

Portiere das Skript von Hand und zieh diese Seite und die Beispiele heran. In den [Beispielen](/wasm/examples/) findest du Muster, die du aus Udon kennst, darunter einen Klickzähler, rundenbasierte Spiele, übers Netzwerk synchronisierte Zustände und Dateispeicher. Der [Skriptvalidator](validator.mdx) meldet typische Fehler beim Umstieg von UdonSharp, etwa falsche Eigenschaftszugriffe (`player.displayName` statt `player.GetUsername()`), Aufrufe zur Besitzverwaltung und Typen ohne Bindung.

## Siehe auch

Unter [Architektur](architecture.md) steht, wie die WASM-Laufzeitumgebung aufgebaut ist. Unter [Berechtigungen](permissions.md) findest du die Aufteilung zwischen den Linkern und die Prüfungen von Besitzer und Geltungsbereich. [Ereignisse](events.md) führt alle Ereignisse mit ihren Signaturen auf, und [Netzwerk](networking.md) beschreibt das Senden und Empfangen von Nachrichten. Die [Beispiele](/wasm/examples/) enthalten direkt testbare Lösungen für häufige Aufgaben beim Skripting. Unter [Nicht verfügbare APIs](api/not-exposed.md) findest du die Funktionen, die die CVR-Sandbox nicht zulässt.
