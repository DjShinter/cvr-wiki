---
title: Vuoropeli
description: "Kahden pelaajan ristinolla maailmoihin. Pienimmän verkkotunnisteen pelaaja tarkistaa jokaisen siirron ja lähettää laudan tilan kaikille."
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Ristinollaa pelataan 3×3-ruudukolla, ja pelaajat valitaan verkkotunnisteiden perusteella. Pelaajat, joilla on kaksi pienintä verkkotunnistetta, saavat merkit X ja O. Jokaisen siirron tarkistaa tilasta vastaava pelaaja, jonka verkkotunniste on pienin (eli X niin kauan kuin hän on instanssissa). Kun pelaaja napsauttaa ruutua, peliasiakas lähettää tilasta vastaavalle pelaajalle viestin `MSG_MOVE`. Hän tekee siirron, jos se on sääntöjen mukainen, ja lähettää uuden tilan kaikille. Kyseessä on pieni mutta kokonainen vuoropeliesimerkki, jossa pelitilasta vastaa yksi pelaaja. Skripti on tarkoitettu maailmaan. Sen käyttämät kutsut toimivat myös propeissa, mutta yhteinen pelilauta kuuluu maailmaan.

## Skenen asetukset [#scene-setup]

Luo maailmaan Canvas-objekti, jossa painikkeet muodostavat 3×3-ruudukon. Määritä kunkin painikkeen On Click () -luetteloon kutsu metodiin `OnCellClicked(int)` komponentissa `TurnBasedGame`. Syötä kutsun argumentiksi kiinteä kokonaisluku vasemman yläkulman arvosta `0` oikean alakulman arvoon `8` saakka.

Lisää kullekin ruudulle `TextMeshProUGUI`-komponentilla varustettu lapsiobjekti. Lisää `TurnBasedGame`-komponentti maailman GameObjectiin ja täytä sen `Cell Labels` -taulukko indeksijärjestyksessä 0..8. Lisää vuoron ja voittajan ilmoittamiseen tekstikenttä `statusLabel` (TMP) sekä Reset-painike, joka kutsuu metodia `OnResetClicked`. Molemmat painikkeiden kutsumat metodit ovat `public`, ja niillä on `[ExternallyVisible]`-attribuutti.

## Viestiprotokolla [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Kaikki viestit käyttävät lähetystapaa `SendType.Reliable`. Muiden pelaajien siirto- ja nollauspyynnöt lähetetään vain tilasta vastaavalle pelaajalle (`new short[] { owner.GetNetworkId() }`, jossa `owner` on metodin `GetAuthority()` palauttama pelaaja). Tilasta vastaavan pelaajan lähettämät tilannekuvat puolestaan menevät kaikille (`playerIds: null`). Jokainen viesti muodostetaan `BufferWriter`-luokalla ja luetaan `BufferReader`-tyypillä.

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

Pelaajat eivät muuta omaa paikallista pelilautaansa suoraan napsauttamalla ruutua. Pelilauta muuttuu vain tilasta vastaavan pelaajan kautta tai häneltä saapuvan `MSG_STATE`-viestin perusteella. Pelitila pysyy näin yhtenäisenä, vaikka toisen pelaajan näkymä olisi yhden ruudun jäljessä.

## Toteutusperiaatteet [#design-notes]

Yhteistä tilaa päivittää vain siitä vastaava pelaaja. Metodia `Networking.GetInstanceOwner()` ei voi käyttää vastuun jakamiseen, sillä pelin nykyisessä buildissa se on paikkamerkki, joka ei palauta todellista pelaajaa. Kukin peliasiakas kutsuu siksi metodia `GetAuthority()`, joka valitsee metodin `Player.GetAllPlayers()` palauttamista pelaajista sen, jonka verkkotunniste on pienin. Verkkotunnisteet tulevat palvelimelta ja ovat samat kaikilla peliasiakkailla, joten kaikki valitsevat saman pelaajan. Pelilautaa muuttavia metodeja (`ApplyMove`, `ResetLocal`) kutsutaan vain haarassa, jossa `IsAuthority()`-ehto täyttyy, tai tilasta vastaavalle pelaajalle saapuneen viestin käsittelijässä. `OnCellClicked` muuttaa taulukkoa `board[]` suoraan vain silloin, kun napsauttaja on tilasta vastaava pelaaja. Säilytä tämä toimintatapa yksinomaan kyseisen pelaajan omia napsautuksia varten.

Tarkista kaikkien saapuvien viestien lähettäjä. Toinen peliasiakas ei saa pystyä väärentämään `MSG_STATE`-viestiä ja muuttamaan pelilautaa, joten hylkää viesti, jos sen lähettäjä ei ole metodin `GetAuthority()` palauttama pelaaja. Viestin `MSG_MOVE` tapauksessa päättele merkki (X tai O) lähettäjän Player-objektin perusteella ja jätä peliasiakkaan mahdollisesti väittämä merkki huomiotta.

Skripti lähettää viestin `MSG_STATE` kerran jokaisesta sallitusta siirrosta eikä joka ruudulla. Kahden pelaajan tavanomaisella pelitahdilla viestejä lähetetään muutama minuutissa. Tilasta vastaava pelaaja lähettää tilan kaikille myös tapahtumassa `OnPlayerJoined`, jotta myöhemmin liittyvät saavat sen heti. Kun pelaaja poistuu, `OnPlayerLeft` antaa pelaajan kutsuun `IsAuthority(player)` ohitettavana pelaajana, sillä poistuva pelaaja voi vielä näkyä pelaajalistalla tapahtuman käsittelyn aikana. Jos tilasta vastaava pelaaja poistui, jäljelle jääneistä pienimmän verkkotunnisteen saanut pelaaja ottaa vastuun ja lähettää pelilaudan tilan heti uudelleen kaikille. Siirrot lähetetään lähetystavalla `SendType.Reliable` lähetystavan `SendType.Unreliable` sijaan, sillä viestin kadotessa pelaaja menettää vuoronsa, mikä turhauttaa pelaajaa.

Älä järjestä samanaikaisia siirtoja aikaleimojen mukaan. Tilasta vastaavan pelaajan peliasiakkaan käsittelyjärjestys ratkaisee, ja myöhässä saapuvan siirron sallittavuus tarkistetaan vastaanottohetken pelilaudan perusteella. `Player.GetAllPlayers()` palauttaa pelaajat kullekin peliasiakkaalle eri järjestyksessä, joten älä koskaan jaa rooleja luettelon järjestyksen perusteella. `BindPlayers()` järjestää pelaajat verkkotunnisteen mukaan, ja se suoritetaan uudelleen tapahtumissa `OnPlayerJoined` ja `OnPlayerLeft`.

Unity ei näytä `[WasmSerialized]`-attribuutilla merkittyjä yksityisiä kenttiä, joten pelilauta on jokaisen latauksen alussa tyhjä. Määrittele kenttä muodossa `[SerializeField] private byte[] board = new byte[9];`, jotta pelilaudalle voi asettaa testitilanteen Inspectorissa.

## Testaus [#test-it]

Peli edellyttää kahta pelaajaa. Lähetä siis maailma ja liity samaan instanssiin kahdella peliasiakkaalla (toisen pelaajan kanssa tai toisella käyttäjätilillä). Build & Test lataa maailman vain paikalliselle peliasiakkaalle.

1. Tilatekstinä näkyy ”X's turn”. Napsauta ruutua X:n peliasiakkaalla. X ilmestyy ruutuun kummallakin peliasiakkaalla.
2. Tee seuraava siirto O:n peliasiakkaalla. Napsautus väärällä vuorolla tai varattuun ruutuun ei tee mitään.
3. Muodosta kolmen merkin suora ja tarkkaile voittajailmoitusta. Paina sitten Reset-painiketta.
4. Pyydä toista pelaajaa liittymään kesken pelin. Hänen pelilautansa näyttää nykyisen tilan heti, kun maailma on latautunut hänen peliasiakkaallaan.

## Tarkistin [#validator]

Liitä `TurnBasedGame.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti määrittelee pelitapahtumat `OnPlayerJoined` ja `OnPlayerLeft`.

## Laajennusideat [#extending-it]

| Laajennus | Idea |
| --- | --- |
| Yli kaksi pelaajaa | Luo aulajono tyypillä `Queue<Player>` ja anna katsojille vuorollaan merkki X tai O, kun paikka vapautuu. |
| Uusintaottelu | Näytä voiton jälkeen ”Pelataanko uudelleen?” -painike, joka lähettää viestin `MSG_RESET`. |
| Katsojan näkymä | Peliin osallistumattomat voivat vain katsella pelilautaa. `MyMarker` palauttaa heille arvon 0, eivätkä heidän napsautuksensa vaikuta peliin. |
| Yhteyden katkeaminen | Jos X poistuu kesken pelin, siirrä jonon seuraava pelaaja hänen tilalleen ja lähetä tila kaikille. |
| Vuoroajastin | Anna tilasta vastaavan pelaajan valvoa 30 sekunnin vuoroaikaa. Vuorossa oleva pelaaja häviää, jos hän ei tee siirtoa ajoissa. |

## Koko lähdekoodi [#full-source]

Lähdekoodin voi myös ladata tiedostona [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

[Verkkoliikenne](../../networking.md)-sivulla kuvataan malli, jossa pelitilasta vastaa pienimmän verkkotunnisteen saanut pelaaja. [Pelaajatapahtumat](../../events.md#player-events)-osiossa luetellaan `OnPlayerJoined` ja `OnPlayerLeft`. Yksinkertaisempi, yhtä arvoa verkossa synkronoiva toteutus löytyy sivulta [Esimerkki 06: Verkossa synkronoitava laskuri](../06-networked-counter.md).
