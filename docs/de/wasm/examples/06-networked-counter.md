---
title: "06: Vernetzter Klickzähler"
description: Der Spieler mit der niedrigsten Netzwerk-ID verwaltet den gemeinsamen Zähler einer Instanz und sendet den Stand per Reliable. BufferWriter schreibt die Nutzdaten, die auf den anderen Clients mit BufferReader gelesen werden.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

In diesem Beispiel teilen sich alle Spieler einer Instanz denselben Klickzähler. Nur der zuständige Client ändert `count` und sendet den neuen Zählerstand an alle, sodass die übrigen Clients den Wert aus seinen `Reliable`-Nachrichten übernehmen können. Das Skript sendet und empfängt mit `Networking.SendMessage` und `Networking.OnReceiveMessage`, schreibt und liest die Nutzdaten mit `BufferWriter` / `BufferReader` und regelt den Wechsel der Zuständigkeit über `OnPlayerLeft`.

## Szenenaufbau im Weltkontext [#scene-setup-world-context]

Der Aufbau entspricht [02: Klickzähler](02-click-counter.md). Zum Canvas gehören ein oder zwei Button-Komponenten und ein `TextMeshProUGUI` für die Anzeige. Die Schaltflächen werden mit `OnClicked` und `OnResetClicked` verbunden. Als Zählerkomponente dient `NetworkedCounter` anstelle von `ClickCounter`.

## Code [#code]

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

Der Quellcode steht in `examples/06_NetworkedCounter.cs`.

## Zuständigkeit für den Zählerstand [#the-authority-pattern]

Zwei Fehler sind bei Netzwerkskripten besonders schwer zu beherrschen. Wenn alle Clients den Zustand ändern dürfen, können Änderungen kollidieren, Zustände auseinanderlaufen oder der zuletzt verarbeitete Schreibzugriff einen anderen überschreiben. Außerdem können Clients ohne Zuständigkeit Nachrichten an alle senden, die von anderen Clients übernommen werden.

Das Skript vermeidet beide Fehler, indem es nur einem Client Schreibzugriff gewährt. Für die Auswahl läge `Networking.GetInstanceOwner()` nahe, doch im aktuellen Spiel-Build ist der Aufruf ein Platzhalter und liefert keinen tatsächlichen Spieler. Der Vergleich mit `LocalPlayer.PlayerObject` ergibt daher auf keinem Client eine Übereinstimmung. Stattdessen ermittelt jeder Client die Zuständigkeit selbst. Dazu durchläuft `GetAuthority` die Liste aus `Player.GetAllPlayers()`, in der sowohl der lokale als auch alle anderen Spieler stehen, und gibt den Spieler mit der niedrigsten Netzwerk-ID zurück. Da der Server die IDs vergibt und sie auf allen Clients übereinstimmen, kommt jeder Client ohne Nachrichtenaustausch zum selben Ergebnis. Die Reihenfolge der Liste kann dagegen von Client zu Client abweichen, weshalb das Skript die IDs vergleicht, anstatt den ersten Eintrag zu übernehmen.

Vier Stellen im Code hängen von der Zuständigkeit ab.

1. Die lokalen Schreibzugriffe sind auf den zuständigen Client beschränkt. `OnClicked` und `OnResetClicked` kehren vorzeitig zurück, wenn `IsAuthority()` den Wert false liefert. Auf allen übrigen Clients bleibt ein Klick damit ohne Wirkung.
2. Bei eingehenden Nachrichten prüft `HandleMessage` den Absender und verwirft die Nachricht, wenn `sender` von `GetAuthority()` abweicht.
3. Sobald ein Spieler beitritt, sendet der zuständige Client in `OnPlayerJoined` den aktuellen Zählerstand an alle, damit ihn auch der neu beigetretene Spieler erhält.
4. Beim Verlassen der Instanz kann der betreffende Spieler noch in der Liste stehen, während das Ereignis verarbeitet wird. Deshalb ruft `OnPlayerLeft` die Methode `IsAuthority(player)` mit diesem Spieler als `ignore` auf. Der Client, der dadurch die Zuständigkeit übernimmt, sendet seinen Zählerstand sofort an alle, damit alle Kopien wieder denselben Wert haben.

## Serialisierung mit BufferWriter und BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Der Zählerstand wird in diesem Format übertragen.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` bezieht sein Array aus einem gemeinsamen Array-Pool. Dank der Deklaration mit `using var` wird es nach dem Senden an den Pool zurückgegeben. `Networking.SendMessage(BufferWriter, ...)` überträgt nur die bis dahin geschriebenen Bytes (`writer.Span`). Auf der Empfängerseite liest `BufferReader` als `ref struct` unmittelbar aus dem vom Host übergebenen `Span<byte>`, ohne die Daten zu kopieren. Die Einzelheiten zum Format stehen unter [BufferReader und BufferWriter](../api/buffer-reader-writer.md).

Das Tag-Byte ermöglicht Erweiterungen, ohne bestehende Parser zu beeinträchtigen. Für weitere Nachrichtentypen lassen sich etwa `MSG_RESET = 2` und `MSG_SNAPSHOT = 3` definieren, da der Ereignishandler unbekannte Tags ignoriert.

## Wahl des Sendetyps [#sendtype-choice]

Da Klicks auf Schaltflächen einzelne Ereignisse sind, verwendet das Skript `SendType.Reliable`, damit jede Aktualisierung alle Clients in der richtigen Reihenfolge erreicht. Für kontinuierliche Datenströme, etwa eine Positionsangabe pro Frame, eignen sich dagegen `SendType.Unreliable` oder `SendType.UnreliableSequenced`.

## Berechtigungsmodell [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` und `LocalPlayer.PlayerObject` sind in Welten und Props gebunden und kommen ohne Zugriffsprüfung aus. Die Senderate ist pro VM begrenzt. Die Seite [Netzwerk](../networking.md) führt die Grenzwerte, die Sendetypen und die Möglichkeiten zur Adressierung auf.

## Erweiterungsmöglichkeiten [#extending-it]

Bei einem eigenen Zähler pro Spieler erübrigt sich eine zentrale Zuständigkeit. Die Zählerstände lassen sich in einem `Dictionary<short, int>` mit `Player.GetNetworkId()` als Schlüssel ablegen, und jeder Spieler sendet seinen eigenen Wert an alle.

Bei jedem Beitritt sendet das Skript den Zählerstand an alle, was für eine einzelne Ganzzahl wenig Aufwand bedeutet. Sind mehr Zustandsdaten zu übertragen, kann der zuständige Client `MSG_COUNT` mit der Empfängerliste `new short[] { player.GetNetworkId() }` in `OnPlayerJoined(Player player)` gezielt an den neu beigetretenen Spieler senden. Da die Welt auf dem empfangenden Client zu diesem Zeitpunkt noch laden kann, ist es zuverlässiger, wenn dieser den Wert aus seinem eigenen `Start` anfordert.

Klicks in rascher Folge lassen sich mithilfe von `Time.time` in einem kurzen Zeitfenster bündeln, sodass weniger Nachrichten anfallen. Soll die Anzeige schon vor der Bestätigung auf einen Klick reagieren, können die übrigen Clients ihre Anzeige sofort aktualisieren und den Klick beim zuständigen Client melden. Dieser übernimmt die Änderung und sendet das Ergebnis an alle.

Die Seite [Ereignisse](../events.md) dokumentiert `OnPlayerJoined`, `OnPlayerLeft` und den Delegaten `Networking.OnReceiveMessage`. Unter [Netzwerk](../networking.md) ist das Modell für die Zuständigkeit ausführlicher beschrieben.
