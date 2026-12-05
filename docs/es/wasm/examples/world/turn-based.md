---
title: Juego por turnos
description: Juego de tres en raya para dos jugadores en un mundo. El jugador con el ID de red más bajo tiene la autoridad, valida cada jugada y difunde el tablero.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Este tablero de tres en raya de 3×3 asigna X y O a los dos jugadores con los ID de red más bajos. Quien tiene el ID más bajo valida todas las jugadas, así que X conserva la autoridad mientras siga en la instancia. Cuando un jugador pulsa una casilla, su cliente envía un `MSG_MOVE` al jugador con autoridad. Si la jugada es válida, este la aplica y difunde el nuevo estado a todos. Es un ejemplo pequeño y completo de un juego por turnos con un solo jugador con autoridad. Todas las llamadas del script también están disponibles para los objetos generables, pero el tablero compartido forma parte del mundo.

## Configuración de la escena

Crea un Canvas en el mundo con una cuadrícula de 3×3 botones. El evento `onClick` de cada botón llama a `OnCellClicked(int)` en el componente `TurnBasedGame` con un argumento entero estático, desde `0` para la casilla superior izquierda hasta `8` para la inferior derecha. Durante la compilación, el CCK reconecta el evento a `TriggerScriptEventInt`.

Añade un `TextMeshProUGUI` como hijo de cada casilla y rellena el arreglo `cellLabels[]` en orden, del 0 al 8. Añade un `statusLabel` (TMP) para indicar de quién es el turno y quién gana, y conecta un botón Reset a `OnResetClicked`. Los dos métodos que reciben las pulsaciones son `public` y llevan el atributo `[ExternallyVisible]`.

## Protocolo de mensajes

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Todos los mensajes usan `SendType.Reliable`. Las jugadas y los reinicios que solicitan los demás jugadores se envían solo al jugador con autoridad (`new short[] { owner.GetNetworkId() }`, donde `owner` es el resultado de `GetAuthority()`). Ese jugador difunde las instantáneas a todos (`playerIds: null`). Cada mensaje se escribe con un `BufferWriter` y se lee con un `BufferReader`.

## Bucle de autoridad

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

Al pulsar una casilla, los demás jugadores no escriben en su copia local del tablero. El tablero solo cambia cuando interviene el jugador con autoridad o llega un `MSG_STATE` suyo. Así se mantiene la coherencia de la partida aunque la vista de otro jugador lleve un fotograma de retraso.

## Notas de diseño

Solo el jugador con autoridad puede modificar el estado compartido. En la versión actual del juego, `Networking.GetInstanceOwner()` es un método provisional que no devuelve un jugador real. Por eso cada cliente ejecuta `GetAuthority()`, que elige al jugador con el ID de red más bajo de `Player.GetAllPlayers()`. Como el servidor asigna los ID de red y todos los clientes ven los mismos, todos eligen al mismo jugador. Las llamadas que cambian el tablero (`ApplyMove`, `ResetLocal`) se hacen solo en una rama que comprueba `IsAuthority()` o en el manejador de un mensaje que recibió el jugador con autoridad. `OnCellClicked` solo modifica `board[]` directamente si quien pulsa tiene la autoridad. Reserva esa vía para las pulsaciones de ese jugador.

Comprueba el remitente de cada mensaje que recibas. Para impedir que otro cliente falsifique un `MSG_STATE` y sobrescriba el tablero, rechaza el mensaje si el remitente no coincide con `GetAuthority()`. En `MSG_MOVE`, determina la marca (X u O) a partir de la identidad Player del remitente e ignora cualquier marca que declare el cliente.

`MSG_STATE` se envía una vez por jugada válida, de modo que dos jugadores a un ritmo normal solo generan unos pocos mensajes por minuto. El jugador con autoridad también difunde el tablero desde `OnPlayerJoined` para que quienes entren más tarde vean enseguida el estado actual. Cuando un jugador sale, `OnPlayerLeft` lo pasa a `IsAuthority(player)` para excluirlo, ya que todavía puede aparecer en la lista mientras se ejecuta el evento. Si quien salió tenía la autoridad, el jugador con el siguiente ID de red más bajo asume el papel y vuelve a difundir el tablero de inmediato. Usa `SendType.Reliable` en lugar de `SendType.Unreliable` para las jugadas, porque si se pierde una, el jugador se queda sin su turno.

Evita ordenar por marca de tiempo las jugadas simultáneas. El orden que cuenta es el del cliente con autoridad, que valida cada jugada contra el tablero vigente cuando la recibe, aunque llegue tarde. `Player.GetAllPlayers()` devuelve los jugadores en un orden distinto en cada cliente, así que evita asignar papeles según la posición en la lista. `BindPlayers()` los ordena por ID de red y vuelve a ejecutarse en `OnPlayerJoined` y `OnPlayerLeft`.

Con `[WasmSerialized]` en el arreglo del tablero, puedes configurar un estado de prueba en el Inspector y usarlo durante la ejecución.

## Validador de scripts

Pega `TurnBasedGame.cs` en el [validador de scripts](../../validator.mdx) y selecciona el contexto **World**. El script define los eventos del juego `OnPlayerJoined` y `OnPlayerLeft`.

## Cómo ampliar el ejemplo

| Ampliación | Idea |
| --- | --- |
| Más de 2 jugadores | Usa `Queue<Player>` como cola de espera para que los espectadores pasen a jugar como X u O a medida que se liberen plazas. |
| Revancha | Cuando alguien gane, muestra un botón con el texto «¿Jugar otra vez?» que envíe `MSG_RESET`. |
| Vista de espectador | Quienes no participan ven el tablero en modo de solo lectura. Para ellos, `MyMarker` devuelve 0 y pulsar las casillas no hace nada. |
| Gestión de desconexiones | Si X se va a mitad de la partida, asigna su plaza al siguiente jugador de la cola y difunde el tablero. |
| Límite de tiempo por jugada | El jugador con autoridad aplica un límite de 30 segundos por turno. Quien tiene el turno pierde la partida si no juega a tiempo. |

## Código fuente completo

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

## Páginas relacionadas

En [Red](../../networking.md) se explica cómo asignar la autoridad según el ID de red más bajo. La sección de [eventos de red](../../events.md#networking-events) recoge `OnPlayerJoined` y `OnPlayerLeft`. Para ver un ejemplo más sencillo que sincroniza un solo valor, consulta [Ejemplo 06, contador sincronizado en red](../06-networked-counter.md).
