---
title: Jeu de rôle en réseau
description: Un jeu de rôle multijoueur pour les mondes. Le joueur au plus petit identifiant réseau gère le groupe, dont les membres gagnent de l’XP, montent de niveau et consultent les caractéristiques des autres grâce à un instantané de l’état partagé.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Cette version multijoueur du [jeu de rôle](rpg.md) réunit jusqu’à 64 joueurs dans un groupe au sein d’un même monde. Le joueur qui fait autorité détient l’état de référence (`List<PartyMember>`) et traite toutes les actions. Les autres joueurs lui envoient des demandes `MSG_ATTACK`, `MSG_REST` ou `MSG_JOIN_REQUEST`. Il les valide, les applique puis diffuse un instantané complet. Chaque client désigne le joueur au plus petit identifiant réseau parmi ceux que renvoie `Player.GetAllPlayers()`. L’état reste en mémoire tant qu’un joueur qui possède le dernier instantané est encore dans l’instance. Il disparaît une fois que tout le monde est parti. Pour le conserver plus longtemps, ajoutez un stockage persistant avec `FileStorage`. Le script utilise `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` et `Networking`.

## Configuration de la scène

Ajoutez deux libellés TMP. `partyLabel` affiche les caractéristiques de chaque membre et `statusLabel` indique le résultat des actions. Ajoutez les boutons Attack et Rest et reliez-les aux méthodes `OnAttackClicked` et `OnRestClicked`, marquées `[ExternallyVisible]`. Placez un composant `NetworkedRpg` à la racine du monde.

## Attribution de l’autorité

Le propriétaire de l’instance serait le candidat naturel pour faire autorité. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` est une implémentation provisoire qui ne renvoie aucun joueur réel. Une comparaison comme `GetInstanceOwner() == LocalPlayer.PlayerObject` est donc toujours fausse, quel que soit le client. Le script désigne lui-même le joueur qui fait autorité. `GetAuthority()` renvoie le joueur au plus petit identifiant réseau parmi ceux que fournit `Player.GetAllPlayers()`. Le serveur attribue les identifiants et tous les clients voient les mêmes valeurs, donc tous choisissent le même joueur. Évitez de vous fier à l’ordre de `GetAllPlayers()`, car il varie d’un client à l’autre.

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## Protocole des messages

| Marqueur | Nom | Expéditeur → Destinataire | Bloc de données |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | Tout joueur → Joueur qui fait autorité | (aucun) |
| 2 | `MSG_STATE` | Joueur qui fait autorité → Tous les joueurs | Nombre de membres (`int`) + 18 octets par membre |
| 3 | `MSG_ATTACK` | Tout joueur → Joueur qui fait autorité | (aucun) |
| 4 | `MSG_REST` | Tout joueur → Joueur qui fait autorité | (aucun) |

Les données de chaque membre occupent 18 octets, selon le format suivant.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Un instantané pour quatre joueurs occupe 77 octets (1 octet pour le marqueur, 4 pour le nombre de membres et 4 × 18 pour leurs données). Le `BufferWriter` est créé avec la capacité exacte (`5 + party.Count * 18`) et peut s’agrandir au besoin.

## Choix de conception

Stockez l’état du groupe dans une structure compacte (`PartyMember`) qui contient uniquement les champs à répliquer. Laissez les références Unity comme `Player` ou `Transform` hors de l’état répliqué. Transmettez `netId` et retrouvez le joueur côté client avec `Player.GetAllPlayers()` au besoin. Pour identifier un joueur, utilisez `GetNetworkId()` pour la session ou `GetUserId()` pour un identifiant persistant (qui exige `AccessUserIdentity`). Évitez `GetUsername()`, car les noms d’utilisateur peuvent changer.

Le groupe continue d’exister lors d’un transfert d’autorité. Quand un joueur quitte l’instance, `OnPlayerLeft` appelle `IsAuthority(player)` en lui passant le joueur à ignorer, car celui-ci peut encore figurer dans la liste pendant le traitement de l’événement. Si le joueur qui faisait autorité est parti, celui qui a désormais le plus petit identifiant réseau passe la vérification. Il possède déjà le dernier instantané reçu. Il s’ajoute au groupe s’il n’y figure pas, retire le membre parti et rediffuse l’état. Un instantané peut en écraser un autre. Si le `MSG_JOIN_REQUEST` d’un nouvel arrivant croise un `MSG_STATE` en cours d’acheminement, le nouveau joueur reçoit deux états coup sur coup et conserve le second.

Acceptez uniquement les `MSG_STATE` du joueur qui fait actuellement autorité. Vérifiez `sender == GetAuthority()` avant toute modification et contrôlez les limites du tableau à la réception. Un expéditeur malveillant pourrait annoncer `count = 2147483647`. Fixez donc une limite raisonnable avant toute allocation (64 ici).

Diffusez l’état uniquement quand il change, par exemple quand une attaque touche, quand un joueur arrive ou part, ou lors d’un transfert d’autorité. À cette échelle, un instantané complet reste assez petit et plus simple à gérer que des mises à jour différentielles pour chaque caractéristique. Un protocole différentiel devient intéressant à partir de plusieurs centaines de membres ou pour des données de position détaillées.

Avant d’enregistrer `party` dans `FileStorage`, décidez comment transférer l’état si le joueur qui fait autorité quitte l’instance. Ajoutez le stockage persistant seulement si les règles de votre jeu l’exigent, et prévoyez d’abord ce transfert.

## Validateur

Collez `NetworkedRpg.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Le script définit les événements de jeu `OnPlayerJoined` et `OnPlayerLeft`.

`PartyMember` est une structure `[Serializable]` composée de types primitifs. Vous pouvez donc marquer `List<PartyMember>` avec `[WasmSerialized]`. Comme tout type sérialisable personnalisé, la structure est déclarée `partial` pour que le générateur de code source du CCK puisse la compléter.

## Pistes d’extension

| Extension | Idée |
| --- | --- |
| Groupe persistant d’une session à l’autre | À chaque diffusion, le joueur qui fait autorité écrit `party` dans `FileStorage`. Celui qui prend le relais récupère l’état via `Load()`. Décidez si l’état est propre au monde ou à certains utilisateurs. |
| PNJ ennemis | Simulez-les sur le client du joueur qui fait autorité. Les PNJ font partie de `party` et se distinguent par le bit de signe de leur `netId` négatif. Les actions des clients ne peuvent pas les cibler. |
| Inventaire et butin | Conservez les objets dans un tableau séparé pour chaque membre, car un champ de type tableau empêcherait `PartyMember` de rester une structure simple. Envoyez une mise à jour différentielle quand un butin est attribué. |
| Messagerie de groupe | Ajoutez un marqueur `MSG_CHAT` suivi d’une chaîne écrite avec `BufferWriter.Write(string)`. Le joueur qui fait autorité rediffuse le message et peut ainsi filtrer le spam. |

## Code source complet

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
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

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Voir aussi

La page [Réseau](../../networking.md) présente SendType, l’adressage et la MTU. La section [Événements réseau](../../events.md#networking-events) répertorie `OnPlayerJoined` et `OnPlayerLeft`, qui servent au transfert d’autorité. Pour une machine à états plus simple avec un seul joueur qui fait autorité, consultez [Jeu au tour par tour](turn-based.md).
