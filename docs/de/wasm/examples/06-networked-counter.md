---
title: "06: Vernetzter Klickzähler"
description: "Gemeinsamer Zähler einer Instanz: Der Spieler mit der niedrigsten Netzwerk-ID ist zuständig und sendet mit BufferWriter gepackte Reliable-Updates."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Dieses Beispiel erweitert den Klickzähler um einen gemeinsamen Zählerstand für alle Spieler einer Instanz. Der zuständige Spieler ändert `count` und sendet den Wert an alle, sodass die übrigen Clients die Aktualisierungen von diesem Spieler übernehmen. Das Beispiel verwendet `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` und `BufferReader` und berücksichtigt den Wechsel der Zuständigkeit, wenn der zuständige Spieler die Instanz verlässt. Es ist für Welten konzipiert.

## Einrichtung der Szene [#scene-setup]

Der Aufbau entspricht [02: Klickzähler](02-click-counter.md), mit einem Canvas im Weltkoordinatensystem, einer oder zwei Button-Komponenten und einem `TextMeshProUGUI` für die Anzeige. Als Zählerkomponente wird `NetworkedCounter` anstelle von `ClickCounter` hinzugefügt. Die Textanzeige wird in `Display` gezogen und die Schaltflächen werden mit `OnClicked` und `OnResetClicked` verbunden.

## Code [#code]

Dieses Skript ist für Welten vorgesehen. Es läuft auch in Props.

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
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
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

Das Skript steht auch unter [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs) zum Download bereit.

## Zuständigkeit für den Zählerstand [#the-authority-pattern]

Zwei typische Fehler treten bei Netzwerkskripten auf. Wenn alle Clients den Zustand ändern, entstehen Konflikte und die Zustände der Clients weichen voneinander ab. Außerdem können nicht zuständige Clients Aktualisierungen senden, die andere Clients übernehmen.

Das Skript vermeidet beide Fehler, indem es nur einem Client erlaubt, den Zustand zu ändern. Für die Auswahl bietet sich `Networking.GetInstanceOwner()` an. Im aktuellen Spiel-Build gibt die Methode jedoch keinen tatsächlichen Spieler zurück, sodass der Vergleich mit `LocalPlayer.PlayerObject` auf keinem Client eine Übereinstimmung ergibt. Jeder Client ermittelt deshalb selbst den zuständigen Spieler. Dazu durchläuft `GetAuthority` die Liste aus `Player.GetAllPlayers()` (alle anderen Spieler sowie den lokalen Spieler) und gibt den Spieler mit der niedrigsten Netzwerk-ID zurück. Da der Server die Netzwerk-IDs vergibt und diese auf allen Clients übereinstimmen, ermitteln alle Clients denselben Spieler ohne Nachrichtenaustausch. Die Reihenfolge der Liste kann dagegen je nach Client abweichen. Deshalb vergleicht das Skript die IDs, anstatt den ersten Eintrag zu übernehmen.

Vier Stellen im Code hängen von der Zuständigkeit ab.

1. Lokale Schreibzugriffe sind beschränkt. `OnClicked` und `OnResetClicked` kehren vorzeitig zurück, wenn `IsAuthority()` false ergibt. Auf allen anderen Clients bleibt ein Klick damit ohne Wirkung.
2. Eingehende Nachrichten werden geprüft. `HandleMessage` verwirft jede Nachricht, deren `sender` von `GetAuthority()` abweicht. Das Spiel trägt `sender` selbst ein, sodass ein Client sich nicht als anderer Spieler ausgeben kann.
3. Neu beigetretene Spieler erhalten den Zählerstand. `OnPlayerJoined` wird beim Beitritt eines Spielers auf allen Clients aufgerufen, auch auf dem eigenen Client beim eigenen Beitritt. Der zuständige Client sendet den aktuellen Zählerstand, damit ihn der neu beigetretene Spieler übernimmt.
4. Bei einem Wechsel der Zuständigkeit wird der Zählerstand erneut synchronisiert. `OnPlayerLeft` ruft `IsAuthority(player)` mit dem Spieler, der die Instanz verlässt, als `ignore` auf, weil dieser während des Ereignisses noch in der Liste stehen kann. Der nun zuständige Client sendet sofort seinen Zählerstand, sodass alle Clients wieder denselben Wert übernehmen.

## Serialisierung der Nachricht [#packing-the-message]

Die Nachricht besteht aus einem Tag-Byte, gefolgt vom Zählerstand.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` schreibt Werte primitiver Datentypen in einen Bytepuffer, den er aus einem gemeinsamen Pool bezieht. Durch die Deklaration mit `using var` wird der Puffer nach dem Senden der Nachricht zurückgegeben. `Networking.SendMessage(BufferWriter, ...)` überträgt nur die bis dahin geschriebenen Bytes. Auf der Empfängerseite liest `BufferReader` die Werte in derselben Reihenfolge aus dem `Span<byte>`, den der Ereignishandler erhält. Ein Lesezugriff über das Ende des Puffers hinaus löst `IndexOutOfRangeException` aus. Unter [BufferReader und BufferWriter](../api/buffer-reader-writer.md) ist das Format dokumentiert.

Das Tag-Byte ermöglicht Erweiterungen des Protokolls, ohne die Funktion älteren Codes zu beeinträchtigen. Für weitere Nachrichten lassen sich `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` und so weiter verwenden, da der Ereignishandler unbekannte Tags ignoriert.

## Wahl des Sendetyps [#choosing-a-send-type]

Klicks auf Schaltflächen sind einzelne Ereignisse. Das Skript verwendet daher `SendType.Reliable`, damit jeder Client jede Aktualisierung in der richtigen Reihenfolge erhält. Fehlt dieses Argument, verwendet `SendMessage` den Standardwert `SendType.Unreliable`. Für kontinuierliche Datenströme, beispielsweise eine Positionsangabe pro Frame, eignen sich `Unreliable` oder `UnreliableSequenced`.

## Grenzwerte [#limits]

Alle Skripte einer Welt oder einer gespawnten Kopie eines Props teilen sich ein Versandbudget von etwa 8 KB pro Sekunde mit einem Kurzzeitlimit von 32 KB. Nachrichten mit mehr als 8113 Bytes werden ohne Fehlermeldung verworfen. Der Absender empfängt seine eigene Nachricht nur, wenn `loopback: true` übergeben wird. Unter [Netzwerk](../networking.md) sind die Grenzwerte und Regeln zur Adressierung aufgeführt.

## Unterstützte Inhaltstypen [#where-it-works]

`Networking` lässt sich sowohl in Welten als auch in Props verwenden. Bei einem Prop kommunizieren die Kopien desselben gespawnten Props miteinander. Bei Avataren erreichen die Nachrichten des Avatarträgers im aktuellen Spiel-Build die anderen Spieler grundsätzlich nicht ([Beispiele im Avatarkontext](avatar/index.md)).

## Test [#test-it]

Build & Test lädt die Welt nur auf dem eigenen Client. Für den Test muss die Welt daher hochgeladen und dieselbe Instanz mit zwei Clients betreten werden (mit einem weiteren Spieler oder einem zweiten Konto).

1. Auf beiden Clients klicken. Nur der zuständige Client ändert die Zahl, und beide Anzeigen zeigen denselben Wert.
2. Einen dritten Spieler beitreten lassen oder mit dem zweiten Client erneut beitreten. Die Anzeige des neu beigetretenen Spielers zeigt sofort den aktuellen Zählerstand.
3. Den zuständigen Spieler die Instanz verlassen lassen. Der verbleibende Client übernimmt die Zuständigkeit, behält den Zählerstand bei und reagiert nun selbst auf Klicks.

Falls die Anzeigen voneinander abweichen, lassen sich die Spiellogs aller beteiligten Clients ([Spiellogs](/logs/)) auf Ausnahmen in `HandleMessage` prüfen.

## Erweiterungen [#extending-it]

Bei einem eigenen Zähler pro Spieler erübrigt sich eine zentrale Zuständigkeit. Die Zählerstände lassen sich in einem `Dictionary<short, int>` mit `Player.GetNetworkId()` als Schlüssel ablegen, und jeder Spieler sendet seinen eigenen Wert.

Bei jedem Beitritt sendet das Skript den Zählerstand an alle, was für eine einzelne Ganzzahl wenig Aufwand bedeutet. Bei umfangreicheren Zustandsdaten kann der zuständige Client die Nachricht `MSG_COUNT` gezielt nur an `new short[] { player.GetNetworkId() }` in `OnPlayerJoined(Player player)` senden. Da die Welt auf dem neu beigetretenen Client zu diesem Zeitpunkt noch laden kann, ist es zuverlässiger, wenn dieser den Wert aus seinem eigenen `Start` anfordert.

Klicks in rascher Folge lassen sich mithilfe von `Time.time` zeitlich begrenzen, sodass weniger Nachrichten anfallen. Damit alle Spieler klicken können, können die übrigen Clients eine Anfrage für den Klick an den zuständigen Client senden, der die Änderung übernimmt und das Ergebnis an alle sendet.

Unter [Ereignisse](../events.md) sind `OnPlayerJoined`, `OnPlayerLeft` und der Delegat `Networking.OnReceiveMessage` dokumentiert. Unter [Netzwerk](../networking.md) ist das Modell für die Zuständigkeit ausführlicher beschrieben.
