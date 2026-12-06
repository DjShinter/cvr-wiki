---
title: 턴제 게임
description: 네트워크 ID가 가장 낮은 플레이어 한 명이 모든 수를 검증하고 게임판을 브로드캐스트하는 월드용 2인 틱택토입니다.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

3×3 게임판에서 두 명이 겨루는 틱택토 예제로, 네트워크 ID가 낮은 순서대로 두 플레이어가 X와 O를 맡습니다. 가장 낮은 ID를 가진 플레이어 한 명이 모든 수를 검증하므로 X가 인스턴스에 남아 있는 동안에는 X에게 처리 권한이 있습니다. 칸을 누르면 클라이언트가 처리 권한을 가진 플레이어에게 `MSG_MOVE`를 보내고, 이 플레이어는 규칙에 맞는 수를 반영해 새 상태를 모두에게 브로드캐스트합니다. 규모는 작지만 한 명에게 처리 권한을 맡기는 턴제 게임의 전 과정을 보여 주는 예제입니다. 스크립트에서 쓰는 호출은 모두 프롭에서도 사용할 수 있지만, 게임판은 모두가 공유하므로 월드에 배치합니다.

## 씬 설정 [#scene-setup]

월드에 Canvas를 만들고 버튼을 3×3으로 배치합니다. 각 버튼의 `onClick`은 `TurnBasedGame` 컴포넌트의 `OnCellClicked(int)`를 호출하도록 연결하고, 고정 정수 인수는 왼쪽 위 칸에 `0`, 오른쪽 아래 칸에 `8`이 오도록 순서대로 지정합니다. 빌드 과정에서 호출이 `TriggerScriptEventInt`로 다시 연결됩니다.

각 칸에 `TextMeshProUGUI` 자식 오브젝트를 추가한 뒤 `cellLabels[]` 배열에 0번부터 8번까지 순서대로 연결합니다. 현재 차례와 승자를 표시할 `statusLabel`(TMP)을 추가하고, Reset 버튼을 만들어 `OnResetClicked`에 연결합니다. 버튼이 호출하는 두 메서드는 모두 `public`으로 선언되어 있으며 `[ExternallyVisible]`이 지정되어 있습니다.

## 메시지 프로토콜 [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

모든 메시지는 `SendType.Reliable`로 전송합니다. 다른 플레이어가 보낸 수와 초기화 요청은 처리 권한을 가진 플레이어에게만 전달합니다. 수신자는 `new short[] { owner.GetNetworkId() }`로 지정하며, 여기서 `owner`는 `GetAuthority()`의 반환값입니다. 그 플레이어가 보내는 스냅샷은 모두에게 전송합니다(`playerIds: null`). 메시지는 `BufferWriter`로 작성하고 `BufferReader`로 읽습니다.

## 수 검증과 게임판 갱신 [#the-authority-loop]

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

처리 권한이 없는 플레이어가 칸을 눌러도 해당 클라이언트의 게임판이 바로 바뀌지는 않습니다. 게임판을 변경할 수 있는 경우는 처리 권한을 가진 플레이어가 직접 변경하거나 그 플레이어가 보낸 `MSG_STATE`를 수신했을 때뿐이므로, 다른 플레이어의 화면이 한 프레임 늦어도 게임 상태를 일관되게 유지할 수 있습니다.

## 설계 고려 사항 [#design-notes]

공유 상태를 변경할 수 있는 플레이어는 처리 권한을 가진 한 명뿐입니다. 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않는 스텁이므로 이 역할을 맡을 플레이어를 찾는 데 사용할 수 없습니다. 각 클라이언트는 `GetAuthority()`를 실행해 `Player.GetAllPlayers()`의 결과에서 네트워크 ID가 가장 낮은 플레이어를 찾습니다. 서버가 각 플레이어에게 할당한 ID는 모든 클라이언트에서 같으므로 어디서든 같은 플레이어가 선택됩니다. 게임판을 바꾸는 `ApplyMove`와 `ResetLocal`은 `IsAuthority()` 검사를 통과한 분기나 처리 권한을 가진 플레이어가 받은 메시지의 핸들러에서만 호출합니다. `OnCellClicked`에서 `board[]`를 직접 바꾸는 경로는 처리 권한을 가진 플레이어가 직접 칸을 눌렀을 때만 실행되도록 제한합니다.

모든 수신 메시지의 송신자를 확인합니다. 다른 클라이언트가 `MSG_STATE`를 위조해 게임판을 덮어쓰지 못하도록, 송신자가 `GetAuthority()`의 반환값과 일치하는 경우에만 이 메시지를 반영합니다. `MSG_MOVE`의 기호(X 또는 O)는 클라이언트가 제시한 값이 아닌 송신자의 Player 식별 정보로 결정합니다.

`MSG_STATE`는 프레임마다 전송하지 않고 규칙에 맞는 수를 반영할 때 한 번씩만 보냅니다. 두 명이 보통 속도로 플레이하면 1분에 메시지 몇 건이 오가는 정도입니다. 나중에 들어온 플레이어도 현재 상태를 바로 받도록, 처리 권한을 가진 플레이어는 `OnPlayerJoined`에서도 상태를 브로드캐스트합니다. 이벤트 처리 중에는 나가는 플레이어가 목록에 남아 있을 수 있으므로 `OnPlayerLeft`는 그 플레이어를 `IsAuthority(player)`에 넘겨 검사에서 제외합니다. 처리 권한을 가진 플레이어가 나가면 그다음으로 네트워크 ID가 낮은 플레이어가 권한을 이어받아 즉시 게임판을 다시 브로드캐스트합니다. 수는 `SendType.Reliable`로 전송합니다. `SendType.Unreliable`을 사용해 전송 중 수가 유실되면 플레이어는 수를 두고도 차례를 잃기 때문입니다.

여러 수가 동시에 들어오면 타임스탬프로 정렬하지 않고 처리 권한을 가진 플레이어의 클라이언트에서 처리한 순서를 따릅니다. 늦게 도착한 수는 받은 시점의 게임판을 기준으로 검증합니다. `Player.GetAllPlayers()`에서 반환하는 플레이어 순서는 클라이언트마다 다르므로 목록에 나온 순서로 역할을 정하지 않습니다. `BindPlayers()`는 플레이어를 네트워크 ID 순으로 정렬하며, `OnPlayerJoined`와 `OnPlayerLeft`에서 다시 실행됩니다.

게임판 배열에 `[WasmSerialized]`를 지정하면 Inspector에서 설정한 테스트 상태를 런타임에도 적용할 수 있습니다.

## 검증기 [#validator]

`TurnBasedGame.cs`의 내용을 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. 스크립트에서 정의하는 게임 이벤트는 `OnPlayerJoined`와 `OnPlayerLeft`입니다.

## 추가 실습 [#extending-it]

| 추가 기능 | 구현 아이디어 |
| --- | --- |
| 3인 이상 참여 | 로비에 `Queue<Player>` 대기열을 두고 X나 O 자리가 빌 때마다 관전자가 순서대로 그 자리를 맡도록 합니다. |
| 재대결 | 승자가 나오면 `MSG_RESET`을 보내는 다시 하기 버튼을 표시합니다. |
| 관전 화면 | 참가하지 않은 플레이어에게는 읽기 전용으로 게임판을 표시합니다. 이때 `MyMarker`는 0을 반환하며, 칸을 눌러도 아무 동작도 하지 않습니다. |
| 접속 종료 처리 | 게임 도중 X가 나가면 대기열의 다음 플레이어에게 그 자리를 넘기고 상태를 브로드캐스트합니다. |
| 차례당 제한 시간 | 처리 권한을 가진 플레이어가 차례마다 30초 타이머를 적용합니다. 수를 둘 차례인 플레이어가 시간 안에 두지 않으면 패배로 처리합니다. |

## 전체 소스 [#full-source]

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

## 관련 문서 [#related]

[네트워킹](../../networking.md)에서는 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 맡기는 방식을 설명합니다. `OnPlayerJoined`와 `OnPlayerLeft`는 [네트워킹 이벤트](../../events.md#networking-events)에 정리되어 있습니다. [예제 06. 네트워크 카운터](../06-networked-counter.md)에서는 값 하나만 동기화하는 더 간단한 구현을 볼 수 있습니다.
