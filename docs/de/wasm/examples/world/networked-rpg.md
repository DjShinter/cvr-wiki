---
title: Mehrspieler-Rollenspiel
description: "Mehrspieler-Rollenspiel für Welten: Die kleinste Netzwerk-ID bestimmt den Gruppenleiter. Mitglieder sammeln XP, steigen auf und sehen Werte der anderen."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

In der Mehrspielervariante des [Rollenspiels](rpg.md) bilden bis zu 64 Spieler eine gemeinsame Gruppe in einer Welt. Ein zuständiger Spieler verwaltet den maßgeblichen Spielzustand (`List<PartyMember>`) und verarbeitet alle Aktionen. Die anderen Spieler senden Anfragen vom Typ `MSG_ATTACK`, `MSG_REST` oder `MSG_JOIN_REQUEST`. Der zuständige Client prüft die Anfragen, führt die Aktionen aus und sendet einen vollständigen Snapshot an alle Clients. Zuständig ist der Spieler mit der kleinsten Netzwerk-ID, den jeder Client selbst anhand von `Player.GetAllPlayers()` ermittelt. Der Zustand liegt ausschließlich im Arbeitsspeicher und bleibt erhalten, solange sich noch ein Spieler mit dem letzten Snapshot in der Instanz befindet. Sobald alle Spieler die Instanz verlassen, geht der Zustand verloren. Mit `FileStorage` lässt er sich darüber hinaus dauerhaft speichern. Das Skript verwendet `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` und `Networking` und ist für Welten vorgesehen.

## Szeneneinrichtung [#scene-setup]

Für die Szene werden zwei TMP-Anzeigen angelegt, `partyLabel` für die Charakterwerte aller Gruppenmitglieder und `statusLabel` für Rückmeldungen zu Aktionen. Die beiden Schaltflächen Attack und Rest werden mit den als `[ExternallyVisible]` gekennzeichneten Methoden `OnAttackClicked` und `OnRestClicked` verknüpft. Die Komponente `NetworkedRpg` wird einem GameObject in der Welt hinzugefügt. Beide Anzeigen werden per Drag-and-drop zugewiesen.

## Zuständigkeit für den Gruppenzustand [#authority-model]

Der über `Networking.GetInstanceOwner()` ermittelte Spieler wäre für die Zuständigkeit naheliegend. Im aktuellen Spiel-Build dient die Methode jedoch nur als Platzhalter und gibt keinen tatsächlichen Spieler zurück, sodass ein Vergleich wie `GetInstanceOwner() == LocalPlayer.PlayerObject` auf keinem Client wahr ist. Das Skript bestimmt daher selbst den zuständigen Spieler. `GetAuthority()` gibt aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID zurück. Da der Server die Netzwerk-IDs vergibt und diese auf allen Clients übereinstimmen, fällt die Wahl überall auf denselben Spieler. Die Reihenfolge in `GetAllPlayers()` eignet sich dafür nicht, weil sie je nach Client unterschiedlich ist.

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## Nachrichtenprotokoll [#message-protocol]

| Tag | Name | Absender → Empfänger | Nutzdaten |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | beliebiger Client → zuständiger Client | keine |
| 2 | `MSG_STATE` | zuständiger Client → alle Clients | Anzahl der Gruppenmitglieder als `int` und 18 Byte pro Mitglied |
| 3 | `MSG_ATTACK` | beliebiger Client → zuständiger Client | keine |
| 4 | `MSG_REST` | beliebiger Client → zuständiger Client | keine |

Pro Gruppenmitglied werden 18 Byte benötigt.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Bei vier Spielern umfasst ein Snapshot 77 Byte. Davon entfallen ein Byte auf das Tag, vier Byte auf die Anzahl und 4 × 18 Byte auf die Mitgliedsdaten. Der `BufferWriter` wird mit exakt dieser Kapazität angelegt (`5 + party.Count * 18`) und wächst bei Bedarf.

## Hinweise zur Umsetzung [#design-notes]

Der Gruppenzustand wird als kompaktes Struct (`PartyMember`) gespeichert, das nur die zu synchronisierenden Felder enthält. Objektverweise wie `Player` oder `Transform` gehören nicht in den synchronisierten Zustand, denn sie sind ausschließlich auf dem jeweiligen Client aussagekräftig. Stattdessen wird `netId` gesendet, damit sich der Spieler bei Bedarf lokal über `Player.GetAllPlayers()` ermitteln lässt. Zur Identifizierung eignet sich `GetNetworkId()` innerhalb einer Sitzung oder `GetUserId()` für eine dauerhafte Zuordnung, wofür `AccessUserIdentity` erforderlich ist. `GetUsername()` ist ungeeignet, da sich Benutzernamen ändern können.

Die Gruppe bleibt bei einem Wechsel der Zuständigkeit bestehen. Wenn ein Spieler die Instanz verlässt, ruft `OnPlayerLeft` die Methode `IsAuthority(player)` mit dem ausscheidenden Spieler als Ausnahme auf, da dieser während des Ereignisses noch in der Spielerliste stehen kann. Hat der bisher zuständige Spieler die Instanz verlassen, erfüllt nun der Spieler mit der nächstkleineren Netzwerk-ID die Bedingung. Dessen Client verfügt bereits über den letzten empfangenen Snapshot, fügt bei Bedarf den eigenen Spieler hinzu, entfernt das ausgeschiedene Mitglied und sendet den neuen Zustand an alle. Snapshots dürfen einander überschreiben. Überschneidet sich die Anfrage `MSG_JOIN_REQUEST` eines später beitretenden Spielers mit einer gerade übertragenen Nachricht `MSG_STATE`, empfängt dessen Client kurz nacheinander zwei Zustände und übernimmt den zweiten.

`MSG_STATE` wird ausschließlich vom aktuell zuständigen Spieler akzeptiert. Vor jeder Änderung wird `sender == GetAuthority()` geprüft. Beim Empfang sind außerdem die Array-Grenzen zu überprüfen. Ein böswilliger Absender könnte `count = 2147483647` angeben, daher ist die Anzahl vor der Speicherzuweisung auf einen angemessenen Höchstwert zu begrenzen, hier auf 64.

Der Zustand wird nur bei tatsächlichen Änderungen an alle Clients gesendet, etwa nach einem Treffer, einem Beitritt, dem Verlassen der Instanz oder einem Wechsel der Zuständigkeit. Eine Übertragung pro Frame ist zu vermeiden. Ein vollständiger Snapshot ist weniger aufwendig als einzelne Delta-Übertragungen pro Charakterwert und bei dieser Gruppengröße hinreichend klein. Bei mehreren hundert Mitgliedern oder fein aufgelösten Positionsdaten lohnen sich Protokolle, die nur Änderungen übertragen.

Vor der dauerhaften Speicherung von `party` in `FileStorage` ist zu klären, wie sich der Zustand beim Ausscheiden des zuständigen Spielers übergeben lässt. Die Speicherung sollte nur bei entsprechendem Bedarf im Spielkonzept vorgesehen und von Anfang an bei dessen Entwurf berücksichtigt werden.

## Funktionstest [#test-it]

Für den Test wird die Welt hochgeladen und dieselbe Instanz mit mindestens zwei Clients betreten (durch andere Spieler oder mit zusätzlichen Accounts). Build & Test lädt die Welt nur auf dem eigenen Client.

1. Auf jedem Client prüfen, ob die Gruppenanzeige alle Mitglieder anhand ihrer Netzwerk-ID auflistet.
2. Auf einem Client, der für den Gruppenzustand nicht zuständig ist, Attack betätigen. Die Erfahrungspunkte des betreffenden Spielers steigen auf allen Clients, nachdem der zuständige Client die Aktion verarbeitet hat.
3. Einen weiteren Spieler beitreten lassen. Er erscheint mit Stufe 1 in der Gruppe.
4. Den zuständigen Spieler die Instanz verlassen lassen. Der Spieler mit der nächstkleineren Netzwerk-ID übernimmt die Zuständigkeit, erhält die Gruppe und entfernt das ausgeschiedene Mitglied.

## Validator [#validator]

Zur Prüfung wird `NetworkedRpg.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. Das Skript definiert die Spielereignisse `OnPlayerJoined` und `OnPlayerLeft`.

`PartyMember` ist ein mit `[Serializable]` gekennzeichnetes Struct aus primitiven Typen, sodass sich `List<PartyMember>` mit `[WasmSerialized]` kennzeichnen lässt. Wie jeder eigene serialisierbare Typ ist es als `partial` deklariert, damit das CCK den Code zum Speichern erzeugen kann.

## Erweiterungen [#extending-it]

| Erweiterung | Ansatz |
| --- | --- |
| Sitzungsübergreifender Gruppenzustand | Bei jeder Übertragung an alle Clients schreibt der zuständige Client `party` in `FileStorage`. Ein später zuständiger Client lädt den Zustand bei der Übernahme mit `Load()`. Dabei ist festzulegen, ob der Zustand der Welt oder einzelnen Benutzern zugeordnet ist. |
| Gegnerische NPCs | Der zuständige Client simuliert die NPCs. Sie sind Teil von `party` und werden durch ein gesetztes Vorzeichenbit in `netId` gekennzeichnet. Client-Aktionen können sie nicht als Ziel auswählen. |
| Inventar und Beute | Gegenstände in einem separaten Array pro Mitglied speichern (ein Array als Feld würde verhindern, dass `PartyMember` ein reines Struct aus primitiven Typen bleibt). Beim Erhalt von Beute eine Delta-Übertragung senden. |
| Gruppenchat | Ein Tag `MSG_CHAT` mit einer Zeichenkette, die mit `BufferWriter.Write(string)` geschrieben wird. Der zuständige Client sendet die Nachricht erneut an alle Clients und kann dabei Spam filtern. |

## Vollständiger Quellcode [#full-source]

Der Quellcode lässt sich auch als [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs) herunterladen.

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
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

    // --- UI ---

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Verwandte Themen [#related]

[Netzwerk](../../networking.md) erläutert SendType, Adressierung und Größenlimits für Nachrichten. Der Abschnitt [Spielerereignisse](../../events.md#player-events) führt `OnPlayerJoined` und `OnPlayerLeft` auf, die den Wechsel der Zuständigkeit steuern. Das Beispiel [Rundenbasiertes Spiel](turn-based.md) zeigt einen einfacheren Zustandsautomaten mit einem zuständigen Spieler.
