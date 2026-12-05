---
title: Jogo por turnos
description: Um jogo da velha para dois jogadores em um mundo. O jogador com o menor ID de rede tem a autoridade, valida cada jogada e envia o tabuleiro a todos.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Este exemplo monta um tabuleiro de jogo da velha de 3×3 em que os dois jogadores com os menores IDs de rede ficam com X e O. O jogador com o menor ID de rede tem a autoridade (ou seja, X enquanto estiver na instância) e valida cada jogada. Ao clicar em uma casa, o cliente envia `MSG_MOVE` à autoridade, que aplica a jogada se ela for válida e envia o novo estado a todos. O exemplo é pequeno, mas já implementa uma partida completa por turnos com uma única autoridade. O script usa apenas chamadas disponíveis também em props, mas o tabuleiro compartilhado fica no mundo.

## Configuração da cena

Crie um Canvas no mundo com uma grade de botões de 3×3. Configure o `onClick` de cada botão para chamar `OnCellClicked(int)` no componente `TurnBasedGame`, com um argumento int fixo de `0` para a casa superior esquerda até `8` para a inferior direita. Durante a build, a chamada é redirecionada para `TriggerScriptEventInt`.

Coloque um `TextMeshProUGUI` como filho de cada casa e preencha o array `cellLabels[]` na ordem de 0 a 8. Adicione um `statusLabel` (TMP) para mostrar de quem é a vez e quem venceu, e um botão Reset que chame `OnResetClicked`. Os dois métodos que os botões chamam são `public` e têm o atributo `[ExternallyVisible]`.

## Protocolo de mensagens

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Todas as mensagens usam `SendType.Reliable`. As jogadas e os pedidos para reiniciar a partida que vêm de outros jogadores vão só para a autoridade (`new short[] { owner.GetNetworkId() }`, em que `owner` é o resultado de `GetAuthority()`). As cópias do estado enviadas pela autoridade vão para todos (`playerIds: null`). O script monta cada mensagem com um `BufferWriter` e a lê com um `BufferReader`.

## Como a autoridade processa as jogadas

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

O clique dos jogadores sem autoridade não altera a cópia local do tabuleiro. O tabuleiro só muda quando a autoridade aplica uma jogada ou quando o cliente recebe um `MSG_STATE` dela. Assim, a partida continua consistente mesmo se a versão do tabuleiro que outro jogador vê estiver um quadro atrasada.

## Decisões de implementação

Só a autoridade pode escrever no estado compartilhado. Na build atual do jogo, `Networking.GetInstanceOwner()` é uma implementação vazia que não retorna um jogador real. Por isso, cada cliente executa `GetAuthority()`, que escolhe em `Player.GetAllPlayers()` o jogador com o menor ID de rede. Como o servidor fornece os mesmos IDs de rede para todos os clientes, todos escolhem o mesmo jogador. As rotinas que alteram o tabuleiro (`ApplyMove`, `ResetLocal`) só são chamadas em um ramo que verifica `IsAuthority()` ou na rotina que trata uma mensagem recebida pela autoridade. `OnCellClicked` só altera `board[]` diretamente quando quem clica é a autoridade. Mantenha esse caminho reservado aos cliques da própria autoridade.

Confira o remetente de cada mensagem recebida. Para impedir que outro cliente falsifique um `MSG_STATE` e reescreva o tabuleiro, descarte a mensagem se o remetente for diferente do jogador retornado por `GetAuthority()`. Em `MSG_MOVE`, determine a marca (X ou O) pela identidade Player do remetente e ignore qualquer marca declarada pelo cliente.

O script envia `MSG_STATE` uma vez por jogada válida, o que dá poucas mensagens por minuto no ritmo normal de uma partida com dois jogadores. Em `OnPlayerJoined`, a autoridade também envia o estado a todos para que quem acabou de entrar receba o tabuleiro atual na hora. Quando alguém sai, `OnPlayerLeft` passa esse jogador a `IsAuthority(player)` para ignorá-lo, pois ele ainda pode estar na lista enquanto o evento é processado. Se quem saiu tinha a autoridade, o jogador com o próximo menor ID de rede assume e reenvia o tabuleiro a todos na hora. As jogadas usam `SendType.Reliable` em vez de `SendType.Unreliable`, pois uma mensagem perdida custa o turno ao jogador.

Processe jogadas simultâneas na ordem em que chegam à autoridade, sem tentar ordená-las pelo horário. Quando uma jogada chega atrasada, a autoridade verifica se ela ainda é válida no tabuleiro atual. `Player.GetAllPlayers()` retorna os jogadores em uma ordem diferente em cada cliente. Para atribuir X e O, `BindPlayers()` ordena a lista pelo ID de rede e é chamado novamente em `OnPlayerJoined` e `OnPlayerLeft`.

O atributo `[WasmSerialized]` no array do tabuleiro permite usar em tempo de execução o estado de teste que você preenche no Inspector.

## Validador

Cole `TurnBasedGame.cs` no [validador](../../validator.mdx) com o contexto **World**. O script define os eventos de jogo `OnPlayerJoined` e `OnPlayerLeft`.

## Como ampliar o exemplo

| Extensão | Ideia |
| --- | --- |
| Mais de dois jogadores | Use `Queue<Player>` para organizar uma fila na sala de espera. Quando vagar o lugar de X ou O, passe o próximo espectador para essa posição. |
| Revanche | Depois de uma vitória, mostre um botão «Jogar de novo?» que envie `MSG_RESET`. |
| Visão de espectador | Quem está fora da partida vê o tabuleiro em modo de somente leitura. `MyMarker` retorna 0 e os cliques dessas pessoas não têm efeito. |
| Tratamento de desconexões | Se X sair no meio da partida, coloque o próximo jogador da fila no lugar e envie a atualização a todos. |
| Tempo para jogar | A autoridade aplica um limite de 30 segundos por turno. O jogador da vez perde a partida se não jogar a tempo. |

## Código-fonte completo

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

## Veja também

[Rede](../../networking.md) explica como escolher a autoridade pelo menor ID de rede. A seção de [eventos de rede](../../events.md#networking-events) lista `OnPlayerJoined` e `OnPlayerLeft`. Para um exemplo em rede mais simples, com um único valor compartilhado, consulte [Exemplo 06: Contador em rede](../06-networked-counter.md).
