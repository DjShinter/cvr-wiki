---
title: Netzwerk
description: Binäre Nachrichten zwischen den Kopien von Welt-, Prop- oder Avatarskripten auf den Clients anderer Spieler, Empfängerauswahl, zuverlässige und unzuverlässige Zustellung, Größenlimits und Senderaten, Wahl des zuständigen Spielers, später beitretende Spieler und Prüfung empfangener Nachrichten.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "435f8db0950c"
---

Jeder Spieler in einer Instanz führt eine eigene Kopie eines Skripts aus, deren Änderungen nicht automatisch synchronisiert werden. Mit `Networking.SendMessage` sendet eine Kopie Bytes an dasselbe Skript auf den Clients anderer Spieler. Über `Networking.OnReceiveMessage` erhält sie deren Nachrichten. Welche Daten übertragen werden, welcher Client welchen Teil des Zustands verwaltet und wie später beitretende Spieler auf den aktuellen Stand gebracht werden, hängt von der Implementierung des Skripts ab. Das Verfahren funktioniert in Welten, Props und Avataren gleichermaßen ohne Berechtigung, mit einer unter [Avatarskripte](#avatar-scripts) beschriebenen Einschränkung für Avatare.

## Die API [#the-api]

Im Spiel sind die API-Elemente statisch in `CVR.Networking` deklariert. Auch `SendType` befindet sich im Namensraum `CVR`. In der CCK-Fassung der API, gegen die Unity Skripte kompiliert, befinden sich beide in `WasmScripting`. Netzwerkskripte benötigen daher am Anfang sowohl `using CVR;` als auch `using WasmScripting;`, und die betreffenden Bezeichner dürfen nicht mit ausgeschriebenem Namensraum verwendet werden.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| API-Element | Beschreibung |
| --- | --- |
| `SendMessage` | Stellt die Bytes zur Übertragung an die anderen Kopien in die Warteschlange. Die Überladung mit `BufferWriter` sendet die bisher geschriebenen Daten. Die Methode hat keinen Rückgabewert und löst beim Verwerfen einer Nachricht keine Ausnahme aus. |
| `OnReceiveMessage` | Wird für jede empfangene Nachricht genau einmal aufgerufen und übergibt den Spieler, der sie gesendet hat. |
| `WillMessageBeDropped(size)` | Liefert `true`, wenn eine Nachricht mit `size` Byte zu groß ist oder die Warteschlange zum aktuellen Zeitpunkt überlaufen ließe. |
| `NetworkCloggedPercentage()` | Auslastung des Kurzzeitlimits von 0 bis 1. |
| `Ping` | Ping des lokalen Clients zum Spielserver in Millisekunden. |
| `GetServerStartTime()` | Gibt im aktuellen Spiel-Build 0 zurück. |
| `GetServerUptime()` | Liefert im aktuellen Spiel-Build die aktuelle Unix-Zeit in Millisekunden anhand der Uhr des jeweiligen Spielers. Der Wert eignet sich daher nicht als gemeinsame Zeitbasis. |
| `GetInstanceOwner()` | Platzhalter im aktuellen Spiel-Build. Der Rückgabewert ist ein Objekt ohne zugehörigen realen Spieler. Siehe [Zuständigkeit für den gemeinsamen Zustand](#authority-patterns). |

Zum Packen und Entpacken der Nutzdaten dienen [BufferWriter und BufferReader](api/buffer-reader-writer.md). `BufferWriter.Position` gibt die Anzahl der geschriebenen Bytes an. `Length` bezeichnet die Größe des zugrunde liegenden, meist größeren Puffers. Die Nachrichtengröße wird daher mit `Position` ermittelt.

## Senden und Empfangen [#sending-and-receiving]

Die Anmeldung des Ereignishandlers erfolgt in `Start`, die Abmeldung in `OnDestroy`. Jede Nachricht beginnt mit einem Tag-Byte, damit der Empfänger den Inhalt der nachfolgenden Bytes zuordnen kann.

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` stellt einen Nachrichtenkanal für den gesamten Inhalt bereit. Jedes angemeldete Behaviour einer Welt erhält sämtliche an die Welt zugestellten Nachrichten, weshalb das Tag-Byte auch hier zur Unterscheidung dient. Jedes Prop und jeder Avatar hat einen eigenen, vom Kanal der Welt getrennten Nachrichtenkanal.

Der Span `message` ist nur während der Ausführung des Ereignishandlers gültig, weil der zugrunde liegende Speicher bei dessen Rückkehr freigegeben wird. Benötigte Daten müssen sofort gelesen oder mit `message.ToArray()` kopiert werden. Löst ein Ereignishandler eine Ausnahme aus, wird diese abgefangen und protokolliert. Weitere Handler für dieselbe Nachricht werden übersprungen. Nachrichten von Spielern, die dem empfangenden Client noch nicht bekannt sind, werden bereits vor der Zustellung an das Skript verworfen.

## Empfänger einer Nachricht [#who-receives-a-message]

Eine Nachricht erreicht denselben Inhalt auf anderen Clients der Instanz. Bei einer Welt ist das ihr Weltskript, bei einem Prop sind es die Kopien genau dieses gespawnten Props. Zwei separat gespawnte Exemplare desselben Props empfangen keine Nachrichten voneinander.

| `playerIds` | Empfänger |
| --- | --- |
| `null` oder ein leeres Array | Alle anderen Spieler der Instanz, die den Inhalt geladen haben und sein Skript ausführen. |
| Netzwerk-IDs aus `Player.GetNetworkId()` | Nur die angegebenen Spieler. Die ID des lokalen Spielers und die IDs von Spielern außerhalb der Instanz werden zunächst entfernt. Bleibt keine ID übrig, wird die Nachricht verworfen. Bei mehr als 28 IDs wird die Nachricht in mehreren Kopien gesendet, die jeweils auf das Versandbudget angerechnet werden. |

Hat der Inhaltsfilter Scripts auf einem Client das Avatar- oder Prop-Skript entfernt, fehlt dort die entsprechende Kopie und es werden keine Nachrichten zugestellt (siehe [Ausführung des Skripts auf den Clients](runtime-lifecycle.md#who-runs-your-code)). Das Prop oder der Avatar sollte auch ohne Skript ein brauchbares Erscheinungsbild und Verhalten aufweisen.

Die lokale Kopie erhält die Nachricht nur mit `loopback: true`. Beim Loopback wird der eigene Ereignishandler sofort innerhalb von `SendMessage` mit `LocalPlayer.PlayerObject` als Absender aufgerufen, selbst wenn die Nachricht für alle anderen Empfänger verworfen wird.

## Zuverlässige und unzuverlässige Zustellung [#reliable-or-unreliable]

| `SendType` | Zustellung im aktuellen Spiel-Build |
| --- | --- |
| `Reliable` | Zuverlässige Zustellung durch das Spiel. Geeignet für Ereignisse und Zustände, die ankommen müssen, etwa das Betätigen einer Schaltfläche, ein Rundenergebnis oder der Zustand für einen neu beigetretenen Spieler. |
| `Unreliable` | Unzuverlässige Zustellung, bei der Nachrichten verloren gehen können. Geeignet für häufige Aktualisierungen, bei denen die nächste Nachricht die vorherige ersetzt, etwa eine mehrmals pro Sekunde gesendete Position. |
| `UnreliableSequenced` | Der Versand entspricht genau dem von `Unreliable`. Das Spiel stellt keine Reihenfolge sicher. |

Wenn die Reihenfolge bei unzuverlässig zugestellten Daten relevant ist, muss jede Nachricht einen Zähler enthalten. Nachrichten mit einem älteren Zählerstand als dem zuletzt übernommenen werden ignoriert.

## Größenlimits und Senderaten [#size-and-rate-limits]

Jede geladene Kopie eines Inhalts hat ein eigenes Versandbudget, also die Welt, jedes gespawnte Prop und jeder Avatar.

| Grenzwert | Wert | Folge bei Überschreitung |
| --- | --- | --- |
| Nachrichtengröße | 8113 Byte Nutzdaten | Die Nachricht wird beim Aufruf von `SendMessage` ohne Fehlermeldung oder Logeintrag verworfen. |
| Dauerhafte Senderate | 8 KB pro Sekunde | Nachrichten verbleiben in der Warteschlange, bis wieder Versandbudget verfügbar ist. |
| Kurzzeitlimit | 32 KB | Auch hier pausiert der Versand, bis wieder Versandbudget verfügbar ist. |
| Warteschlange | 256 KB | Neue Nachrichten werden beim Aufruf von `SendMessage` ohne Meldung verworfen. |

Wartende Nachrichten behalten ihre Reihenfolge. Ein Rückstau häufiger Aktualisierungen verzögert daher auch ein dahinter eingereihtes, zuverlässig zuzustellendes Ereignis. `WillMessageBeDropped(size)` ermöglicht eine vorherige Prüfung der Nachrichtengröße und der Warteschlangenkapazität (erste und letzte Tabellenzeile). Das Kurzzeitlimit bleibt dabei unberücksichtigt. Dessen Auslastung lässt sich mit `NetworkCloggedPercentage()` überwachen, sodass entbehrliche Aktualisierungen bei hoher Auslastung ausgesetzt werden können. Die Warteschlange wird auch beim Trennen der Verbindung und beim Entladen des Inhalts geleert.

Häufige Nachrichten sollten klein bleiben und unzuverlässig zugestellt werden. Der Zustand sollte bei Änderungen statt in jedem Frame übertragen werden. Datenmengen über etwa 8 KB werden in nummerierte Abschnitte unterteilt, die der Empfänger wieder zusammensetzt.

## Bündelung und Versand [#batching-and-flushing]

`SendMessage` stellt eine Nachricht lediglich in die Warteschlange. Einmal pro Netzwerk-Tick (40-mal pro Sekunde, sofern die Instanz keine andere Tickrate verwendet) sendet das Spiel die wartenden Nachrichten. Aufeinanderfolgende Nachrichten mit derselben Zustellart und denselben Empfängern werden zu Nachrichtenbündeln von bis zu etwa 8 KB zusammengefasst. Pro Nachricht fallen 4 Byte und pro Bündel 11 Byte an zusätzlichen Daten an, die auf das Versandbudget angerechnet werden.

Jedes Bündel wird anhand des Namens des Wurzelobjekts des Inhalts an denselben Inhalt auf den anderen Clients adressiert. Bei Welten und Props heißt das Wurzelobjekt auf allen Clients gleich, sodass die Nachrichten die jeweiligen Kopien erreichen.

### Avatarskripte [#avatar-scripts]

Bei Avataren funktioniert diese Zuordnung im aktuellen Spiel-Build nicht. Ein Avatar ist dem Spielerobjekt seines Trägers untergeordnet. Auf anderen Clients trägt dieses Objekt die Benutzer-ID des Avatarträgers als Namen, auf dessen eigenem Client heißt es jedoch `_PLAYERLOCAL`. Damit hat die Kopie auf dem Client des Avatarträgers eine andere Adresse als alle übrigen Kopien. Nachrichten vom Avatar auf dem Client seines Trägers erreichen keine der anderen Kopien, und Nachrichten an die Kopie des Trägers kommen nie an. Kopien auf den Clients zweier Betrachter haben dagegen dieselbe Adresse und können Nachrichten austauschen.

Da jeder Client seinem eigenen Spielerobjekt denselben Namen gibt, erreicht eine Nachricht von der Kopie des Avatarträgers dennoch einen Empfänger. Auf jedem anderen Client wird sie an den Avatar zugestellt, den der jeweilige Spieler trägt, sofern dieser Avatar Skripte enthält. Das gilt auch dann, wenn es sich um einen anderen Avatar handelt. Ein an `OnReceiveMessage` angemeldetes Avatarskript kann deshalb Nachrichten von Avataren anderer Spieler erhalten. Jede Avatarnachricht sollte mit einem nur für diesen Avatar verwendeten Tag beginnen. Die Länge muss geprüft und unbekannte Nachrichten müssen ignoriert werden. Netzwerklogik für einen Avatar lässt sich in einem vom Avatar gespawnten Prop unterbringen, wie im Beispiel zum [Umschalten von Avatar-Zubehör](/wasm/examples/avatar/accessory-toggle/).

## Zuständigkeit für den gemeinsamen Zustand [#authority-patterns]

Ein gemeinsamer Zustand lässt sich am einfachsten verwalten, wenn ein zuständiger Spieler ihn ändert und alle anderen ihn nur lesen. In einer Welt liegt es nahe, diese Aufgabe dem Instanzbesitzer zuzuweisen. `Networking.GetInstanceOwner()` gibt im aktuellen Spiel-Build jedoch ein Objekt zurück, dem kein realer Spieler zugeordnet ist. Der Ausdruck `GetInstanceOwner() == LocalPlayer.PlayerObject` ergibt daher auf jedem Client false. Auch `OnInstanceOwnerChange` hilft bei der anfänglichen Ermittlung nicht, da das Ereignis erst bei einem Besitzerwechsel ausgelöst wird und das Skript bis dahin keine Auskunft über den Besitzer erhält.

Der zuständige Spieler lässt sich auf jedem Client unabhängig nach denselben Kriterien auswählen. `Player.GetAllPlayers()` listet alle anderen Spieler sowie den lokalen Spieler auf. Da der Server die Netzwerk-IDs vergibt, stimmen sie auf allen Clients überein. Wird der Spieler mit der niedrigsten Netzwerk-ID ausgewählt, kommen alle Clients ohne Nachrichtenaustausch zum selben Ergebnis.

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Jeder Schreibzugriff wird von `IsAuthority()` abhängig gemacht. Beim Empfang wird ein Zustand nur übernommen, wenn `sender == GetAuthority()` gilt. In `OnPlayerLeft` kann der Spieler, der die Instanz verlässt, noch in der Liste enthalten sein. Er wird deshalb als `ignore` übergeben. War er bisher zuständig, besteht der Spieler mit der nächsthöheren ID die Prüfung sofort und sendet den ihm bekannten Zustand, damit alle Clients auf demselben Stand bleiben. Da sich die Reihenfolge von `GetAllPlayers()` zwischen den Clients unterscheidet, dürfen Rollen wie Teamzugehörigkeit oder Zugreihenfolge nie anhand der Listenposition vergeben werden. Stattdessen wird nach Netzwerk-ID sortiert oder anhand der Netzwerk-IDs verglichen.

| Inhalt | Zuständiger Spieler | Prüfung |
| --- | --- | --- |
| Welt | Spieler mit der niedrigsten Netzwerk-ID | Die oben gezeigten Hilfsmethoden. |
| Prop | Spieler, der das Prop gespawnt hat | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` auf dem Client des Spielers, der das Prop gespawnt hat. Beim Empfang wird `sender` mit `Prop.GetCurrentProp().GetSpawner()` verglichen. |
| Avatar | Avatarträger, mit der oben beschriebenen Einschränkung | `WasmUtils.GetOwnerContext()` gibt bei Avataren im aktuellen Spiel-Build `None` zurück. Daher wird `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` verglichen. |

Für bestimmte Zustände eignen sich zwei weitere Verfahren besser. Wenn jeder Spieler nur seinen eigenen Eintrag ändert (seine Punktzahl oder seinen Sitzplatz), ist kein zentral zuständiger Spieler erforderlich. Jeder Spieler sendet seinen eigenen Wert und die Empfänger übernehmen einen Eintrag nur von dem Spieler, dem er gehört. Wenn Spieler einzelne Aktionen senden (etwa „einen Punkt hinzufügen“), werden diese zuverlässig an den zuständigen Spieler übermittelt. Dessen Client verarbeitet sie in der Reihenfolge ihres Eingangs und sendet das Ergebnis zurück. Das Beispiel am Ende der Seite zeigt dieses Verfahren.

## Später beitretende Spieler [#late-joiners]

Frühere Nachrichten werden nicht erneut zugestellt. Ein neu beitretender Client oder eine später geladene Kopie eines Props erhält nur Nachrichten, die nach dem Laden gesendet werden. Nachrichten für Inhalte, die ein Client noch nicht geladen hat, werden verworfen. Bei einem späteren Beitritt muss daher der aktuelle Zustand gesendet werden.

In einer Welt übernimmt dies der zuständige Spieler in `OnPlayerJoined`. Das Ereignis wird bei einem Beitritt auf allen bereits in der Instanz befindlichen Clients ausgelöst, wie die Hilfsmethode oben zeigt. Die Kopie eines Props auf dem Client eines neu beigetretenen Spielers wird häufig erst kurz nach dem Beitritt geladen und verpasst daher diese Übertragung. Beim Laden fragt die spätere Kopie in `Start` den Zustand bei dem Spieler an, der das Prop gespawnt hat. Dessen Client antwortet dem Absender. Das folgende Prop-Beispiel setzt dieses Verfahren um.

## Prüfung empfangener Nachrichten [#checking-what-you-receive]

Jeder Spieler der Instanz, der den Inhalt geladen hat, kann beliebige Bytes an ihn senden. Jede empfangene Nachricht muss daher als Eingabe geprüft werden.

| Prüfung | Grund |
| --- | --- |
| Absender | Der gemeinsame Zustand wird nur vom zuständigen Spieler bzw. dem Spieler, der das Prop gespawnt hat, übernommen. Der eigene Eintrag eines Spielers wird nur von diesem Spieler akzeptiert. |
| Länge und Tag | `BufferReader` löst bei einer zu kurzen Nachricht eine `IndexOutOfRangeException` aus ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain."). Vor dem Lesen muss `Remaining` geprüft werden, oder die Lesezugriffe werden mit `try`/`catch (Exception)` abgesichert. |
| Jeder Wert | Zahlen werden auf den vorgesehenen Wertebereich begrenzt und Indizes außerhalb der Arrays verworfen. Eine in der Nachricht enthaltene Anzahl darf nur innerhalb einer festgelegten Grenze zur Zuweisung von Arrays oder Zeichenketten verwendet werden. |
| Zulässige Auswirkungen einer Nachricht | Eine Nachricht darf dem Absender keine Möglichkeiten eröffnen, die ihm sonst nicht gewährt würden. |

## Tests [#testing]

Eine über Build & Test gestartete Welt läuft offline. Das Spiel trennt vor dem Laden die Verbindung und öffnet eine lokale Testinstanz (in den Instanzdetails steht "You are currently in a local test instance."). Andere Spieler können nicht beitreten und keine gesendete Nachricht verlässt den Client. Netzwerktests müssen daher in der hochgeladenen Welt stattfinden.

Für den Test werden zwei Clients mit unterschiedlichen Konten in derselben Instanz benötigt. Jeder Sende- und Empfangsvorgang sollte mit der Netzwerk-ID des Absenders (`sender.GetNetworkId()`) protokolliert werden. Anschließend werden typische Fehlerfälle von Netzwerkskripten geprüft. Dazu gehören ein Beitritt nach einer Zustandsänderung, das Verlassen der Instanz durch den zuständigen Spieler, ein vor der Ankunft des zweiten Clients gespawntes Prop und bei Avatarskripten die Frage, ob die Kopie auf dem Client des Avatarträgers überhaupt beteiligt ist.

## Beispiele [#examples]

Dieses Weltskript verwaltet einen gemeinsamen Punktestand. Jeder Spieler kann die Schaltfläche betätigen. Der zuständige Client übernimmt die Änderung, sendet den neuen Punktestand an alle Spieler, bringt später beitretende Spieler auf den aktuellen Stand und übergibt beim Verlassen der Instanz die Zuständigkeit.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

Mit diesem Prop-Skript kann der Spieler, der das Prop gespawnt hat, zwischen untergeordneten GameObjects wechseln. Nur seine Kopie ändert den Zustand. Eine später geladene Kopie fragt den aktuellen Zustand bei diesem Spieler an.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Die Beispiele [Vernetzter Klickzähler](examples/06-networked-counter.md), [Rundenbasiertes Spiel](examples/world/turn-based.md), [Mehrspieler-Rollenspiel](examples/world/networked-rpg.md) und [Würfel-Prop](examples/prop/dice-roller.md) verwenden dieselben Verfahren in umfangreicheren Skripten.

## Verwandte Themen [#related]

Die Seite [BufferWriter und BufferReader](api/buffer-reader-writer.md) beschreibt das Packen der Nutzdaten. Unter [Ereignisse](events.md) sind `OnPlayerJoined` und `OnPlayerLeft` aufgeführt. [WASM-Skripte für Props](prop-scripting.md) erläutert die Rolle des Spielers, der ein Prop gespawnt hat, und die übrigen Kopien des Props. Die Seite [Grenzwerte](limits.md) führt alle Budgets zusammen.
