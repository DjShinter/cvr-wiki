---
title: Vuoropeli
description: Maailmassa pelattava kahden pelaajan ristinolla, jossa pienimmän verkkotunnisteen pelaaja tarkistaa jokaisen siirron ja lähettää pelilaudan tilan kaikille.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Tässä 3×3-ruudukossa pelattavassa ristinollassa kaksi pienimmän verkkotunnisteen pelaajaa saavat merkit X ja O. Pienimmän tunnisteen pelaaja tarkistaa jokaisen siirron. Ohjausvastuu on siis X:llä niin kauan kuin hän on instanssissa. Kun pelaaja napsauttaa ruutua, hänen peliasiakkaansa lähettää `MSG_MOVE`-viestin ohjaavalle pelaajalle. Jos siirto on sallittu, ohjaava pelaaja tekee sen ja lähettää uuden tilan kaikille. Tämä on pieni mutta kokonainen esimerkki vuoropelistä, jossa yhdellä pelaajalla on ohjausvastuu. Skripti käyttää vain kutsuja, jotka toimivat myös esineissä, mutta yhteinen pelilauta kuuluu maailmaan.

## Skenen asetukset

Luo maailmaan Canvas-objekti, jossa on 3×3 painikkeen ruudukko. Kytke jokaisen painikkeen `onClick` kutsumaan metodia `OnCellClicked(int)` komponentissa `TurnBasedGame`. Anna argumentiksi kiinteä kokonaisluku. Käytä vasemmassa yläkulmassa arvoa `0` ja etene riveittäin oikean alakulman arvoon `8`. Koonti vaihtaa kytkennän käyttämään kutsua `TriggerScriptEventInt`.

Lisää jokaiselle ruudulle `TextMeshProUGUI`-lapsiobjekti ja täytä `cellLabels[]`-taulukko järjestyksessä 0..8. Lisää `statusLabel` (TMP) vuoro- ja voittoviesteille sekä Reset-painike, joka kutsuu metodia `OnResetClicked`. Kumpikin painikkeiden kutsuma metodi on `public` ja merkitty attribuutilla `[ExternallyVisible]`.

## Viestiprotokolla

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Kaikki viestit käyttävät lähetystapaa `SendType.Reliable`. Muiden pelaajien siirto- ja nollauspyynnöt menevät vain ohjaavalle pelaajalle (`new short[] { owner.GetNetworkId() }`, jossa `owner` on metodin `GetAuthority()` palauttama pelaaja). Ohjaava pelaaja lähettää tilannekuvat kaikille (`playerIds: null`). Skripti kirjoittaa jokaisen viestin luokalla `BufferWriter` ja lukee sen luokalla `BufferReader`.

## Siirtojen käsittely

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

Muiden pelaajien napsautukset lähettävät vain siirtopyynnön. Pelilauta päivittyy ohjaavan pelaajan tekemästä muutoksesta tai tältä saadusta `MSG_STATE`-viestistä. Näin pelin tila pysyy yhtenäisenä, vaikka toisen pelaajan näkymä olisi ruudun jäljessä.

## Toteutuksessa huomioitavaa

Vain ohjaava pelaaja voi muuttaa yhteistä tilaa. Pelin nykyisessä koontiversiossa `Networking.GetInstanceOwner()` on paikkamerkki, joka ei palauta oikeaa pelaajaa. Siksi kukin peliasiakas kutsuu metodia `GetAuthority()`, joka valitsee metodin `Player.GetAllPlayers()` listaamista pelaajista sen, jolla on pienin verkkotunniste. Tunnisteet tulevat palvelimelta ja ovat kaikilla peliasiakkailla samat, joten kaikki valitsevat saman pelaajan. Pelilautaa muuttavia metodeja (`ApplyMove`, `ResetLocal`) kutsutaan vain `IsAuthority()`-ehdon läpäisevässä haarassa tai ohjaavan pelaajan vastaanottaman viestin käsittelijässä. `OnCellClicked` muuttaa `board[]`-taulukkoa suoraan vain ohjaavan pelaajan napsautuksesta. Pidä tämä reitti vain hänen käytössään.

Tarkista saapuvien viestien lähettäjä. Estä toista peliasiakasta väärentämästä `MSG_STATE`-viestiä ja kirjoittamasta pelilautaa uusiksi. Hyväksy tilaviesti vain metodin `GetAuthority()` palauttamalta pelaajalta. Kun saat `MSG_MOVE`-viestin, päättele merkki (X tai O) viestin lähettäneen Player-olion perusteella ja jätä asiakkaan ilmoittama merkki huomiotta.

Skripti lähettää `MSG_STATE`-viestin kerran kutakin sallittua siirtoa kohti. Kahden pelaajan tavallisella pelitahdilla viestejä kertyy muutama minuutissa. Ohjaava pelaaja lähettää tilan kaikille myös tapahtumassa `OnPlayerJoined`, jotta uudet pelaajat näkevät sen heti. Kun pelaaja poistuu, `OnPlayerLeft` antaa hänet metodille `IsAuthority(player)` ohitettavaksi, sillä hän voi vielä olla listalla tapahtumaa käsiteltäessä. Jos ohjaava pelaaja poistui, pienimmän jäljellä olevan verkkotunnisteen pelaaja ottaa vastuun ja lähettää pelilaudan heti kaikille. Lähetä siirrot luotettavasti lähetystavalla `SendType.Reliable`. Lähetystavalla `SendType.Unreliable` siirto voi kadota, jolloin pelaaja menettää vuoronsa.

Käsittele samanaikaiset siirrot ohjaavan pelaajan paikallisessa saapumisjärjestyksessä. Tarkista myöhässä saapuva siirto sen saapuessa pelilaudan senhetkistä tilaa vasten. `Player.GetAllPlayers()` palauttaa pelaajat eri järjestyksessä eri peliasiakkailla, joten jaa roolit verkkotunnisteen perusteella. `BindPlayers()` järjestää pelaajat verkkotunnisteen mukaan ja suoritetaan uudelleen tapahtumissa `OnPlayerJoined` ja `OnPlayerLeft`.

Kun pelilautataulukko on merkitty attribuutilla `[WasmSerialized]`, Inspectorissa täyttämäsi testitila siirtyy ajoympäristöön.

## Tarkistin

Liitä `TurnBasedGame.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti määrittelee pelitapahtumat `OnPlayerJoined` ja `OnPlayerLeft`.

## Jatkoideoita

| Laajennus | Idea |
| --- | --- |
| Yli kaksi pelaajaa | Pidä odottavat katsojat jonossa `Queue<Player>` ja anna jonossa seuraavalle merkki X tai O, kun paikka vapautuu. |
| Uusintaottelu | Näytä voiton jälkeen ”Pelataanko uudelleen?” -painike, joka lähettää viestin `MSG_RESET`. |
| Katsojan näkymä | Katsojat voivat vain katsoa pelilautaa. `MyMarker` palauttaa heille arvon 0, eivätkä heidän napsautuksensa tee mitään. |
| Yhteyden katkeaminen | Jos X poistuu kesken pelin, nosta jonon seuraava pelaaja hänen tilalleen ja lähetä uusi tila kaikille. |
| Vuoroajastin | Anna ohjaavan pelaajan valvoa 30 sekunnin aikarajaa. Aikarajan umpeutuessa vuorossa oleva pelaaja häviää, jos hän ei ole tehnyt siirtoa. |

## Koko lähdekoodi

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

## Katso myös

[Verkkoliikenne](../../networking.md) kuvaa mallin, jossa pienimmän verkkotunnisteen pelaaja saa ohjausvastuun. Kohdassa [Verkkotapahtumat](../../events.md#networking-events) esitellään `OnPlayerJoined` ja `OnPlayerLeft`. Jos tarvitset yksinkertaisemman esimerkin yhden arvon synkronoinnista, katso [Esimerkki 06, verkossa synkronoitava laskuri](../06-networked-counter.md).
