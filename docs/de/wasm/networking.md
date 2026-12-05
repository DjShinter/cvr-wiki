---
title: Netzwerk
description: Wie CVR-WASM-Skripte Nachrichten mit binären Nutzdaten an andere Spieler senden und wie das Spiel diese Nachrichten bündelt, begrenzt und verwirft.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Mit `Networking.SendMessage` schickt dein Skript Nachrichten an seine Kopien auf anderen Clients. Du stellst Nutzdaten als Byte in die Warteschlange, entweder für alle anderen Spieler oder für eine Liste von Netzwerk-IDs von Spielern. Einmal pro Netzwerk-Tick bündelt CVR die Warteschlange jeder VM in Mod-Netzwerknachrichten. Pro VM stehen dauerhaft 8 KB/s, kurzzeitig 32 KB und 256 KB für die Warteschlange zur Verfügung. Eine einzelne Nachricht darf höchstens 8113 Byte Nutzdaten enthalten.

Die API ist in beiden Linkern verfügbar. Du kannst sie also in Welten, Props und Avataren aufrufen. Bei Avataren gibt es im aktuellen Spielbuild eine Einschränkung. Nachrichten von der Avatar-Kopie auf dem Client des Trägers erreichen die anderen Kopien nie (siehe [Nachrichten bündeln und senden](#batching-and-flushing)).

## Gast-API

Im Gast verwendest du die Klasse `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Zum Packen der Nutzdaten verwendest du in der Regel [BufferWriter und BufferReader](api/buffer-reader-writer.md).

## Hostimporte

Alle folgenden Importe liegen im Modul `CVR` und stammen aus `NetworkingBindings`. Sie kommen ohne Aufruf von `CheckAccess` aus.

| Import | Signatur | Hinweise |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` ist ein Array von Netzwerk-IDs vom Typ `short`. Bei Länge 0 geht die Nachricht an alle anderen Spieler |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Siehe [Größenlimits](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Platzhalter, der in diesem Build das rohe Handle `0` zurückgibt. Der Gast erhält damit ein `Player`-Objekt ohne zugehörigen Spieler. Eine Alternative findest du unter [Zuständigkeit für den gemeinsamen Zustand](#authority-patterns) |
| `Networking_get_Ping_1` | `() -> i32` | Ping der Verbindung zum Spielserver in ms |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Gibt in diesem Build 0 zurück |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Aktuelle Unix-Zeit in ms abzüglich der Startzeit. In diesem Build entspricht der Wert daher der aktuellen Zeit |

Das Gastmodul verarbeitet das Flag `loopback` intern. Der Host bekommt es daher nie zu sehen.

## Zustellmodi

Die Modi stehen im Enum `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Der Host unterscheidet nur zwischen zuverlässiger und unzuverlässiger Zustellung. Er sendet `Reliable` zuverlässig und die beiden anderen Modi unzuverlässig. Verwende `Reliable` für einzelne Ereignisse, etwa eine beendete Runde oder das Drücken eines Buttons. Verwende `Unreliable` für häufige Zustandsänderungen, bei denen nur der neueste Wert zählt. Wenn bei unzuverlässiger Zustellung die Reihenfolge wichtig ist, gib den Nachrichten eine eigene Sequenznummer mit.

## Senden

`WasmNetworkManager.SendMessage` verwirft die Nachricht in vier Fällen ohne Fehlermeldung. Der Client kann gerade nicht senden (`TempNetworkManager.CanSendMessage()` ergibt false), die Nutzdaten belegen zusammen mit 15 Byte für die Header mehr als 8128 Byte, die Warteschlange der VM würde 262144 Byte überschreiten oder du hast eine Empfängerliste angegeben, in der keine ID zu einem bekannten anderen Spieler gehört.

Deine eigene Client-ID wird aus Empfängerlisten entfernt. Bei mehr als 28 Spielern teilt CVR die Liste auf und stellt mehrere Kopien der Nachricht in die Warteschlange.

## Nachrichten bündeln und senden

`FlushMessages` läuft in der Player-Loop-Phase `Initialization` von Unity und arbeitet für jede VM die folgenden Schritte ab.

1. Zieht vom Zähler für gesendete Byte 8192 Byte pro Sekunde ab.
2. Wartet bis zum nächsten Sendezeitpunkt, also `1 / MetaPort.SystemTickRate` Sekunden nach dem letzten.
3. Leert die gesamte Warteschlange, wenn der Client nicht senden kann.
4. Fasst aufeinanderfolgende Nachrichten mit gleicher Zustellart und denselben Empfängern zu einem Nachrichtenbündel mit bis zu 8128 Byte zusammen. Davon entfallen 11 Byte auf den Header des Bündels und 4 Byte auf jede Nachricht.
5. Hält das Bündel zurück, wenn es den Zähler über 32768 angerechnete Byte bringen würde, und beendet die Verarbeitung für diesen Tick.

Jedes Nachrichtenbündel enthält die `NetworkId` der VM. Auf anderen Clients erhält nur die VM mit derselben ID das Bündel. Die ID ist ein Hashwert aus dem Namen des Wurzelobjekts (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` in `Assembly-CSharp.dll`). Bei Welten und Props hat das Wurzelobjekt auf allen Clients denselben Namen. Ihre Kopien haben daher dieselbe ID.

Bei Avataren weichen die IDs im aktuellen Spielbuild voneinander ab. Als Wurzel dient das Spielerobjekt, unter dem der Avatar hängt. Auf anderen Clients trägt dieses Objekt die Benutzer-ID des Trägers als Namen. Auf dem Client des Trägers heißt es dagegen `_PLAYERLOCAL`. Bis der Avatar geladen ist, hat sich das Tag bereits von `Player` zu `LocalPlayer` geändert. Deshalb wird der Zweig für die Benutzer-ID dort nie ausgeführt. Die Kopie beim Träger erhält so eine andere ID als alle anderen Kopien. Nachrichten von seinem Avatar verwerfen die anderen Clients oder leiten sie an das eigene Avatar-Skript des Empfängers weiter, sofern es eines gibt. Nachrichten an die Kopie beim Träger kommen nie an. Die Kopien auf den Clients zweier anderer Spieler haben dieselbe ID und können sich gegenseitig Nachrichten senden. Wenn du Netzwerklogik für einen Avatar brauchst, leg sie wie im Beispiel [Zubehör umschalten](/wasm/examples/avatar/accessory-toggle/) in ein am Avatar befestigtes Prop.

## Empfangen

Auf dem empfangenden Client sucht das Spiel die VM anhand ihrer `NetworkId`, ermittelt das zum Absender gehörende `Player`-Objekt und ruft pro Nachricht einmal den Gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` auf. Der Export löst im Gast `Networking.OnReceiveMessage` aus.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Der Empfänger ignoriert Nachrichten von Spielern, die ihm noch nicht bekannt sind.

## Größenlimits

Die Konstanten stehen in `WasmNetworkManager`.

| Konstante | Wert | Bedeutung |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Dauerhafte Senderate pro VM |
| `MaxBytesSendSpike` | 32768 | Kurzzeitlimit für den Zähler gesendeter Byte |
| `MaxBytesQueued` | 262144 | Obergrenze für die Warteschlange pro VM |
| `MaxBatchBytes` | 8128 | Maximale Größe eines Nachrichtenbündels. Einzelne Nutzdaten sind höchstens 8113 Byte groß |

`WillMessageBeDropped(size)` liefert true, wenn die Warteschlange überlaufen würde oder `size + 15 > 8128` gilt. Den Zähler für das Kurzzeitlimit prüfst du mit `NetworkCloggedPercentage()`. Drossle den Versand, solange der Wert hoch bleibt. Er ist bei 1 nicht gedeckelt und kann darüber liegen.

Halte häufige Nachrichten klein und sende sie unzuverlässig. Teile Daten über etwa 8 KB in gekennzeichnete Abschnitte auf, die der Empfänger wieder zusammensetzt. Lass entbehrliche Updates aus, wenn `NetworkCloggedPercentage()` steigt.

## Empfänger adressieren

Du adressierst Spieler über die Netzwerk-ID vom Typ `short`, die `Player.GetNetworkId()` liefert. Eine Spielerliste bekommst du mit `Player.GetAllPlayers()` oder `Player.GetRemotePlayers()`. Ist die ID-Liste leer oder null, geht die Nachricht an alle anderen Spieler der Instanz. Der Absender bekommt seine eigene Nachricht nur dann zurück, wenn du `loopback: true` übergibst.

## Zuständigkeit für den gemeinsamen Zustand

Im einfachsten Modell schreibt ein zuständiger Spieler den gemeinsamen Zustand. Alle anderen lesen ihn nur. In einer Welt bietet sich dafür der Besitzer der Instanz an, doch `Networking.GetInstanceOwner()` ist im aktuellen Spielbuild ein Platzhalter. Die Hostfunktion in `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) gibt das rohe Handle `0` zurück. Der Gast erhält dadurch ein `Player`-Objekt ohne zugehörigen Spieler. `GetInstanceOwner() == LocalPlayer.PlayerObject` ist daher auf jedem Client false. `OnInstanceOwnerChange` hilft hier ebenfalls wenig. Das Ereignis wird erst beim Wechsel des Besitzers ausgelöst. Bis dahin kann ein Skript nicht ermitteln, wer die Instanz besitzt.

Lass stattdessen jeden Client selbst denselben zuständigen Spieler bestimmen. `Player.GetAllPlayers()` liefert die anderen Spieler und den lokalen Spieler. Der Server vergibt die Netzwerk-IDs, deshalb sind sie auf allen Clients gleich. Wähle den Spieler mit der niedrigsten Netzwerk-ID. So kommen alle Clients ohne eine einzige Nachricht zum selben Ergebnis.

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

Prüfe vor jeder lokalen Änderung `IsAuthority()` und übernimm beim Empfang den Zustand nur, wenn `sender == GetAuthority()` gilt. In `OnPlayerJoined` sendet der zuständige Spieler den aktuellen Zustand an den neu hinzugekommenen Spieler. In `OnPlayerLeft` kann der Spieler, der gerade geht, noch in `GetAllPlayers()` auftauchen. Übergib ihn daher als `ignore`. War er bisher zuständig, besteht der Spieler mit der nächsthöheren ID die Prüfung sofort und sendet den Zustand, den er zuletzt kannte. So bleiben alle auf demselben Stand. Die Reihenfolge in `GetAllPlayers()` unterscheidet sich je nach Client. Wenn du Teams zuteilst oder eine Zugreihenfolge festlegst, sortiere oder vergleiche nach Netzwerk-ID. Die Beispiele [Vernetzter Klickzähler](examples/06-networked-counter.md), [Rundenbasiertes Spiel](examples/world/turn-based.md) und [Mehrspieler-Rollenspiel](examples/world/networked-rpg.md) setzen dieses Modell vollständig um.

Bei einem Prop übernimmt der Spieler, der es gespawnt hat, diese Aufgabe. Prüfe beim Senden `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` und vergleiche beim Empfang den Absender mit `Prop.GetCurrentProp().GetSpawner()`.

In einem zweiten Modell schreibt jeder Spieler nur seinen eigenen Zustand. Das ist günstig, aber die Nachrichten können sich überholen. Gib deshalb einen Zeitstempel oder eine Sequenznummer mit. In einem dritten Modell sendest du einzelne Aktionen zuverlässig und lässt jeden Client sie selbst anwenden.

Prop- und Avatar-Skripte laufen bei allen drei Modellen auf jedem Client, der den Inhalt geladen hat. Wenn bei einem Prop nur der Spieler senden soll, der es gespawnt hat, prüfe `WasmUtils.GetOwnerContext()`. Bei einem Avatar liefert der Aufruf im aktuellen Spielbuild `None`. Vergleiche dort `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject`.

## Props

Im aktuellen Spielbuild nutzt eine Prop-VM denselben Netzwerkcode in `WasmScripting.WasmNetworkManager` und dieselben Konstanten wie eine Welt-VM. Da keiner der Importe eine Zugriffsprüfung ausführt, können sowohl die Kopie beim Spieler, der das Prop gespawnt hat, als auch die Kopien bei allen anderen Spielern senden.

| Frage | Antwort für den aktuellen Spielbuild |
| --- | --- |
| Budget | Pro VM und damit pro geladener Prop-Instanz gelten 8192 Byte pro Sekunde dauerhaft, 32768 Byte kurzzeitig, 262144 Byte in der Warteschlange und 8113 Byte pro Nachricht |
| Empfänger | Kopien derselben Prop-Instanz auf anderen Clients. Das Nachrichtenbündel enthält die `NetworkId` der VM, einen Hashwert aus dem Namen des Wurzelobjekts |
| Später hinzukommende Spieler | Der Host speichert keinen Nachrichtenverlauf. Eine später geladene Kopie bekommt nur Nachrichten, die nach dem Laden gesendet wurden. Frag in `Start` beim Spieler, der das Prop gespawnt hat, nach dem aktuellen Zustand |
| Das Prop bewegen | Das Spiel synchronisiert Props über ein eigenes System. Es läuft unabhängig von `WasmNetworkManager` und dessen Budget. Ob dieses System auch eine rein per Skript ausgelöste Bewegung des Wurzelobjekts erkennt, ist offen. Creator berichten, dass es klappt, wenn das Prop beim Spieler, der es gespawnt hat, zusätzlich einen `CVRParameterStream` ausführt. Teste das, bevor du dich darauf verlässt |
| Verwerfen ohne Fehlermeldung | `SendMessage` kehrt ohne Fehlermeldung zurück, wenn der Client nicht senden kann, die Nachricht größer als 8113 Byte ist, die Warteschlange über 262144 Byte wachsen würde oder alle angegebenen Spieler-IDs zu dir selbst gehören oder unbekannt sind. Bei einem Verbindungsabbruch leert CVR die Warteschlange |

Da jede Kopie senden kann, prüfe mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, ob dein Client den gemeinsamen Zustand senden soll. Vergleiche beim Empfang den Absender mit `Prop.GetCurrentProp().GetSpawner()`. Das Beispiel [Würfel](examples/prop/dice-roller.md) zeigt beide Prüfungen.

## Quelle

| Quelle | Inhalt |
| --- | --- |
| `NetworkingBindings` | Hostimporte |
| `WasmNetworkManager` | Warteschlange, Bündeln von Nachrichten, Budgets und Empfang |
| `SendType` | Zustellmodi |
| `WasmScripting.Networking` | Gast-API |

## Siehe auch

[BufferWriter und BufferReader](api/buffer-reader-writer.md) zeigt, wie du Nutzdaten packst. Unter [Ereignisse](events.md) findest du `OnPlayerJoined` und `OnPlayerLeft` für den Wechsel der Zuständigkeit. Die Seite [Grenzwerte](limits.md) sammelt alle Budgets.
