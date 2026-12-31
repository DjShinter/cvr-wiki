---
title: Juego por turnos
description: Tres en raya para dos jugadores en mundos, donde el jugador con el ID de red más bajo tiene la autoridad para validar cada jugada y difundir el tablero.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Este tres en raya se juega en un tablero de 3 × 3 casillas y asigna las marcas X y O a los dos jugadores con los ID de red más bajos. Todas las jugadas las valida el jugador con autoridad, que es el que tiene el ID de red más bajo (X, mientras siga en la instancia). Cuando un cliente pulsa una casilla, envía un `MSG_MOVE` al jugador con autoridad, que aplica la jugada si es válida y difunde el nuevo estado a todos. Es un ejemplo breve y completo de juego por turnos con un único jugador con autoridad. Está pensado para mundos. Aunque las llamadas del script también están disponibles en los props, un tablero de juego compartido tiene su lugar en el mundo.

## Configuración de la escena [#scene-setup]

El tablero se monta en un Canvas del mundo con una cuadrícula de 3 × 3 botones. En On Click () de cada botón se configura una llamada a `OnCellClicked(int)` del componente `TurnBasedGame` con un argumento int fijo que se introduce en la entrada, desde `0` para la casilla superior izquierda hasta `8` para la inferior derecha.

Cada casilla lleva un `TextMeshProUGUI` en un objeto hijo. Se añade el componente `TurnBasedGame` a un GameObject del mundo y se rellenan las entradas de su arreglo `Cell Labels` en orden, del 0 al 8. También se añade un `statusLabel` (TMP) para los mensajes de turno y de victoria, y un botón Reset conectado a `OnResetClicked`. Los dos métodos que reciben las pulsaciones son `public` y llevan el atributo `[ExternallyVisible]`.

## Protocolo de mensajes [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Todos los mensajes se envían con `SendType.Reliable`. Las jugadas y las solicitudes de reinicio de los demás jugadores se envían únicamente al jugador con autoridad (`new short[] { owner.GetNetworkId() }`, donde `owner` es el resultado de `GetAuthority()`). Las instantáneas del estado que envía el jugador con autoridad llegan a todos (`playerIds: null`). Cada mensaje se prepara con un `BufferWriter` y se lee con un `BufferReader`.

## Ciclo de validación de jugadas [#the-authority-loop]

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

Las pulsaciones de los jugadores sin autoridad nunca modifican directamente su tablero local. El tablero solo cambia por acción del jugador con autoridad o al recibir un `MSG_STATE` de este. Así se mantiene la coherencia de la partida aunque el tablero que ve otro jugador lleve un fotograma de retraso.

## Consideraciones de diseño [#design-notes]

El jugador con autoridad es el único que modifica el estado compartido. `Networking.GetInstanceOwner()` no puede determinar quién cumple esa función porque, en la versión actual del juego, es una implementación provisional que no devuelve ningún jugador real. Por eso cada cliente ejecuta `GetAuthority()`, que elige al jugador con el ID de red más bajo entre los que devuelve `Player.GetAllPlayers()`. Los ID de red proceden del servidor y coinciden en todos los clientes, de modo que todos eligen al mismo jugador. Las llamadas que modifican el tablero (`ApplyMove`, `ResetLocal`) solo se hacen en una rama condicionada por `IsAuthority()` o dentro del manejador de un mensaje recibido por el jugador con autoridad. `OnCellClicked` solo modifica `board[]` directamente si quien pulsa la casilla tiene la autoridad. Esa vía está reservada a las pulsaciones del jugador con autoridad y se debe mantener inaccesible para los demás.

Hay que comprobar el remitente de cada mensaje recibido. Para impedir que otro cliente falsifique un `MSG_STATE` y sobrescriba el tablero, se descarta cualquier mensaje de este tipo cuyo remitente no sea el jugador que devuelve `GetAuthority()`. Para `MSG_MOVE`, la marca (X u O) se obtiene de la identidad del remitente como Player, sin confiar en lo que declare el cliente.

Se envía un `MSG_STATE` por cada jugada válida en vez de enviarlo en cada fotograma. Con dos jugadores a un ritmo normal, esto supone unos pocos mensajes por minuto. El jugador con autoridad también difunde el estado desde `OnPlayerJoined` para que quienes entren más tarde lo reciban de inmediato. Cuando un jugador sale, `OnPlayerLeft` lo pasa a `IsAuthority(player)` como jugador que debe excluirse (puede seguir figurando en la lista mientras se ejecuta el evento). Si quien sale tenía la autoridad, el jugador con el siguiente ID de red más bajo la asume y vuelve a difundir el tablero de inmediato. Las jugadas se envían con `SendType.Reliable` en vez de `SendType.Unreliable`, ya que perder un mensaje de jugada supone perder un turno y causa frustración al jugador.

Las marcas de tiempo no deben usarse para ordenar las jugadas simultáneas. Cuenta el orden local del jugador con autoridad, y las jugadas que llegan tarde se validan con el tablero que hay en el momento de recibirlas. `Player.GetAllPlayers()` devuelve los jugadores en un orden distinto en cada cliente, por lo que nunca se debe usar su posición en la lista para asignar las marcas. `BindPlayers()` los ordena por ID de red y vuelve a ejecutarse en `OnPlayerJoined` y `OnPlayerLeft`.

Unity no muestra los campos privados con `[WasmSerialized]`, por lo que el tablero empieza vacío cada vez que se carga. Para configurar una posición de prueba en el Inspector, se declara el campo como `[SerializeField] private byte[] board = new byte[9];`.

## Pruebas [#test-it]

La partida requiere dos jugadores, así que hay que subir el mundo y entrar en la misma instancia desde dos clientes (con otro jugador o una segunda cuenta). Build & Test solo carga el mundo en el cliente local.

1. La etiqueta de estado muestra "X's turn". El cliente que juega con X pulsa una casilla y aparece una X en ambos clientes.
2. El otro cliente, O, juega el siguiente turno. Las pulsaciones fuera de turno o sobre una casilla ocupada no tienen efecto.
3. Completar una línea para ver el mensaje de victoria y pulsar Reset.
4. Hacer que otro cliente entre a mitad de partida. Su tablero muestra el estado actual en cuanto termina de cargar su copia del mundo.

## Validador de scripts [#validator]

Para validar el script, se pega el contenido de `TurnBasedGame.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. Define los eventos del juego `OnPlayerJoined` y `OnPlayerLeft`.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Idea |
| --- | --- |
| Más de 2 jugadores | Una cola de espera con `Queue<Player>` permite que los espectadores se alternen como X u O a medida que se liberen plazas. |
| Revancha | Tras una victoria, se muestra un botón «¿Jugar otra vez?» que envía `MSG_RESET`. |
| Vista de espectador | El tablero es de solo lectura para quienes no participan. `MyMarker` devuelve 0 y las pulsaciones no tienen efecto. |
| Gestión de desconexiones | Si X sale a mitad de partida, se asigna su plaza al siguiente jugador de la cola y se difunde el tablero. |
| Límite de tiempo por turno | El jugador con autoridad impone un límite de 30 segundos por turno. El jugador al que le toca pierde si no hace su jugada a tiempo. |

## Código fuente completo [#full-source]

El script también está disponible para descargar como [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

La página de [Red](../../networking.md) explica el patrón de asignación de autoridad al jugador con el ID de red más bajo, y la sección de [eventos de jugadores](../../events.md#player-events) recoge `OnPlayerJoined` y `OnPlayerLeft`. El [ejemplo 06: contador sincronizado en red](../06-networked-counter.md) muestra un caso más sencillo en el que se sincroniza un solo valor.
