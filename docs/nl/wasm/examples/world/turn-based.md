---
title: Beurtspel
description: Boter-kaas-en-eieren voor twee spelers in een wereld, waarbij de speler met het laagste netwerk-ID elke zet controleert en de bordstand met alle spelers deelt.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Dit voorbeeld implementeert boter-kaas-en-eieren op een bord van 3×3 vakjes. De twee spelers met de laagste netwerk-ID's krijgen de rollen X en O. De speler met het laagste netwerk-ID controleert elke zet, dus X zolang die in de instantie aanwezig is. Klikt een andere speler op een vakje, dan stuurt diens client een `MSG_MOVE` naar de beslissende client. Als de zet geldig is, voert die client hem uit en stuurt de nieuwe bordstand naar iedereen. Zo ontstaat een klein, volledig voorbeeld van een beurtspel waarin één speler de speltoestand bepaalt. Alle gebruikte aanroepen zijn ook beschikbaar voor props, maar het gedeelde speelbord hoort in de wereld thuis.

## Scèneconfiguratie [#scene-setup]

Voeg aan de wereld een Canvas met een raster van 3×3 knoppen toe. Laat `onClick` op elke knop de methode `OnCellClicked(int)` van de component `TurnBasedGame` aanroepen met een vast geheel getal als argument, van `0` voor het vakje linksboven tot `8` voor het vakje rechtsonder. Het buildproces leidt die aanroep om naar `TriggerScriptEventInt`.

Voeg aan elk vakje een onderliggend object met `TextMeshProUGUI` toe en vul de array `cellLabels[]` in van 0 tot en met 8. Voeg een `statusLabel` (TMP) toe voor meldingen over de beurt en de winnaar, en koppel een knop Reset aan `OnResetClicked`. De twee methoden die de knoppen aanroepen, zijn gedeclareerd als `public` en dragen het attribuut `[ExternallyVisible]`.

## Berichtprotocol [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Het script gebruikt voor alle berichten `SendType.Reliable`. Andere spelers sturen hun zetten en resetverzoeken uitsluitend naar de beslissende client (`new short[] { owner.GetNetworkId() }`, waarbij `owner` het resultaat is van `GetAuthority()`), terwijl die client momentopnamen naar alle spelers stuurt (`playerIds: null`). De verzendende client bouwt elk bericht op met een `BufferWriter` en de ontvangende client leest het uit met een `BufferReader`.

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

Bij een klik van een andere speler wijzigt diens lokale bord nooit rechtstreeks. Alleen de beslissende client past de bordstand aan en de andere clients nemen die stand over zodra ze een `MSG_STATE` van die client ontvangen. Zo blijft het spel consistent, ook wanneer de weergave bij een andere speler een frame achterloopt.

## Ontwerpkeuzes [#design-notes]

Alleen de beslissende client mag de gedeelde speltoestand wijzigen. De rol valt niet toe te wijzen met `Networking.GetInstanceOwner()`, omdat deze methode in de huidige build van het spel een stub is die geen echte speler teruggeeft. Daarom voert elke client `GetAuthority()` uit, dat uit de resultaten van `Player.GetAllPlayers()` de speler met het laagste netwerk-ID selecteert. Omdat de server dezelfde netwerk-ID's aan alle clients doorgeeft, kiezen ze allemaal dezelfde speler. Het script roept de methoden die het bord wijzigen (`ApplyMove`, `ResetLocal`) uitsluitend aan na een geslaagde controle met `IsAuthority()` of bij de afhandeling van een bericht dat de beslissende client heeft ontvangen. `OnCellClicked` wijzigt `board[]` alleen rechtstreeks als de speler die de speltoestand bepaalt zelf klikt. Houd die mogelijkheid voorbehouden aan die speler.

Controleer bij elk inkomend bericht wie het heeft verstuurd en weiger een `MSG_STATE` zodra de afzender niet overeenkomt met `GetAuthority()`. Zo kan een andere client de bordstand niet met een vervalst bericht overschrijven. Leid bij `MSG_MOVE` het teken (X of O) uitsluitend af uit de identiteit van de afzender in het Player-object, ongeacht welk teken die client eventueel opgeeft.

De beslissende client stuurt één `MSG_STATE` per geldige zet en doet dat dus niet standaard elk frame. Als twee spelers in een normaal tempo klikken, zijn dat een paar berichten per minuut. Via `OnPlayerJoined` stuurt die client de bordstand ook naar alle spelers, zodat spelers die later aansluiten de actuele stand direct ontvangen. Bij vertrek geeft `OnPlayerLeft` de vertrekkende speler mee aan `IsAuthority(player)`, zodat de controle die speler overslaat als die tijdens de afhandeling van de gebeurtenis nog in de spelerslijst staat. Vertrekt de speler die de speltoestand bepaalt, dan neemt de speler met het laagste resterende netwerk-ID het over en stuurt diens client meteen de bordstand naar iedereen. Gebruik voor zetten `SendType.Reliable`, want bij `SendType.Unreliable` kan een zet verloren gaan. Dat kost de speler een beurt en kan tot frustratie leiden.

Sorteer gelijktijdige zetten nooit op tijdstempel, want de lokale ontvangstvolgorde op de beslissende client is bepalend. Die client toetst een zet die later binnenkomt aan de bordstand op het moment van ontvangst. Omdat `Player.GetAllPlayers()` per client een andere volgorde kan opleveren, is de plaats in die lijst nooit geschikt om de rollen te verdelen. `BindPlayers()` sorteert de spelers op netwerk-ID en wordt opnieuw uitgevoerd bij `OnPlayerJoined` en `OnPlayerLeft`.

Met het attribuut `[WasmSerialized]` op de array met de bordstand blijft een in de Inspector ingevulde teststand tijdens het uitvoeren beschikbaar.

## Scriptvalidator [#validator]

Plak `TurnBasedGame.cs` voor validatie in de [scriptvalidator](../../validator.mdx) en stel de context in op **World**. In het script zijn de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft` gedefinieerd.

## Uitbreidingen [#extending-it]

| Uitbreiding | Idee |
| --- | --- |
| Meer dan twee spelers | Houd in de lobby een wachtrij met `Queue<Player>` bij en geef de eerstvolgende toeschouwer de rol X of O zodra een plek vrijkomt. |
| Nieuwe partij | Toon na een overwinning de knop Opnieuw spelen, waarmee de client `MSG_RESET` verstuurt. |
| Toeschouwersweergave | Toeschouwers kunnen het bord bekijken zonder het te wijzigen, doordat `MyMarker` voor hen 0 teruggeeft en hun klikken geen effect hebben. |
| Uitval van een speler | Laat als X tijdens de partij wegvalt de eerstvolgende speler uit de wachtrij invallen en stuur de bijgewerkte bordstand naar iedereen. |
| Tijdslimiet per beurt | Laat de beslissende client een tijdslimiet van 30 seconden per beurt bewaken. Doet de speler die aan de beurt is niet op tijd een zet, dan verliest die de partij. |

## Volledige broncode [#full-source]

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

De pagina [Netwerkcommunicatie](../../networking.md) beschrijft het patroon waarbij de speler met het laagste netwerk-ID de speltoestand bepaalt. Bij de [netwerkgebeurtenissen](../../events.md#networking-events) staan `OnPlayerJoined` en `OnPlayerLeft`. [Voorbeeld 06 (Gesynchroniseerde teller)](../06-networked-counter.md) biedt een eenvoudiger netwerkvoorbeeld waarin de clients één waarde synchroniseren.
