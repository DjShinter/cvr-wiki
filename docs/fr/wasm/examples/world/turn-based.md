---
title: Jeu au tour par tour
description: "Morpion à deux joueurs pour les mondes : le joueur au plus petit identifiant réseau fait autorité, valide chaque coup et diffuse la grille."
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "3803cce71134"
---

Ce morpion se joue sur une grille de 3×3 cases. Les rôles de X et O sont attribués, dans cet ordre, aux deux joueurs dont les identifiants réseau sont les plus petits. La validation de chaque coup revient au joueur dont l’identifiant réseau est le plus petit, c’est-à-dire X tant qu’il reste dans l’instance. Lorsqu’un joueur clique sur une case, son client envoie un message `MSG_MOVE` au joueur qui fait autorité. Celui-ci joue le coup s’il respecte les règles et diffuse le nouvel état de la grille à tous les joueurs. Cet exemple simple couvre le fonctionnement complet d’un jeu au tour par tour avec une seule autorité. Il est conçu pour un monde. Tous les appels du script sont aussi disponibles pour les props, mais un plateau de jeu partagé a sa place dans le monde.

## Configuration de la scène [#scene-setup]

Créez un Canvas dans le monde et disposez-y neuf boutons en grille de 3×3. Dans la liste On Click () de chaque bouton, configurez un appel à `OnCellClicked(int)` sur le composant `TurnBasedGame` et saisissez un argument entier statique, de `0` pour la case en haut à gauche à `8` pour celle en bas à droite.

Ajoutez un enfant doté d’un composant `TextMeshProUGUI` à chaque case, placez le composant `TurnBasedGame` sur un GameObject du monde et renseignez son tableau `Cell Labels` dans l’ordre des indices 0 à 8. Ajoutez un libellé `statusLabel` (TMP) pour indiquer le tour en cours et le vainqueur, ainsi qu’un bouton Reset relié à `OnResetClicked`. Les deux méthodes appelées par les boutons sont `public` et portent l’attribut `[ExternallyVisible]`.

## Protocole des messages [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

Tous les messages utilisent `SendType.Reliable`. Les autres joueurs envoient leurs coups et leurs demandes de réinitialisation uniquement au joueur qui fait autorité (`new short[] { owner.GetNetworkId() }`, où `owner` est le résultat de `GetAuthority()`). Ce dernier diffuse les instantanés de l’état à tous les joueurs (`playerIds: null`). Chaque message est préparé avec un `BufferWriter` et lu avec un `BufferReader`.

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

Les autres joueurs ne peuvent pas modifier leur grille locale en cliquant sur une case. Seul le joueur qui fait autorité peut modifier directement la grille. Chez les autres joueurs, elle change à la réception d’un `MSG_STATE` envoyé par celui-ci. La partie reste ainsi cohérente même si l’affichage d’un autre joueur a une image de retard.

## Choix de conception [#design-notes]

Seul le joueur qui fait autorité peut modifier l’état partagé. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` est une implémentation provisoire qui ne renvoie aucun joueur réel et ne peut donc pas servir à désigner l’autorité. Chaque client exécute `GetAuthority()`, qui sélectionne le joueur ayant le plus petit identifiant réseau parmi ceux renvoyés par `Player.GetAllPlayers()`. Les identifiants réseau sont attribués par le serveur et ont la même valeur sur tous les clients. Chaque client désigne donc le même joueur. Les méthodes qui modifient la grille (`ApplyMove`, `ResetLocal`) sont uniquement appelées dans une branche où `IsAuthority()` est vrai ou lors du traitement d’un message reçu par le joueur qui fait autorité. Dans `OnCellClicked`, le tableau `board[]` n’est modifié directement que si ce joueur est à l’origine du clic. Réservez cet accès direct à ses propres clics.

Vérifiez l’expéditeur de chaque message entrant. Pour empêcher un autre client de falsifier un `MSG_STATE` et d’écraser l’état de la grille, rejetez tout message de ce type dont l’expéditeur ne correspond pas à `GetAuthority()`. Pour un `MSG_MOVE`, déterminez le symbole (X ou O) d’après l’identité de l’expéditeur fournie par son objet Player, sans utiliser une valeur déclarée par son client.

Un message `MSG_STATE` est envoyé à chaque coup valide plutôt qu’à chaque image. À un rythme de jeu habituel pour deux joueurs, cela représente quelques messages par minute. Le joueur qui fait autorité diffuse aussi l’état depuis `OnPlayerJoined` pour que les nouveaux arrivants le reçoivent immédiatement. Lorsqu’un joueur quitte l’instance, `OnPlayerLeft` le transmet à `IsAuthority(player)` pour l’exclure de la vérification, car il peut encore figurer dans la liste pendant le traitement de l’événement. Si le joueur qui faisait autorité est parti, celui dont l’identifiant réseau est désormais le plus petit prend le relais et rediffuse immédiatement la grille. Les coups sont envoyés avec `SendType.Reliable` plutôt qu’avec `SendType.Unreliable`, car un message perdu fait perdre son tour au joueur, ce qui peut être frustrant.

Évitez d’ordonner les coups simultanés d’après leurs horodatages. L’ordre local du joueur qui fait autorité prévaut. Les coups qui arrivent en retard sont validés d’après l’état de la grille au moment de leur réception. Comme `Player.GetAllPlayers()` renvoie les joueurs dans un ordre différent sur chaque client, n’utilisez jamais leur position dans cette liste pour attribuer les rôles. La méthode `BindPlayers()` les trie par identifiant réseau et s’exécute à nouveau lors de `OnPlayerJoined` et de `OnPlayerLeft`.

Unity n’affiche pas les champs privés marqués `[WasmSerialized]`. La grille est donc vide à chaque chargement. Pour définir une position de test dans la fenêtre Inspector, déclarez le tableau sous la forme `[SerializeField] private byte[] board = new byte[9];`.

## Tests en jeu [#test-it]

La partie nécessite deux joueurs. Envoyez le monde et rejoignez la même instance depuis deux clients (avec un autre joueur ou un second compte). Build & Test ne charge le monde que sur le client local.

1. Vérifiez que le libellé d’état affiche « X's turn ». Cliquez sur une case depuis le client qui joue X et vérifiez qu’un X apparaît sur les deux clients.
2. Jouez le tour suivant depuis l’autre client, qui joue O. Un clic hors tour ou sur une case occupée reste sans effet.
3. Complétez un alignement pour afficher le message de victoire, puis appuyez sur Reset.
4. Faites rejoindre l’instance à un autre client en cours de partie. Sa grille affiche l’état actuel dès que sa copie du monde est prête.

## Validateur [#validator]

Collez `TurnBasedGame.cs` dans le [validateur](../../validator.mdx) en sélectionnant le contexte **World**. Le script définit les événements de jeu `OnPlayerJoined` et `OnPlayerLeft`.

## Pistes d’extension [#extending-it]

| Extension | Idée |
| --- | --- |
| Plus de deux joueurs | Une file d’attente `Queue<Player>` dans le salon permet aux spectateurs de prendre le rôle de X ou O à mesure que des places se libèrent. |
| Revanche | Après une victoire, affichez un bouton « Rejouer ? » qui envoie `MSG_RESET`. |
| Vue spectateur | Les personnes qui ne participent pas voient la grille en lecture seule. `MyMarker` renvoie 0 et leurs clics restent sans effet. |
| Gestion des déconnexions | Si X quitte l’instance en cours de partie, attribuez son rôle au joueur suivant dans la file d’attente et diffusez le nouvel état. |
| Temps limité par tour | Le joueur qui fait autorité impose une limite de 30 secondes par tour. Le joueur dont c’est le tour perd par forfait s’il ne joue pas dans le délai imparti. |

## Code source complet [#full-source]

Le script est aussi disponible en téléchargement à l’adresse [/assets/examples/world/TurnBasedGame.cs](/assets/examples/world/TurnBasedGame.cs).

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

La page [Réseau](../../networking.md) décrit comment confier l’autorité au joueur dont l’identifiant réseau est le plus petit. La section [Événements des joueurs](../../events.md#player-events) répertorie `OnPlayerJoined` et `OnPlayerLeft`. Pour un exemple de synchronisation plus simple, limité à une seule valeur, consultez le [compteur synchronisé sur le réseau (exemple 06)](../06-networked-counter.md).
