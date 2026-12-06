---
title: Jeu au tour par tour
description: Un morpion à deux joueurs conçu pour les mondes, dans lequel le joueur dont l’identifiant réseau est le plus petit fait autorité, valide chaque coup et diffuse l’état de la grille.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

Dans ce morpion sur une grille de 3×3 cases, les rôles de X et O reviennent, dans cet ordre, aux deux joueurs dont les identifiants réseau sont les plus petits. X fait donc autorité et valide chaque coup tant qu’il reste dans l’instance. Lorsqu’un autre joueur clique sur une case, son client envoie un `MSG_MOVE` au joueur qui fait autorité. Si le coup est valide, ce dernier l’applique et diffuse le nouvel état à tous les joueurs. Ce petit exemple couvre le fonctionnement complet d’un jeu au tour par tour avec une seule autorité. Les appels utilisés par le script sont aussi disponibles pour les props, mais la grille commune a sa place dans le monde.

## Configuration de la scène [#scene-setup]

Dans le monde, créez un Canvas comportant une grille de 3×3 boutons. Configurez l’événement `onClick` de chaque bouton pour qu’il appelle `OnCellClicked(int)` sur le composant `TurnBasedGame` avec un entier statique comme argument, de `0` pour la case supérieure gauche à `8` pour la case inférieure droite. À la compilation, le CCK redirige cet appel vers `TriggerScriptEventInt`.

Pour chaque case, créez un GameObject enfant doté d’un composant `TextMeshProUGUI`, puis renseignez le tableau `cellLabels[]` dans l’ordre des indices 0 à 8. Prévoyez aussi un libellé `statusLabel` (TMP) qui indique à qui est le tour et qui a gagné, ainsi qu’un bouton Reset relié à `OnResetClicked`. Chacune des deux méthodes appelées par les boutons est `public` et porte l’attribut `[ExternallyVisible]`.

## Protocole des messages [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Tous les messages sont envoyés avec `SendType.Reliable`. Les autres joueurs adressent leurs coups et leurs demandes de réinitialisation au seul joueur qui fait autorité (`new short[] { owner.GetNetworkId() }`, où `owner` est le joueur renvoyé par `GetAuthority()`), tandis que celui-ci diffuse les instantanés de l’état à tous les joueurs (`playerIds: null`). À l’envoi, le script prépare chaque message avec un `BufferWriter`, puis le lit à la réception avec un `BufferReader`.

## Traitement des coups par l’autorité [#the-authority-loop]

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

Seul le joueur qui fait autorité peut modifier sa grille locale en cliquant sur une case. Chez les autres joueurs, la grille est mise à jour à la réception d’un `MSG_STATE` envoyé par ce joueur, ce qui garantit la cohérence de la partie même si l’affichage d’un de ces clients a une image de retard.

## Choix de conception [#design-notes]

L’état partagé ne peut être modifié que par le joueur qui fait autorité. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` est une implémentation provisoire qui ne renvoie aucun joueur réel et ne permet donc pas de désigner ce joueur. Chaque client appelle `GetAuthority()`, qui retient le plus petit identifiant réseau parmi les joueurs fournis par `Player.GetAllPlayers()`. Puisque le serveur attribue les identifiants et que tous les clients disposent des mêmes valeurs, chacun désigne le même joueur. Le script n’appelle les méthodes qui modifient la grille (`ApplyMove`, `ResetLocal`) que si `IsAuthority()` confirme que le client fait autorité, ou depuis le gestionnaire d’un message reçu par ce client. Le gestionnaire `OnCellClicked` ne modifie directement `board[]` que si le clic vient du joueur qui fait autorité. Réservez-lui cet accès direct.

Vérifiez l’identité de l’expéditeur pour chaque message entrant. Pour empêcher un autre client de falsifier un `MSG_STATE` et d’écraser l’état de la grille, rejetez tout message de ce type qui ne provient pas du joueur désigné par `GetAuthority()`. Pour un `MSG_MOVE`, déterminez le symbole (X ou O) d’après l’identité de l’expéditeur fournie par Player, sans tenir compte d’un symbole que le client pourrait déclarer.

Le joueur qui fait autorité envoie un `MSG_STATE` à chaque coup valide plutôt qu’à chaque image, ce qui représente quelques messages par minute lorsque deux joueurs cliquent à un rythme habituel. Il diffuse aussi l’état depuis `OnPlayerJoined` pour que les nouveaux arrivants le reçoivent immédiatement. Lorsqu’un joueur quitte l’instance, `OnPlayerLeft` le passe en argument à `IsAuthority(player)` pour l’exclure de la vérification, puisqu’il peut encore figurer dans la liste pendant le traitement de l’événement. Si le joueur qui faisait autorité est parti, celui dont l’identifiant réseau est désormais le plus petit prend le relais et rediffuse aussitôt l’état de la grille. Les coups passent par `SendType.Reliable` plutôt que par `SendType.Unreliable`, car la perte d’un message prive le joueur de son tour, ce qui peut le frustrer.

Si plusieurs coups sont envoyés en même temps, traitez-les dans l’ordre où le client qui fait autorité les reçoit, sans utiliser leurs horodatages. Validez chaque coup arrivé en retard d’après l’état de la grille à sa réception. Comme `Player.GetAllPlayers()` renvoie les joueurs dans un ordre qui varie d’un client à l’autre, écartez leur position dans cette liste pour l’attribution des rôles. La méthode `BindPlayers()` trie les joueurs par identifiant réseau et s’exécute à nouveau lors de `OnPlayerJoined` et de `OnPlayerLeft`.

Grâce à l’attribut `[WasmSerialized]` du tableau qui contient la grille, le script retrouve en jeu l’état de test renseigné dans la fenêtre Inspector.

## Validateur [#validator]

Collez `TurnBasedGame.cs` dans le [validateur](../../validator.mdx) en sélectionnant le contexte **World**. Ce script définit deux événements de jeu, `OnPlayerJoined` et `OnPlayerLeft`.

## Pistes d’extension [#extending-it]

| Extension | Idée |
| --- | --- |
| Plus de deux joueurs | Utilisez une file d’attente `Queue<Player>` pour faire passer les spectateurs au rôle de X ou O quand une place se libère. |
| Revanche | Après une victoire, affichez un bouton « Rejouer ? » qui envoie `MSG_RESET`. |
| Vue spectateur | Les spectateurs voient la grille en lecture seule. `MyMarker` renvoie 0 et leurs clics restent sans effet. |
| Gestion des déconnexions | Si X quitte l’instance en cours de partie, faites jouer la prochaine personne dans la file d’attente et diffusez le nouvel état. |
| Temps de jeu limité par tour | Le joueur qui fait autorité impose une limite de 30 secondes par tour. Le joueur dont c’est le tour perd par forfait s’il ne joue pas dans le temps imparti. |

## Code source complet [#full-source]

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

## Ressources connexes [#related]

La page [Réseau](../../networking.md) décrit comment confier l’autorité au joueur dont l’identifiant réseau est le plus petit, tandis que la section [Événements réseau](../../events.md#networking-events) répertorie `OnPlayerJoined` et `OnPlayerLeft`. Pour un exemple de synchronisation plus simple, limité à une seule valeur, consultez le [compteur synchronisé sur le réseau (exemple 06)](../06-networked-counter.md).
