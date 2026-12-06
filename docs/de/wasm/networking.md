---
title: Netzwerk
description: Binäre Nachrichten zwischen CVR-WASM-Skripten und die Regeln, nach denen das Spiel sie bündelt, begrenzt und verwirft.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Über `Networking.SendMessage` sendet ein Skript Nachrichten an seine Kopien auf anderen Clients. Der Aufruf stellt binäre Nutzdaten in die Warteschlange, entweder für alle anderen Spieler oder für die Spieler mit den angegebenen Netzwerk-IDs. Einmal pro Netzwerk-Tick bündelt CVR die Einträge aus der Warteschlange jeder VM zu Mod-Netzwerknachrichten. Pro VM gelten eine dauerhafte Senderate von 8 KB/s, ein Kurzzeitlimit von 32 KB und eine Warteschlangengröße von höchstens 256 KB. Das Limit für die Nutzdaten einer einzelnen Nachricht liegt bei 8113 Byte.

Da beide Linker die API bereitstellen, lässt sie sich in Welten, Props und Avataren aufrufen. Im aktuellen Spiel-Build erreichen Nachrichten der Avatar-Kopie auf dem Client des Avatarträgers allerdings keine der übrigen Kopien (siehe [Bündelung und Versand](#batching-and-flushing)).

## Gast-API [#guest-api]

Netzwerkaufrufe im Gast laufen über `WasmScripting.Networking`. Die Empfangsschnittstelle und die Methoden von `WasmScripting.Networking` sind wie folgt deklariert.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

Zum Schreiben und Lesen der Nutzdaten dienen in der Regel [BufferReader und BufferWriter](api/buffer-reader-writer.md).

## Hostimporte [#host-imports]

Die Importe im Modul `CVR` stammen aus `NetworkingBindings` und rufen `CheckAccess` nicht auf.

| Import | Signatur | Hinweise |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | Das Array `ids` enthält die Netzwerk-IDs vom Typ `short`. Ein leeres Array adressiert alle anderen Spieler. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Prüfung der [Größenlimits](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Der Platzhalter liefert in diesem Build das Handle mit dem Rohwert `0`, sodass im Gast ein `Player`-Wrapper ohne zugehörigen Spieler entsteht. Ein anderes Verfahren beschreibt der Abschnitt zur [Zuständigkeit für den gemeinsamen Zustand](#authority-patterns). |
| `Networking_get_Ping_1` | `() -> i32` | Ping zum Spielserver in Millisekunden. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Rückgabewert in diesem Build ist 0. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Von der aktuellen Unix-Zeit in Millisekunden wird die Startzeit abgezogen. Da diese in diesem Build 0 beträgt, entspricht der Rückgabewert der aktuellen Unix-Zeit. |

Das Gastmodul verarbeitet das Flag `loopback` selbst und gibt es daher nicht an den Host weiter.

## Zustellmodi [#delivery-modes]

Das Enum `SendType` definiert drei Zustellmodi.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Der Host unterscheidet nur zwischen zuverlässiger und unzuverlässiger Zustellung. Er versendet Nachrichten im Modus `Reliable` zuverlässig und in den beiden übrigen Modi unzuverlässig. Für einzelne Ereignisse wie das Ende einer Runde oder das Betätigen einer Schaltfläche eignet sich `Reliable`, für häufige Zustandsmeldungen, bei denen nur der neueste Wert zählt, dagegen `Unreliable`. Kommt es bei unzuverlässiger Zustellung auf die Reihenfolge an, muss das Skript eine eigene Sequenznummer mitsenden.

## Warteschlange für ausgehende Nachrichten [#sending]

`WasmNetworkManager.SendMessage` verwirft eine Nachricht ohne Fehlermeldung, wenn der Client gerade nicht senden kann (`TempNetworkManager.CanSendMessage()` liefert false), wenn die Nutzdaten samt 15 Byte Header mehr als 8128 Byte belegen oder wenn die Warteschlange der VM durch die Nachricht über 262144 Byte anwachsen würde. Dasselbe gilt bei einer angegebenen Empfängerliste, wenn darin keine ID zu einem bekannten anderen Spieler gehört.

CVR entfernt die ID des sendenden Clients aus der Empfängerliste. Umfasst die Liste mehr als 28 Spieler, teilt CVR sie auf und stellt für jede Teilliste eine Kopie der Nachricht in die Warteschlange.

## Bündelung und Versand [#batching-and-flushing]

Unity ruft `FlushMessages` in der Player-Loop-Phase `Initialization` auf. Für jede VM gilt der folgende Ablauf.

1. Den Zähler für die gesendete Datenmenge um 8192 Byte pro Sekunde verringern.
2. Bis zum nächsten Versandzeitpunkt warten, der `1 / MetaPort.SystemTickRate` Sekunden nach dem vorherigen liegt.
3. Die gesamte Warteschlange leeren, falls der Client nicht senden kann.
4. Aufeinanderfolgende Nachrichten mit derselben Zustellart und denselben Empfängern zu einem Bündel von höchstens 8128 Byte zusammenfassen. Dabei fallen 11 Byte für den Header des Bündels und 4 Byte pro Nachricht an.
5. Das Bündel zurückhalten und die Verarbeitung für diesen Tick beenden, wenn der Zähler durch den Versand mehr als 32768 angerechnete Byte erfassen würde.

Das Nachrichtenbündel trägt die `NetworkId` der sendenden VM, damit es auf den anderen Clients jeweils nur an die VM mit derselben ID zugestellt wird. Die ID ist ein Hashwert, den das Spiel aus dem Namen des Wurzelobjekts des Inhalts bildet (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` in `Assembly-CSharp.dll`). Weil das Wurzelobjekt einer Welt oder eines Props auf allen Clients gleich heißt, stimmen die IDs der Kopien überein.

Bei Avataren dient das übergeordnete Spielerobjekt als Wurzelobjekt, dessen Name im aktuellen Spiel-Build vom Client abhängt. Auf den Clients anderer Spieler trägt es die Benutzer-ID des Avatarträgers als Namen, auf dessen eigenem Client heißt es `_PLAYERLOCAL`. Beim Laden des Avatars ist das Tag dort bereits von `Player` zu `LocalPlayer` gewechselt, sodass der Codezweig für die Benutzer-ID nie ausgeführt wird. Die Kopie auf dem Client des Avatarträgers erhält deshalb eine andere Netzwerk-ID als alle übrigen Kopien. Die anderen Clients verwerfen Nachrichten dieser Kopie oder stellen sie gegebenenfalls dem Skript des jeweils eigenen Avatars zu. Nachrichten an die Kopie des Avatarträgers kommen nie an. Auf zwei anderen Clients stimmen die IDs hingegen überein, sodass deren Kopien Nachrichten austauschen können. Für Netzwerklogik am Avatar eignet sich daher ein am Avatar befestigtes Prop, wie im Beispiel zum [Umschalten von Avatar-Zubehör](/wasm/examples/avatar/accessory-toggle/).

## Empfang [#receiving]

Der empfangende Client ermittelt anhand der `NetworkId` die Ziel-VM und ordnet dem Absender das zugehörige `Player`-Objekt zu. Anschließend ruft das Spiel für jede Nachricht einmal den Gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` auf, der im Gast `Networking.OnReceiveMessage` auslöst.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Ist der Absender dem empfangenden Client noch nicht als Spieler bekannt, wird die Nachricht ignoriert.

## Größenlimits [#size-budget]

Die Grenzwerte für den Versand sind in `WasmNetworkManager` definiert.

| Konstante | Wert | Bedeutung |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Dauerhafte Senderate je VM |
| `MaxBytesSendSpike` | 32768 | Kurzzeitlimit für den Zähler der gesendeten Datenmenge |
| `MaxBytesQueued` | 262144 | Maximale Größe der Warteschlange je VM |
| `MaxBatchBytes` | 8128 | Maximale Größe eines Nachrichtenbündels bei höchstens 8113 Byte Nutzdaten pro Nachricht |

`WillMessageBeDropped(size)` liefert true, wenn die Warteschlange durch die Nachricht überlaufen würde oder `size + 15 > 8128` gilt. Das Kurzzeitlimit bleibt bei dieser Prüfung unberücksichtigt. Die Auslastung des Kurzzeitlimits lässt sich mit `NetworkCloggedPercentage()` abfragen. Der Wert kann über 1 liegen, da er nicht nach oben begrenzt wird. Solange er hoch bleibt, sollte der Versand gedrosselt werden.

Für häufige Nachrichten eignen sich kleine Nutzdaten und eine unzuverlässige Zustellung. Datenmengen über etwa 8 KB lassen sich in gekennzeichnete Abschnitte aufteilen, die der Empfänger wieder zusammensetzt. Steigt `NetworkCloggedPercentage()`, sollten entbehrliche Aktualisierungen ausgesetzt werden.

## Adressierung der Empfänger [#addressing]

Spieler werden über ihre Netzwerk-ID vom Typ `short` adressiert, die sich mit `Player.GetNetworkId()` abfragen lässt. Die Spieler lassen sich über `Player.GetAllPlayers()` oder `Player.GetRemotePlayers()` auflisten. Ist die ID-Liste leer oder null, wird die Nachricht an alle anderen Spieler der Instanz zugestellt. Mit `loopback: true` erhält auch der Absender die eigene Nachricht.

## Zuständigkeit für den gemeinsamen Zustand [#authority-patterns]

Im einfachsten Modell darf nur der zuständige Spieler den gemeinsamen Zustand ändern, während alle anderen ihn lediglich lesen. In einer Welt liegt es nahe, diese Aufgabe dem Besitzer der Instanz zuzuweisen. `Networking.GetInstanceOwner()` ist im aktuellen Spiel-Build allerdings nur ein Platzhalter. Die Hostfunktion in `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) liefert das Handle mit dem Rohwert `0`, sodass im Gast ein `Player`-Wrapper ohne zugehörigen Spieler entsteht. Der Ausdruck `GetInstanceOwner() == LocalPlayer.PlayerObject` ergibt deshalb auf jedem Client false. Auch `OnInstanceOwnerChange` eignet sich nicht zur anfänglichen Ermittlung des Besitzers, da das Ereignis erst bei einem Besitzerwechsel ausgelöst wird. Bis dahin kann das Skript den Besitzer der Instanz nicht ermitteln.

Der zuständige Spieler lässt sich auf jedem Client unabhängig ermitteln. `Player.GetAllPlayers()` enthält neben den anderen Spielern auch den lokalen Spieler. Da der Server die Netzwerk-IDs vergibt, stimmen sie auf allen Clients überein. Wird der Spieler mit der niedrigsten Netzwerk-ID als zuständig festgelegt, kommen alle Clients ohne Nachrichtenaustausch zum selben Ergebnis.

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Lokale Schreibzugriffe sind nur zulässig, wenn `IsAuthority()` true ergibt. Beim Empfang wird ein Zustand nur übernommen, wenn `sender == GetAuthority()` gilt. In `OnPlayerJoined` sendet der zuständige Spieler den aktuellen Zustand an den neu beigetretenen Spieler. Da der Spieler, der die Instanz verlässt, in `OnPlayerLeft` noch in der Liste von `GetAllPlayers()` enthalten sein kann, wird er als `ignore` übergeben. War er bisher zuständig, geht die Zuständigkeit bei der Prüfung sofort auf den Spieler mit der nächsthöheren ID über. Dieser sendet den ihm zuletzt bekannten Zustand erneut, damit alle Clients auf demselben Stand bleiben. Weil die Reihenfolge in `GetAllPlayers()` je nach Client unterschiedlich ist, darf die Position in der Liste weder die Teamzuordnung noch die Zugreihenfolge bestimmen. Dazu werden die Spieler nach Netzwerk-ID sortiert oder anhand dieser IDs verglichen. Die Beispiele [Vernetzter Klickzähler](examples/06-networked-counter.md), [Rundenbasiertes Spiel](examples/world/turn-based.md) und [Mehrspieler-Rollenspiel](examples/world/networked-rpg.md) zeigen die vollständige Umsetzung.

Bei einem Prop erübrigt sich die Wahl, da der Spieler zuständig ist, der es gespawnt hat. Vor dem Versand wird `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` geprüft. Beim Empfang wird der Absender mit `Prop.GetCurrentProp().GetSpawner()` verglichen.

Ein zweites Modell beschränkt die Schreibzugriffe jedes Spielers auf den eigenen Zustand. Das verursacht wenig Aufwand, allerdings können die Nachrichten in anderer Reihenfolge eintreffen, als sie gesendet wurden. Deshalb wird ein Zeitstempel oder eine Sequenznummer mitgesendet. In einem dritten Modell werden einzelne Aktionen zuverlässig übertragen, sodass jeder Client sie selbst anwenden kann.

Unabhängig vom gewählten Modell laufen Prop- und Avatar-Skripte auf jedem Client, der den Inhalt geladen hat. Soll bei einem Prop ausschließlich der Spieler senden, der es gespawnt hat, wird der Besitzerkontext mit `WasmUtils.GetOwnerContext()` geprüft. Bei einem Avatar liefert dieser Aufruf im aktuellen Spiel-Build `None`. Ob der lokale Spieler den Avatar trägt, lässt sich dort durch den Vergleich von `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` feststellen.

## Props [#props]

Für Props gibt es im aktuellen Spiel-Build keinen eigenen Netzwerkpfad. Prop-VMs verwenden denselben Netzwerkcode in `WasmScripting.WasmNetworkManager` und dieselben Konstanten wie Welt-VMs. Da die Importe keine Zugriffsprüfung ausführen, kann jede Kopie senden, sowohl auf dem Client des Spielers, der das Prop gespawnt hat, als auch auf den Clients aller anderen Spieler.

| Aspekt | Verhalten im aktuellen Spiel-Build |
| --- | --- |
| Versandlimits | Je VM und damit je geladener Prop-Instanz gelten eine dauerhafte Senderate von 8192 Byte pro Sekunde, ein Kurzzeitlimit von 32768 Byte, bis zu 262144 Byte in der Warteschlange und höchstens 8113 Byte pro Nachricht. |
| Empfänger | Nachrichten erreichen die Kopien derselben Prop-Instanz auf anderen Clients. Im Nachrichtenbündel steht die `NetworkId` der VM, die als Hashwert aus dem Namen des Wurzelobjekts gebildet wird. |
| Später beitretende Spieler | Da der Host keinen Nachrichtenverlauf speichert, werden frühere Nachrichten nicht erneut zugestellt. Eine später geladene Kopie erhält nur Nachrichten, die nach dem Laden gesendet werden. Der aktuelle Zustand sollte in `Start` bei dem Spieler angefragt werden, der das Prop gespawnt hat. |
| Bewegung des Props | Das Spiel synchronisiert Props über ein eigenes System, das weder `WasmNetworkManager` noch dessen Versandbudget nutzt. Ob das System eine ausschließlich per Skript gesteuerte Bewegung des Wurzelobjekts erfasst, ist noch nicht bestätigt. Erfahrungsberichten zufolge wird die Bewegung synchronisiert, wenn auf dem Client des Spielers, der das Prop gespawnt hat, zusätzlich ein `CVRParameterStream` für das Prop läuft. Bevor ein Skript auf diese Synchronisierung angewiesen ist, sollte das Verhalten geprüft werden. |
| Verwerfen von Nachrichten ohne Fehlermeldung | `SendMessage` kehrt ohne Fehler zurück, wenn der Client nicht senden kann, die Nachricht größer als 8113 Byte ist, die Warteschlange über 262144 Byte anwachsen würde oder jede angegebene Spieler-ID entweder zum Absender gehört oder unbekannt ist. Wird die Verbindung getrennt, leert CVR die Warteschlange. |

Da jede Kopie senden kann, sollten Nachrichten über den gemeinsamen Zustand nur versendet werden, wenn `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` gilt. Beim Empfang wird der Absender mit `Prop.GetCurrentProp().GetSpawner()` verglichen. Im Beispiel [Würfel-Prop](examples/prop/dice-roller.md) sind beide Prüfungen umgesetzt.

## Quelle [#source]

| Quelle | Inhalt |
| --- | --- |
| `NetworkingBindings` | Hostimporte |
| `WasmNetworkManager` | Warteschlange, Nachrichtenbündelung, Versandlimits und Empfang |
| `SendType` | Zustellmodi |
| `WasmScripting.Networking` | Gast-API |

## Verwandte Themen [#related]

Die Seite zu [BufferReader und BufferWriter](api/buffer-reader-writer.md) erläutert das Packen von Nutzdaten. Unter [Ereignisse](events.md) sind `OnPlayerJoined` und `OnPlayerLeft` beschrieben, die den Wechsel der Zuständigkeit steuern. Die Seite [Grenzwerte](limits.md) führt alle Budgets zusammen.
