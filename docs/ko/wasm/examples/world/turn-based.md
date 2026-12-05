---
title: 턴제 게임
description: 월드에서 두 명이 즐기는 틱택토입니다. 네트워크 ID가 가장 낮은 플레이어가 모든 수를 검증하고 게임판을 브로드캐스트합니다.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

3×3 게임판에서 두 명이 겨루는 틱택토 예제입니다. 네트워크 ID가 가장 낮은 두 플레이어가 각각 X와 O를 맡습니다. ID가 가장 낮은 플레이어 한 명이 모든 수를 검증하므로, X가 인스턴스에 있는 동안에는 X가 처리 권한을 가집니다. 클라이언트에서 칸을 누르면 처리 권한을 가진 플레이어에게 `MSG_MOVE`를 보냅니다. 그 플레이어는 규칙에 맞는 수를 반영하고 새 상태를 모두에게 브로드캐스트합니다. 한 플레이어에게 처리 권한을 맡기는 턴제 게임의 흐름을 이 작은 예제로 모두 확인할 수 있습니다. 스크립트는 프롭에서도 쓸 수 있는 호출만 사용하지만, 모두가 같은 게임판을 보도록 월드에 배치합니다.

## 씬 설정

월드 Canvas에 버튼을 3×3으로 배치하세요. 각 버튼의 `onClick`에서 `TurnBasedGame` 컴포넌트의 `OnCellClicked(int)`를 호출하도록 연결하세요. 고정 정수 인수는 왼쪽 위 칸의 `0`부터 오른쪽 아래 칸의 `8`까지 지정하세요. 빌드할 때 이 연결은 `TriggerScriptEventInt`로 바뀝니다.

각 칸에 `TextMeshProUGUI` 자식 오브젝트를 추가하고 `cellLabels[]` 배열을 0번부터 8번까지 순서대로 채우세요. 누구 차례인지, 누가 이겼는지 표시하는 `statusLabel`(TMP)을 추가하고 Reset 버튼을 `OnResetClicked`에 연결하세요. 버튼이 호출하는 두 메서드는 모두 `public`이며 `[ExternallyVisible]`이 붙어 있습니다.

## 메시지 프로토콜

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

모든 메시지는 `SendType.Reliable`을 사용합니다. 다른 플레이어가 보낸 수와 초기화 요청은 처리 권한을 가진 플레이어에게만 전달합니다(`new short[] { owner.GetNetworkId() }`, 여기서 `owner`는 `GetAuthority()`의 반환값입니다). 처리 권한을 가진 플레이어가 보낸 스냅샷은 모두에게 전달합니다(`playerIds: null`). 각 메시지는 `BufferWriter`로 쓰고 `BufferReader`로 읽습니다.

## 처리 권한을 가진 플레이어의 동작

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

다른 플레이어가 칸을 눌러도 그 클라이언트의 게임판은 바로 바뀌지 않습니다. 게임판은 처리 권한을 가진 플레이어가 직접 바꾸거나, 그 플레이어가 보낸 `MSG_STATE`를 수신했을 때만 바뀝니다. 다른 플레이어의 화면이 한 프레임 늦더라도 이 방식으로 게임 상태를 일관되게 유지할 수 있습니다.

## 설계 시 고려할 점

공유 상태에는 처리 권한을 가진 플레이어만 쓸 수 있습니다. 현재 게임 빌드에서 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않는 스텁이라 이 역할을 맡길 플레이어를 찾는 데 쓸 수 없습니다. 그래서 각 클라이언트는 `GetAuthority()`로 `Player.GetAllPlayers()`의 결과에서 네트워크 ID가 가장 낮은 플레이어를 고릅니다. 서버가 할당한 네트워크 ID는 모든 클라이언트에서 같으므로 같은 플레이어가 선택됩니다. 게임판을 바꾸는 `ApplyMove`와 `ResetLocal`은 `IsAuthority()` 검사에 성공한 분기나 처리 권한을 가진 플레이어가 받은 메시지의 핸들러 안에서만 호출합니다. `OnCellClicked`가 `board[]`를 직접 바꾸는 경로는 처리 권한을 가진 플레이어가 직접 칸을 눌렀을 때만 사용하세요.

메시지를 받을 때마다 송신자를 확인하세요. 다른 클라이언트가 위조한 `MSG_STATE`로 게임판을 덮어쓰지 못하도록 송신자가 `GetAuthority()`의 반환값과 다르면 이 메시지를 거부하세요. `MSG_MOVE`를 받으면 메시지에 적힌 값을 믿지 말고 송신자의 Player 식별 정보로 기호(X 또는 O)를 정하세요.

`MSG_STATE`는 매 프레임 보내지 않고 규칙에 맞는 수를 반영할 때마다 한 번씩 보냅니다. 두 명이 보통 속도로 플레이하면 분당 몇 건이면 충분합니다. 처리 권한을 가진 플레이어는 `OnPlayerJoined`에서도 브로드캐스트하므로 나중에 들어온 플레이어도 현재 상태를 바로 받습니다. 플레이어가 나가면 `OnPlayerLeft`가 해당 플레이어를 제외하도록 `IsAuthority(player)`에 넘깁니다. 이벤트가 처리되는 동안에는 나가는 플레이어가 목록에 남아 있을 수 있습니다. 처리 권한을 가진 플레이어가 나갔다면 그다음으로 네트워크 ID가 낮은 플레이어가 권한을 넘겨받아 즉시 게임판을 다시 브로드캐스트합니다. 수를 보낼 때는 `SendType.Reliable`을 사용합니다. `SendType.Unreliable`을 사용하면 전송 도중 수가 유실되어 플레이어가 자기 차례를 놓칠 수 있습니다.

동시에 들어온 수를 타임스탬프로 정렬하지 마세요. 처리 권한을 가진 플레이어의 클라이언트에서 처리한 순서를 기준으로 삼고, 늦게 도착한 수는 수신 시점의 게임판을 기준으로 검증합니다. `Player.GetAllPlayers()`는 클라이언트마다 플레이어를 다른 순서로 반환하므로 목록의 위치로 역할을 정하지 마세요. `BindPlayers()`는 네트워크 ID로 정렬하고 `OnPlayerJoined`와 `OnPlayerLeft`에서 다시 실행됩니다.

게임판 배열에 `[WasmSerialized]`를 붙이면 Inspector에서 채운 테스트 상태가 런타임에도 반영됩니다.

## 검증기

`TurnBasedGame.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트를 선택하세요. 스크립트는 `OnPlayerJoined`와 `OnPlayerLeft` 게임 이벤트를 정의합니다.

## 더 해보기

| 추가 기능 | 구현 아이디어 |
| --- | --- |
| 세 명 이상 참여 | 로비에 `Queue<Player>` 대기열을 두고 X 또는 O 자리가 비면 관전자를 순서대로 참가시키세요. |
| 재대결 | 승자가 나오면 `MSG_RESET`을 보내는 다시 하기 버튼을 표시하세요. |
| 관전 화면 | 참가하지 않은 플레이어에게 게임판을 읽기 전용으로 보여 주세요. 이때 `MyMarker`는 0을 반환하고 칸을 눌러도 아무 일도 일어나지 않습니다. |
| 접속 종료 처리 | 게임 도중 X가 나가면 대기열의 다음 플레이어를 참가시키고 상태를 브로드캐스트하세요. |
| 차례 제한 시간 | 처리 권한을 가진 플레이어가 차례마다 30초 타이머를 관리합니다. 차례인 플레이어가 시간 안에 수를 두지 않으면 패배로 처리하세요. |

## 전체 소스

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

## 관련 문서

네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 주는 방법은 [네트워킹](../../networking.md)에서 설명합니다. `OnPlayerJoined`와 `OnPlayerLeft`는 [네트워킹 이벤트](../../events.md#networking-events)에서 확인하세요. 값 하나만 동기화하는 더 간단한 예제는 [예제 06. 네트워크 카운터](../06-networked-counter.md)를 참고하세요.
