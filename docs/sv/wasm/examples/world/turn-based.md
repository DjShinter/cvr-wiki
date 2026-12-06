---
title: Turbaserat spel
description: Tre i rad för två spelare i en värld. Spelaren med lägst nätverks-ID har skrivrätt, kontrollerar varje drag och sänder ut spelbrädets tillstånd.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Spelet är tre i rad på ett bräde med 3×3 rutor, där de två spelarna med lägst nätverks-ID tilldelas X respektive O. Den med lägst nätverks-ID har skrivrätt och kontrollerar varje drag. Det innebär att X har skrivrätt så länge X är kvar i instansen. När en spelare klickar på en ruta skickar spelarens klient ett `MSG_MOVE` till klienten med skrivrätt, som utför draget om det är giltigt och sänder ut det nya tillståndet till alla. Det är ett litet men komplett exempel på ett turbaserat spel där en enda spelare har skrivrätt. Skriptet använder bara anrop som också är tillgängliga för props, men det gemensamma spelbrädet hör hemma i världen.

## Scenkonfiguration [#scene-setup]

Skapa en Canvas i världen och ordna knapparna i ett rutnät med 3×3 rutor. Koppla varje knapps `onClick` till `OnCellClicked(int)` på komponenten `TurnBasedGame` och ange ett fast heltalsargument för varje ruta, från `0` överst till vänster till `8` nederst till höger. Byggprocessen kopplar om anropet till `TriggerScriptEventInt`.

Ge varje ruta ett barnobjekt med `TextMeshProUGUI` och fyll i arrayen `cellLabels[]` i ordning från 0 till 8. Lägg till `statusLabel` (TMP) som visar vems tur det är och vem som vinner, samt knappen Återställ som kopplas till `OnResetClicked`. Båda metoderna som är kopplade till knapparna är `public` och har attributet `[ExternallyVisible]`.

## Meddelandeprotokoll [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Samtliga meddelanden skickas med `SendType.Reliable`. Drag och begäranden om återställning från övriga spelare går bara till spelaren med skrivrätt (`new short[] { owner.GetNetworkId() }`, där `owner` är spelaren som `GetAuthority()` returnerar). När den spelaren sänder ut en ögonblicksbild går den till alla (`playerIds: null`). Avsändaren skriver varje meddelande med en `BufferWriter` och mottagaren läser det med en `BufferReader`.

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

För spelare utan skrivrätt ändrar ett klick på en ruta aldrig det lokala brädet direkt. Brädet ändras bara när klienten med skrivrätt uppdaterar det eller när en annan klient tar emot `MSG_STATE` därifrån. Det håller spelet synkroniserat även om en annan spelares vy ligger en bildruta efter.

## Skriptets utformning [#design-notes]

Det gemensamma tillståndet får bara ändras av spelaren med skrivrätt. I den aktuella spelbuilden är `Networking.GetInstanceOwner()` en stubb som inte returnerar någon verklig spelare och därför inte kan användas för att utse den som ska ha skrivrätt. Varje klient anropar därför `GetAuthority()`, som väljer spelaren med lägst nätverks-ID i listan från `Player.GetAllPlayers()`. Eftersom servern tilldelar nätverks-ID:n och alla klienter ser samma ID:n väljer de samma spelare. De metoder som ändrar brädet (`ApplyMove`, `ResetLocal`) anropas endast där `IsAuthority()` är sant eller i hanteraren för ett meddelande som den spelaren har tagit emot. Den del av `OnCellClicked` som ändrar `board[]` direkt är reserverad för klick från spelaren med skrivrätt och ska vara spärrad för alla andra.

Avsändaren måste kontrolleras för varje inkommande meddelande. För att en annan klient inte ska kunna förfalska ett `MSG_STATE` och skriva om brädet godtas meddelandet bara från den spelare som `GetAuthority()` returnerar. För `MSG_MOVE` avgör identiteten för avsändarens Player-objekt om markeringen blir X eller O. Klienten får aldrig ange markeringen själv.

Skriptet sänder ut `MSG_STATE` en gång per giltigt drag och ska aldrig göra det vid varje bildruta. I normal speltakt blir det bara några få meddelanden i minuten för två spelare. Spelaren med skrivrätt sänder också ut tillståndet från `OnPlayerJoined` så att spelare som ansluter senare får det direkt. När någon lämnar instansen anropar `OnPlayerLeft` metoden `IsAuthority(player)`, som bortser från spelaren eftersom den fortfarande kan finnas med i listan medan händelsen behandlas. Om den som lämnar har skrivrätt tar spelaren med näst lägst nätverks-ID över och sänder genast ut brädets tillstånd på nytt. Drag skickas med `SendType.Reliable`. Med `SendType.Unreliable` kan ett drag försvinna på vägen och spelaren gå miste om sin tur, vilket blir frustrerande.

Samtidiga drag ska aldrig sorteras efter tidsstämpel. Den lokala ordningen på klienten med skrivrätt gäller, och försenade drag kontrolleras mot det bräde som gäller när de tas emot. Eftersom `Player.GetAllPlayers()` returnerar spelarna i olika ordning på olika klienter får rollerna aldrig tilldelas efter placering i listan. `BindPlayers()` sorterar spelarna efter nätverks-ID och anropas på nytt vid `OnPlayerJoined` och `OnPlayerLeft`.

Med attributet `[WasmSerialized]` på brädets array kan ett testtillstånd anges i Inspector och sedan användas när skriptet körs.

## Skriptvalideraren [#validator]

Välj kontexten **World** i [Skriptvalideraren](../../validator.mdx) och klistra in `TurnBasedGame.cs`. I skriptet definieras spelhändelserna `OnPlayerJoined` och `OnPlayerLeft`.

## Möjliga utökningar [#extending-it]

| Utökning | Idé |
| --- | --- |
| Fler än två spelare | Använd `Queue<Player>` för att köa åskådare i lobbyn så att de får spela som X eller O när en plats blir ledig. |
| Ny omgång | När någon har vunnit visas knappen ”Spela igen?”. Ett klick på den skickar `MSG_RESET`. |
| Åskådarvy | Åskådarna kan se brädet men inte ändra det. För dem returnerar `MyMarker` värdet 0, och deras klick har ingen effekt. |
| Hantering av frånkoppling | Om X lämnar mitt i en omgång får nästa spelare i kön ta över, varefter skriptet sänder ut det nya tillståndet. |
| Tidsgräns per drag | Spelaren med skrivrätt begränsar varje tur till 30 sekunder. Spelaren som har turen förlorar om draget inte görs i tid. |

## Fullständig källkod [#full-source]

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

[Nätverk](../../networking.md) beskriver modellen där spelaren med lägst nätverks-ID får skrivrätt. Bland [nätverkshändelserna](../../events.md#networking-events) finns `OnPlayerJoined` och `OnPlayerLeft`. [Exempel 06, nätverkssynkroniserad räknare](../06-networked-counter.md) visar ett enklare nätverksexempel där bara ett värde synkroniseras.
