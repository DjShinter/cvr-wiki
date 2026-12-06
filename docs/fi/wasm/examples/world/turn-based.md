---
title: Vuoropeli
description: Maailmassa pelattava kahden pelaajan ristinolla, jossa jokaisen siirron tarkistaa pelaaja, jonka verkkotunniste on pienin. Hän lähettää myös pelilaudan tilan kaikille.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Tässä pienessä mutta kokonaisessa vuoropeliesimerkissä pelataan ristinollaa 3×3-ruudukolla, ja ohjausvastuu on yhdellä pelaajalla. Kaksi pelaajaa, joiden verkkotunnisteet ovat pienimmät, saavat merkit X ja O. Ohjausvastuu kuuluu heistä sille, jonka tunniste on pienempi, joten X tarkistaa jokaisen siirron niin kauan kuin hän on instanssissa.

Kun pelaaja, jolla ei ole ohjausvastuuta, napsauttaa ruutua, hänen peliasiakkaansa lähettää ohjaavalle pelaajalle `MSG_MOVE`-viestin. Jos siirto on sääntöjen mukainen, ohjaava pelaaja tekee sen ja lähettää uuden tilan kaikille. Kaikki skriptin käyttämät kutsut toimivat myös propeissa, mutta yhteinen pelilauta sijoitetaan maailmaan.

## Skenen asetukset [#scene-setup]

Luo maailmaan Canvas-objekti ja asettele painikkeet 3×3-ruudukoksi. Kytke kunkin painikkeen `onClick` kutsumaan metodia `OnCellClicked(int)` komponentissa `TurnBasedGame` ja anna argumentiksi kiinteä kokonaisluku. Anna vasemman yläkulman painikkeelle arvo `0` ja kasvata arvoa riveittäin oikean alakulman arvoon `8` saakka. Koonti muuttaa kytkennän käyttämään `TriggerScriptEventInt`-kutsua.

Lisää kullekin ruudulle lapsiobjekti, jossa on `TextMeshProUGUI`-komponentti, ja täytä `cellLabels[]`-taulukko samassa järjestyksessä indeksistä 0 indeksiin 8. Lisää `statusLabel` (TMP), jossa kerrotaan, kenen vuoro on ja kuka voitti, sekä Reset-painike, joka kutsuu metodia `OnResetClicked`. Molemmat painikkeiden kutsumat metodit ovat `public`, ja ne on merkitty `[ExternallyVisible]`-attribuutilla.

## Viestiprotokolla [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Skripti käyttää kaikissa viesteissä `SendType.Reliable`-lähetystapaa. Muut pelaajat lähettävät siirto- ja nollauspyynnöt vain ohjaavalle pelaajalle (`new short[] { owner.GetNetworkId() }`, jossa `owner` on `GetAuthority()`-metodin palauttama pelaaja). Ohjaava pelaaja puolestaan lähettää tilannekuvat kaikille (`playerIds: null`). Skripti käyttää viestien kirjoittamiseen `BufferWriter`-luokkaa ja lukemiseen `BufferReader`-tyyppiä.

## Siirtojen käsittely [#the-authority-loop]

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

Muiden pelaajien napsautuksista lähtee vain siirtopyyntö. Pelilauta päivittyy ainoastaan ohjaavan pelaajan tekemästä muutoksesta tai tämän lähettämästä `MSG_STATE`-viestistä. Pelin tila pysyy näin yhtenäisenä, vaikka toisen pelaajan näkymä olisi yhden ruudun jäljessä.

## Toteutusperiaatteet [#design-notes]

Yhteistä tilaa saa muuttaa vain ohjaava pelaaja. Pelin nykyisessä buildissa `Networking.GetInstanceOwner()` on paikkamerkki eikä palauta oikeaa pelaajaa. Siksi kukin peliasiakas kutsuu metodia `GetAuthority()`, joka hakee pelaajalistan kutsulla `Player.GetAllPlayers()` ja valitsee pelaajan, jonka verkkotunniste on pienin. Koska palvelimelta tulevat tunnisteet näkyvät samoina kaikille peliasiakkaille, kaikki valitsevat saman pelaajan.

Pelilautaa muuttavia metodeja (`ApplyMove`, `ResetLocal`) kutsutaan vain haarassa, jossa `IsAuthority()`-ehto täyttyy, tai ohjaavan pelaajan vastaanottaman viestin käsittelijässä. `OnCellClicked` muuttaa `board[]`-taulukkoa suoraan vain silloin, kun ohjaava pelaaja itse napsauttaa ruutua. Säilytä tämä rajaus.

Tarkista jokaisen saapuvan viestin lähettäjä. Hyväksy `MSG_STATE`-viesti vain `GetAuthority()`-metodin palauttamalta pelaajalta, jotta toinen peliasiakas ei voi väärentää viestiä ja korvata pelilaudan tilaa. Päättele `MSG_MOVE`-viestin merkki (X tai O) lähettäjän Player-objektista ja jätä peliasiakkaan mahdollisesti ilmoittama merkki huomiotta.

Skripti lähettää `MSG_STATE`-viestin kerran kunkin sallitun siirron jälkeen. Tilannekuvia ei lähetetä joka ruudulla, joten kahden pelaajan tavallisella pelitahdilla viestejä kertyy muutama minuutissa. Ohjaava pelaaja lähettää pelilaudan tilan kaikille myös `OnPlayerJoined`-tapahtumassa, jotta myöhemmin liittyvät pelaajat saavat sen heti.

Kun pelaaja poistuu, `OnPlayerLeft` välittää poistuvan pelaajan `IsAuthority(player)`-kutsuun, jotta tarkistus ohittaa hänet. Hän saattaa vielä näkyä pelaajalistalla tapahtuman käsittelyn aikana. Jos lähtijä oli ohjaava pelaaja, vastuun ottaa jäljelle jääneistä se, jonka verkkotunniste on pienin, ja hän lähettää pelilaudan tilan heti kaikille. Lähetä siirrot `SendType.Reliable`-lähetystavalla, sillä `SendType.Unreliable`-lähetystavalla viesti voi kadota, jolloin pelaaja menettää vuoronsa ja voi turhautua.

Älä järjestä samanaikaisia siirtoja aikaleiman mukaan. Käsittele siirrot siinä järjestyksessä, jossa ne saapuvat ohjaavan pelaajan peliasiakkaalle, ja tarkista myöhässä saapuva siirto pelilaudan senhetkisen tilan perusteella. Koska `Player.GetAllPlayers()` palauttaa pelaajat eri järjestyksessä eri peliasiakkailla, jaa roolit verkkotunnisteen perusteella. `BindPlayers()` järjestää pelaajat verkkotunnisteen mukaan, ja skripti kutsuu metodia uudelleen tapahtumissa `OnPlayerJoined` ja `OnPlayerLeft`.

Merkitse pelilautataulukko `[WasmSerialized]`-attribuutilla, niin Inspectorissa määritetty testitila välittyy ajoympäristöön.

## Tarkistin [#validator]

Liitä `TurnBasedGame.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skriptissä määritellään pelitapahtumat `OnPlayerJoined` ja `OnPlayerLeft`.

## Laajennusideat [#extending-it]

| Laajennus | Idea |
| --- | --- |
| Yli kaksi pelaajaa | Pidä odottavat katsojat jonossa `Queue<Player>` ja anna jonossa seuraavalle merkki X tai O, kun paikka vapautuu. |
| Uusintaottelu | Näytä voiton jälkeen ”Pelataanko uudelleen?” -painike, joka lähettää viestin `MSG_RESET`. |
| Katsojan näkymä | Katsojat voivat vain katsoa pelilautaa. `MyMarker` palauttaa heille arvon 0, eivätkä heidän napsautuksensa tee mitään. |
| Yhteyden katkeaminen | Jos X poistuu kesken pelin, nosta jonon seuraava pelaaja hänen tilalleen ja lähetä uusi tila kaikille. |
| Vuoroajastin | Anna ohjaavan pelaajan valvoa 30 sekunnin aikarajaa. Aikarajan umpeutuessa vuorossa oleva pelaaja häviää, jos hän ei ole tehnyt siirtoa. |

## Koko lähdekoodi [#full-source]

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

## Aiheesta lisää [#related]

[Verkkoliikenne](../../networking.md)-sivu kuvaa mallin, jossa ohjausvastuun saa pelaaja, jonka verkkotunniste on pienin. [Verkkotapahtumat](../../events.md#networking-events)-osiossa luetellaan muun muassa `OnPlayerJoined` ja `OnPlayerLeft`. [Verkossa synkronoitavan laskurin esimerkki 06](../06-networked-counter.md) näyttää yksinkertaisemman tavan synkronoida yksi arvo verkossa.
