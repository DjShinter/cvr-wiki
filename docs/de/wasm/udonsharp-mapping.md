---
title: Portierungsreferenz für UdonSharp und CVR WASM
description: "Zuordnung von Basisklassen, Ereignissen, Netzwerkfunktionen, Besitz und Eingaben bei der Portierung von UdonSharp aus VRChat auf CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Vieles aus der Skripterstellung mit UdonSharp in VRChat lässt sich auf CVR WASM übertragen. UdonSharp übersetzt eine eingeschränkte Teilmenge von C# in Udon-Bytecode für VRChat, während CVR WASM einen größeren Teil der Sprache mit NativeAOT zu WebAssembly kompiliert und den Code in Wasmtime ausführt. In beiden Systemen erben Skripte von einer Behaviour-Basisklasse und können auf eine API nach dem Muster von `Player`, auf Ereignisse für Spieler, Props und Welten sowie auf Netzwerknachrichten zugreifen.

Für die Portierung sind zwei Unterschiede besonders wichtig. Während Udon die Synchronisierung von Feldern übernimmt, muss in WASM jeder gemeinsame Zustand über explizite Nachrichten synchronisiert werden. Außerdem unterstützt WASM Generics, LINQ, Vererbung, try/catch und binäre Serialisierung, die in dieser Form in Udon fehlen. Die folgenden Tabellen stellen die Entsprechungen für eine schrittweise Portierung gegenüber.

Als Grundlage dienen UdonSharp (https://github.com/vrchat-community/UdonSharp) und die Stub-Klassen `CVR` und `WasmScripting` (`Assembly-CSharp.dll`), die das WASM-Paket des CCK mitliefert.

## Architekturübersicht [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` mit vorgeschriebenem `partial` |
| Laufzeitumgebung | Eigene, stapelbasierte Udon-VM | Wasmtime 34 mit Epochenunterbrechung |
| Sprachumfang | C#-Teilmenge ohne Generics, LINQ und try/catch, weitgehend auch ohne Delegates | Vollständiges C# über NativeAOT, einschließlich Generics, LINQ, try/catch und async auf einem Thread |
| Kompilierungsergebnis | Udon-Assembly, gespeichert in einem `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Skripte je Objekt | Ein `UdonSharpBehaviour` pro Komponente | Eine VM pro Wurzelobjekt eines Avatars, Props oder einer Welt, die von mehreren Behaviours gemeinsam genutzt wird |
| Reflection | Durch vom Compiler erzeugte Stubs nachgebildet | Standardmäßig deaktiviert (`<IlcDisableReflection>true</IlcDisableReflection>`), für einzelne Projekte aktivierbar |
| Threads | Ein Thread | Ein Thread, da WASM-Threads deaktiviert sind |

Die Seiten [Architektur](architecture.md), [Laufzeitzyklus](runtime-lifecycle.md) und [Skripterstellung](authoring.md) erläutern diese Aspekte für CVR im Detail.

## Basisklassen im Vergleich [#base-class-mapping]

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

Bei der Portierung ist `partial` erforderlich, weil der Quellcodegenerator für jede von `WasmBehaviour` abgeleitete Klasse eine weitere Teildeklaration mit dem nötigen Serialisierungscode erzeugt (siehe [Skripterstellung](authoring.md#create-a-behaviour)).

## Grundbegriffe und API-Entsprechungen [#concepts]

| Konzept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokaler Spieler | `Networking.LocalPlayer` liefert `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` liefert `CVR.Player` |
| Andere Spieler | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Anzeigename des Spielers | `player.displayName` | `player.GetUsername()` |
| Dauerhafte Benutzer-ID | `player.userId` (in der öffentlichen Version veraltet und über Sitzungsgrenzen hinweg nicht stabil) | `player.GetUserId()` erfordert die Weltberechtigung `AccessUserIdentity` |
| Netzwerk-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Welt und Szene | `VRC.SDKBase.Utilities.IsValid(...)` | Für ein Weltskript liegt die Szene immer im Geltungsbereich „Self“. Die Getter für die Welt stehen in `CVR.World`. |
| Abfrage des Besitzers | `Networking.IsOwner(gameObject)` oder `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Es gibt keinen Besitz pro GameObject. In Welten bestimmen alle Clients anhand der niedrigsten Netzwerk-ID unabhängig voneinander denselben zuständigen Spieler (siehe [Zuständigkeit für den gemeinsamen Zustand](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` liefert im aktuellen Spiel-Build keinen tatsächlichen Spieler. Bei Props trifft `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` auf den Spieler zu, der das Prop gespawnt hat. |
| Besitzübertragung | `Networking.SetOwner(player, gameObject)` | Keine eingebaute Entsprechung. Wenn sich die Zuständigkeit nach der niedrigsten Netzwerk-ID richtet, wechselt sie in `OnPlayerLeft` automatisch, sobald der bisher zuständige Spieler die Instanz verlässt. |
| Logausgabe | `Debug.Log(...)` | `Debug.Log(...)` (manuell über `WasmScripting.Bindings.Manual.DebugLinks` angebunden) |

Die vollständige Spieler-API ist unter [Player in den CVR-Hostfunktionen](api/cvr-bindings.md#player) dokumentiert. Die Seite [Berechtigungen](permissions.md) erläutert die Regeln für Besitzer und Geltungsbereiche.

## Ereignisse und ihre Entsprechungen [#event-callbacks]

| UdonSharp-Ereignis | Entsprechung in CVR WASM | Verhalten und Hinweise |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Gleichnamig | WASM bietet zusätzlich `PostUpdate`, `PostLateUpdate` und `PostFixedUpdate` an, um Code nach den Systemen von Unity und CVR auszuführen (siehe [Ausführungsreihenfolge](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Gleichnamig | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Abweichender Parametertyp |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Abweichender Name mit der Endung `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR übergibt nur den Spieler, sodass sich der auslösende Trigger aus dem Argument nicht ermitteln lässt. Für Ereignisse am jeweiligen Trigger eignet sich Unitys `OnTriggerEnter(Collider)` (siehe [Spielerereignisse](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Gleichnamig | Unity-Physikereignis mit identischem Verhalten |
| `OnCollisionEnter(Collision)` | Gleichnamig | |
| `OnPickup`, `OnDrop` (VRCPickup) | Keine direkte Entsprechung | In CVR werden Interaktionen über `CVRPointer` bzw. `CVRInteractable` und persistente UnityEvents eingerichtet. |
| `OnPreSerialization`, `OnDeserialization` | Keine Entsprechung | Udon synchronisiert automatisch, während CVR explizite Netzwerknachrichten über `Networking.SendMessage` und `OnReceiveMessage` verwendet. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Zwar gibt es `OnInstanceOwnerChange(CVR.Player)`, doch `Networking.GetInstanceOwner()` liefert im aktuellen Spiel-Build keinen tatsächlichen Spieler. Daher wird die Zuständigkeit anhand der niedrigsten Netzwerk-ID bestimmt und bei `OnPlayerLeft` übertragen. |
| `OnInputJump(bool, UdonInputEventArgs)` | Über `CVRInput` lässt sich in `Update` der Wert von `CVRInput.GetButtonDown(CVRButton.Jump)` abfragen. Alternativ kann ein Ereignishandler für `OnInputReady` registriert werden. |
| `OnAvatarEyeHeightChanged` | Keine direkte Entsprechung | Eine Änderung lässt sich erkennen, indem der Rückgabewert von `LocalPlayer.PlayerObject.GetCurrentHeight()` mit dem zuvor erfassten Wert verglichen wird. |
| `OnStationEntered(VRCPlayerApi)` | Keine direkte Entsprechung | CVR stellt dafür Sitzkomponenten bereit. Eine integrierte API für Stationen gibt es nicht. |
| `VRCPlayerApi.IsUserInVR()` | Für diese Methode gibt es keine direkte API-Bindung. `LocalPlayer.GetPlaySpaceOffset()` liefert einen Anhaltspunkt, da `PlayerSetup.GetPlayerPlaySpaceOffset` bei `isUsingVr == false` immer `Vector3.zero` zurückgibt. Im Desktop-Modus ergibt sich damit stets der Nullvektor, während der Wert im VR-Modus nach einer Bewegung im VR-Spielbereich davon abweicht. Ein VR-Spieler, der regungslos genau im Mittelpunkt des Trackings steht, liefert ebenfalls den Nullvektor. |

Die Seite [Ereignisse](events.md) listet alle CVR-Ereignisse auf.

## Netzwerk [#networking]

Die größten Unterschiede zwischen beiden Systemen liegen in der Synchronisierung über das Netzwerk.

### Synchronisierung von Zustandsdaten in Udon [#networked-state-udons-approach]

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

Udon bestimmt das Übertragungsformat und den Zeitpunkt der Serialisierung und synchronisiert den Zustand auch für später beitretende Spieler. In CVR muss das Skript alle drei Aufgaben übernehmen.

### Synchronisierung von Zustandsdaten in CVR [#networked-state-cvrs-approach]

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

Das Skript legt das Protokoll und den SendType fest und prüft, ob die Nachricht vom zuständigen Spieler stammt. Aus Sicht des CVR-Teams bleibt der Bandbreitenbedarf dadurch vorhersehbar, weil keine weiteren Übertragungen im Hintergrund anfallen. Dafür ist mehr eigener Code nötig. Das Beispiel [Klickzähler mit Netzwerksynchronisierung](examples/06-networked-counter.md) enthält die vollständige Umsetzung. [BufferReader und BufferWriter](api/buffer-reader-writer.md) erläutert das Packen der Nutzdaten, und [Netzwerk](networking.md) beschreibt die Grenzwerte und die Bedingungen, unter denen Nachrichten verworfen werden.

### Besitzmodell [#ownership-model]

| Vorgang | UdonSharp | CVR WASM |
| --- | --- | --- |
| Ebene der Zuständigkeit | Pro `GameObject` | Keine eingebaute Zuweisung. Das Skript bestimmt einen zuständigen Spieler für die gesamte Instanz. |
| Besitzübernahme | `Networking.SetOwner(player, gameObject)` | Keine direkte Übernahme möglich. Zuständig ist der Spieler mit der niedrigsten Netzwerk-ID. |
| Besitzaufgabe | Implizit beim Trennen der Verbindung | Implizit beim Trennen der Verbindung. In `OnPlayerLeft` übernimmt der verbleibende Spieler mit der niedrigsten Netzwerk-ID. |
| Abfrage | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Selbst implementierte Hilfsmethoden `GetAuthority()` und `IsAuthority()` auf Grundlage von `Player.GetAllPlayers()` |
| Ereignis beim Zuständigkeitswechsel | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Der Spieler, der die Instanz verlässt, wird übergeben und bei der Auswahl übersprungen. |

CVR hat einen Instanzbesitzer, den die Skript-API im aktuellen Spiel-Build jedoch nicht abfragen kann. `Networking.GetInstanceOwner()` ist ein Platzhalter ohne tatsächlichen Spieler als Rückgabewert, und `OnInstanceOwnerChange` wird nur bei einem Wechsel ausgelöst. Beide eignen sich daher nicht, um die Zuständigkeit zu bestimmen. Die [Muster für die Zuständigkeit](networking.md#authority-patterns) beschreiben die Hilfsmethode, die stattdessen die niedrigste Netzwerk-ID verwendet. Da die Netzwerk-IDs auf allen Clients gleich sind, die Reihenfolge von `Player.GetAllPlayers()` aber abweichen kann, dürfen Rollen nie anhand der Listenposition vergeben werden.

Für ein Prop zeigt `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` an, dass der lokale Spieler es selbst gespawnt hat. Bei Avatarskripten lautet der Besitzerkontext im aktuellen Client `None` (siehe [Berechtigungen](permissions.md)).

### Benutzerdefinierte Ereignisse zwischen Clients [#custom-events-across-clients]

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

Soll die Nachricht nur an den zuständigen Spieler gehen, lässt er sich über die Hilfsmethode `GetAuthority()` ermitteln. Das Skript übergibt dann `new short[] { owner.GetNetworkId() }` als `playerIds`.

## Eingaben [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (in U# ausführbar, in VRC jedoch eingeschränkt) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC-Eingabeereignisse (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Abruf von `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` und weiteren Eingabewerten in `Update` |
| Eingabe über `UdonInputEventArgs.floatValue` | Schreibzugriff über `CVRInput.SetMovement(...)`, der sich nur in Weltskripten auswirkt |

[CVR Input](api/cvr-input.md) erläutert, wie die Eingabewerte in zwei Speicherpuffern abgelegt werden und welche Skripte sie überschreiben dürfen.

## Speicherung von Zustandsdaten [#storage]

| Speicherzweck | UdonSharp | CVR WASM |
| --- | --- | --- |
| Dauerhafter Spielstand pro Welt | Keine eingebaute Speicherung. Als Umweg lassen sich URL/VRCString über externe Dienste verwenden. | `WasmScripting.FileStorage` ist nur in Welten verfügbar, hat ein Speicherkontingent pro Welt und legt die Daten verschlüsselt auf dem Datenträger ab. |
| Dauerhafte Speicherung pro Spieler | Keine eingebaute Speicherung | Derselbe Dateispeicher, wobei die Daten in der Speicherdatei anhand von `Player.GetUserId()` nach Spielern unterteilt werden. |
| Zustand innerhalb einer Sitzung | Mit `[UdonSynced]` markierte Felder | `[WasmSerialized]` für private Felder und `Networking.SendMessage` zur Synchronisierung zwischen Clients |

Für Daten, die dauerhaft innerhalb einer einzelnen Welt gespeichert werden sollen, bietet CVR einen integrierten Dateispeicher. Die Seite [Dateispeicher](file-storage.md) und die Beispiele für ein [Idle-Spiel](examples/world/idle.md) und ein [Rollenspiel](examples/world/rpg.md) zeigen die Verwendung.

## HTTP und externe Ein- und Ausgabe [#http--external-io]

| Vorgang | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webanfragen | `VRCImageDownloader` / `VRCStringDownloader`, nur eingeschränkt und für freigegebene Domains verfügbar | Eine HTTP-Hostfunktion fehlt in diesem Build. Die Weltberechtigungen `HttpApiAllowed` und `HttpAllowedDomains` werden bereits gespeichert (siehe [Weltberechtigungen](world-permissions.md)). |
| Textur-Download von einer URL | `VRCImageDownloader.DownloadImage` | Noch nicht möglich. Die Texturen müssen mit der Welt ausgeliefert werden. |
| Raw Sockets | Nicht möglich | Nicht möglich |

## Sprachfunktionen [#language-features]

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Auf eingebaute generische Typen beschränkt | Über NativeAOT vollständig unterstützt |
| LINQ | Nicht unterstützt | Vollständig unterstützt |
| `try` / `catch` / `finally` | Eingeschränkt oder deaktiviert | Vollständig unterstützt. Ausnahmen werden über die WASM-Grenze hinweg an den Host zurückgegeben. |
| `async` / `await` | Nicht unterstützt | Auf C#-Ebene unterstützt, allerdings nur auf einem Thread. Fortsetzungen werden innerhalb desselben Aufrufs ausgeführt. |
| Eigene Klassen ohne Behaviour-Basisklasse | Unter bestimmten Voraussetzungen mit `[System.Serializable]` | Über `[WasmSerialized]` an der Klasse. Die Felder folgen den üblichen Regeln der Serialisierung. |
| Schnittstellen | Nicht unterstützt | Unterstützt |
| Vererbung | Nur direkt von `UdonSharpBehaviour` abgeleitete Klassen. Abstrakte Zwischenklassen sind nicht möglich. | Beliebige Vererbungsketten, auch mit abstrakten Zwischenklassen |
| `struct` | Teilweise unterstützt | Vollständig unterstützt, einschließlich schreibgeschützter Structs und Record-Structs |
| Delegates, `Action` und `Func` | Nicht unterstützt | Unterstützt |
| Unsicherer Code und Zeiger | Nicht unterstützt | WASM blockiert unsicheren Code und bietet keinen direkten Zugriff über Zeiger. |
| Reflection | Ausschließlich für `GetProgramVariable` und `SendCustomEvent` nachgebildet | Standardmäßig deaktiviert (`IlcDisableReflection=true`), für einzelne Projekte aktivierbar |
| `Span<T>` und `ReadOnlySpan<T>` | Nicht unterstützt | Vollständig unterstützt und in der gesamten Sandbox verwendet |

C#-Konstrukte, die an einer Spracheinschränkung von UdonSharp scheitern, funktionieren in WASM meist unverändert. In der umgekehrten Richtung gilt das seltener.

## Attribute [#attributes]

| UdonSharp-Attribut | Entsprechung in CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ohne direkte Entsprechung. Die Synchronisierung erfolgt explizit über Netzwerknachrichten. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Nicht anwendbar |
| `[FieldChangeCallback("PropertyName")]` | Das Feld lässt sich in einer Eigenschaft kapseln, deren Setter die zusätzliche Logik ausführt. |
| `[RecursiveMethod]` | Nicht erforderlich, da WASM gewöhnliche Rekursion unterstützt. |
| `[SerializeField]` | Gleiches Verhalten wie in Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Diese Attribute werden unterstützt, bleiben aber nur dann im WASM-Modul erhalten, wenn `UNITY_EDITOR_ATTRIBUTES` in den Präprozessorsymbolen des Projekts gesetzt ist (siehe [Verfügbare Attribute](api/available-attributes.md)). |
| `[ExternallyVisible]` | Erforderlich für jede Methode, die der Host anhand ihres Namens aufruft, etwa für persistente UnityEvent-Listener (Button.onClick usw.) sowie Aufrufe durch `CVRInteractable` oder Animationsereignisse. Ohne das Attribut bleibt der Aufruf ohne Wirkung, und es erscheint keine Fehlermeldung. Lebenszyklusereignisse (`Start`, `Update`, ...) und Spielereignisse (`OnPlayerJoined`, `OnPlayerLeft`, ...) erkennt der Host anhand der Enum-Namen, weshalb sie das Attribut nicht benötigen. Einzelheiten stehen unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md#externallyvisible-is-required). |

## Typische Portierungsmuster [#common-porting-patterns]

### Zähler mit manueller Synchronisierung [#manual-sync-counter]

Beispiel in UdonSharp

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

In CVR ist der Spieler mit der niedrigsten Netzwerk-ID für die Zustandsübertragung zuständig.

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

Die vollständige CVR-Fassung zum Vergleich steht im Beispiel [Klickzähler mit Netzwerksynchronisierung](examples/06-networked-counter.md).

### Spielstandsanzeige mit Spielerliste [#player-list-scoreboard]

Abfrage in UdonSharp

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Abfrage in CVR WASM

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` lässt sich in Welten, Props und Avataren aufrufen. Wird die Liste vorgehalten, kann sie bei den Spielereignissen `OnPlayerJoined` und `OnPlayerLeft` aktualisiert werden, sodass wiederholte Abfragen entfallen.

### Stationen und Sitzkomponenten [#station--chair]

Udon hat integrierte Stationen (`VRCStation`). In CVR übernehmen die Sitzkomponenten des CCK (`CVRSeat`) diese Aufgabe und werden über UnityEvents mit einem `WasmBehaviour` verknüpft. Die Komponente steuert das Hinsetzen, während das WASM-Skript lediglich auf das UnityEvent reagiert.

## Funktionen mit Anpassungsbedarf [#things-that-dont-port-cleanly]

| Udon-Funktion | Umsetzung in CVR |
| --- | --- |
| Glättung synchronisierter Werte in Udon | `[UdonSynced(UdonSyncMode.Linear)]` und `Smooth` interpolieren synchronisierte Float-Werte. Da CVR keine Entsprechung anbietet, muss das Skript anhand der lokalen Zeit und des empfangenen Zustands interpolieren. |
| VRChat-Interaktionen (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR verwendet die CCK-Komponenten `CVRPointer` und `CVRInteractable`, die sich über persistente UnityEvents verknüpfen lassen. |
| Stationen | Da CVR keine integrierten Stationen hat, kommen die Sitzkomponenten des CCK zum Einsatz. |
| Quest-Kompatibilität in VRChat | Auf allen Plattformen wird dieselbe Version der WASM-Skripte ausgeliefert. Plattformspezifische Varianten entfallen. |
| Abruf von Inhalten über URLs | CVR kennt bereits die Flags für die entsprechenden Weltberechtigungen, stellt aber noch keine HTTP-Bindung bereit. Bis dahin müssen Inhalte, die bisher heruntergeladen wurden, mit der Welt ausgeliefert werden. |
| `OnPlayerHeldItemPickupDrop` | Ohne Entsprechung |

## Zusätzliche Funktionen in CVR [#things-cvr-has-that-udon-doesnt]

| Funktion | Einsatzmöglichkeiten |
| --- | --- |
| `FileStorage` | Dauerhafte Speicherung von Spielständen pro Welt |
| Größerer C#-Sprachumfang | Generics, LINQ, async und vollständiges try/catch |
| Ereignisse für einzelne Ausführungsphasen | Ausführung von Code über `PostUpdate`, `PostLateUpdate` und `PostFixedUpdate`, nachdem die Systeme von Unity und CVR gelaufen sind. |
| `BufferWriter` / `BufferReader` | Kompaktes Binärformat für Netzwerknachrichten |
| API `WorldPermissions` | Freigaben durch Spieler für Benutzeridentität, HTTP und Speicherkontingent |
| `CVRInput` mit Schreibzugriff (nur in Weltskripten) | Steuerung der Eingaben des lokalen Spielers per Skript |
| Eine VM pro Wurzelobjekt | Hunderte Behaviours können in einer Welt koordiniert werden und einen Zustand teilen, ohne dass für jede Komponente eine eigene VM nötig ist. |
| Serialisierung über den Quellcodegenerator | Kompakter als Udons Synchronisierung über Reflection |

## Grenzen der automatischen Portierung [#is-a-translation-layer-feasible]

Eine direkte Übersetzung von UdonSharp-Code nach WASM ist wegen der grundlegenden Unterschiede zwischen den Laufzeitumgebungen kaum praktikabel. Für den Besitz pro GameObject in Udon fehlt ein direktes Gegenstück in WASM. Welche Lösung passt, hängt davon ab, ob ein einzelner Spieler mit der niedrigsten Netzwerk-ID zuständig sein soll, der Spieler, der das Prop gespawnt hat, oder ob die Zuständigkeit nach dem Peer-to-Peer-Prinzip verteilt werden soll. Zudem ist für jedes Feld mit `[UdonSynced]` festzulegen, wie oft der Zustand gesendet wird, ob die Nachrichten nur Änderungen oder vollständige Snapshots enthalten und wie später beitretende Spieler synchronisiert werden. Diese Entscheidungen lassen sich nicht aus dem Code ableiten. Weil Udon Generics, LINQ und try/catch deaktiviert, verwendet Udon-Code diese Funktionen nicht. Auch in der umgekehrten Richtung drohen daher Fehler bei der Portierung.

Praktikabel ist eine manuelle Portierung anhand dieser Referenz und der zugehörigen Beispiele. Die [Beispiele](/wasm/examples/) zeigen aus Udon bekannte Muster wie Klickzähler, rundenbasierte Spiele, über das Netzwerk synchronisierte Zustände und Dateispeicherung. Der [Skriptvalidator](validator.mdx) meldet typische Fehler bei der Portierung aus UdonSharp, etwa den Zugriff auf die falsche Eigenschaft (`player.displayName` anstelle von `player.GetUsername()`), Aufrufe zur Besitzverwaltung und Typen ohne API-Bindung.

## Verwandte Themen [#related]

[Architektur](architecture.md) erläutert den Aufbau der WASM-Laufzeitumgebung. [Berechtigungen](permissions.md) beschreibt die Aufteilung zwischen den Linkern sowie die Prüfungen von Besitzerkontext und Geltungsbereich. Die Seite [Ereignisse](events.md) führt alle Ereignisse mit Signaturen auf, während [Netzwerk](networking.md) das Senden und Empfangen von Nachrichten erklärt. Die [Beispiele](/wasm/examples/) enthalten direkt prüfbare Lösungen für häufige Anforderungen in Spielen. Unter [Nicht verfügbare APIs](api/not-exposed.md) sind die Funktionen aufgeführt, die in der CVR-Sandbox nicht verfügbar sind.
