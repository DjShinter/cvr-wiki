---
title: Jogo por turnos
description: "Jogo da velha para dois jogadores em mundos: uma única autoridade, o jogador com o menor ID de rede, valida cada jogada e envia o tabuleiro a todos."
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Neste jogo da velha com um tabuleiro de 3×3, os IDs de rede determinam quem joga: os dois jogadores com os menores IDs de rede assumem os papéis de X e O. Uma única autoridade valida todas as jogadas. Essa função cabe ao jogador com o menor ID de rede, ou seja, X enquanto estiver na instância. Quando um jogador clica em uma casa, o cliente envia um `MSG_MOVE` à autoridade, que aplica a jogada se for válida e envia o novo estado a todos. O exemplo é pequeno, mas implementa um jogo completo por turnos com uma única autoridade. O script foi escrito para mundos e usa apenas chamadas que também estão disponíveis em props, mas um tabuleiro compartilhado deve ficar no mundo.

## Configuração da cena [#scene-setup]

Crie um Canvas no mundo com uma grade de 3×3 botões. Na lista On Click () de cada botão, configure uma chamada a `OnCellClicked(int)` no componente `TurnBasedGame`, com um argumento inteiro fixo preenchido na entrada, de `0` na casa superior esquerda a `8` na inferior direita.

Adicione um `TextMeshProUGUI` a um GameObject filho de cada casa, coloque o componente `TurnBasedGame` em um GameObject do mundo e preencha o array `Cell Labels` na ordem de 0 a 8. Adicione um `statusLabel` (TMP) para indicar de quem é a vez e quem venceu, além de um botão Reset ligado a `OnResetClicked`. Os dois métodos chamados pelos botões são `public` e têm o atributo `[ExternallyVisible]`.

## Protocolo de mensagens [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Todas as mensagens usam `SendType.Reliable`. As jogadas e os pedidos dos demais jogadores para reiniciar a partida são enviados apenas à autoridade (`new short[] { owner.GetNetworkId() }`, em que `owner` é o resultado de `GetAuthority()`), enquanto as cópias do estado enviadas pela autoridade chegam a todos (`playerIds: null`). O script monta cada mensagem com um `BufferWriter` e a lê com um `BufferReader`.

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

Os jogadores nunca alteram diretamente a cópia local do tabuleiro ao clicar. O tabuleiro só muda por ação da autoridade ou quando o cliente recebe um `MSG_STATE` da autoridade. Assim, a partida permanece consistente mesmo quando outro jogador vê o tabuleiro com um quadro de atraso.

## Decisões de implementação [#design-notes]

Somente a autoridade pode escrever no estado compartilhado. `Networking.GetInstanceOwner()` não pode cumprir essa função, pois na build atual do jogo é uma implementação provisória que não retorna um jogador real. Por isso, cada cliente executa `GetAuthority()`, que escolhe o jogador com o menor ID de rede entre os retornados por `Player.GetAllPlayers()`. Os IDs de rede vêm do servidor e são iguais em todos os clientes, então todos escolhem o mesmo jogador. Os métodos que alteram o tabuleiro (`ApplyMove`, `ResetLocal`) só são chamados em um ramo condicionado a `IsAuthority()` ou no manipulador de uma mensagem recebida pela autoridade. `OnCellClicked` só altera `board[]` diretamente quando o clique vem da autoridade. Reserve esse caminho aos cliques da própria autoridade.

Verifique o remetente de cada mensagem recebida. Para impedir que outro cliente falsifique um `MSG_STATE` e sobrescreva o tabuleiro, rejeite a mensagem se o remetente não for o jogador retornado por `GetAuthority()`. Em `MSG_MOVE`, determine a marca (X ou O) pela identidade do remetente representada por Player, sem aceitar uma marca informada pelo cliente.

O script envia `MSG_STATE` uma vez por jogada válida, em vez de enviar a cada quadro. No ritmo normal de uma partida entre dois jogadores, isso equivale a poucas mensagens por minuto. A autoridade também envia o estado a todos em `OnPlayerJoined`, para que quem entrar depois receba imediatamente o estado atual. Quando um jogador sai, `OnPlayerLeft` o passa para `IsAuthority(player)` como o jogador a ignorar, pois ele ainda pode constar na lista durante a execução do evento. Se a autoridade sair, o jogador com o menor ID de rede entre os restantes assume a função e envia o tabuleiro a todos imediatamente. As jogadas usam `SendType.Reliable` em vez de `SendType.Unreliable`, pois a perda de uma mensagem significa perder a vez, o que frustra o jogador.

Não tente ordenar jogadas simultâneas pelo horário. Vale a ordem local da autoridade, e as jogadas que chegam com atraso são validadas no momento do recebimento, com base no estado atual do tabuleiro. Como `Player.GetAllPlayers()` retorna os jogadores em uma ordem diferente em cada cliente, nunca atribua os papéis pela posição na lista. `BindPlayers()` ordena os jogadores pelo ID de rede e volta a ser executado em `OnPlayerJoined` e `OnPlayerLeft`.

O Unity não exibe campos privados com `[WasmSerialized]`, por isso o tabuleiro começa vazio a cada carregamento. Para montar uma posição de teste no Inspector, declare o campo como `[SerializeField] private byte[] board = new byte[9];`.

## Teste da partida [#test-it]

A partida exige dois jogadores. Envie o mundo e entre na mesma instância com dois clientes (outro jogador ou uma segunda conta), pois Build & Test carrega o mundo apenas no cliente local.

1. A mensagem de status indica "X's turn". Clique em uma casa no cliente que representa X e verifique se aparece um X nos dois clientes.
2. O outro cliente (O) joga no turno seguinte. Clicar fora da vez ou em uma casa ocupada não produz efeito.
3. Complete uma linha para ver a mensagem de vitória e pressione Reset.
4. Faça outro cliente entrar durante a partida. O tabuleiro deve exibir o estado atual assim que a cópia do mundo desse cliente estiver pronta.

## Validador [#validator]

Cole `TurnBasedGame.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. O script define os eventos do jogo `OnPlayerJoined` e `OnPlayerLeft`.

## Extensões do exemplo [#extending-it]

| Extensão | Ideia |
| --- | --- |
| Mais de dois jogadores | Organize uma fila na sala de espera com `Queue<Player>` e passe os espectadores para os papéis de X ou O conforme surjam vagas. |
| Revanche | Após uma vitória, mostre um botão "Jogar de novo?" que envie `MSG_RESET`. |
| Visão de espectador | Quem está fora da partida vê o tabuleiro em modo de somente leitura. `MyMarker` retorna 0 e os cliques não produzem efeito. |
| Tratamento de desconexões | Se X sair durante a partida, coloque o próximo jogador da fila no lugar e envie a atualização a todos. |
| Tempo para jogar | A autoridade impõe um temporizador de 30 segundos por turno, e o jogador da vez perde a partida se não jogar a tempo. |

## Código-fonte completo [#full-source]

Também é possível baixar o arquivo [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

A página [Rede](../../networking.md) explica o padrão de autoridade baseado no menor ID de rede, e a seção [eventos de jogador](../../events.md#player-events) apresenta `OnPlayerJoined` e `OnPlayerLeft`. Para um exemplo mais simples com um único valor em rede, consulte [Exemplo 06: Contador em rede](../06-networked-counter.md).
