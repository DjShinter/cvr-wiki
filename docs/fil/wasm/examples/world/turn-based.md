---
title: Larong turn-based
description: "Tic-tac-toe sa world para sa 2 manlalaro: may awtoridad ang may pinakamababang network ID, nagva-validate ng bawat galaw at nagbo-broadcast ng board."
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Sa 3×3 na tic-tac-toe board na ito, batay sa network ID ang pagpili sa mga manlalaro. Ang dalawang may pinakamababang network ID ang nagiging X at O. Iisa ang may awtoridad na sumusuri sa bawat galaw, ang manlalarong may pinakamababang network ID (kaya si X ito habang nasa instance pa siya). Kapag may pumindot sa isang cell, nagpapadala ang client ng `MSG_MOVE` sa may awtoridad. Kung pinapayagan ng mga patakaran ang galaw, inilalapat ito ng may awtoridad at ibino-broadcast sa lahat ang bagong state. Isa itong maliit at kumpletong halimbawa ng larong turn-based na iisa ang may awtoridad. Para ito sa world. Magagamit din sa mga prop ang lahat ng tawag na ginagamit ng script, pero sa world nababagay ang board na pinagsasaluhan ng mga manlalaro.

## Pag-set up ng scene [#scene-setup]

Gumawa ng Canvas sa world na may 3×3 na grid ng mga button. Sa On Click () ng bawat button, ipatawag ang `OnCellClicked(int)` sa component na `TurnBasedGame` gamit ang static na argument na int na direktang inilalagay sa entry, mula `0` para sa cell sa kaliwang itaas hanggang `8` para sa cell sa kanang ibaba.

Lagyan ng child na `TextMeshProUGUI` ang bawat cell, ilagay ang component na `TurnBasedGame` sa isang GameObject sa world, at punan ang array nitong `Cell Labels` ayon sa pagkakasunod mula 0 hanggang 8. Magdagdag ng `statusLabel` (TMP) para sa mga mensahe kung kanino ang turn at kung sino ang nanalo, at ng button na Reset na nakakabit sa `OnResetClicked`. Ang parehong tinatawag na method ay `public` at may `[ExternallyVisible]`.

## Protocol ng mga mensahe [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Gumagamit ang lahat ng mensahe ng `SendType.Reliable`. Sa may awtoridad lamang ipinapadala ang mga galaw at reset mula sa ibang manlalaro (`new short[] { owner.GetNetworkId() }`, kung saan ang `owner` ang ibinabalik ng `GetAuthority()`). Sa lahat naman ipinapadala ang mga snapshot mula sa may awtoridad (`playerIds: null`). Binubuo ang bawat mensahe gamit ang `BufferWriter` at binabasa gamit ang `BufferReader`.

## Loop ng may awtoridad [#the-authority-loop]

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

Hindi direktang nasusulat ng mga manlalaro sa lokal na board ang galaw kapag pumipindot sila. Nagbabago lamang ang board sa pamamagitan ng may awtoridad o kapag nakatanggap ng `MSG_STATE` mula sa may awtoridad. Sa ganitong paraan, pare-pareho ang state ng laro kahit nahuhuli nang isang frame ang board na nakikita ng ibang manlalaro.

## Mga tala sa disenyo [#design-notes]

Ang may awtoridad lamang ang maaaring sumulat sa shared na state. Hindi maaaring gampanan ng `Networking.GetInstanceOwner()` ang papel na ito dahil placeholder ito sa kasalukuyang build ng laro at walang ibinabalik na aktuwal na manlalaro. Kaya pinapatakbo ng bawat client ang `GetAuthority()` upang piliin ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Mula sa server ang mga network ID at pareho ang mga ito sa bawat client, kaya iisang manlalaro ang napipili ng lahat. Tinatawag lamang ang bawat method na nagbabago sa board (`ApplyMove`, `ResetLocal`) mula sa branch kung saan totoo ang `IsAuthority()` o sa loob ng handler ng mensaheng natanggap ng may awtoridad. Direktang binabago lamang ng `OnCellClicked` ang `board[]` kapag ang may awtoridad ang pumindot. Para sa sariling pagpindot ng may awtoridad ang bahaging ito ng code, kaya huwag itong hayaang magamit ng ibang manlalaro.

Suriin ang nagpadala ng bawat natatanggap na mensahe. Hindi dapat makapagpadala ng pekeng `MSG_STATE` ang ibang client upang baguhin ang board, kaya tanggihan ang mensahe kung iba ang nagpadala sa ibinabalik ng `GetAuthority()`. Para sa `MSG_MOVE`, ibatay ang marka (X o O) sa pagkakakilanlan ng nagpadalang Player at huwag gamitin ang markang inaangkin ng client.

Isang beses lamang ipinapadala ang `MSG_STATE` sa bawat pinapayagang galaw, sa halip na sa bawat frame, kaya ilang mensahe lamang kada minuto ang naipapadala sa karaniwang bilis ng pagpindot ng dalawang manlalaro. Nagbo-broadcast din ang may awtoridad mula sa `OnPlayerJoined` upang matanggap agad ng mga manlalarong sumali kalaunan ang kasalukuyang state. Kapag may umalis, ipinapasa siya ng `OnPlayerLeft` sa `IsAuthority(player)` bilang manlalarong hindi dapat isama sa pagsusuri (maaari pa siyang nasa listahan habang tumatakbo ang event). Kung ang may awtoridad ang umalis, agad pumapalit ang manlalarong may kasunod na pinakamababang network ID at muling ibino-broadcast ang board. Gumagamit ng `SendType.Reliable` sa halip na `SendType.Unreliable` para sa mga galaw, dahil kapag nawala ang mensahe, masasayang ang turn at maaaring mainis ang manlalaro.

Huwag ayusin ayon sa timestamp ang mga galaw na magkakasabay. Sundin ang lokal na pagkakasunod ng pagproseso sa client na may awtoridad at suriin ang mga galaw na nahuli batay sa kasalukuyang board sa oras ng pagtanggap. Iba-iba sa bawat client ang pagkakasunod ng mga manlalarong ibinabalik ng `Player.GetAllPlayers()`, kaya huwag gamitin ang posisyon sa listahan sa pagtatalaga ng mga papel sa laro. Inaayos ng `BindPlayers()` ang listahan ayon sa network ID at tumatakbo itong muli sa `OnPlayerJoined` at `OnPlayerLeft`.

Hindi ipinapakita ng Unity ang mga private field na may `[WasmSerialized]`, kaya laging walang laman ang board sa pagsisimula ng bawat pag-load. Upang makapagtakda ng posisyon sa board para sa pagsubok sa Inspector, ideklara ito bilang `[SerializeField] private byte[] board = new byte[9];`.

## Pagsubok sa script [#test-it]

Kailangan ng laro ng dalawang manlalaro, kaya i-upload ang world at sumali sa parehong instance mula sa dalawang client (ibang manlalaro o pangalawang account). Sa sariling client lamang nilo-load ng Build & Test ang world.

1. Ipinapakita ng status ang "X's turn". Pumindot ng cell mula sa client na X at lalabas ang X sa parehong client.
2. Gawin ang susunod na galaw mula sa kabilang client na O. Walang epekto ang pagpindot kung hindi pa turn ng manlalaro o may marka na ang cell.
3. Kumpletuhin ang isang linya upang makita ang mensahe kung sino ang nanalo, saka pindutin ang Reset.
4. Pasalihin ang isa pang client habang naglalaro. Ipapakita ng board nito ang kasalukuyang state sa sandaling handa na ang kopya nito ng world.

## Validator ng Script [#validator]

I-paste ang `TurnBasedGame.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Idinedeklara nito ang mga event sa laro na `OnPlayerJoined` at `OnPlayerLeft`.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Ideya |
| --- | --- |
| Higit sa 2 manlalaro | Pila sa lobby gamit ang `Queue<Player>` upang makapalit ang mga manonood bilang X o O kapag may nabakanteng puwesto. |
| Muling paglalaro | Kapag may nanalo, magpakita ng button na "Maglaro ulit?" na nagpapadala ng `MSG_RESET`. |
| View para sa mga manonood | Read-only ang board para sa mga hindi kasali sa paglalaro. Nagbabalik ng 0 ang `MyMarker` at walang epekto ang pagpindot nila. |
| Pagpapalit kapag may nadiskonekta | Kung umalis si X habang naglalaro, ibigay ang puwesto niya sa susunod na manlalaro sa pila at i-broadcast ang board. |
| Timer sa bawat galaw | Ipatupad sa may awtoridad ang limitasyong 30 segundo bawat turn. Matatalo ang manlalarong may turn kung hindi siya nakagalaw sa takdang oras. |

## Buong source code [#full-source]

Maaari rin itong i-download bilang [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

## Mga kaugnay na pahina [#related]

Ipinaliliwanag sa [Networking](../../networking.md) ang paraan ng pagtatalaga ng awtoridad batay sa pinakamababang network ID. Nakalista naman sa seksiyon ng [mga event ng manlalaro](../../events.md#player-events) ang `OnPlayerJoined` at `OnPlayerLeft`. Para sa mas simpleng halimbawa ng networking na iisang value lamang ang sini-sync, tingnan ang [Halimbawa 06: Counter na naka-sync sa network](../06-networked-counter.md).
