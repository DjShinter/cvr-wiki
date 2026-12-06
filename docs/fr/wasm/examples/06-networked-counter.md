---
title: "06. Compteur synchronisé sur le réseau"
description: Tous les joueurs de l’instance partagent le même compteur. Celui dont l’identifiant réseau est le plus petit fait autorité et diffuse les mises à jour en mode Reliable, avec BufferWriter et BufferReader pour la sérialisation.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Cette variante du compteur de clics en partage la valeur avec tous les joueurs de l’instance. Un seul joueur fait autorité. Lorsque son client modifie `count`, il diffuse la nouvelle valeur et les autres clients appliquent les mises à jour `Reliable` qu’ils reçoivent de lui. Le script utilise `Networking.SendMessage` et `Networking.OnReceiveMessage` pour échanger les messages, `BufferWriter` et `BufferReader` pour sérialiser et lire les données, et `OnPlayerLeft` pour transférer l’autorité au départ d’un joueur.

## Configuration de la scène dans un monde [#scene-setup-world-context]

Partez de la même scène que dans [02. Compteur de clics](02-click-counter.md), avec un composant Canvas, un ou deux composants Button et un composant `TextMeshProUGUI` pour afficher le compteur. Reliez les boutons à `OnClicked` et `OnResetClicked`, puis ajoutez le composant `NetworkedCounter` à la place de `ClickCounter`.

## Code [#code]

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

Le fichier source est `examples/06_NetworkedCounter.cs`.

## Attribution de l’autorité [#the-authority-pattern]

Deux problèmes sont particulièrement difficiles à résoudre dans un script réseau. Si tous les clients modifient le même état, leurs valeurs risquent d’entrer en conflit, de diverger ou de dépendre de la dernière écriture. Des clients qui ne font pas autorité peuvent aussi diffuser des messages parasites que les autres clients acceptent.

Le script évite ces deux problèmes en réservant la modification du compteur à un seul joueur. Le choix de `Networking.GetInstanceOwner()` paraît naturel, mais cette implémentation vide ne renvoie aucun joueur dans la version actuelle du jeu. L’égalité avec `LocalPlayer.PlayerObject` n’est donc jamais vérifiée, quel que soit le client. Chaque client détermine lui-même qui fait autorité. `GetAuthority` parcourt `Player.GetAllPlayers()`, qui comprend les joueurs distants et le joueur local, puis renvoie celui dont l’identifiant réseau est le plus petit. Les identifiants attribués par le serveur sont les mêmes pour tous, ce qui permet aux clients de désigner le même joueur sans échanger de messages. Le script compare les identifiants, car l’ordre des joueurs dans la liste varie d’un client à l’autre.

Ce choix intervient à quatre endroits dans le script.

1. Les méthodes `OnClicked` et `OnResetClicked` se terminent aussitôt si `IsAuthority()` renvoie faux. Les clics restent ainsi sans effet sur les autres clients.
2. À la réception d’un message, `HandleMessage` l’ignore si son expéditeur `sender` ne correspond pas au joueur renvoyé par `GetAuthority()`.
3. Dans `OnPlayerJoined`, le client qui fait autorité diffuse la valeur actuelle du compteur pour que le joueur qui vient de rejoindre l’instance la reçoive.
4. Au départ d’un joueur, `OnPlayerLeft` appelle `IsAuthority(player)` en passant ce joueur comme argument `ignore`, puisqu’il peut encore figurer dans la liste pendant le traitement de l’événement. Le client qui prend le relais diffuse aussitôt sa valeur pour que tous les clients adoptent la même.

## Sérialisation avec BufferWriter et BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Le message suit ce format de données réseau.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` emprunte le tableau dans lequel il écrit à un pool de tableaux partagé. Grâce à la déclaration `using var`, le tableau est restitué après l’envoi. `Networking.SendMessage(BufferWriter, ...)` ne transmet que les octets déjà écrits (`writer.Span`). À la réception, `BufferReader` est une `ref struct` qui lit directement le `Span<byte>` fourni par l’hôte, sans le copier. La page [BufferReader et BufferWriter](../api/buffer-reader-writer.md) décrit le format de sérialisation.

L’octet qui sert de marqueur permet de faire évoluer le protocole sans perturber la lecture des messages. De nouveaux messages peuvent ainsi recevoir des marqueurs tels que `MSG_RESET = 2` et `MSG_SNAPSHOT = 3`, puisque le gestionnaire ignore ceux qu’il ne reconnaît pas.

## Choix du mode de livraison [#sendtype-choice]

Les clics étant des événements ponctuels, le script utilise `SendType.Reliable` pour que chaque client reçoive toutes les mises à jour dans l’ordre. Pour un flux continu, comme l’envoi d’une position à chaque image, utilisez plutôt `SendType.Unreliable` ou `SendType.UnreliableSequenced`.

## Modèle d’autorisation [#permission-model]

Les liaisons `Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` et `LocalPlayer.PlayerObject` sont disponibles dans les mondes et les props sans contrôle d’accès. Les envois sont soumis à une limite de fréquence par VM. La page [Réseau](../networking.md) indique ces limites et décrit les modes de livraison et la façon de désigner les destinataires.

## Variantes du compteur [#extending-it]

Les compteurs individuels n’exigent aucune autorité commune. Utilisez un `Dictionary<short, int>` dont les clés proviennent de `Player.GetNetworkId()`, puis faites diffuser à chaque client la valeur du compteur de son joueur.

Le script diffuse l’état à tous les clients dès qu’un joueur rejoint l’instance, ce qui coûte peu pour un seul entier. Pour un état plus volumineux, faites envoyer `MSG_COUNT` par le client qui fait autorité uniquement à `new short[] { player.GetNetworkId() }` dans `OnPlayerJoined(Player player)`. Comme le monde peut encore être en cours de chargement chez le nouvel arrivant, faites partir la demande de valeur du `Start` de son propre script pour fiabiliser l’échange.

Si les joueurs enchaînent les clics, temporisez les envois avec `Time.time` pour regrouper les clics rapprochés et réduire le nombre de messages. Pour une interface optimiste, faites envoyer aux autres clients une demande lorsqu’ils enregistrent un clic. Le client qui fait autorité traite la demande, puis diffuse le résultat.

La page [Événements](../events.md) décrit `OnPlayerJoined`, `OnPlayerLeft` et le délégué `Networking.OnReceiveMessage`. La page [Réseau](../networking.md) détaille le fonctionnement de l’autorité.
