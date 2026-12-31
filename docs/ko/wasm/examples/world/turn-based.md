---
title: 턴제 게임
description: 네트워크 ID가 가장 낮은 플레이어 한 명이 모든 수를 검증하고 게임판을 브로드캐스트하는 월드용 2인 틱택토입니다.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

네트워크 ID에 따라 참가자가 정해지는 3×3 틱택토 게임판입니다. ID가 가장 낮은 두 플레이어가 각각 X와 O를 맡습니다. 모든 수를 검증할 권한은 네트워크 ID가 가장 낮은 한 명에게 있으므로 X가 인스턴스에 있는 동안에는 X가 검증을 담당합니다. 칸을 누르면 클라이언트가 처리 권한을 가진 플레이어에게 `MSG_MOVE`를 보냅니다. 이 플레이어는 규칙에 맞는 수를 게임판에 반영하고 새 상태를 모두에게 브로드캐스트합니다. 한 명에게 처리 권한을 맡기는 턴제 게임을 작지만 완전한 형태로 구현한 예제입니다. 월드용으로 작성되었으며, 프롭에서도 사용할 수 있는 API만 호출하지만 공유 게임판은 월드에 배치하는 데 적합합니다.

## 씬 설정 [#scene-setup]

월드에 Canvas를 만들고 버튼을 3×3 격자로 배치합니다. 각 버튼의 On Click ()에서 `TurnBasedGame` 컴포넌트의 `OnCellClicked(int)`를 호출하도록 연결합니다. 호출 항목에 왼쪽 위 칸의 `0`부터 오른쪽 아래 칸의 `8`까지 정적 정수 인수를 직접 입력합니다.

각 칸에 `TextMeshProUGUI` 자식 오브젝트를 추가하고, 월드의 게임 오브젝트에 `TurnBasedGame` 컴포넌트를 붙인 뒤 `Cell Labels` 배열에 0번부터 8번까지 순서대로 연결합니다. 차례와 승자를 표시할 `statusLabel`(TMP)을 추가하고 Reset 버튼을 `OnResetClicked`에 연결합니다. 버튼에서 호출하는 두 메서드는 모두 `public`이며 `[ExternallyVisible]`이 지정되어 있습니다.

## 메시지 프로토콜 [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

모든 메시지는 `SendType.Reliable`로 전송합니다. 다른 플레이어가 보낸 수와 초기화 요청은 처리 권한을 가진 플레이어에게만 전달합니다(`new short[] { owner.GetNetworkId() }`, 여기서 `owner`는 `GetAuthority()`의 반환값입니다). 처리 권한을 가진 플레이어가 보내는 스냅샷은 모두에게 전달합니다(`playerIds: null`). 각 메시지는 `BufferWriter`로 작성하고 `BufferReader`로 읽습니다.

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

일반 플레이어가 칸을 눌러도 로컬 게임판에 직접 수를 반영하지 않습니다. 게임판은 처리 권한을 가진 플레이어가 변경하거나 해당 플레이어가 보낸 `MSG_STATE`를 수신했을 때만 바뀝니다. 따라서 다른 플레이어의 화면이 한 프레임 늦더라도 게임 상태가 일관되게 유지됩니다.

## 설계 고려 사항 [#design-notes]

공유 상태를 변경할 수 있는 사람은 처리 권한을 가진 플레이어 한 명뿐입니다. 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 자리표시자로, 실제 플레이어를 반환하지 않으므로 이 역할에 사용할 수 없습니다. 모든 클라이언트에서 `GetAuthority()`를 실행해 `Player.GetAllPlayers()`로 얻은 플레이어 중 네트워크 ID가 가장 낮은 사람을 선택합니다. 네트워크 ID는 서버에서 할당하며 모든 클라이언트에서 동일하므로 같은 플레이어가 선택됩니다. 게임판을 변경하는 모든 경로(`ApplyMove`, `ResetLocal`)는 `IsAuthority()` 검사를 통과한 분기나 처리 권한을 가진 플레이어가 받은 메시지의 핸들러 안에서만 호출됩니다. `OnCellClicked`는 처리 권한을 가진 플레이어가 칸을 눌렀을 때만 `board[]`를 직접 변경합니다. 해당 플레이어가 직접 수를 둘 수 있도록 마련한 경로이므로 다른 플레이어는 이 경로로 수를 반영할 수 없게 해야 합니다.

수신하는 모든 메시지의 송신자를 확인합니다. 다른 클라이언트가 `MSG_STATE`를 위조해 게임판을 덮어쓸 수 없도록 송신자가 `GetAuthority()`의 반환값과 다르면 해당 메시지를 거부합니다. `MSG_MOVE`의 기호(X 또는 O)는 항상 송신자의 Player 식별 정보로 결정하며, 클라이언트가 제시한 값은 사용하지 않습니다.

`MSG_STATE`는 규칙에 맞는 수를 둘 때마다 한 번씩 전송합니다. 프레임마다 전송할 필요가 없으므로 두 명이 일반적인 속도로 칸을 누르면 분당 메시지 몇 건 정도면 충분합니다. 처리 권한을 가진 플레이어는 `OnPlayerJoined`에서도 상태를 브로드캐스트하므로 나중에 들어온 플레이어는 현재 상태를 바로 받습니다. 플레이어가 나갈 때는 이벤트가 실행되는 동안에도 해당 플레이어가 목록에 남아 있을 수 있으므로 `OnPlayerLeft`에서 나가는 플레이어를 `IsAuthority(player)`에 넘겨 검사 대상에서 제외합니다. 처리 권한을 가진 플레이어가 나갔다면 그다음으로 네트워크 ID가 낮은 플레이어가 권한을 이어받아 게임판을 즉시 다시 브로드캐스트합니다. 수를 전송할 때는 `SendType.Reliable`을 사용합니다. `SendType.Unreliable`로 보냈다가 수가 유실되면 플레이어가 차례를 잃어 불편을 겪기 때문입니다.

동시에 들어온 수의 순서를 타임스탬프로 정하지 않습니다. 처리 권한을 가진 플레이어의 클라이언트에서 처리한 순서를 따르며, 늦게 도착한 수는 수신 시점의 게임판을 기준으로 검증합니다. `Player.GetAllPlayers()`가 반환하는 플레이어 순서는 클라이언트마다 다르므로 목록에서의 위치로 역할을 정하면 안 됩니다. `BindPlayers()`는 네트워크 ID 순으로 정렬하며 `OnPlayerJoined`와 `OnPlayerLeft`에서 다시 실행됩니다.

Unity는 `[WasmSerialized]`가 지정된 비공개 필드를 표시하지 않으므로 월드를 로드할 때마다 빈 게임판으로 시작합니다. Inspector에서 테스트용 게임판 상태를 설정하려면 `[SerializeField] private byte[] board = new byte[9];`로 선언합니다.

## 동작 테스트 [#test-it]

게임에 두 명이 필요하므로 월드를 업로드한 뒤 두 클라이언트에서 같은 인스턴스에 들어갑니다(다른 플레이어 또는 두 번째 계정). Build & Test는 로컬 클라이언트에서만 월드를 로드합니다.

1. 상태에 "X's turn"이 표시됩니다. X를 맡은 클라이언트에서 칸을 누르면 두 클라이언트에 모두 X가 표시됩니다.
2. O를 맡은 다른 클라이언트에서 다음 수를 둡니다. 자기 차례가 아닐 때나 이미 기호가 있는 칸을 누르면 아무 동작도 하지 않습니다.
3. 같은 기호 세 개를 한 줄로 완성해 승자 메시지를 확인한 뒤 Reset을 누릅니다.
4. 게임 도중 다른 클라이언트를 참가시킵니다. 해당 클라이언트의 월드가 준비되는 즉시 게임판에 현재 상태가 표시됩니다.

## 검증기 [#validator]

`TurnBasedGame.cs`의 내용을 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. 이 스크립트에서는 게임 이벤트 `OnPlayerJoined`와 `OnPlayerLeft`를 정의합니다.

## 추가 실습 [#extending-it]

| 추가 기능 | 구현 아이디어 |
| --- | --- |
| 3인 이상 참여 | 로비에 `Queue<Player>` 대기열을 만들어 X나 O 자리가 빌 때마다 관전자가 차례로 참가하도록 합니다. |
| 재대결 | 승자가 나오면 `MSG_RESET`을 보내는 다시 하기 버튼을 표시합니다. |
| 관전 화면 | 참가자가 아닌 플레이어는 게임판을 읽기 전용으로 볼 수 있습니다. `MyMarker`가 0을 반환하며 칸을 눌러도 아무 동작도 하지 않습니다. |
| 접속 종료 처리 | 게임 도중 X가 나가면 대기열의 다음 플레이어에게 자리를 넘기고 상태를 브로드캐스트합니다. |
| 차례당 제한 시간 | 처리 권한을 가진 플레이어가 각 차례에 30초 제한을 적용하고 현재 차례인 플레이어가 시간 내에 수를 두지 않으면 패배로 처리합니다. |

## 전체 소스 [#full-source]

[/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs)에서 다운로드할 수도 있습니다.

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

[네트워킹](../../networking.md)에서는 네트워크 ID가 가장 낮은 플레이어에게 처리 권한을 맡기는 방식을 설명하고, [플레이어 이벤트](../../events.md#player-events)에는 `OnPlayerJoined`와 `OnPlayerLeft`가 정리되어 있습니다. 값 하나만 동기화하는 간단한 네트워킹 예제는 [예제 06. 네트워크 카운터](../06-networked-counter.md)에서 볼 수 있습니다.
