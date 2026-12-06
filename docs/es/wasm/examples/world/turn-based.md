---
title: Juego por turnos
description: Tres en raya para dos jugadores en un mundo, donde el jugador con el ID de red más bajo tiene la autoridad para validar cada jugada y difundir el estado del tablero.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Este tres en raya usa un tablero de 3 × 3 y asigna las marcas X y O a los dos jugadores con los ID de red más bajos. La autoridad corresponde al jugador con el ID más bajo, es decir, a X mientras siga en la instancia. Cuando alguien pulsa una casilla, su cliente envía un `MSG_MOVE` al jugador con autoridad, que comprueba si la jugada es válida antes de aplicarla y difundir el nuevo estado a todos.

El ejemplo reúne en un script breve todo lo necesario para un juego por turnos con un solo jugador con autoridad. Aunque las llamadas del script también están disponibles para los props, el tablero que comparten los jugadores forma parte del mundo.

## Configuración de la escena [#scene-setup]

El tablero se monta en un Canvas del mundo con una cuadrícula de 3 × 3 botones. El evento `onClick` de cada botón llama a `OnCellClicked(int)` en el componente `TurnBasedGame` con un argumento entero fijo, que va de `0` para la casilla superior izquierda a `8` para la inferior derecha. Durante la compilación, el CCK reconecta cada evento a `TriggerScriptEventInt`.

Cada casilla lleva un `TextMeshProUGUI` en un objeto hijo, y sus referencias se asignan en el arreglo `cellLabels[]` en orden, del 0 al 8. La etiqueta `statusLabel` (TMP) indica de quién es el turno y quién gana, y el botón «Reiniciar» se conecta a `OnResetClicked`. Los dos métodos que reciben las pulsaciones son `public` y llevan el atributo `[ExternallyVisible]`.

## Protocolo de mensajes [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Todos los mensajes se envían con `SendType.Reliable`. Las jugadas y las solicitudes de reinicio de los demás jugadores se dirigen únicamente al jugador con autoridad (`new short[] { owner.GetNetworkId() }`, donde `owner` es el resultado de `GetAuthority()`), mientras que las instantáneas que este difunde llegan a todos (`playerIds: null`). Cada mensaje se prepara con un `BufferWriter` y se lee con un `BufferReader`.

## Bucle de autoridad [#the-authority-loop]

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

En los clientes sin autoridad, pulsar una casilla no modifica la copia local del tablero. Los cambios solo los aplica el jugador con autoridad, y los demás los reciben mediante un `MSG_STATE` que este envía. Así la partida se mantiene coherente aunque el tablero que ve otro jugador lleve un fotograma de retraso.

## Notas de diseño [#design-notes]

El jugador con autoridad es el único que puede modificar el estado compartido. Como en la versión actual del juego `Networking.GetInstanceOwner()` tiene una implementación provisional y no devuelve ningún jugador real, no sirve para determinar quién tiene la autoridad. Cada cliente ejecuta `GetAuthority()` para elegir al jugador con el ID de red más bajo de la lista que devuelve `Player.GetAllPlayers()`. Los ID de red que asigna el servidor coinciden en todos los clientes, por lo que todos eligen al mismo jugador.

Las llamadas que modifican el tablero (`ApplyMove`, `ResetLocal`) se hacen únicamente en una rama que exige que `IsAuthority()` sea verdadero o en el manejador de un mensaje que haya recibido el jugador con autoridad. `OnCellClicked` modifica directamente `board[]` solo cuando el jugador con autoridad pulsa una casilla.

Al recibir un mensaje, se comprueba siempre quién lo envió. Para evitar que otro cliente falsifique un `MSG_STATE` y sobrescriba el tablero, se descarta el mensaje si el remitente no es el jugador que devuelve `GetAuthority()`. En `MSG_MOVE`, la marca (X u O) se determina a partir del objeto Player que identifica al remitente, sin tener en cuenta la marca que declare el cliente.

El script envía un `MSG_STATE` por jugada válida en lugar de hacerlo en cada fotograma, de modo que dos jugadores a un ritmo normal solo generan unos pocos mensajes por minuto. El jugador con autoridad también difunde el tablero desde `OnPlayerJoined` para que quienes entren más tarde reciban de inmediato el estado actual.

Cuando alguien sale de la instancia, `OnPlayerLeft` llama a `IsAuthority(player)` con el jugador saliente para excluirlo de la elección, ya que aún puede figurar en la lista mientras se ejecuta el evento. Si ese jugador tenía la autoridad, quien tiene el siguiente ID de red más bajo la asume y vuelve a difundir el tablero de inmediato. Las jugadas se envían mediante `SendType.Reliable` en lugar de `SendType.Unreliable`, porque perder un mensaje de jugada deja al jugador sin su turno, lo que puede resultar frustrante.

Para las jugadas simultáneas cuenta el orden en que las recibe el cliente con autoridad. Las marcas de tiempo no intervienen, y una jugada que llega tarde se valida con el estado que tiene el tablero al recibirla. Como `Player.GetAllPlayers()` devuelve los jugadores en un orden distinto en cada cliente, la posición en esa lista no sirve para asignar X y O. `BindPlayers()` ordena los jugadores por ID de red y vuelve a ejecutarse en `OnPlayerJoined` y `OnPlayerLeft`.

El atributo `[WasmSerialized]` del arreglo del tablero permite configurar un estado de prueba en el Inspector y conservarlo al ejecutar el juego.

## Validador de scripts [#validator]

Para validar el script, se pega el contenido de `TurnBasedGame.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. El código define los eventos del juego `OnPlayerJoined` y `OnPlayerLeft`.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Idea |
| --- | --- |
| Más de dos jugadores | Una cola de espera con `Queue<Player>` permite que los espectadores jueguen como X u O a medida que se liberen plazas. |
| Revancha | Tras una victoria, aparece un botón con el texto «¿Jugar otra vez?» que envía `MSG_RESET` al pulsarlo. |
| Vista de espectador | El tablero es de solo lectura para quienes no participan. En esos clientes, `MyMarker` devuelve 0 y las pulsaciones en las casillas no tienen efecto. |
| Gestión de desconexiones | Si X sale a mitad de la partida, la plaza se asigna al siguiente jugador de la cola y se difunde el tablero. |
| Límite de tiempo por turno | El jugador con autoridad fija un límite de 30 segundos por turno. Quien no haga su jugada a tiempo pierde la partida. |

## Código fuente completo [#full-source]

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

## Páginas relacionadas [#related]

La página de [Red](../../networking.md) explica cómo se asigna la autoridad al jugador con el ID de red más bajo, y la sección de [eventos de red](../../events.md#networking-events) recoge `OnPlayerJoined` y `OnPlayerLeft`. El [ejemplo 06, contador sincronizado en red](../06-networked-counter.md) es un caso más sencillo en el que se sincroniza un solo valor.
