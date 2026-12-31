---
title: Jeu de rôle en réseau
description: "RPG multijoueur de monde : le joueur au plus petit identifiant réseau gère le groupe, dont les membres gagnent des XP, des niveaux et voient leurs stats."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

Cette version multijoueur du [jeu de rôle](rpg.md) permet de réunir jusqu’à 64 joueurs dans un groupe au sein d’un monde. Un seul joueur fait autorité. Il détient l’état de référence (`List<PartyMember>`) et traite chaque action. Les autres joueurs lui envoient des requêtes `MSG_ATTACK`, `MSG_REST` ou `MSG_JOIN_REQUEST`, qu’il valide et applique avant de diffuser un instantané complet de l’état. Le rôle revient au joueur dont l’identifiant réseau est le plus petit, que chaque client détermine à partir de `Player.GetAllPlayers()`. L’état est conservé uniquement en mémoire. Il subsiste donc tant qu’un joueur possédant le dernier instantané reste dans l’instance, puis disparaît lorsque tout le monde l’a quittée. Pour le conserver au-delà de cette durée, ajoutez un stockage persistant avec `FileStorage`. Le script utilise `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` et `Networking` et s’exécute dans un monde.

## Configuration de la scène [#scene-setup]

Ajoutez deux libellés TMP, `partyLabel` pour présenter les caractéristiques de chaque membre et `statusLabel` pour afficher le résultat des actions. Ajoutez deux boutons, Attack et Rest, et associez-les respectivement aux méthodes `[ExternallyVisible]` `OnAttackClicked` et `OnRestClicked`. Placez un composant `NetworkedRpg` sur un GameObject du monde, puis glissez les deux libellés dans les champs correspondants.

## Attribution de l’autorité [#authority-model]

Le propriétaire de l’instance serait le candidat naturel pour ce rôle, mais dans la version actuelle du jeu, `Networking.GetInstanceOwner()` est une implémentation provisoire qui ne renvoie aucun joueur réel. Une comparaison telle que `GetInstanceOwner() == LocalPlayer.PlayerObject` est donc toujours fausse sur tous les clients. Le script désigne lui-même le joueur qui fait autorité. `GetAuthority()` renvoie le joueur dont l’identifiant réseau est le plus petit parmi les résultats de `Player.GetAllPlayers()`. Le serveur attribuant les identifiants réseau et tous les clients recevant les mêmes valeurs, chacun désigne le même joueur. Évitez de vous fier à l’ordre des résultats de `GetAllPlayers()`, car il varie d’un client à l’autre.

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

## Protocole des messages [#message-protocol]

| Marqueur | Nom | Expéditeur → Destinataire | Bloc de données |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | Tout joueur → Joueur qui fait autorité | (aucun) |
| 2 | `MSG_STATE` | Joueur qui fait autorité → Tous les joueurs | Nombre de membres (`int`) + 18 octets par membre |
| 3 | `MSG_ATTACK` | Tout joueur → Joueur qui fait autorité | (aucun) |
| 4 | `MSG_REST` | Tout joueur → Joueur qui fait autorité | (aucun) |

Les données de chaque membre occupent 18 octets.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Pour quatre joueurs, un instantané occupe 77 octets, dont 1 pour le marqueur, 4 pour le nombre de membres et 4 × 18 pour leurs données. Le `BufferWriter` est créé avec exactement cette capacité (`5 + party.Count * 18`), qui augmente si nécessaire.

## Choix de conception [#design-notes]

Représentez l’état du groupe par une structure compacte (`PartyMember`) contenant uniquement les champs à répliquer. Excluez les références à des objets, comme `Player` ou `Transform`, de l’état répliqué, car elles n’ont de sens que sur le client qui les détient. Envoyez `netId` et retrouvez localement le joueur à partir de `Player.GetAllPlayers()` lorsque nécessaire. Pour identifier un joueur, utilisez `GetNetworkId()` (pour une session) ou `GetUserId()` (identifiant persistant, qui exige `AccessUserIdentity`), jamais `GetUsername()`, car le nom d’utilisateur peut changer.

Le groupe survit à un transfert d’autorité. Lorsqu’un joueur quitte l’instance, `OnPlayerLeft` appelle `IsAuthority(player)` en lui passant le joueur à ignorer, car celui-ci peut encore figurer dans la liste pendant l’événement. Si le joueur qui faisait autorité est parti, celui dont l’identifiant réseau est désormais le plus petit satisfait à cette vérification. Il possède déjà le dernier instantané reçu. Il s’ajoute donc au groupe s’il n’y figure pas encore, retire le membre parti et rediffuse l’état. Les instantanés peuvent s’écraser les uns les autres. Si le message `MSG_JOIN_REQUEST` d’un nouvel arrivant croise un message `MSG_STATE` en transit, le nouvel arrivant reçoit deux états à peu d’intervalle et conserve le second.

Acceptez les messages `MSG_STATE` uniquement du joueur qui fait actuellement autorité, vérifiez `sender == GetAuthority()` avant toute modification et contrôlez les limites des tableaux à la réception. Un expéditeur malveillant pourrait annoncer `count = 2147483647`. Fixez donc un plafond raisonnable (64 ici) avant d’allouer la mémoire.

Diffusez l’état uniquement lorsqu’il change (une attaque atteint sa cible, un joueur rejoint ou quitte l’instance, ou l’autorité est transférée), jamais à chaque image. Un instantané complet est plus simple que des mises à jour différentielles distinctes pour chaque caractéristique, et sa taille reste faible à cette échelle. Les protocoles différentiels commencent à présenter un intérêt avec plusieurs centaines de membres ou des données de position plus détaillées.

Avant de rendre `party` persistant avec `FileStorage`, réfléchissez à la façon dont l’état sera transféré lorsque le joueur qui fait autorité quittera l’instance. N’ajoutez un stockage persistant que si les besoins du jeu le justifient, et prévoyez d’abord ce transfert dans la conception.

## Test du jeu [#test-it]

Envoyez le monde et rejoignez la même instance depuis au moins deux clients (d’autres joueurs ou des comptes secondaires). Build & Test charge le monde uniquement sur le client local.

1. Vérifiez que le libellé du groupe affiche tous les membres par identifiant réseau sur chaque client.
2. Appuyez sur Attack depuis un client qui ne fait pas autorité. Ses XP augmentent sur tous les clients une fois l’action appliquée par le joueur qui fait autorité.
3. Faites rejoindre l’instance à un nouveau joueur. Il apparaît dans le groupe au niveau 1.
4. Faites quitter l’instance au joueur qui fait autorité. Le joueur dont l’identifiant réseau est désormais le plus petit prend le relais, conserve le groupe et en retire le joueur parti.

## Validateur [#validator]

Collez `NetworkedRpg.cs` dans le [validateur](../../validator.mdx) avec le contexte **World**. Le script définit les événements de jeu `OnPlayerJoined` et `OnPlayerLeft`.

`PartyMember` est une structure de types primitifs portant l’attribut `[Serializable]`, ce qui permet de marquer `List<PartyMember>` avec `[WasmSerialized]`. Comme tout type sérialisable personnalisé, elle est déclarée `partial` pour que le CCK puisse générer le code de sauvegarde.

## Pistes d’extension [#extending-it]

| Extension | Idée |
| --- | --- |
| Groupe persistant d’une session à l’autre | Le joueur qui fait autorité écrit `party` dans `FileStorage` à chaque diffusion. Un autre joueur le charge avec `Load()` lorsqu’il prend le relais. Déterminez si l’état appartient au monde ou à des utilisateurs précis. |
| PNJ ennemis | Simulez-les sur le client du joueur qui fait autorité. Les PNJ font partie de `party` et se distinguent par le bit de signe de leur `netId` négatif. Aucune action des clients ne peut les cibler. |
| Inventaire et attribution de butin | Conservez les objets dans un tableau distinct pour chaque membre (un champ de type tableau empêcherait `PartyMember` de rester une structure simple) et envoyez une mise à jour différentielle lorsque du butin est attribué. |
| Messagerie de groupe | Un marqueur `MSG_CHAT` accompagné d’une chaîne écrite avec `BufferWriter.Write(string)`. Le joueur qui fait autorité rediffuse le message, ce qui lui permet de filtrer le spam. |

## Code source complet [#full-source]

Le fichier est également disponible au téléchargement sous [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

## Voir aussi [#related]

La page [Réseau](../../networking.md) présente SendType, l’adressage et les limites de taille des messages, et la section [Événements liés aux joueurs](../../events.md#player-events) répertorie `OnPlayerJoined` et `OnPlayerLeft`, qui permettent le transfert d’autorité. Pour un exemple de machine à états plus simple avec un seul joueur faisant autorité, consultez [Jeu au tour par tour](turn-based.md).
