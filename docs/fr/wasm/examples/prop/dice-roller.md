---
title: "Prop pour lancer un dé"
description: Un dé que seul le joueur qui a fait apparaître le prop peut lancer, avec un résultat identique pour tous les joueurs de l’instance.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Ce prop est un dé dont vous pouvez régler le nombre de faces. Il montre comment synchroniser l’état d’un prop pour tous les joueurs. Seul le joueur qui a fait apparaître le dé peut le lancer. Le résultat est envoyé en mode `Reliable` et les autres clients acceptent uniquement les messages de ce joueur. Si un client charge le prop plus tard, il demande à ce joueur quelle face est affichée. Le script identifie le rôle du joueur local avec `WasmUtils.GetOwnerContext()`.

## Configuration de la scène (racine du prop)

Sur le GameObject racine du prop, ajoutez un composant `DiceRoller`. Ajoutez un enfant `TextMeshProUGUI` pour afficher le nombre obtenu et assignez-le à `faceLabel`. Pour afficher des messages d’état, vous pouvez aussi assigner un texte TMP à `statusLabel`.

Ajoutez un `Button` dont l’événement `OnClick ()` appelle `Roll()`, ou un `CVRInteractable` dont l’opération `MethodCall` effectue cet appel. `Roll` est `public` et porte l’attribut `[ExternallyVisible]`, deux conditions pour servir de cible à un UnityEvent (voir [Redirection des événements Unity](../../unity-events-rewiring.md)).

## Points clés du code

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

Le code utilise le nom complet `UnityEngine.Random`, car `using System;` rend aussi `System.Random` disponible.

## Protocole des messages

| Marqueur | Nom | Expéditeur et destinataires | Bloc de données |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Du joueur qui a fait apparaître le prop vers tous les joueurs ou vers le demandeur seul | Valeur de la face sous forme d’`int` |
| 2 | `MSG_REQUEST` | Du demandeur vers le joueur qui a fait apparaître le prop | Aucun |

## Pourquoi le joueur qui fait apparaître le prop fait autorité

Le prop figure dans la scène de chaque client, mais seul le joueur qui l’a fait apparaître doit pouvoir en modifier l’état. Si chaque client lançait son propre dé, les résultats pourraient différer. En laissant ce joueur lancer le dé et diffuser le résultat, vous affichez le même nombre chez tout le monde. En vérifiant l’expéditeur à la réception, vous empêchez les autres joueurs de falsifier un lancer.

## Synchronisation des nouveaux arrivants

Un joueur qui rejoint l’instance après un lancer charge le prop alors que le résultat a déjà été diffusé. Dans `Start`, le script de ce joueur envoie `MSG_REQUEST` à l’identifiant réseau du joueur qui a fait apparaître le prop. Celui-ci répond avec `MSG_RESULT` en ciblant uniquement l’expéditeur. Comme la demande part de la VM du nouvel arrivant, cette VM est déjà prête à recevoir la réponse.

## Conseils et erreurs courantes

Vérifiez avec `WasmUtils.GetOwnerContext()` si le joueur local a fait apparaître le prop. Pour chaque message `MSG_RESULT` reçu, comparez l’expéditeur au joueur renvoyé par `Prop.GetCurrentProp().GetSpawner()`. Appliquez ce contrôle à tout message qui modifie l’état pour que les autres joueurs ne puissent pas le modifier. Validez aussi le bloc de données. Le gestionnaire ignore les faces hors de l’intervalle `1..sides`. Utilisez `Reliable` pour les événements ponctuels comme les lancers. Envoyez un message par lancer du joueur, sans en envoyer à chaque `Update`. Pour répondre à une demande, adressez la réponse au seul demandeur avec `new short[] { sender.GetNetworkId() }`.

`prop.Destroy()` exige le contexte de propriétaire `Self`. L’appel lève donc une exception sur le client d’un autre joueur. Seule la VM du joueur qui a fait apparaître le prop peut l’appeler.

Vérifiez les bornes de `Random.Range`. La surcharge pour les entiers inclut `min` et exclut `max`. Ainsi, `Random.Range(1, 7)` renvoie une valeur de 1 à 6. C’est pour cette raison que l’exemple utilise `sides + 1`.

## Validateur

Collez `DiceRoller.cs` dans le [validateur](../../validator.mdx) et sélectionnez le contexte **Prop**. Le script passe aussi dans le contexte **World**, car il n’utilise aucune API réservée aux mondes.

## Pistes d’extension

| Extension | Mise en œuvre |
| --- | --- |
| Lancer de plusieurs dés | Lancez N dés et envoyez les résultats dans un `byte[]`. `BufferWriter.Write(byte[])` ajoute la longueur automatiquement. |
| Dé simulé par la physique | Remplacez le lancer au clic par un dé physique et lisez la face du dessus quand le dé s’immobilise. |
| Animation du lancer | Faites défiler les valeurs dans le libellé pendant 200 ms avant d’afficher le résultat. |
| Historique des lancers | Conservez les 10 derniers résultats dans un tampon circulaire et affichez-les dans un second libellé. |

## Code source complet

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Voir aussi

La page [Contexte d’un prop](/wasm/examples/prop/) présente les possibilités de ce contexte. La page [Événements](../../events.md#prop-events) donne les signatures des événements des props, et la page [Réseau](../../networking.md) détaille `SendType` et le choix des destinataires.
