---
title: Beurtspel
description: Boter-kaas-en-eieren voor twee spelers in een wereld. De speler met het laagste netwerk-ID beheert het spel, controleert elke zet en stuurt de bordstand naar iedereen.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Dit voorbeeld speelt boter-kaas-en-eieren op een bord van 3×3 vakjes. De twee spelers met de laagste netwerk-ID's spelen als X en O. De speler met het laagste netwerk-ID is de beheerder en controleert elke zet. Dat is dus X zolang die speler in de instantie zit. Klikt een speler op een vakje, dan stuurt diens client een `MSG_MOVE` naar de beheerder. Als de zet geldig is, voert de beheerder die uit en stuurt de nieuwe bordstand naar iedereen. Zo heb je een klein, volledig voorbeeld van een beurtspel met één beheerder. Het script gebruikt alleen aanroepen die ook op props beschikbaar zijn, maar een gedeeld speelbord hoort thuis in de wereld.

## De scène instellen

Maak een Canvas in de wereld met een raster van 3×3 knoppen. Laat `onClick` van elke knop `OnCellClicked(int)` aanroepen op de component `TurnBasedGame`. Geef per knop een vast geheel getal mee, van `0` voor het vakje linksboven tot `8` voor het vakje rechtsonder. Tijdens de build wordt de aanroep omgeleid naar `TriggerScriptEventInt`.

Geef elk vakje een onderliggend object met `TextMeshProUGUI` en vul de array `cellLabels[]` in de volgorde 0..8. Voeg een `statusLabel` (TMP) toe om aan te geven wie aan de beurt is en wie wint. Koppel een knop Reset aan `OnResetClicked`. Beide methoden die je aan de knoppen koppelt, zijn `public` en hebben het attribuut `[ExternallyVisible]`.

## Berichtprotocol

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alle berichten gebruiken `SendType.Reliable`. Zetten en resetverzoeken van andere spelers gaan alleen naar de beheerder (`new short[] { owner.GetNetworkId() }`, waarbij `owner` het resultaat is van `GetAuthority()`). De beheerder stuurt momentopnamen naar iedereen (`playerIds: null`). Het script bouwt elk bericht op met een `BufferWriter` en leest het uit met een `BufferReader`.

## Hoe de beheerder een zet verwerkt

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

Als een speler op een vakje klikt, schrijft diens client de zet nooit op eigen gezag naar het lokale bord. Alleen de beheerder voert zetten uit. De andere clients werken hun bord bij zodra ze een `MSG_STATE` van de beheerder ontvangen. Zo blijft het spel consistent, ook als de weergave bij een andere speler een frame achterloopt.

## Ontwerpkeuzes

Alleen de beheerder schrijft naar de gedeelde speltoestand. `Networking.GetInstanceOwner()` kan die rol niet bepalen, want in de huidige build is het een stub die geen echte speler teruggeeft. Elke client voert daarom `GetAuthority()` uit. Die methode kiest uit `Player.GetAllPlayers()` de speler met het laagste netwerk-ID. Alle clients krijgen dezelfde netwerk-ID's van de server en kiezen daardoor dezelfde speler. De methoden die het bord wijzigen (`ApplyMove`, `ResetLocal`) worden alleen aangeroepen na een geslaagde `IsAuthority()`-controle of vanuit de afhandeling van een bericht aan de beheerder. `OnCellClicked` wijzigt `board[]` alleen rechtstreeks als de beheerder zelf klikt. Houd die route voorbehouden aan de beheerder.

Controleer de afzender van elk inkomend bericht. Weiger een `MSG_STATE` als de afzender afwijkt van `GetAuthority()`. Zo kan een andere client de bordstand niet overschrijven met een vervalst bericht. Bepaal bij `MSG_MOVE` het teken (X of O) aan de hand van de identiteit in het Player-object van de afzender. Laat de afzender nooit zelf een teken opgeven.

De beheerder stuurt na elke geldige zet één `MSG_STATE`. Bij twee spelers die in een normaal tempo klikken, zijn dat maar een paar berichten per minuut. De beheerder stuurt de bordstand ook vanuit `OnPlayerJoined`, zodat spelers die later aansluiten die meteen zien. Als een speler vertrekt, geeft `OnPlayerLeft` die speler mee aan `IsAuthority(player)` om die buiten beschouwing te laten. Tijdens de gebeurtenis kan die nog in de spelerslijst staan. Als de beheerder vertrekt, neemt de speler die daarna het laagste netwerk-ID heeft het over en stuurt die meteen de bordstand rond. Zetten gebruiken `SendType.Reliable`. Met `SendType.Unreliable` kan een zet verloren gaan en raakt de speler zijn beurt kwijt.

Sorteer zetten die tegelijk binnenkomen niet op tijdstempel. De volgorde waarin de beheerder de zetten ontvangt is bepalend. Een zet die later binnenkomt, wordt getoetst aan de bordstand op dat moment. `Player.GetAllPlayers()` geeft de spelers op elke client in een andere volgorde terug. Deel de rollen dus nooit uit op basis van hun plek in de lijst. `BindPlayers()` sorteert op netwerk-ID en draait opnieuw bij `OnPlayerJoined` en `OnPlayerLeft`.

Met `[WasmSerialized]` op de array van het bord kun je in de Inspector een teststand invullen die tijdens het uitvoeren beschikbaar is.

## Scriptvalidator

Plak `TurnBasedGame.cs` in de [scriptvalidator](../../validator.mdx) en kies **World** als context. Het script definieert de spelgebeurtenissen `OnPlayerJoined` en `OnPlayerLeft`.

## Uitbreidingen

| Uitbreiding | Idee |
| --- | --- |
| Meer dan twee spelers | Houd met `Queue<Player>` een wachtrij bij in de lobby. Laat toeschouwers op volgorde als X of O spelen zodra er een plek vrijkomt. |
| Opnieuw spelen | Toon na een overwinning een knop om opnieuw te spelen die `MSG_RESET` verstuurt. |
| Meekijken | Toeschouwers kunnen het bord alleen lezen. `MyMarker` geeft 0 terug en klikken op een vakje doet niets. |
| Vertrekkende spelers opvangen | Vertrekt X tijdens het spel, laat dan de volgende speler uit de wachtrij invallen en stuur de bordstand naar iedereen. |
| Tijdslimiet per zet | De beheerder geeft elke speler 30 seconden per beurt. Wie niet op tijd een zet doet, verliest de partij. |

## Volledige broncode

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

## Zie ook

[Netwerkcommunicatie](../../networking.md) beschrijft hoe je de speler met het laagste netwerk-ID als beheerder kiest. In de sectie [netwerkgebeurtenissen](../../events.md#networking-events) vind je `OnPlayerJoined` en `OnPlayerLeft`. Zie [Voorbeeld 06, Gesynchroniseerde teller](../06-networked-counter.md) voor een eenvoudiger netwerkvoorbeeld met één waarde.
