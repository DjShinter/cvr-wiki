---
title: "06. Compteur synchronisé sur le réseau"
description: Un compteur partagé dans une instance, dont le joueur qui possède le plus petit identifiant réseau diffuse les mises à jour en mode Reliable, avec BufferWriter et BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Cet exemple reprend le compteur de clics et partage sa valeur avec tous les joueurs de l’instance. Un seul joueur fait autorité. Il modifie `count` et diffuse sa valeur, puis tous les autres clients appliquent les mises à jour `Reliable` qu’ils reçoivent de lui. Le script utilise `Networking.SendMessage` et `Networking.OnReceiveMessage` pour les messages, `BufferWriter` et `BufferReader` pour les données, et `OnPlayerLeft` pour transférer l’autorité.

## Configuration de la scène (contexte de monde)

Reprenez la scène de l’exemple [02. Compteur de clics](02-click-counter.md), avec un Canvas, un ou deux composants Button et un `TextMeshProUGUI` pour l’affichage. Reliez les boutons à `OnClicked` et à `OnResetClicked`, puis ajoutez le composant `NetworkedCounter` à la place de `ClickCounter`.

## Code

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

Fichier source `examples/06_NetworkedCounter.cs`.

## Attribution de l’autorité

Deux problèmes sont particulièrement difficiles à résoudre dans les scripts réseau. Quand tout le monde modifie le même état, les valeurs entrent en conflit, divergent ou s’écrasent selon l’ordre d’arrivée. Un client qui ne fait pas autorité peut aussi envoyer des messages parasites que les autres acceptent.

Le script évite ces problèmes en confiant les écritures à un seul joueur. Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` est une implémentation provisoire qui ne renvoie aucun joueur. Une comparaison avec `LocalPlayer.PlayerObject` donne donc toujours un résultat négatif. Chaque client désigne lui-même le joueur qui fait autorité. `GetAuthority` parcourt `Player.GetAllPlayers()` (les joueurs distants et vous) et renvoie le joueur dont l’identifiant réseau est le plus bas. Le serveur attribue ces identifiants et tous les clients voient les mêmes, ce qui leur permet de choisir le même joueur sans échanger de message. L’ordre de la liste varie selon les clients, d’où la comparaison des identifiants.

Quatre parties du code dépendent de ce choix.

1. Conditionnez les écritures locales. `OnClicked` et `OnResetClicked` se terminent aussitôt si `IsAuthority()` est faux. Les clics des autres clients restent sans effet.
2. Vérifiez les messages entrants. `HandleMessage` ignore les messages dont le `sender` diffère du joueur renvoyé par `GetAuthority()`.
3. Transmettez la valeur aux nouveaux arrivants. Dans `OnPlayerJoined`, le joueur qui fait autorité diffuse la valeur actuelle du compteur pour que le nouveau joueur la reçoive.
4. Resynchronisez les clients lors du transfert d’autorité. `OnPlayerLeft` appelle `IsAuthority(player)` avec le joueur qui quitte l’instance comme argument `ignore`, car il peut encore figurer dans la liste pendant l’événement. Le client qui prend le relais rediffuse aussitôt sa valeur pour que tous les clients se calent sur elle.

## Sérialisation avec BufferWriter et BufferReader

Le format de données réseau est le suivant.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` emprunte son tableau au pool de tableaux partagé. La déclaration `using var` le rend au pool après l’envoi. `Networking.SendMessage(BufferWriter, ...)` transmet uniquement les octets déjà écrits (`writer.Span`). À la réception, `BufferReader` est une `ref struct` qui lit directement le `Span<byte>` fourni par l’hôte, sans copie. La page [BufferReader et BufferWriter](../api/buffer-reader-writer.md) décrit le format de sérialisation.

L’octet de type permet de faire évoluer le protocole sans casser la lecture des messages. Vous pouvez définir d’autres types, comme `MSG_RESET = 2` ou `MSG_SNAPSHOT = 3`. Le gestionnaire ignore ceux qu’il ne connaît pas.

## Choix du SendType

Les clics sont des événements ponctuels. `SendType.Reliable` permet à chaque client de recevoir toutes les mises à jour dans l’ordre. Pour un flux continu, comme une position à chaque image, utilisez `SendType.Unreliable` ou `SendType.UnreliableSequenced`.

## Modèle d’autorisation

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` et `LocalPlayer.PlayerObject` ne font aucun contrôle d’accès et sont exposés dans les mondes et les props. Une limite de fréquence s’applique aux envois de chaque VM. La page [Réseau](../networking.md) indique les limites, les modes d’envoi et les options de ciblage.

## Aller plus loin

Pour des compteurs individuels, utilisez un `Dictionary<short, int>` indexé par `Player.GetNetworkId()` et faites diffuser sa propre valeur à chaque joueur. Une autorité commune devient alors superflue.

Le script diffuse sa valeur à tout le monde à chaque arrivée, ce qui coûte peu pour un seul entier. Si vous synchronisez un état plus volumineux, faites envoyer `MSG_COUNT` uniquement à `new short[] { player.GetNetworkId() }` dans `OnPlayerJoined(Player player)`. Le monde peut encore être en cours de chargement chez le nouveau joueur. Pour un échange plus fiable, faites-lui demander la valeur depuis son propre `Start`.

Si les joueurs cliquent rapidement, utilisez `Time.time` pour regrouper les clics rapprochés et réduire le nombre de messages. Pour une interface optimiste, laissez les autres clients envoyer une demande de prise en compte de leur clic au joueur qui fait autorité. Son client applique la demande puis diffuse le résultat.

La page [Événements](../events.md) décrit `OnPlayerJoined`, `OnPlayerLeft` et le délégué `Networking.OnReceiveMessage`. La page [Réseau](../networking.md) explique plus en détail comment attribuer l’autorité.
