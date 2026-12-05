---
title: Larong Turn-Based
description: Tic-tac-toe para sa dalawang manlalaro sa world. Ang manlalarong may pinakamababang network ID ang may awtoridad na mag-validate ng bawat galaw at mag-broadcast ng board.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

May 3×3 na tic-tac-toe board ang larong ito. Ang dalawang manlalarong may pinakamababang network ID ang magiging X at O. Ang manlalarong may pinakamababang network ID ang may awtoridad na mag-validate ng bawat galaw, kaya si X ang may awtoridad habang nasa instance pa siya. Kapag may nag-click sa isang cell, nagpapadala ang client ng `MSG_MOVE` sa may awtoridad. Kung pasok sa rules ang galaw, ina-apply niya ito at bino-broadcast sa lahat ang bagong state. Isa itong maliit pero kumpletong halimbawa ng larong turn-based na iisa ang may awtoridad. Puwede rin sa prop ang lahat ng tawag na ginagamit ng script, pero sa world nakalagay ang board na ginagamit ng lahat.

## Pag-set up ng scene

Gumawa ng Canvas sa world na may 3×3 na grid ng mga button. Tinatawag ng `onClick` ng bawat button ang `OnCellClicked(int)` sa `TurnBasedGame` component gamit ang static na argument na int, mula `0` para sa cell sa kaliwang itaas hanggang `8` para sa cell sa kanang ibaba. Sa pag-build, nire-redirect ang tawag sa `TriggerScriptEventInt`.

Lagyan ng `TextMeshProUGUI` na child ang bawat cell at punan ang array na `cellLabels[]` ayon sa pagkakasunod mula 0 hanggang 8. Magdagdag ng `statusLabel` (TMP) para ipakita kung kaninong turn na at kung sino ang nanalo. Ikabit ang Reset button sa `OnResetClicked`. Parehong `public` at may `[ExternallyVisible]` ang dalawang method na tinatawag ng mga button.

## Protocol ng mga mensahe

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Gumagamit ng `SendType.Reliable` ang lahat ng mensahe. Sa may awtoridad lang ipinapadala ang mga galaw at reset mula sa ibang manlalaro (`new short[] { owner.GetNetworkId() }`, kung saan ang `owner` ang resulta ng `GetAuthority()`). Sa lahat naman ipinapadala ang mga snapshot mula sa may awtoridad (`playerIds: null`). Bawat mensahe ay binubuo gamit ang `BufferWriter` at binabasa gamit ang `BufferReader`.

## Loop ng may awtoridad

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

Hindi direktang binabago ng click ng mga manlalaro ang lokal nilang board. Nagbabago lang ang board kapag in-update ito ng may awtoridad o kapag nakatanggap ang client ng `MSG_STATE` mula sa kanya. Kaya pare-pareho pa rin ang state ng laro kahit nahuhuli nang isang frame ang nakikita ng ibang manlalaro.

## Mga tala sa disenyo

Ang may awtoridad lang ang puwedeng magbago ng shared na state. Placeholder ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro at wala itong ibinabalik na totoong manlalaro, kaya hindi ito magagamit para roon. Pinapatakbo ng bawat client ang `GetAuthority()` para piliin ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Galing sa server ang mga network ID at pareho ang mga iyon sa lahat ng client, kaya iisang manlalaro ang napipili nila. Ang mga method na nagbabago sa board (`ApplyMove`, `ResetLocal`) ay tinatawag lang sa branch na pumasa sa `IsAuthority()` o sa handler ng mensaheng natanggap ng may awtoridad. Direktang binabago ng `OnCellClicked` ang `board[]` kapag ang may awtoridad mismo ang nag-click. Panatilihing para lang sa may awtoridad ang path na ito.

Suriin ang nagpadala ng bawat mensaheng natatanggap. Tanggihan ang `MSG_STATE` kung ang nagpadala ay iba sa ibinalik ng `GetAuthority()`. Sa ganitong paraan, walang ibang client na makakapagpadala ng pekeng update para baguhin ang board. Para sa `MSG_MOVE`, ibatay ang marka (X o O) sa identity ng nagpadalang Player. Balewalain ang anumang markang inaangkin ng client.

Isang beses lang ipinapadala ang `MSG_STATE` sa bawat galaw na pasok sa rules, kaya hindi kailangang magpadala sa bawat frame. Sa karaniwang bilis ng pag-click ng dalawang manlalaro, ilang mensahe lang iyon kada minuto. Nagbo-broadcast din ang may awtoridad mula sa `OnPlayerJoined` para matanggap agad ng mga bagong sali ang kasalukuyang state. Kapag may umalis, ipinapasa siya ng `OnPlayerLeft` sa `IsAuthority(player)` para hindi siya isama sa pagsusuri, dahil puwede pa siyang nasa listahan habang tumatakbo ang event. Kung ang may awtoridad ang umalis, papalit agad ang manlalarong may kasunod na pinakamababang network ID at muli niyang ibo-broadcast ang board. Gumagamit ang mga galaw ng `SendType.Reliable` dahil kapag may mensaheng nawala sa `SendType.Unreliable`, mawawalan ng turn ang manlalaro at puwede siyang mainis.

Huwag gumamit ng timestamp para ayusin ang pagkakasunod ng mga galaw na sabay na ipinadala. Sundin ang pagkakasunod ng pagtanggap ng may awtoridad. Kapag may nahuling galaw, i-validate ito ayon sa board sa oras na matanggap ito. Iba-iba ang order ng mga manlalarong ibinabalik ng `Player.GetAllPlayers()` sa bawat client, kaya huwag magtalaga ng papel ayon sa posisyon sa listahan. Nagso-sort ang `BindPlayers()` ayon sa network ID at tumatakbo ulit sa `OnPlayerJoined` at `OnPlayerLeft`.

Dahil may `[WasmSerialized]` ang array ng board, magagamit sa runtime ang state na inilagay mo sa Inspector para sa pag-test.

## Validator

I-paste ang `TurnBasedGame.cs` sa [validator](../../validator.mdx) gamit ang context na **World**. Dinedefine nito ang mga event sa laro na `OnPlayerJoined` at `OnPlayerLeft`.

## Mga puwedeng idagdag

| Puwedeng idagdag | Ideya |
| --- | --- |
| Higit sa dalawang manlalaro | Gumamit ng queue sa lobby na may `Queue<Player>` para sumalang bilang X o O ang mga manonood kapag may nabakanteng slot. |
| Rematch | Kapag may nanalo na, magpakita ng button na “Laro ulit?” na nagpapadala ng `MSG_RESET`. |
| View para sa manonood | Read-only ang board para sa mga hindi kasali. Nagbabalik ng 0 ang `MyMarker` at walang epekto ang mga click nila. |
| Kapag may nadiskonekta | Kung umalis si X habang naglalaro, ipalit ang susunod na manlalaro sa queue at i-broadcast ang board. |
| Timer sa bawat galaw | Magtakda ang may awtoridad ng 30 segundo bawat turn. Talo ang manlalarong may turn kung hindi siya makagalaw sa oras. |

## Buong source code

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

## Kaugnay na mga page

Ipinaliliwanag sa [Networking](../../networking.md) kung paano pumili ng may awtoridad batay sa pinakamababang network ID. Nakalista naman sa seksiyong [Mga event ng networking](../../events.md#networking-events) ang `OnPlayerJoined` at `OnPlayerLeft`. Para sa mas simpleng halimbawa na iisang value lang ang sini-sync, tingnan ang [Halimbawa 06: Counter na Naka-sync sa Network](../06-networked-counter.md).
