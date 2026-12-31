---
title: Beurtspel
description: "Boter-kaas-en-eieren voor twee spelers in werelden: de speler met het laagste netwerk-ID controleert elke zet en verstuurt de bordstand naar iedereen."
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Op dit bord van 3×3 vakjes voor boter-kaas-en-eieren bepalen de netwerk-ID's de spelersrollen. De twee spelers met de laagste netwerk-ID's spelen als X en O. De speler met het laagste netwerk-ID controleert elke zet, dus X zolang die in de instantie aanwezig is. Zodra een speler op een vakje klikt, stuurt de client een `MSG_MOVE` naar de beslissende client. Die voert de zet uit als deze geldig is en stuurt de nieuwe bordstand naar iedereen. Dit is een klein, volledig voorbeeld van een beurtspel waarin één speler de speltoestand bepaalt. De gebruikte aanroepen zijn ook beschikbaar voor props, maar een gedeeld speelbord hoort in de wereld thuis.

## Scèneconfiguratie [#scene-setup]

Maak in de wereld een Canvas met een raster van 3×3 knoppen. Stel bij On Click () van elke knop de aanroep naar `OnCellClicked(int)` op de component `TurnBasedGame` in. Vul bij elke aanroep een vast geheel getal in als argument, van `0` voor het vakje linksboven tot `8` voor het vakje rechtsonder.

Geef elk vakje een onderliggend object met `TextMeshProUGUI`, voeg de component `TurnBasedGame` toe aan een GameObject in de wereld en vul de array `Cell Labels` in de volgorde 0..8. Voeg een `statusLabel` (TMP) toe voor meldingen over de beurt en de winnaar. Koppel een knop Reset aan `OnResetClicked`. Beide aangeroepen methoden zijn `public` en hebben het attribuut `[ExternallyVisible]`.

## Berichtprotocol [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle berichten gebruiken `SendType.Reliable`. Andere spelers sturen zetten en resetverzoeken uitsluitend naar de beslissende client (`new short[] { owner.GetNetworkId() }`, waarbij `owner` het resultaat is van `GetAuthority()`). Die client stuurt momentopnamen naar iedereen (`playerIds: null`). Het script bouwt elk bericht op met een `BufferWriter` en leest het uit met een `BufferReader`.

## Verwerking van zetten [#the-authority-loop]

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant A as All players
  P->>O: clicks a cell, MSG_MOVE
  Note over O: Validate: correct turn, empty cell, no winner yet
  O->>A: apply, then broadcast MSG_STATE
  Note over O: The authority's own click is applied directly, then MSG_STATE goes out
```

Een klik op een vakje wijzigt de lokale bordstand van een andere speler nooit rechtstreeks. De bordstand verandert uitsluitend op de beslissende client of bij ontvangst van een `MSG_STATE` van die client. Daardoor blijft het spel consistent, ook als de weergave bij een andere speler een frame achterloopt.

## Ontwerpkeuzes [#design-notes]

Alleen de beslissende client mag de gedeelde toestand wijzigen. `Networking.GetInstanceOwner()` kan die rol niet toewijzen, omdat de methode in de huidige build van het spel een stub is die geen echte speler teruggeeft. Daarom voert elke client `GetAuthority()` uit, dat uit de resultaten van `Player.GetAllPlayers()` de speler met het laagste netwerk-ID selecteert. De netwerk-ID's komen van de server en zijn op alle clients gelijk, zodat elke client dezelfde speler kiest. Alle methoden die de bordstand wijzigen (`ApplyMove`, `ResetLocal`) worden uitsluitend aangeroepen in een vertakking met een geslaagde controle via `IsAuthority()` of bij de afhandeling van een bericht op de beslissende client. `OnCellClicked` wijzigt `board[]` alleen rechtstreeks als de speler die de toestand bepaalt zelf klikt. Houd die mogelijkheid voorbehouden aan deze speler.

Controleer bij elk inkomend bericht de afzender. Een andere client mag de bordstand niet met een vervalst `MSG_STATE` kunnen overschrijven. Verwerp daarom elk bericht van dit type waarvan de afzender niet overeenkomt met `GetAuthority()`. Leid bij `MSG_MOVE` het teken X of O uitsluitend af uit de identiteit van de afzender als Player, ongeacht wat de client zelf opgeeft.

Per geldige zet verstuurt de beslissende client één `MSG_STATE`. Bij twee spelers die in een normaal tempo spelen, levert dat slechts een handvol berichten per minuut op in plaats van een bericht per frame. De client verstuurt de bordstand ook vanuit `OnPlayerJoined`, zodat spelers die later aansluiten meteen de actuele stand ontvangen. Bij vertrek geeft `OnPlayerLeft` de vertrekkende speler mee aan `IsAuthority(player)`, zodat die buiten beschouwing blijft (de speler kan tijdens de gebeurtenis nog in de lijst staan). Als de speler die de toestand bepaalt vertrekt, neemt de speler met het laagste resterende netwerk-ID de rol over en stuurt diens client onmiddellijk de bordstand naar iedereen. Gebruik voor zetten `SendType.Reliable` in plaats van `SendType.Unreliable`. Een verloren bericht kost de speler namelijk een beurt en leidt tot frustratie.

Sorteer gelijktijdige zetten nooit op tijdstempel. De volgorde waarin de beslissende client de zetten verwerkt, is bepalend. Die client toetst een later binnengekomen zet aan de bordstand op het moment van ontvangst. `Player.GetAllPlayers()` levert op elke client een andere spelersvolgorde op. Gebruik de positie in die lijst dus nooit om rollen toe te wijzen. `BindPlayers()` sorteert op netwerk-ID en wordt opnieuw uitgevoerd bij `OnPlayerJoined` en `OnPlayerLeft`.

Unity toont privévelden met `[WasmSerialized]` niet in de Inspector, waardoor het bord bij het laden van de wereld steeds leeg is. Declareer het veld als `[SerializeField] private byte[] board = new byte[9];` om in de Inspector een teststand in te vullen.

## Testprocedure [#test-it]

Het spel vereist twee spelers. Upload daarom de wereld en betreed dezelfde instantie vanaf twee clients (met een andere speler of een tweede account). Build & Test laadt de wereld alleen op de eigen client.

1. De status toont "X's turn". Klik op de client die als X speelt op een vakje. Op beide clients verschijnt een X.
2. Speel de volgende beurt op de andere client, O. Een klik buiten de eigen beurt of op een bezet vakje heeft geen effect.
3. Maak een rij van drie gelijke tekens om de melding over de winnaar te zien en druk vervolgens op Reset.
4. Laat tijdens een partij een andere client aansluiten. Zodra de wereld daar geladen is, toont het bord de actuele stand.

## Scriptvalidator [#validator]

Plak `TurnBasedGame.cs` in de [scriptvalidator](../../validator.mdx) met de context **World**. Het script definieert de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft`.

## Uitbreidingen [#extending-it]

| Uitbreiding | Idee |
| --- | --- |
| Meer dan twee spelers | Houd in de lobby een wachtrij bij met `Queue<Player>` en laat toeschouwers invallen als X of O zodra er plaatsen vrijkomen. |
| Nieuwe partij | Toon na een overwinning een knop om opnieuw te spelen waarmee de client `MSG_RESET` verstuurt. |
| Toeschouwersweergave | Toeschouwers kunnen het bord alleen bekijken. Voor hen geeft `MyMarker` de waarde 0 terug en hebben klikken geen effect. |
| Uitval van een speler | Laat de volgende speler uit de wachtrij invallen als X tijdens de partij vertrekt en stuur de bordstand naar iedereen. |
| Tijdslimiet per beurt | Laat de beslissende client een tijdslimiet van 30 seconden per beurt hanteren. Wie niet op tijd een zet doet, verliest de partij. |

## Volledige broncode [#full-source]

Het bestand is ook beschikbaar als download via [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class TurnBasedGame : WasmBehaviour
{
    public TextMeshProUGUI[] cellLabels = new TextMeshProUGUI[9];
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private byte[] board = new byte[9];
    [WasmSerialized] private byte currentTurn = 1;
    [WasmSerialized] private byte winner;

    private Player _playerX;
    private Player _playerO;

    private const byte MSG_MOVE  = 1;
    private const byte MSG_STATE = 2;
    private const byte MSG_RESET = 3;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        BindPlayers();
        RefreshCells();
        RefreshStatus();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    public void OnPlayerJoined(Player player) { BindPlayers(); if (IsAuthority()) BroadcastState(); }
    public void OnPlayerLeft(Player player)
    {
        BindPlayers(player);
        RefreshStatus();
        if (IsAuthority(player)) BroadcastState(); // the next authority takes over
    }

    // Bind each cell's Button.onClick here with a static int argument 0..8.
    [ExternallyVisible]
    public void OnCellClicked(int idx)
    {
        if (winner != 0) return;
        if (idx < 0 || idx >= 9 || board[idx] != 0) return;

        byte me = MyMarker();
        if (me == 0 || me != currentTurn) return;

        if (IsAuthority())
        {
            ApplyMove(idx, me);
            BroadcastState();
        }
        else
        {
            SendMove(idx);
        }
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) { SendReset(); return; }
        ResetLocal();
        BroadcastState();
    }

    // --- logic ---

    private void ApplyMove(int idx, byte marker)
    {
        if (idx < 0 || idx >= 9 || board[idx] != 0 || marker == 0) return;
        board[idx] = marker;
        byte w = CheckWinner();
        if (w != 0) { winner = w; }
        else { currentTurn = (byte)(3 - marker); }
        RefreshCells();
        RefreshStatus();
    }

    private void ResetLocal()
    {
        for (int i = 0; i < 9; i++) board[i] = 0;
        currentTurn = 1; winner = 0;
        RefreshCells(); RefreshStatus();
    }

    private byte CheckWinner()
    {
        int[,] lines = new int[,] { {0,1,2},{3,4,5},{6,7,8},{0,3,6},{1,4,7},{2,5,8},{0,4,8},{2,4,6} };
        for (int i = 0; i < lines.GetLength(0); i++)
        {
            byte a = board[lines[i, 0]], b = board[lines[i, 1]], c = board[lines[i, 2]];
            if (a != 0 && a == b && b == c) return a;
        }
        return 0;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_MOVE:
                r.Read(out int moveIdx);
                if (!IsAuthority()) return;
                if (sender == null) return;
                byte marker = (sender == _playerX) ? (byte)1 : (sender == _playerO ? (byte)2 : (byte)0);
                if (marker != currentTurn || winner != 0) return;
                ApplyMove(moveIdx, marker);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender == null || sender != owner) return;
                for (int i = 0; i < 9; i++) { r.Read(out byte v); board[i] = v; }
                r.Read(out byte turnByte);
                r.Read(out byte winByte);
                currentTurn = turnByte; winner = winByte;
                RefreshCells(); RefreshStatus();
                break;

            case MSG_RESET:
                if (!IsAuthority()) return;
                if (sender != _playerX && sender != _playerO) return;
                ResetLocal();
                BroadcastState();
                break;
        }
    }

    private void SendMove(int idx)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(8);
        w.Write(MSG_MOVE);
        w.Write(idx);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendReset()
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_RESET);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void BroadcastState()
    {
        using var w = new BufferWriter(20);
        w.Write(MSG_STATE);
        for (int i = 0; i < 9; i++) w.Write(board[i]);
        w.Write(currentTurn);
        w.Write(winner);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    // --- players ---

    // X and O are the two players with the lowest network ids, so every client agrees.
    // GetAllPlayers lists players in a different order on each client.
    private void BindPlayers(Player ignore = null)
    {
        _playerX = null; _playerO = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            short id = p.GetNetworkId();
            if (_playerX == null || id < _playerX.GetNetworkId()) { _playerO = _playerX; _playerX = p; }
            else if (_playerO == null || id < _playerO.GetNetworkId()) _playerO = p;
        }
    }

    private byte MyMarker()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return 0;
        if (_playerX == me) return 1;
        if (_playerO == me) return 2;
        return 0;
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

    private void RefreshCells()
    {
        if (cellLabels == null) return;
        for (int i = 0; i < 9 && i < cellLabels.Length; i++)
        {
            if (cellLabels[i] == null) continue;
            cellLabels[i].text = board[i] == 1 ? "X" : board[i] == 2 ? "O" : "";
        }
    }

    private void RefreshStatus()
    {
        if (statusLabel == null) return;
        if (winner == 1) { statusLabel.text = "X wins!"; return; }
        if (winner == 2) { statusLabel.text = "O wins!"; return; }
        bool full = true;
        for (int i = 0; i < 9; i++) if (board[i] == 0) { full = false; break; }
        if (full) { statusLabel.text = "Draw."; return; }
        statusLabel.text = currentTurn == 1 ? "X's turn" : "O's turn";
    }
}
```

## Verwante onderwerpen [#related]

[Netwerkcommunicatie](../../networking.md) beschrijft hoe de speler met het laagste netwerk-ID de toestand bepaalt. Bij de [spelersgebeurtenissen](../../events.md#player-events) staan `OnPlayerJoined` en `OnPlayerLeft`. [Voorbeeld 06: Gesynchroniseerde teller](../06-networked-counter.md) is een eenvoudiger voorbeeld waarin de clients één waarde synchroniseren.
