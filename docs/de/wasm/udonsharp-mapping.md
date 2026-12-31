---
title: Portierungsreferenz für UdonSharp und CVR WASM
description: "Portierungsreferenz für VRChat-Creator: Entsprechungen für UdonSharp-Basisklassen, Ereignisse, Netzwerkfunktionen, Besitz und Eingaben in CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Viele der aus der Skripterstellung mit UdonSharp in VRChat bekannten Konzepte lassen sich auf CVR WASM übertragen. UdonSharp kompiliert eine eingeschränkte Teilmenge von C# zu Udon-Bytecode für VRChat, während CVR WASM Skripte in nahezu uneingeschränktem C# zu WebAssembly kompiliert, das im Spiel in einer Sandbox mit einem Zeitlimit pro Aufruf ausgeführt wird. In beiden Systemen erben Skriptklassen von einem gemeinsamen Basis-Behaviour und können auf eine API nach dem Muster von `Player`, auf Ereignisse für Spieler, Props und Welten sowie auf Netzwerknachrichten zugreifen.

Zwei wesentliche Unterschiede sind bei der Portierung zu berücksichtigen. Während Udon Felder automatisch synchronisiert, muss in WASM jeder gemeinsam genutzte Zustand explizit über Nachrichten synchronisiert werden. WASM unterstützt außerdem Generics, LINQ, Vererbung, try/catch und binäre Serialisierung, die in Udon fehlen. Die folgenden Tabellen stellen die jeweiligen Entsprechungen für eine schrittweise Portierung gegenüber.

Der Vergleich basiert auf UdonSharp (https://github.com/vrchat-community/UdonSharp) und auf den Klassen `CVR` und `WasmScripting`, gegen die CVR-Skripte kompiliert werden und die das WASM-Modul des CCK mitliefert.

## Architekturübersicht [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (erfordert `partial`) |
| Laufzeitumgebung | Eigene, stapelbasierte Udon-VM | WebAssembly in einer Sandbox mit einem Zeitlimit pro Aufruf (siehe [Grenzwerte](limits.md#compute-budget)) |
| Sprachumfang | C#-Teilmenge ohne Generics, größtenteils ohne Delegaten sowie ohne LINQ und try/catch | Nahezu vollständiges, vorab kompiliertes C# (Generics, LINQ, try/catch, async auf einem Thread) |
| Kompilierungsergebnis | Udon-Assembly, gespeichert in einem `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Skripte je Objekt | Ein `UdonSharpBehaviour` pro Komponente | Ein Skriptmodul pro Inhalt (Welt, Prop oder Avatar), dessen Zeitbudget und Netzwerkkanal von allen zugehörigen Behaviours gemeinsam genutzt werden |
| Reflection | Durch vom Compiler erzeugte Stubs nachgebildet | Standardmäßig deaktiviert. Über `enableReflection` im `CCKWasmProjectDescriptor` aktivierbar, wodurch das Modul größer wird. |
| Threads | Ein Thread | Ein Thread, keine Worker-Threads |

Die Seiten [Skriptausführung](architecture.md), [Lebenszyklus eines Skripts](runtime-lifecycle.md) und [Erstellung eines WASM-Skripts](authoring.md) erläutern diese Aspekte für CVR ausführlicher.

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

Bei der Portierung wird häufig `partial` vergessen. Das Schlüsselwort ist für von `WasmBehaviour` abgeleitete Klassen erforderlich, weil das CCK den anderen Teil der Klasse erzeugt, der die Inspector-Werte wiederherstellt und Ereignisse an die entsprechenden Methoden weiterleitet (siehe [Erstellung eines WASM-Skripts](authoring.md#create-a-behaviour)).

## Grundbegriffe und API-Entsprechungen [#concepts]

| Konzept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokaler Spieler | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andere Spieler | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Anzeigename des Spielers | `player.displayName` | `player.GetUsername()` |
| Dauerhafte Benutzer-ID | `player.userId` (in der öffentlichen Version veraltet und über Sitzungsgrenzen hinweg nicht stabil) | `player.GetUserId()` erfordert die Weltberechtigung `AccessUserIdentity` |
| Netzwerk-ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Zerstörte Objekte | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` oder `obj.IsDestroyed()`. Ein Weltskript darf alles in der Szene seiner eigenen Welt verändern. |
| Abfrage des Besitzers | `Networking.IsOwner(gameObject)` oder `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Es gibt keinen Besitz pro GameObject. In einer Welt bestimmen alle Clients unabhängig voneinander denselben zuständigen Spieler anhand der niedrigsten Netzwerk-ID (siehe [Zuständigkeit für den gemeinsamen Zustand](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` gibt im aktuellen Spiel-Build keinen tatsächlichen Spieler zurück. Bei einem Prop gilt `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` für den Spieler, der es gespawnt hat. |
| Besitzübertragung | `Networking.SetOwner(player, gameObject)` | Keine integrierte Entsprechung. Bei einer Zuständigkeit anhand der niedrigsten Netzwerk-ID erfolgt der Wechsel in `OnPlayerLeft`, sobald der bisher zuständige Spieler die Instanz verlässt. |
| Logausgabe | `Debug.Log(...)` | `Debug.Log(...)` schreibt in die Datei `Player.log` des Spiels (siehe [Compilerfehler und Debugging](errors-and-debugging.md#where-the-log-is)). |

Die vollständige Spieler-API ist unter [Player in der CVR-API](api/cvr-bindings.md#player) dokumentiert. [Berechtigungen](permissions.md) erläutert die Regeln für Besitz und Geltungsbereiche.

## Ereignisse und ihre Entsprechungen [#event-callbacks]

| UdonSharp-Ereignis | Entsprechung in CVR WASM | Hinweise |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Gleichnamig | Mit `PostUpdate`, `PostLateUpdate` und `PostFixedUpdate` lässt sich zusätzlich Code nach den Systemen von Unity und CVR ausführen (siehe [Ausführungsreihenfolge](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Gleichnamig | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Abweichender Parametertyp |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Abweichender Name mit der Endung `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR übergibt nur ein Argument, aus dem nicht hervorgeht, welchen Collider der Spieler betreten hat. Unitys `OnTriggerEnter(Collider)` wird bei Spieler-Collidern nie ausgelöst. Daher muss jeder Triggerbereich ein eigenes GameObject mit eigenem Skript erhalten (siehe [Spielerereignisse](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Gleichnamig | Unity-Physikereignis mit identischem Verhalten |
| `OnCollisionEnter(Collision)` | Gleichnamig | |
| `OnPickup`, `OnDrop` (VRCPickup) | Keine direkte Entsprechung | In CVR werden Interaktionen über `CVRPointer` bzw. `CVRInteractable` und persistente UnityEvents eingerichtet. |
| `OnPreSerialization`, `OnDeserialization` | Keine Entsprechung | Udon synchronisiert automatisch, während CVR explizite Netzwerknachrichten über `Networking.SendMessage` und `OnReceiveMessage` verwendet. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Zwar existiert `OnInstanceOwnerChange(CVR.Player)`, doch `Networking.GetInstanceOwner()` gibt im aktuellen Spiel-Build keinen tatsächlichen Spieler zurück. Daher wird die Zuständigkeit anhand der niedrigsten Netzwerk-ID bestimmt und bei `OnPlayerLeft` übertragen. |
| `OnInputJump(bool, UdonInputEventArgs)` | Über `CVRInput` lässt sich `CVRInput.GetButtonDown(CVRButton.Jump)` in `Update` abfragen. Alternativ lässt sich ein Ereignishandler für `OnInputReady` registrieren. |
| `OnAvatarEyeHeightChanged` | Keine direkte Entsprechung | Eine Änderung lässt sich durch den Vergleich des Rückgabewerts von `LocalPlayer.PlayerObject.GetCurrentHeight()` mit dem zuvor erfassten Wert feststellen. |
| `OnStationEntered(VRCPlayerApi)` | Keine direkte Entsprechung | CVR verwendet Sitzkomponenten und besitzt keine integrierte API für Stationen. |
| `VRCPlayerApi.IsUserInVR()` | Keine direkte Entsprechung. `LocalPlayer.GetPlaySpaceOffset()` liefert einen Anhaltspunkt. Im Desktop-Modus meldet das Spiel stets einen Versatz von null, nach einer Bewegung im VR-Spielbereich hingegen einen von null verschiedenen Wert. Bei einem VR-Spieler, der regungslos genau im Mittelpunkt des Trackings steht, ergibt sich ebenfalls ein Versatz von null. |

Die vollständige Liste der CVR-Ereignisse steht unter [Ereignisse](events.md).

## Netzwerk [#networking]

Bei der Netzwerkkommunikation unterscheiden sich beide Systeme am stärksten.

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

Udon übernimmt das Übertragungsformat, die zeitliche Planung der Serialisierung und die Synchronisierung für später beitretende Spieler. In CVR müssen diese drei Aufgaben im Skript implementiert werden.

### Synchronisierung von Zustandsdaten in CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

Das Skript legt das Protokoll und den Sendetyp (SendType) fest und prüft die Zuständigkeit des Absenders. Das CVR-Team betrachtet diese Vorgehensweise als Vorteil, weil der Bandbreitenbedarf vorhersehbar ist und im Hintergrund keine zusätzlichen Daten verarbeitet werden. Dafür ist mehr Code erforderlich. Das [Beispiel eines Klickzählers mit Netzwerksynchronisierung](examples/06-networked-counter.md) enthält eine vollständige Umsetzung. [BufferReader und BufferWriter](api/buffer-reader-writer.md) beschreibt das Zusammenstellen der Binärdaten und [Netzwerk](networking.md) die Limits und die Bedingungen, unter denen Nachrichten verworfen werden.

### Besitzmodell [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Geltung | Pro `GameObject` | Keine integrierte Regelung. Das Skript bestimmt einen zuständigen Spieler für die gesamte Instanz. |
| Besitz übernehmen | `Networking.SetOwner(player, gameObject)` | Nicht möglich. Zuständig ist der Spieler mit der niedrigsten Netzwerk-ID. |
| Besitz abgeben | Automatisch beim Trennen der Verbindung | Automatisch beim Trennen der Verbindung. In `OnPlayerLeft` übernimmt der Spieler mit der nun niedrigsten Netzwerk-ID. |
| Abfrage | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Eigene Hilfsmethoden `GetAuthority()` / `IsAuthority()` auf Basis von `Player.GetAllPlayers()` |
| Ereignis bei der Übergabe | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, wobei der übergebene Spieler beim Ermitteln des Zuständigen ausgeschlossen wird |

CVR kennt zwar einen Instanzbesitzer, doch lässt sich dieser im aktuellen Spiel-Build nicht über die Skript-API abfragen. `Networking.GetInstanceOwner()` ist ein Platzhalter, der keinen tatsächlichen Spieler zurückgibt, und `OnInstanceOwnerChange` wird nur bei einem Wechsel ausgelöst. Beide eignen sich daher nicht zur Bestimmung der Zuständigkeit. Unter [Zuständigkeit für den gemeinsamen Zustand](networking.md#authority-patterns) ist die stattdessen verwendete Hilfsmethode auf Basis der niedrigsten Netzwerk-ID beschrieben. Netzwerk-IDs stimmen auf allen Clients überein, die Reihenfolge von `Player.GetAllPlayers()` hingegen nicht. Rollen dürfen daher keinesfalls anhand der Position in der Liste vergeben werden.

Bei Props lässt sich mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` prüfen, ob der lokale Spieler das Prop gespawnt hat. Bei Avatar-Skripten ergibt sich im aktuellen Client der Besitzerkontext `None` (siehe [Berechtigungen](permissions.md)).

### Benutzerdefinierte Ereignisse zwischen Clients [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Soll die Nachricht nur den zuständigen Spieler erreichen, wird dieser über die eigene Hilfsmethode `GetAuthority()` ermittelt und `new short[] { owner.GetNetworkId() }` als `playerIds` übergeben.

## Eingaben [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (in U# ausführbar, obwohl VRC den Aufruf einschränkt) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, verglichen mit `WasButtonDown` zur Erkennung eines Tastendrucks (`WasPressedThisFrame` liefert im aktuellen CCK-Modul auch beim Loslassen ein positives Ergebnis) |
| VRC-Eingabeereignisse (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Abfrage von `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` usw. in `Update` |
| Eingaben über `UdonInputEventArgs.floatValue` setzen | Schreibzugriff über `CVRInput.SetMovement(...)`, der sich nur aus Weltskripten auswirkt |

[CVR-Eingabe](api/cvr-input.md) erläutert, wann Eingabewerte aktualisiert werden und welche Skripte sie setzen dürfen.

## Speicherung [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Dauerhafte Speicherung pro Welt | Keine integrierte Funktion. Zweckentfremdung von URL/VRCString über externe Dienste. | `WasmScripting.FileStorage` ist nur für Weltskripte verfügbar, nachdem der Spieler die Speicherung erlaubt hat, und unterliegt dem von ihm festgelegten Speicherkontingent. |
| Dauerhafte Speicherung pro Spieler | Keine integrierte Funktion | In der oben genannten Funktion enthalten. Die Dateien liegen auf dem jeweiligen Computer des Spielers, sodass jeder Spielstand bereits einem Spieler zugeordnet ist. |
| Zustand während einer Sitzung | Felder mit `[UdonSynced]` | Gewöhnliche Felder, deren Werte jeder Client für sich speichert. Austausch über `Networking.SendMessage`. |

Für die dauerhafte Speicherung innerhalb einer einzelnen Welt bietet der Dateispeicher von CVR einen erheblichen Vorteil. Siehe [Dateispeicher](file-storage.md) und die Beispiele [Idle](examples/world/idle.md) und [Rollenspiel](examples/world/rpg.md).

## HTTP und externe Ein- und Ausgabe [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webanfragen | `VRCImageDownloader` / `VRCStringDownloader`, mit funktionalen Einschränkungen und auf bestimmte Domains begrenzt | Im aktuellen Spiel-Build gibt es keine HTTP-API für Skripte. Die Weltberechtigungen `HttpApiAllowed` und `HttpAllowedDomains` existieren, werden aber lediglich gespeichert. Siehe [Weltberechtigungen](world-permissions.md). |
| Texturen über URL laden | `VRCImageDownloader.DownloadImage` | Noch nicht möglich. Die Texturen müssen mit der Welt ausgeliefert werden. |
| Raw Sockets | Nicht möglich | Nicht möglich |

## Sprachfunktionen [#language-features]

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Teilweise, nur integrierte, keine eigenen generischen Typen | Vollständig unterstützt (über NativeAOT) |
| LINQ | Nicht unterstützt | Vollständig unterstützt |
| `try` / `catch` / `finally` | Eingeschränkt bzw. deaktiviert | Vollständig unterstützt. Es empfiehlt sich, `Exception` abzufangen und `e.GetBaseException()` auszulesen, weil Fehler aus dem Spiel und Debug-Builds den Ausnahmetyp verändern (siehe [Ausnahmen im Skript](errors-and-debugging.md#exceptions-in-your-script)). |
| `async` / `await` | Nicht unterstützt | Lässt sich kompilieren, aber da alles auf einem Thread ausgeführt wird, ist keine parallele Verarbeitung möglich. |
| Eigene Klassen (außer Behaviours) | Über `[System.Serializable]` mit besonderen Regeln | Die Klasse oder der Struct muss mit `[System.Serializable]` gekennzeichnet und als `partial` deklariert sein. Jedes darin enthaltene Feld muss selbst serialisierbar sein, sonst wird der gesamte Typ übersprungen (siehe [Serialisierung](serialization.md#your-own-classes-and-structs)). Eine Klasse mit `[WasmSerialized]` lässt sich ebenfalls kompilieren, allerdings zeigt und speichert Unity das Feld dann nicht. |
| Schnittstellen | Nicht unterstützt | Unterstützt |
| Vererbung | Nur direkt von `UdonSharpBehaviour` abgeleitete Klassen (keine abstrakten Zwischenklassen) | Beliebige Vererbungshierarchie, auch mit abstrakten Zwischenklassen |
| `struct` | Teilweise | Vollständig unterstützt, einschließlich Readonly Structs und Record Structs |
| Delegaten / `Action` / `Func` | Nicht unterstützt | Unterstützt |
| Unsafe / Zeiger | Nicht unterstützt | Zulässig. Zeiger verweisen auf den eigenen Speicher des Skripts. |
| Reflection | Nur für `GetProgramVariable` / `SendCustomEvent` nachgebildet | Standardmäßig deaktiviert. Mit `enableReflection` im `CCKWasmProjectDescriptor` aktivierbar. |
| `Span<T>` / `ReadOnlySpan<T>` | Nicht unterstützt | Vollständig unterstützt. Netzwerknachrichten und Dateiinhalte werden als Spans übergeben. |

Bei Einschränkungen in UdonSharp funktioniert die gewöhnliche C#-Umsetzung in WASM in der Regel. In der Gegenrichtung trifft dies seltener zu.

## Attribute [#attributes]

| UdonSharp-Attribut | Entsprechung in CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Keine Entsprechung. Die Synchronisierung erfolgt explizit über Netzwerknachrichten. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Nicht anwendbar |
| `[FieldChangeCallback("PropertyName")]` | Das Feld lässt sich in einer Eigenschaft kapseln, deren Setter die zusätzliche Logik ausführt. |
| `[RecursiveMethod]` | Nicht erforderlich, da WASM gewöhnliche Rekursion unterstützt. |
| `[SerializeField]` | Gleiches Verhalten wie in Unity. Das private Feld erscheint im Inspector und sein Wert wird an das Skript übergeben. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Unterstützt, werden aber aus dem WASM-Modul entfernt, sofern `UNITY_EDITOR_ATTRIBUTES` nicht zu den Präprozessorsymbolen des Projekts hinzugefügt wurde. Siehe [Verfügbare Attribute](api/available-attributes.md). |
| `[ExternallyVisible]` | Erforderlich für alle Methoden, die das Spiel anhand ihres Namens aufruft, etwa über persistente UnityEvent-Listener (Button.onClick usw.) und Method Call-Aktionen von `CVRInteractable`. Die Methode muss öffentlich sein und darf kein Argument oder ein einzelnes Argument vom Typ `int`, `float`, `string`, `bool` oder `Object` entgegennehmen. Ohne das Attribut bleibt der Aufruf ohne Fehlermeldung wirkungslos. Animationsereignisse können Skripte nicht direkt aufrufen, da das Spiel alle Animationsereignisse bis auf eine kleine integrierte Auswahl entfernt. Dazu wird das Ereignis `CustomTrigger` genannt und auf dem GameObject des Animators ein `CVRInteractable` mit einer On Custom Trigger-Aktion hinzugefügt, die einen Method Call ausführt. Lebenszyklusereignisse (`Start`, `Update`, ...) und Spielereignisse (`OnPlayerJoined`, `OnPlayerLeft`, ...) werden anhand ihrer Namen erkannt und benötigen das Attribut nicht. Siehe [Skriptaufrufe über Unity-Ereignisse](unity-events-rewiring.md#externallyvisible-is-required). |

## Typische Portierungsmuster [#common-porting-patterns]

### Zähler mit manueller Synchronisierung [#manual-sync-counter]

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

CVR (ein zuständiger Spieler mit der niedrigsten Netzwerk-ID):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

Das [Beispiel eines Klickzählers mit Netzwerksynchronisierung](examples/06-networked-counter.md) erläutert das Verfahren zur Bestimmung der Zuständigkeit Schritt für Schritt.

### Spielstandsanzeige mit Spielerliste [#player-list-scoreboard]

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

`Player.GetAllPlayers()` lässt sich in Welten, Props und Avataren aufrufen. Wird die Liste vorgehalten, lässt sie sich bei den Spielereignissen `OnPlayerJoined` / `OnPlayerLeft` aktualisieren, sodass wiederholte Abfragen entfallen.

### Stationen und Sitzkomponenten [#station--chair]

Udon verfügt über integrierte Stationen (`VRCStation`), die CVR nicht besitzt. In CVR übernehmen die eigenen Sitzkomponenten (CCK `CVRSeat`) diese Aufgabe und werden über UnityEvents mit einem `WasmBehaviour` verknüpft. Die Sitzkomponente steuert das Hinsetzen, während das WASM-Skript lediglich auf das UnityEvent reagiert.

## Funktionen mit Anpassungsbedarf [#things-that-dont-port-cleanly]

| Udon-Funktion | Umsetzung in CVR |
| --- | --- |
| Glättung synchronisierter Werte in Udon | `[UdonSynced(UdonSyncMode.Linear)]` und `Smooth` interpolieren synchronisierte Float-Werte. Da CVR keine Entsprechung bietet, muss das Skript anhand der lokalen Zeit und des empfangenen Zustands interpolieren. |
| Interaktionssystem von VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR verwendet die CCK-Komponenten `CVRPointer` / `CVRInteractable`, die über persistente UnityEvents verknüpft werden. |
| Stationen | Keine integrierte Entsprechung in CVR. Dafür kommen die Sitzkomponenten des CCK zum Einsatz. |
| Quest-Kompatibilität in VRChat | WASM-Skripte werden auf allen Plattformen identisch ausgeliefert, ohne plattformspezifische Varianten. |
| Abruf von Inhalten über URLs | CVR besitzt noch keine HTTP-API für Skripte, sondern nur die entsprechenden Weltberechtigungen. Bis dahin müssen Inhalte, die bisher heruntergeladen wurden, mit der Welt ausgeliefert werden. |
| `OnPlayerHeldItemPickupDrop` | Keine Entsprechung |

## Zusätzliche Funktionen in CVR [#things-cvr-has-that-udon-doesnt]

| Funktion | Einsatzmöglichkeiten |
| --- | --- |
| `FileStorage` | Dauerhafte Speicherung von Spielständen pro Welt |
| Großer C#-Sprachumfang | Generics, LINQ, async und vollständiges try/catch |
| Ereignisse für einzelne Ausführungsphasen | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` werden nach allen Systemen von Unity und CVR ausgeführt. |
| `BufferWriter` / `BufferReader` | Kompaktes Binärformat für Netzwerknachrichten |
| API `WorldPermissions` | Funktionen, die der Spieler pro Welt freigibt: tatsächliche Benutzer-IDs, Dateispeicher und das zugehörige Speicherkontingent. |
| `CVRInput` mit Schreibzugriff (nur in Weltskripten) | Steuerung der Eingaben des lokalen Spielers per Skript |
| Ein Skriptmodul pro Inhalt statt pro Komponente | Behaviours in einer Welt können ihren Zustand direkt gemeinsam nutzen, ohne dass jede Komponente ein eigenes Programm benötigt. |
| Übernahme der Inspector-Werte beim Build | Feldwerte aus dem Inspector gelangen ohne Reflection ins Skript. |

## Grenzen der automatischen Portierung [#is-a-translation-layer-feasible]

Eine direkte Übersetzung von UdonSharp-Code nach WASM ist wegen der grundlegenden Unterschiede zwischen den Laufzeitumgebungen kaum praktikabel. Für den Besitz pro GameObject in Udon gibt es keine direkte Entsprechung in WASM. Welche Lösung geeignet ist, hängt davon ab, ob ein einzelner Spieler mit der niedrigsten Netzwerk-ID zuständig sein soll, der Spieler, der das Prop gespawnt hat, oder ob die Zuständigkeit nach dem Peer-to-Peer-Prinzip verteilt werden soll. Für jedes Feld mit `[UdonSynced]` muss außerdem festgelegt werden, wie oft der Zustand gesendet wird, ob nur Änderungen oder vollständige Snapshots übertragen werden und wie später beitretende Spieler synchronisiert werden. Diese Entscheidungen lassen sich nicht automatisch aus dem Code ableiten. Da Udon Generics, LINQ und try/catch deaktiviert, verwendet Udon-Code diese Funktionen nie. Bei der Portierung in die Gegenrichtung können daher Fehler auftreten.

Praktikabel ist die manuelle Portierung anhand dieser Referenz und der zugehörigen Beispiele. Die [Beispiele](/wasm/examples/) zeigen aus Udon bekannte Muster wie Klickzähler, rundenbasierte Spiele, übers Netzwerk synchronisierte Zustände und Dateispeicherung. Der [Skriptvalidator](validator.mdx) meldet typische Fehler bei der Portierung aus UdonSharp, etwa den Zugriff auf eine Eigenschaft (`player.displayName` anstelle von `player.GetUsername()`), Aufrufe zur Besitzverwaltung und Typen ohne API-Bindung.

## Verwandte Themen [#related]

[Skriptausführung](architecture.md) erläutert den Aufbau der WASM-Laufzeitumgebung und [Berechtigungen](permissions.md) beschreibt, welche Aufrufe und Zugriffe in Welten, Props und Avataren zulässig sind. [Ereignisse](events.md) enthält die vollständige Liste der Ereignisse mit ihren Signaturen und [Netzwerk](networking.md) erläutert das Senden und Empfangen von Nachrichten. Die [Beispiele](/wasm/examples/) enthalten direkt prüfbare Lösungen für häufige Anforderungen in Spielen und [Nicht verfügbare APIs](api/not-exposed.md) führt auf, welche Funktionen die Sandbox von CVR unterbindet.
