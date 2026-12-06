---
title: Jogo por turnos
description: Jogo da velha para dois jogadores em um mundo. Quem tem o menor ID de rede assume a autoridade para validar cada jogada e enviar o estado do tabuleiro a todos.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Neste exemplo de jogo da velha, os dois jogadores com os menores IDs de rede assumem os papéis de X e O em um tabuleiro de 3×3. Quem tem o menor ID de rede assume a autoridade e valida cada jogada. Essa função cabe a X enquanto estiver na instância. Quando outro jogador clica em uma casa, o cliente envia `MSG_MOVE` à autoridade, que aplica a jogada se for válida e envia o novo estado a todos. O exemplo é compacto e implementa uma partida completa por turnos com uma única autoridade. Embora todas as chamadas do script também estejam disponíveis em props, o tabuleiro compartilhado fica no mundo.

## Configuração da cena [#scene-setup]

Crie um Canvas no mundo com uma grade de 3×3 botões e configure o `onClick` de cada botão para chamar `OnCellClicked(int)` no componente `TurnBasedGame`. Passe um inteiro fixo como argumento, de `0` na casa superior esquerda a `8` na inferior direita. Durante a build, a chamada é redirecionada para `TriggerScriptEventInt`.

Adicione um `TextMeshProUGUI` em um GameObject filho de cada casa e preencha o array `cellLabels[]` na ordem de 0 a 8. Adicione `statusLabel` (TMP) para indicar de quem é a vez e quem venceu a partida, além de um botão Reset que chame `OnResetClicked`. Os dois métodos chamados pelos botões são `public` e têm o atributo `[ExternallyVisible]`.

## Protocolo de mensagens [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Todas as mensagens usam `SendType.Reliable`. Os demais jogadores enviam jogadas e pedidos para reiniciar a partida apenas à autoridade (`new short[] { owner.GetNetworkId() }`, em que `owner` é o resultado de `GetAuthority()`), enquanto a autoridade envia cópias do estado a todos (`playerIds: null`). O script grava cada mensagem com um `BufferWriter` e a lê com um `BufferReader`.

## Processamento das jogadas pela autoridade [#the-authority-loop]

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

Quando um jogador sem autoridade clica em uma casa, o clique não altera a cópia local do tabuleiro. Só a autoridade pode alterar o tabuleiro diretamente, e os demais clientes o atualizam quando recebem um `MSG_STATE` dela. A partida se mantém consistente mesmo que outro jogador veja o tabuleiro com um quadro de atraso.

## Decisões de implementação [#design-notes]

Apenas a autoridade pode alterar o estado compartilhado. Como `Networking.GetInstanceOwner()` é uma implementação vazia que não retorna um jogador real na build atual, cada cliente executa `GetAuthority()`, que escolhe o jogador com o menor ID de rede na lista de `Player.GetAllPlayers()`. O servidor atribui os IDs de rede e todos os clientes veem os mesmos valores, por isso chegam à mesma escolha. O script só chama as rotinas que alteram o tabuleiro (`ApplyMove`, `ResetLocal`) em um ramo que verifica `IsAuthority()` ou no manipulador de uma mensagem recebida pela autoridade. Reserve aos cliques da própria autoridade o caminho em que `OnCellClicked` altera `board[]` diretamente.

Verifique o remetente de cada mensagem recebida. Para impedir que outro cliente falsifique um `MSG_STATE` e sobrescreva o tabuleiro, descarte a mensagem se ela vier de alguém que `GetAuthority()` não reconheça como autoridade. Em `MSG_MOVE`, determine a marca (X ou O) pelo objeto Player que identifica o remetente e ignore qualquer marca declarada pelo cliente.

Durante a partida, o script envia `MSG_STATE` uma vez por jogada válida, sem repetir o envio a cada quadro. No ritmo habitual de uma partida com dois jogadores, isso representa poucas mensagens por minuto. A autoridade também envia o estado a todos em `OnPlayerJoined` para que quem entrar depois receba imediatamente a versão atual do tabuleiro. Quando um jogador sai, `OnPlayerLeft` passa esse jogador a `IsAuthority(player)` para excluí-lo da verificação, pois ele ainda pode constar na lista durante o processamento do evento. Se quem saiu detinha a autoridade, o jogador com o menor ID de rede entre os que ficaram assume e reenvia o tabuleiro a todos imediatamente. Use `SendType.Reliable` para as jogadas, pois, com `SendType.Unreliable`, a perda de uma mensagem pode fazer o jogador perder a vez, o que gera frustração.

Processe jogadas simultâneas na ordem em que chegam à autoridade, sem ordená-las pelo horário. Se uma jogada chegar atrasada, a autoridade a valida assim que a recebe, com base no estado atual do tabuleiro. Como `Player.GetAllPlayers()` retorna os jogadores em uma ordem diferente em cada cliente, não atribua X e O pela posição nessa lista. `BindPlayers()` ordena os jogadores pelo ID de rede, e o script volta a chamar o método em `OnPlayerJoined` e `OnPlayerLeft`.

Com `[WasmSerialized]` no array do tabuleiro, o script pode usar em tempo de execução o estado de teste preenchido no Inspector.

## Validador [#validator]

Cole `TurnBasedGame.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. O script define os eventos do jogo `OnPlayerJoined` e `OnPlayerLeft`.

## Extensões do exemplo [#extending-it]

| Extensão | Ideia |
| --- | --- |
| Mais de dois jogadores | Use `Queue<Player>` para organizar uma fila na sala de espera. Quando vagar o lugar de X ou O, passe o próximo espectador para essa posição. |
| Revanche | Depois de uma vitória, mostre um botão «Jogar de novo?» que envie `MSG_RESET`. |
| Visão de espectador | Quem está fora da partida vê o tabuleiro em modo de somente leitura. `MyMarker` retorna 0 e os cliques dessas pessoas não têm efeito. |
| Tratamento de desconexões | Se X sair no meio da partida, coloque o próximo jogador da fila no lugar e envie a atualização a todos. |
| Tempo para jogar | A autoridade aplica um limite de 30 segundos por turno. O jogador da vez perde a partida se não jogar a tempo. |

## Código-fonte completo [#full-source]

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

## Tópicos relacionados [#related]

A página [Rede](../../networking.md) explica como atribuir a autoridade ao jogador com o menor ID de rede, e a seção [Eventos de rede](../../events.md#networking-events) lista `OnPlayerJoined` e `OnPlayerLeft`. Para um exemplo em rede mais simples, com um único valor compartilhado, consulte [Exemplo 06: Contador em rede](../06-networked-counter.md).
