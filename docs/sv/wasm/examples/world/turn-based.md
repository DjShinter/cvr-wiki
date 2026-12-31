---
title: Turbaserat spel
description: Tre i rad för två spelare i en värld, där spelaren med lägst nätverks-ID har skrivrätt, kontrollerar alla drag och sänder ut spelbrädets tillstånd.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Exemplet visar tre i rad på ett bräde med 3×3 rutor, där nätverks-ID avgör vem som spelar. De två spelarna med lägst nätverks-ID får rollerna X respektive O. Alla drag kontrolleras av den spelare som har lägst nätverks-ID och därmed skrivrätt (alltså X så länge X finns kvar i instansen). Vid klick på en ruta skickar klienten ett `MSG_MOVE` till spelaren med skrivrätt, vars klient genomför draget om det är giltigt och sänder ut det nya tillståndet till alla. Det är ett litet, komplett turbaserat spel där en enda spelare har skrivrätt. Skriptet är avsett för världar och använder bara anrop som också finns för props, men det gemensamma spelbrädet hör hemma i världen.

## Scenkonfiguration [#scene-setup]

Skapa en Canvas i världen med knappar i ett rutnät på 3×3. I listan On Click () för varje knapp kopplas ett anrop till `OnCellClicked(int)` på komponenten `TurnBasedGame` med ett statiskt heltalsargument som anges i posten, från `0` för rutan längst upp till vänster till `8` för den längst ner till höger.

Ge varje ruta ett barnobjekt med `TextMeshProUGUI`. Lägg komponenten `TurnBasedGame` på ett GameObject i världen och fyll arrayen `Cell Labels` i ordning från 0 till 8. Lägg till `statusLabel` (TMP) för meddelanden om vems tur det är och vem som har vunnit, samt knappen Reset kopplad till `OnResetClicked`. Båda metoderna som knapparna anropar är `public` och har attributet `[ExternallyVisible]`.

## Meddelandeprotokoll [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Alla meddelanden skickas med `SendType.Reliable`. Övriga spelares drag och återställningsbegäranden skickas bara till spelaren med skrivrätt (`new short[] { owner.GetNetworkId() }`, där `owner` är resultatet av `GetAuthority()`). Ögonblicksbilder från spelaren med skrivrätt skickas däremot till alla (`playerIds: null`). Varje meddelande byggs med en `BufferWriter` och läses med en `BufferReader`.

## Draghantering och skrivrätt [#the-authority-loop]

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

Ett klick från en spelare utan skrivrätt ändrar aldrig brädet på spelarens egen klient direkt. Endast klienten med skrivrätt ändrar brädet eller skickar ett `MSG_STATE` som uppdaterar de andra klienternas bräden. På så sätt förblir spelet konsekvent även om en annan spelares vy ligger en bildruta efter.

## Skriptets utformning [#design-notes]

Bara spelaren med skrivrätt får ändra det gemensamma tillståndet. `Networking.GetInstanceOwner()` kan inte användas för den rollen eftersom metoden i den aktuella spelbuilden är en stubb som inte returnerar någon verklig spelare. Alla klienter anropar därför `GetAuthority()`, som väljer spelaren med lägst nätverks-ID bland dem som `Player.GetAllPlayers()` returnerar. Servern tilldelar nätverks-ID:n som är identiska på alla klienter, så klienterna väljer samma spelare. Metoderna som ändrar brädet (`ApplyMove`, `ResetLocal`) anropas bara i en gren där `IsAuthority()` är sant eller i en hanterare för ett meddelande som spelaren med skrivrätt tagit emot. `OnCellClicked` ändrar `board[]` direkt endast vid den spelarens egna klick. Den möjligheten måste vara spärrad för alla andra.

Avsändaren kontrolleras för varje inkommande meddelande. För att hindra andra klienter från att förfalska ett `MSG_STATE` och skriva om brädet måste meddelanden från andra avsändare än den spelare som `GetAuthority()` returnerar avvisas. För `MSG_MOVE` avgör identiteten hos avsändarens Player-objekt vilken markering (X eller O) som används. Klienten får aldrig själv uppge vilken markering som ska användas.

`MSG_STATE` sänds ut en gång per giltigt drag i stället för varje bildruta. Med två spelare i normal speltakt blir det en handfull meddelanden i minuten. Spelaren med skrivrätt sänder även ut tillståndet från `OnPlayerJoined`, så att spelare som ansluter senare får det direkt. När en spelare lämnar instansen skickar `OnPlayerLeft` spelaren till `IsAuthority(player)` för att utesluta spelaren från kontrollen (spelaren kan fortfarande finnas med i listan medan händelsen behandlas). Om spelaren med skrivrätt lämnar tar den med näst lägst nätverks-ID över och sänder omedelbart ut brädets tillstånd på nytt. Drag skickas med `SendType.Reliable`, eftersom ett drag som går förlorat med `SendType.Unreliable` innebär en förlorad tur och blir frustrerande för spelaren.

Samtidiga drag ska inte ordnas efter tidsstämpel. Ordningen på klienten med skrivrätt avgör, och försenade drag kontrolleras mot brädets tillstånd när de tas emot. `Player.GetAllPlayers()` returnerar spelarna i olika ordning på varje klient, så rollerna får aldrig tilldelas efter positionen i listan. `BindPlayers()` sorterar i stället efter nätverks-ID och körs på nytt vid `OnPlayerJoined` och `OnPlayerLeft`.

Unity visar inte privata fält med `[WasmSerialized]`, så brädet är tomt varje gång världen läses in. För att ställa upp en testposition i Inspector behöver fältet deklareras som `[SerializeField] private byte[] board = new byte[9];`.

## Testning [#test-it]

Spelet kräver två spelare, så ladda upp världen och anslut till samma instans från två klienter (med en annan spelare eller ett andra konto). Build & Test läser bara in världen på den lokala klienten.

1. Kontrollera att statusen visar ”X's turn”. Klicka på en ruta från klienten som spelar X. Ett X visas på båda klienterna.
2. Gör nästa drag från den andra klienten, O. Klick utanför den egna turen eller på en upptagen ruta har ingen effekt.
3. Fyll en rad för att se vinnarmeddelandet och tryck sedan på Reset.
4. Anslut med ytterligare en klient mitt i spelet. Brädet visar det aktuella tillståndet så snart klientens kopia av världen är klar.

## Skriptvalideraren [#validator]

Klistra in `TurnBasedGame.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **World**. Skriptet definierar spelhändelserna `OnPlayerJoined` och `OnPlayerLeft`.

## Utökningar [#extending-it]

| Utökning | Idé |
| --- | --- |
| Fler än två spelare | En kö i lobbyn med `Queue<Player>` där åskådare får spela som X eller O när platser blir lediga. |
| Ny omgång | Visa knappen ”Spela igen?” efter en vinst. Knappen skickar `MSG_RESET`. |
| Åskådarvy | Spelare som inte deltar kan bara se brädet. För dem returnerar `MyMarker` värdet 0 och deras klick har ingen effekt. |
| Hantering av frånkoppling | Om X lämnar under spelets gång får nästa spelare i kön ta över, varefter det nya tillståndet sänds ut. |
| Tidsgräns för drag | Spelaren med skrivrätt begränsar varje tur till 30 sekunder. Den som har turen förlorar om inget drag görs i tid. |

## Fullständig källkod [#full-source]

Skriptet finns också att ladda ner som [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

## Vidare läsning [#related]

[Nätverk](../../networking.md) beskriver modellen där spelaren med lägst nätverks-ID tilldelas skrivrätt. Avsnittet om [spelarhändelser](../../events.md#player-events) listar `OnPlayerJoined` och `OnPlayerLeft`. [Exempel 06, nätverkssynkroniserad räknare](../06-networked-counter.md) visar ett enklare nätverksexempel med ett enda värde.
