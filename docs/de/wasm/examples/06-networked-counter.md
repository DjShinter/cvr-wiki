---
title: "06: Vernetzter Klickzähler"
description: Alle Spieler in der Instanz teilen sich einen Zähler. Der Spieler mit der niedrigsten Netzwerk-ID verwaltet den Zählerstand und verschickt Reliable-Updates, die mit BufferWriter gepackt und mit BufferReader gelesen werden.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Dieses Beispiel erweitert den Klickzähler um einen gemeinsamen Zählerstand für alle Spieler in der Instanz. Ein Spieler ist für den Zähler zuständig. Sein Client ändert `count` und sendet den Wert an alle anderen Clients, die ihn aus den empfangenen `Reliable`-Updates übernehmen. Das Beispiel nutzt `Networking.SendMessage` und `Networking.OnReceiveMessage`, packt und liest die Nutzdaten mit `BufferWriter` / `BufferReader` und übergibt die Zuständigkeit über `OnPlayerLeft`.

## Szene einrichten (Weltkontext)

Richte die Szene wie bei [02: Klickzähler](02-click-counter.md) ein. Du brauchst einen Canvas, einen oder zwei Buttons und ein `TextMeshProUGUI` für die Anzeige. Verbinde die Buttons mit `OnClicked` und `OnResetClicked`. Verwende als Komponente `NetworkedCounter` anstelle von `ClickCounter`.

## Code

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

Quelldatei `examples/06_NetworkedCounter.cs`.

## Wer den Zählerstand verwaltet

Wenn alle Clients den Zustand ändern, können sich Änderungen in die Quere kommen. Zählerstände laufen auseinander oder die zuletzt verarbeitete Änderung überschreibt eine andere. Ein weiteres Problem entsteht, wenn Clients ohne Zuständigkeit Nachrichten senden und andere Clients sie trotzdem übernehmen.

Deshalb darf nur ein Client den Zählerstand ändern. Im aktuellen Spielbuild ist `Networking.GetInstanceOwner()` ein Platzhalter und liefert keinen echten Spieler. Der Vergleich mit `LocalPlayer.PlayerObject` ist daher auf jedem Client falsch. Jeder Client ermittelt den zuständigen Spieler selbst. `GetAuthority` geht die Liste aus `Player.GetAllPlayers()` durch, in der du und die anderen Spieler stehen, und gibt den Spieler mit der niedrigsten Netzwerk-ID zurück. Der Server vergibt die IDs, und sie sind auf allen Clients gleich. So kommen alle ohne eine zusätzliche Nachricht zum selben Ergebnis. Die Reihenfolge der Liste kann sich je nach Client unterscheiden. Deshalb vergleicht das Skript die IDs.

An vier Stellen im Code spielt die Zuständigkeit eine Rolle.

1. Lokale Änderungen sind auf einen Client beschränkt. `OnClicked` und `OnResetClicked` brechen ab, wenn `IsAuthority()` falsch ist. Auf den anderen Clients hat ein Klick damit keine Wirkung.
2. Das Skript prüft eingehende Nachrichten. `HandleMessage` verwirft jede Nachricht, deren `sender` von `GetAuthority()` abweicht.
3. Neu hinzugekommene Spieler erhalten den aktuellen Zählerstand. In `OnPlayerJoined` schickt ihn der zuständige Client an alle, damit ihn auch der Spieler erhält, der gerade beigetreten ist.
4. Beim Wechsel der Zuständigkeit wird der Zählerstand erneut synchronisiert. `OnPlayerLeft` ruft `IsAuthority(player)` mit dem Spieler, der die Instanz verlässt, als `ignore` auf. Dieser Spieler kann während des Ereignisses noch in der Liste stehen. Der neu zuständige Client sendet seinen Wert sofort an alle, damit sie denselben Zählerstand übernehmen.

## Serialisierung mit BufferWriter und BufferReader

Die Nachricht hat folgendes Format.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` leiht sich sein Array aus dem gemeinsamen Array-Pool. Die Deklaration mit `using var` sorgt dafür, dass das Array nach dem Senden wieder in den Pool zurückgeht. `Networking.SendMessage(BufferWriter, ...)` sendet nur die bisher geschriebenen Bytes (`writer.Span`). Beim Empfänger liest `BufferReader` als `ref struct` direkt aus dem `Span<byte>`, den der Host übergibt. Dabei wird nichts kopiert. Das Format ist unter [Buffer Reader und Writer](../api/buffer-reader-writer.md) beschrieben.

Mit dem Kennbyte kannst du das Protokoll erweitern, ohne bestehende Parser anzupassen. Für spätere Nachrichten kannst du etwa `MSG_RESET = 2` oder `MSG_SNAPSHOT = 3` definieren. Der Ereignishandler überspringt unbekannte Kennbytes.

## SendType wählen

Jeder Klick ist ein einzelnes Ereignis. Mit `SendType.Reliable` erhält jeder Client alle Updates in der richtigen Reihenfolge. Verwende für kontinuierliche Daten wie eine Position pro Frame `SendType.Unreliable` oder `SendType.UnreliableSequenced`.

## Berechtigungsmodell

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` und `LocalPlayer.PlayerObject` führen keine Zugriffsprüfung aus. Die Bindungen stehen in Welten und Props zur Verfügung. Für ausgehende Nachrichten gilt ein Limit pro VM. Unter [Netzwerk](../networking.md) findest du die Limits, die Sendetypen und die Adressierung.

## Das Beispiel erweitern

Wenn jeder Spieler einen eigenen Zähler hat, verwaltet er seinen Wert selbst. Verwende ein `Dictionary<short, int>` mit `Player.GetNetworkId()` als Schlüssel und lass jeden Spieler seinen eigenen Zählerstand senden.

Bei jedem Beitritt sendet das Skript den Zählerstand an alle. Für eine einzelne Ganzzahl fällt das kaum ins Gewicht. Bei größeren Datenmengen sollte der zuständige Client `MSG_COUNT` nur an `new short[] { player.GetNetworkId() }` senden. Setze das in `OnPlayerJoined(Player player)` um. Zu diesem Zeitpunkt lädt die Welt beim beitretenden Spieler womöglich noch. Zuverlässiger ist es, wenn sein Client den Wert in seinem eigenen `Start` anfordert.

Wenn Spieler schnell hintereinander klicken, kannst du die Klicks mithilfe von `Time.time` bündeln, damit weniger Nachrichten anfallen. Für eine Anzeige, die sofort auf Klicks reagiert, können die anderen Clients einen Klick beim zuständigen Client melden. Dieser übernimmt die Änderung und sendet das Ergebnis an alle.

Unter [Ereignisse](../events.md) findest du `OnPlayerJoined`, `OnPlayerLeft` und den Delegaten `Networking.OnReceiveMessage`. Unter [Netzwerk](../networking.md) erfährst du mehr darüber, wie du die Zuständigkeit festlegst.
