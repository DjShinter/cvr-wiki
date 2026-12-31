---
title: "06. Compteur synchronisé sur le réseau"
description: "Compteur partagé dans une instance : le joueur au plus petit identifiant réseau fait autorité et envoie les mises à jour Reliable via BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Cette variante du compteur de clics partage sa valeur avec tous les joueurs de l’instance. Un seul joueur fait autorité. Son client modifie `count` et diffuse la valeur à tous les autres clients, qui appliquent les mises à jour reçues de celui-ci. L’exemple utilise `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` et `BufferReader` et prévoit un transfert d’autorité lorsque ce joueur quitte l’instance. Il est conçu pour un monde.

## Configuration de la scène [#scene-setup]

Reprenez la configuration de la scène de l’exemple [02. Compteur de clics](02-click-counter.md), avec un composant Canvas dans le repère du monde, un ou deux composants Button et un composant `TextMeshProUGUI` pour l’affichage. Ajoutez cependant le composant `NetworkedCounter` à la place de `ClickCounter`. Faites glisser le libellé dans le champ `Display` et reliez les boutons à `OnClicked` et `OnResetClicked`.

## Code [#code]

Ce script est destiné aux mondes. Il fonctionne aussi dans un prop.

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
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

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

Le script est aussi disponible au téléchargement à l’adresse [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Attribution de l’autorité [#the-authority-pattern]

Deux problèmes classiques se rencontrent dans les scripts réseau. Si tous les clients modifient l’état partagé, des conflits apparaissent et les valeurs divergent d’un client à l’autre. Des clients qui ne font pas autorité peuvent aussi envoyer des mises à jour que les autres acceptent.

Le script évite ces deux problèmes en réservant l’écriture de l’état à un seul client. `Networking.GetInstanceOwner()` semble être le choix naturel, mais dans la version actuelle du jeu, cette méthode ne renvoie aucun joueur réel. La comparaison avec `LocalPlayer.PlayerObject` est donc toujours fausse sur tous les clients. Chaque client détermine lui-même quel joueur fait autorité. `GetAuthority` parcourt `Player.GetAllPlayers()` (qui comprend les joueurs distants et le joueur local) et renvoie le joueur dont l’identifiant réseau est le plus petit. Ces identifiants sont attribués par le serveur et sont identiques sur tous les clients. Tous désignent ainsi le même joueur sans échange de message. L’ordre des joueurs dans la liste varie d’un client à l’autre, d’où la comparaison des identifiants plutôt que la sélection de la première entrée.

Quatre parties du code reposent sur cette attribution.

1. Les écritures locales sont conditionnelles. Les méthodes `OnClicked` et `OnResetClicked` se terminent immédiatement si `IsAuthority()` renvoie faux. Les clics restent donc sans effet sur les autres clients.
2. Les messages reçus sont contrôlés. `HandleMessage` ignore tout message dont l’expéditeur `sender` ne correspond pas à `GetAuthority()`. Le jeu renseigne lui-même `sender`, de sorte qu’un client ne peut pas usurper l’identité d’un autre joueur.
3. Les nouveaux arrivants reçoivent la valeur. `OnPlayerJoined` s’exécute sur tous les clients lorsqu’un joueur rejoint l’instance, y compris sur le client de ce joueur. Le client qui fait autorité envoie la valeur actuelle du compteur pour que le nouvel arrivant puisse la récupérer.
4. Le transfert d’autorité entraîne une resynchronisation. `OnPlayerLeft` appelle `IsAuthority(player)` avec le joueur qui quitte l’instance comme argument `ignore`, car ce joueur peut encore apparaître dans la liste pendant le traitement de l’événement. Le client qui prend le relais envoie aussitôt sa valeur du compteur pour que tous les clients adoptent cette valeur.

## Sérialisation du message [#packing-the-message]

Le message contient un octet servant de marqueur, suivi de la valeur du compteur.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` écrit des valeurs de types primitifs dans un tampon d’octets emprunté à une réserve partagée. La déclaration `using var` permet de restituer ce tampon une fois le message envoyé. `Networking.SendMessage(BufferWriter, ...)` transmet uniquement les octets déjà écrits. À la réception, `BufferReader` relit les valeurs dans le même ordre dans le `Span<byte>` transmis à la méthode de traitement. Une lecture au-delà de la fin du tampon lève une exception `IndexOutOfRangeException`. La page [BufferReader et BufferWriter](../api/buffer-reader-writer.md) décrit le format.

L’octet servant de marqueur permet de faire évoluer le protocole sans perturber le code existant. Les messages ajoutés par la suite peuvent utiliser les marqueurs `MSG_RESET = 2`, `MSG_SNAPSHOT = 3`, etc. La méthode de traitement ignore les marqueurs inconnus.

## Choix du mode de livraison [#choosing-a-send-type]

Les clics sont des événements ponctuels. Le script utilise donc `SendType.Reliable` pour que chaque client reçoive toutes les mises à jour dans l’ordre. En l’absence de cet argument, `SendMessage` utilise `SendType.Unreliable`. Pour un flux continu, comme une position transmise à chaque image, utilisez `Unreliable` ou `UnreliableSequenced`.

## Limites [#limits]

Tous les scripts d’un monde, ou d’une même copie de prop apparue en jeu, partagent un budget d’envoi d’environ 8 Kio par seconde, avec des pointes jusqu’à 32 Kio. Tout message de plus de 8 113 octets est ignoré sans erreur. L’expéditeur ne reçoit son propre message que si l’argument `loopback: true` est passé. La page [Réseau](../networking.md) indique les limites et les règles de désignation des destinataires.

## Compatibilité [#where-it-works]

Les mondes et les props peuvent utiliser `Networking`. Dans un prop, chaque copie d’un même prop apparu en jeu communique avec les autres copies. Dans un avatar, les messages du joueur qui le porte ne parviennent jamais aux autres joueurs dans la version actuelle du jeu ([Exemples pour les avatars](avatar/index.md)).

## Test en jeu [#test-it]

Build & Test charge le monde uniquement sur le client local. Envoyez donc le monde au service et rejoignez la même instance depuis deux clients (avec un autre joueur ou un deuxième compte).

1. Cliquez sur les deux clients. Un seul, celui qui fait autorité, modifie le compteur, et les deux libellés affichent la même valeur.
2. Faites rejoindre l’instance par un troisième joueur ou rejoignez-la à nouveau avec le deuxième client. Le libellé du nouvel arrivant affiche aussitôt la valeur actuelle du compteur.
3. Faites quitter l’instance au joueur qui fait autorité. Le client restant prend le relais, conserve la valeur du compteur et ses clics fonctionnent désormais.

Si les libellés affichent des valeurs différentes, recherchez dans le journal du jeu de chaque client ([Journaux du jeu](/logs/)) les exceptions dans `HandleMessage`.

## Extensions de l’exemple [#extending-it]

Les compteurs individuels ne nécessitent aucune autorité commune. Utilisez un `Dictionary<short, int>` dont les clés proviennent de `Player.GetNetworkId()` et faites envoyer à chaque joueur sa propre valeur.

Le script envoie la valeur à tous les clients dès qu’un joueur rejoint l’instance, ce qui coûte peu pour un seul entier. Pour un état plus volumineux, faites envoyer `MSG_COUNT` par le client qui fait autorité uniquement à `new short[] { player.GetNetworkId() }` dans `OnPlayerJoined(Player player)`. Le monde du nouvel arrivant peut encore être en cours de chargement à ce moment. Pour fiabiliser l’échange, faites partir la demande de valeur du `Start` de son propre script.

Si les joueurs cliquent rapidement, temporisez les envois avec `Time.time` pour réduire le nombre de messages émis lors de clics rapprochés. Pour permettre à tous les joueurs de cliquer, faites envoyer aux autres clients une demande signalant chaque clic au client qui fait autorité. Celui-ci applique la demande et diffuse le résultat.

La page [Événements](../events.md) décrit `OnPlayerJoined`, `OnPlayerLeft` et le délégué `Networking.OnReceiveMessage`. La page [Réseau](../networking.md) détaille l’attribution de l’autorité.
