---
title: Jeu de rôle en réseau
description: Dans ce jeu de rôle multijoueur à intégrer dans un monde, le joueur dont l’identifiant réseau est le plus petit gère le groupe. Les membres gagnent des points d’expérience, montent de niveau et consultent les caractéristiques des autres grâce à un instantané synchronisé.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

La version multijoueur du [jeu de rôle](rpg.md) permet de former un groupe de 64 joueurs au plus dans un même monde. Le joueur qui fait autorité conserve l’état de référence (`List<PartyMember>`) et traite toutes les actions du groupe. Les autres joueurs lui adressent des requêtes `MSG_ATTACK`, `MSG_REST` ou `MSG_JOIN_REQUEST`, qu’il valide et applique avant de diffuser un instantané complet de l’état. Pour désigner ce joueur, chaque client retient le plus petit identifiant réseau parmi les joueurs renvoyés par `Player.GetAllPlayers()`. Comme l’état n’existe qu’en mémoire, il subsiste tant qu’un joueur qui détient le dernier instantané reste dans l’instance et disparaît quand tout le monde l’a quittée. Ajoutez un stockage persistant avec `FileStorage` pour le conserver plus longtemps. Le script s’appuie sur `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` et `Networking`.

## Configuration de la scène [#scene-setup]

Ajoutez deux libellés TMP, `partyLabel` pour afficher les caractéristiques de chaque membre et `statusLabel` pour indiquer le résultat des actions. Ajoutez les boutons Attack et Rest, puis reliez-les respectivement aux méthodes `OnAttackClicked` et `OnRestClicked`, qui portent l’attribut `[ExternallyVisible]`. Placez le composant `NetworkedRpg` à la racine du monde.

## Attribution de l’autorité [#authority-model]

Le rôle reviendrait naturellement au propriétaire de l’instance, mais dans la version actuelle du jeu, `Networking.GetInstanceOwner()` est une implémentation provisoire qui ne renvoie aucun joueur réel. Une comparaison comme `GetInstanceOwner() == LocalPlayer.PlayerObject` est donc toujours fausse, quel que soit le client. Pour désigner le joueur qui fait autorité, le script appelle `GetAuthority()`, qui renvoie le joueur dont l’identifiant réseau est le plus petit dans la liste fournie par `Player.GetAllPlayers()`. Comme le serveur attribue les identifiants et que tous les clients reçoivent les mêmes valeurs, chacun désigne le même joueur. Écartez l’ordre des résultats de `GetAllPlayers()` comme critère, puisqu’il varie d’un client à l’autre.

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

Le format ci-dessous réserve 18 octets aux données de chaque membre.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Avec quatre joueurs, un instantané occupe 77 octets, dont 1 pour le marqueur, 4 pour le nombre de membres et 4 × 18 pour leurs données. Le script crée le `BufferWriter` avec la capacité exacte requise (`5 + party.Count * 18`), que celui-ci peut augmenter au besoin.

## Choix de conception [#design-notes]

Limitez la structure compacte qui contient l’état du groupe (`PartyMember`) aux champs à répliquer. Excluez les références Unity comme `Player` ou `Transform` de l’état répliqué et transmettez `netId`, qui permet au client de retrouver le joueur au besoin avec `Player.GetAllPlayers()`. Pour identifier un joueur le temps d’une session, utilisez `GetNetworkId()`. Pour un identifiant persistant, utilisez `GetUserId()`, qui exige l’autorisation `AccessUserIdentity`. Écartez `GetUsername()`, puisque le nom d’utilisateur peut changer.

Le groupe subsiste lors d’un transfert d’autorité. Quand un joueur quitte l’instance, `OnPlayerLeft` le passe en argument à `IsAuthority(player)` pour l’exclure de la vérification, car il peut encore figurer dans la liste pendant le traitement de l’événement. Si le joueur qui faisait autorité est parti, la vérification désigne celui dont l’identifiant réseau est désormais le plus petit. Comme il dispose déjà du dernier instantané reçu, il s’ajoute au groupe s’il n’y figure pas encore, retire le membre qui est parti, puis rediffuse l’état. Les instantanés peuvent se remplacer les uns les autres. Lorsque le `MSG_JOIN_REQUEST` d’un nouvel arrivant croise un `MSG_STATE` déjà en transit, le client reçoit deux instantanés à peu d’intervalle et ne conserve que le second.

Acceptez les messages `MSG_STATE` du seul joueur qui fait autorité au moment de la réception. Vérifiez `sender == GetAuthority()` avant de modifier l’état et contrôlez les limites du tableau à la lecture du message. Comme un expéditeur malveillant pourrait annoncer `count = 2147483647`, fixez un plafond raisonnable, ici 64 membres, avant d’allouer de la mémoire.

Limitez la diffusion aux changements d’état, par exemple lorsqu’une attaque touche sa cible, qu’un joueur rejoint ou quitte l’instance, ou que l’autorité change. Évitez toute diffusion à chaque image. À cette échelle, un instantané complet reste suffisamment compact et se gère plus facilement que des mises à jour différentielles par caractéristique. Un protocole différentiel commence à présenter un intérêt à partir de plusieurs centaines de membres ou pour des données de position plus fines.

Avant d’enregistrer `party` dans `FileStorage`, déterminez comment le jeu transférera l’état si le joueur qui fait autorité quitte l’instance. Prévoyez ce transfert dès la conception et n’ajoutez le stockage persistant que s’il répond à un besoin du jeu.

## Validateur [#validator]

Collez `NetworkedRpg.cs` dans le [validateur](../../validator.mdx) en sélectionnant le contexte **World**. Ce script définit deux événements de jeu, `OnPlayerJoined` et `OnPlayerLeft`.

La structure `PartyMember` porte l’attribut `[Serializable]` et ne contient que des champs de types primitifs, ce qui permet de marquer `List<PartyMember>` avec `[WasmSerialized]`. Comme pour tout type sérialisable personnalisé, la déclaration `partial` laisse le générateur de code source du CCK compléter la structure.

## Pistes d’extension [#extending-it]

| Extension | Idée |
| --- | --- |
| Groupe persistant d’une session à l’autre | À chaque diffusion, le joueur qui fait autorité écrit `party` dans `FileStorage`. Celui qui prend le relais récupère l’état via `Load()`. Décidez si l’état est propre au monde ou à certains utilisateurs. |
| PNJ ennemis | Simulez-les sur le client du joueur qui fait autorité. Les PNJ font partie de `party` et se distinguent par le bit de signe de leur `netId` négatif. Les actions des clients ne peuvent pas les cibler. |
| Inventaire et butin | Conservez les objets dans un tableau séparé pour chaque membre, car un champ de type tableau empêcherait `PartyMember` de rester une structure simple. Envoyez une mise à jour différentielle quand un butin est attribué. |
| Messagerie de groupe | Ajoutez un marqueur `MSG_CHAT` suivi d’une chaîne écrite avec `BufferWriter.Write(string)`. Le joueur qui fait autorité rediffuse le message et peut ainsi filtrer le spam. |

## Code source complet [#full-source]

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

## Ressources connexes [#related]

La page [Réseau](../../networking.md) traite de SendType, de l’adressage et de la MTU, tandis que la section [Événements réseau](../../events.md#networking-events) répertorie les événements `OnPlayerJoined` et `OnPlayerLeft`, qui interviennent dans le transfert d’autorité. Pour un exemple de machine à états plus simple qui repose elle aussi sur un seul joueur faisant autorité, consultez [Jeu au tour par tour](turn-based.md).
