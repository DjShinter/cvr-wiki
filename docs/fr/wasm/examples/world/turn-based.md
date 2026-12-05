---
title: Jeu au tour par tour
description: Un jeu de morpion à deux joueurs pour les mondes. Le joueur au plus petit identifiant réseau fait autorité, valide chaque coup et diffuse l’état de la grille.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Dans ce morpion sur une grille de 3×3 cases, les deux joueurs aux plus petits identifiants réseau jouent respectivement X et O. Le joueur au plus petit identifiant valide tous les coups. C’est donc X tant qu’il reste dans l’instance. Quand un joueur clique sur une case, son client envoie un `MSG_MOVE` au joueur qui fait autorité. Ce dernier applique le coup s’il est valide et diffuse le nouvel état à tous les joueurs. Cet exemple simple couvre l’ensemble d’un jeu au tour par tour avec une seule autorité. Le script se limite aux appels également disponibles pour les props, mais la grille de jeu partagée a sa place dans le monde.

## Configuration de la scène

Créez un Canvas dans le monde avec une grille de 3×3 boutons. L’événement `onClick` de chaque bouton appelle `OnCellClicked(int)` sur le composant `TurnBasedGame` avec un argument entier statique, de `0` pour la case en haut à gauche à `8` pour celle en bas à droite. À la compilation, le CCK redirige l’appel vers `TriggerScriptEventInt`.

Ajoutez un enfant `TextMeshProUGUI` à chaque case et remplissez le tableau `cellLabels[]` dans l’ordre des indices 0 à 8. Ajoutez un libellé `statusLabel` (TMP) pour indiquer à qui est le tour et qui a gagné, ainsi qu’un bouton Reset relié à `OnResetClicked`. Les deux méthodes appelées par les boutons sont `public` et portent l’attribut `[ExternallyVisible]`.

## Protocole des messages

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Tous les messages utilisent `SendType.Reliable`. Les autres joueurs envoient leurs coups et leurs demandes de réinitialisation au seul joueur qui fait autorité (`new short[] { owner.GetNetworkId() }`, où `owner` est le résultat de `GetAuthority()`). Les instantanés de l’état qu’il diffuse sont destinés à tous (`playerIds: null`). Chaque message est écrit avec un `BufferWriter` et lu avec un `BufferReader`.

## Traitement des coups par l’autorité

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

Quand un joueur clique, son client ne modifie la grille locale que s’il fait lui-même autorité. Les autres clients appliquent les changements à réception d’un `MSG_STATE` envoyé par ce joueur. La partie reste ainsi cohérente même si l’affichage d’un autre joueur a une image de retard.

## Choix de conception

Seul le joueur qui fait autorité modifie l’état partagé. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` est une implémentation provisoire qui ne renvoie aucun joueur réel. Chaque client appelle donc `GetAuthority()`, qui choisit le joueur au plus petit identifiant réseau parmi ceux que renvoie `Player.GetAllPlayers()`. Les identifiants viennent du serveur et sont identiques sur tous les clients, qui désignent ainsi le même joueur. Le script appelle les méthodes qui modifient la grille (`ApplyMove`, `ResetLocal`) uniquement après une vérification par `IsAuthority()` ou depuis un gestionnaire de messages reçus par le joueur qui fait autorité. `OnCellClicked` modifie directement `board[]` uniquement si le clic vient de ce joueur. Réservez ce chemin à ses propres clics.

Vérifiez l’expéditeur de chaque message entrant. Pour empêcher un autre client d’envoyer un faux `MSG_STATE` et de réécrire la grille, rejetez tout message de ce type dont l’expéditeur diffère de `GetAuthority()`. Pour `MSG_MOVE`, déterminez le symbole (X ou O) à partir de l’identité de l’expéditeur fournie par Player. Le client ne choisit pas son propre symbole.

Le joueur qui fait autorité envoie un `MSG_STATE` par coup valide, ce qui représente quelques messages par minute pour deux joueurs qui jouent à un rythme normal. Il diffuse aussi l’état depuis `OnPlayerJoined` pour que les nouveaux arrivants le reçoivent aussitôt. Quand un joueur part, `OnPlayerLeft` le passe à `IsAuthority(player)` pour l’exclure de la vérification, car il peut encore figurer dans la liste pendant le traitement de l’événement. Si le joueur qui faisait autorité est parti, celui qui a désormais le plus petit identifiant réseau prend le relais et rediffuse aussitôt la grille. Les coups utilisent `SendType.Reliable`, car avec `SendType.Unreliable`, un message perdu coûte un tour au joueur qui a joué.

Si plusieurs coups partent en même temps, traitez-les dans leur ordre d’arrivée sur le client qui fait autorité. Les horodatages ne servent pas à les départager. Validez chaque coup reçu en retard d’après l’état de la grille au moment où il arrive. `Player.GetAllPlayers()` renvoie les joueurs dans un ordre différent sur chaque client. Pour attribuer les rôles, `BindPlayers()` les trie par identifiant réseau. Cette méthode s’exécute de nouveau lors de `OnPlayerJoined` et de `OnPlayerLeft`.

L’attribut `[WasmSerialized]` sur le tableau de la grille permet de retrouver en jeu l’état de test renseigné dans l’Inspector.

## Validateur

Collez `TurnBasedGame.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Le script définit les événements de jeu `OnPlayerJoined` et `OnPlayerLeft`.

## Pistes d’extension

| Extension | Idée |
| --- | --- |
| Plus de deux joueurs | Utilisez une file d’attente `Queue<Player>` pour faire passer les spectateurs au rôle de X ou O quand une place se libère. |
| Revanche | Après une victoire, affichez un bouton « Rejouer ? » qui envoie `MSG_RESET`. |
| Vue spectateur | Les spectateurs voient la grille en lecture seule. `MyMarker` renvoie 0 et leurs clics restent sans effet. |
| Gestion des déconnexions | Si X quitte l’instance en cours de partie, faites jouer la prochaine personne dans la file d’attente et diffusez le nouvel état. |
| Temps de jeu limité par tour | Le joueur qui fait autorité impose une limite de 30 secondes par tour. Le joueur dont c’est le tour perd par forfait s’il ne joue pas dans le temps imparti. |

## Code source complet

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

## Voir aussi

La page [Réseau](../../networking.md) explique comment désigner le joueur qui fait autorité d’après son identifiant réseau. La section [Événements réseau](../../events.md#networking-events) répertorie `OnPlayerJoined` et `OnPlayerLeft`. Pour un exemple réseau plus simple qui ne partage qu’une valeur, consultez [Exemple 06. Compteur synchronisé sur le réseau](../06-networked-counter.md).
