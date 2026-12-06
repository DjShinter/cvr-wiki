---
title: Mehrspieler-Rollenspiel
description: Mehrspieler-Rollenspiel für Welten, in dem der Spieler mit der kleinsten Netzwerk-ID die Gruppe verwaltet. Die Mitglieder sammeln Erfahrungspunkte, steigen auf und sehen anhand eines synchronisierten Snapshots die Charakterwerte der anderen.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

In der Mehrspielervariante des [Rollenspiels](rpg.md) bilden bis zu 64 Spieler in einer Welt eine gemeinsame Gruppe. Der zuständige Client verwaltet den maßgeblichen Gruppenzustand in einer `List<PartyMember>` und verarbeitet sämtliche Aktionen. Die übrigen Clients senden ihre Anfragen als `MSG_ATTACK`, `MSG_REST` oder `MSG_JOIN_REQUEST`. Der zuständige Client prüft die Anfragen, führt zulässige Aktionen aus und sendet einen vollständigen Snapshot an alle. Jeder Client ermittelt über `Player.GetAllPlayers()` selbst, welcher Spieler die kleinste Netzwerk-ID hat und damit zuständig ist.

Da der Gruppenzustand nur im Arbeitsspeicher liegt, bleibt er erhalten, solange mindestens ein Client mit dem letzten Snapshot in der Instanz ist. Sobald alle Spieler die Instanz verlassen haben, geht der Zustand verloren. Mit `FileStorage` lässt sich der Gruppenzustand über die Laufzeit der Instanz hinaus speichern. Das Skript greift auf `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` und `Networking` zu.

## Szeneneinrichtung [#scene-setup]

Die Szene benötigt zwei TMP-Anzeigen, wobei `partyLabel` die Charakterwerte aller Gruppenmitglieder auflistet und `statusLabel` Rückmeldung zu Aktionen gibt. Die Schaltflächen „Attack“ und „Rest“ werden mit den als `[ExternallyVisible]` deklarierten Methoden `OnAttackClicked` und `OnRestClicked` verknüpft. Die Komponente `NetworkedRpg` wird am Wurzelobjekt der Welt hinzugefügt.

## Zuständigkeit für den Gruppenzustand [#authority-model]

Für diese Rolle wäre der Instanzbesitzer die naheliegende Wahl. Im aktuellen Spiel-Build liefert `Networking.GetInstanceOwner()` jedoch keinen tatsächlichen Spieler, da die Methode nur als Platzhalter dient. Ein Vergleich wie `GetInstanceOwner() == LocalPlayer.PlayerObject` ergibt deshalb auf jedem Client den Wahrheitswert „falsch“. Das Skript bestimmt die Zuständigkeit mit `GetAuthority()`, indem die Methode aus der von `Player.GetAllPlayers()` gelieferten Liste den Spieler mit der kleinsten Netzwerk-ID auswählt. Weil der Server die IDs vergibt und sie auf allen Clients übereinstimmen, ermitteln alle Clients denselben Spieler. Die von `GetAllPlayers()` gelieferte Reihenfolge eignet sich dafür nicht, da sie je nach Client unterschiedlich ist.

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
| 2 | `MSG_STATE` | zuständiger Client → alle Clients | Anzahl der Gruppenmitglieder als `int`, gefolgt von 18 Byte je Mitglied |
| 3 | `MSG_ATTACK` | beliebiger Client → zuständiger Client | keine |
| 4 | `MSG_REST` | beliebiger Client → zuständiger Client | keine |

Auf die Felder eines Gruppenmitglieds entfallen zusammen 18 Byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Bei vier Spielern umfasst ein Snapshot 77 Byte, davon ein Tag-Byte, vier Byte für die Anzahl und 4 × 18 Byte für die Mitgliedsdaten. Der `BufferWriter` wird mit genau der benötigten Kapazität angelegt (`5 + party.Count * 18`) und vergrößert den Puffer bei Bedarf.

## Hinweise zur Umsetzung [#design-notes]

Der Gruppenzustand lässt sich in einem kompakten Struct (`PartyMember`) abbilden, das nur die zu synchronisierenden Felder enthält. Unity-Handles wie `Player` oder `Transform` bleiben lokal. Übertragen wird `netId`, sodass der empfangende Client den Spieler bei Bedarf über `Player.GetAllPlayers()` ermitteln kann. Innerhalb einer Sitzung eignet sich dafür die Kennung aus `GetNetworkId()`. Für eine dauerhafte Zuordnung dient `GetUserId()`, wofür die Berechtigung `AccessUserIdentity` erforderlich ist. Der Benutzername aus `GetUsername()` eignet sich für keine der beiden Zuordnungen, da er sich ändern kann.

Die Gruppe bleibt bei einem Wechsel der Zuständigkeit erhalten. Wenn ein Spieler die Instanz verlässt, übergibt `OnPlayerLeft` ihn an `IsAuthority(player)`. Dadurch bleibt er bei der Auswahl unberücksichtigt, auch wenn er während des Ereignisses noch in der Spielerliste steht. War der ausscheidende Spieler zuständig, übernimmt der verbleibende Spieler mit der kleinsten Netzwerk-ID. Dessen Client greift auf den zuletzt empfangenen Snapshot zurück, fügt den eigenen Spieler bei Bedarf hinzu, entfernt das ausgeschiedene Mitglied und sendet den aktualisierten Zustand erneut an alle. Jeder neue Snapshot kann den vorherigen überschreiben. Trifft die Anfrage `MSG_JOIN_REQUEST` eines später beitretenden Spielers ein, während eine `MSG_STATE`-Nachricht noch unterwegs ist, empfängt dessen Client kurz nacheinander zwei Snapshots und übernimmt den zweiten.

Der empfangende Client akzeptiert `MSG_STATE` ausschließlich vom aktuell zuständigen Spieler. Dazu prüft er vor jeder Änderung `sender == GetAuthority()` und kontrolliert beim Empfang die Array-Grenzen. Da ein böswilliger Absender etwa `count = 2147483647` angeben könnte, wird die Anzahl vor der Speicherzuweisung auf einen sinnvollen Höchstwert begrenzt, in diesem Beispiel auf 64.

Der zuständige Client sendet den Zustand nur dann an alle, wenn er sich tatsächlich ändert, etwa wenn ein Angriff trifft, ein Spieler die Instanz betritt oder verlässt oder die Zuständigkeit wechselt. Eine Übertragung in jedem Frame ist zu vermeiden. Bei dieser Gruppengröße bleibt ein vollständiger Snapshot klein genug und ist leichter zu verarbeiten als getrennte Änderungen einzelner Charakterwerte. Bei mehreren hundert Mitgliedern oder fein aufgelösten Positionsdaten kann sich eine Delta-Übertragung lohnen, bei der nur die Änderungen gesendet werden.

Bevor `party` dauerhaft in `FileStorage` gespeichert wird, muss geklärt sein, wie die Speicherung mit der Zustandsübergabe zusammenspielt, wenn der bisher zuständige Spieler die Instanz verlässt. Dauerhafte Speicherung ist nur dann sinnvoll, wenn das Spielkonzept sie erfordert.

## Validator [#validator]

Zur Prüfung wird `NetworkedRpg.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. Das Skript definiert die Spielereignisse `OnPlayerJoined` und `OnPlayerLeft`.

Das Struct `PartyMember` trägt das Attribut `[Serializable]` und enthält nur Felder primitiver Typen. Dadurch lässt sich `List<PartyMember>` mit `[WasmSerialized]` markieren. Wie jeder eigene serialisierbare Typ muss das Struct als `partial` deklariert sein, damit der Quellcodegenerator des CCK es erweitern kann.

## Erweiterungen [#extending-it]

| Erweiterung | Ansatz |
| --- | --- |
| Sitzungsübergreifender Gruppenzustand | Bei jeder Übertragung an alle schreibt der zuständige Client `party` in `FileStorage`. Ein Client, der die Zuständigkeit später übernimmt, liest den gespeicherten Zustand mit `Load()` ein. Dabei ist festzulegen, ob der Zustand der Welt oder einzelnen Benutzern zugeordnet wird. |
| Gegnerische NPCs | Der zuständige Client simuliert die NPCs. Sie sind in `party` enthalten, wobei ein gesetztes Vorzeichenbit in `netId` sie kennzeichnet. Als Ziele für Client-Aktionen sind sie ausgeschlossen. |
| Inventar und Beute | Jedes Gruppenmitglied erhält ein separates Array für Gegenstände, da `PartyMember` mit einem Array als Feld nicht mehr ausschließlich aus primitiven Feldern bestünde. Kommt Beute hinzu, genügt eine Delta-Übertragung. |
| Gruppenchat | Auf das Tag `MSG_CHAT` folgt eine Zeichenkette, die mit `BufferWriter.Write(string)` geschrieben wird. Der zuständige Client kann Spam filtern, bevor er die Nachricht an alle sendet. |

## Vollständiger Quellcode [#full-source]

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

Die Seite [Netzwerk](../../networking.md) erläutert SendType, Adressierung und MTU. Die Übersicht der [Netzwerkereignisse](../../events.md#networking-events) führt `OnPlayerJoined` und `OnPlayerLeft` auf, über die das Beispiel den Wechsel der Zuständigkeit steuert. Das Beispiel [Rundenbasiertes Spiel](turn-based.md) verwendet einen einfacheren Zustandsautomaten mit einem zuständigen Spieler.
