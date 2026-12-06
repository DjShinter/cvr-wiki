---
title: "Lancer de dé avec un prop"
description: Seul le joueur qui a fait apparaître le dé peut le lancer, et tous les joueurs de l’instance voient le même résultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Ce dé au nombre de faces réglable illustre comment synchroniser l’état d’un prop entre tous les clients. Le joueur qui a fait apparaître le prop est le seul à pouvoir lancer le dé. Il diffuse le résultat en mode `Reliable`, et les autres clients acceptent uniquement les résultats dont il est l’expéditeur. Si un client charge sa copie du prop plus tard, il lui demande la valeur affichée sur le dé. Le script détermine si le joueur local a fait apparaître le prop à l’aide de `WasmUtils.GetOwnerContext()`.

## Configuration de la scène (racine du prop) [#scene-setup-prop-root]

Sur le GameObject racine du prop, ajoutez un composant `DiceRoller`. Placez sur un GameObject enfant un composant `TextMeshProUGUI` pour afficher le résultat du lancer et affectez-le à `faceLabel`. Pour afficher également des messages d’état, affectez un texte TMP à `statusLabel`.

Pour déclencher le lancer, ajoutez un composant `Button` dont l’événement `OnClick ()` appelle `Roll()`. Le même appel peut passer par un composant `CVRInteractable` et son opération **Method Call** (`MethodCall`). Pour servir de cible à un événement Unity, `Roll` doit être `public` et porter l’attribut `[ExternallyVisible]` (voir [Redirection des événements Unity](../../unity-events-rewiring.md)).

## Points clés du code [#code-highlights]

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

Le nom qualifié `UnityEngine.Random` évite toute ambiguïté puisque `using System;` rend également `System.Random` accessible.

## Protocole des messages [#message-protocol]

| Marqueur | Nom | Expéditeur et destinataires | Bloc de données |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Du joueur qui a fait apparaître le prop vers tous les joueurs ou vers le demandeur seul | Valeur de la face sous forme d’`int` |
| 2 | `MSG_REQUEST` | Du demandeur vers le joueur qui a fait apparaître le prop | Aucun |

## Pourquoi le joueur qui fait apparaître le prop fait autorop dans sa scène, dont l’état relève du joueur qui l’a fait apparaître. Si chaque client lançait le dé de son côté, les joueurs verraient des nombres différents. En réservant le lancer à ce joueur, puis en diffusant le résultat, le script affiche partout la même valeur. Le contrôle de l’expéditeur à la réception empêche les autres joueurs de falsifier un lancer. [#why-spawner-authoritative]

## Synchronisation des nouveaux arrivants [#late-viewer-re-sync]

Lorsqu’un joueur rejoint l’instance après un lancer, sa copie du prop se charge après celle du joueur qui l’a fait apparaître, alors que le résultat a déjà été diffusé et que sa VM ne pouvait pas encore le recevoir. La synchronisation se fait donc à la demande. Dans `Start`, la VM du nouvel arrivant envoie `MSG_REQUEST` à l’identifiant réseau du joueur qui a fait apparaître le prop, qui lui répond par un `MSG_RESULT` adressé à lui seul. Puisque la demande part de la VM du nouvel arrivant, celle-ci est déjà prête à recevoir la réponse.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Utilisez `WasmUtils.GetOwnerContext()` pour savoir si le joueur local a fait apparaître le prop. À chaque réception de `MSG_RESULT`, vérifiez que l’expéditeur correspond au joueur renvoyé par `Prop.GetCurrentProp().GetSpawner()`. Ce contrôle doit s’appliquer à tout message qui modifie l’état, faute de quoi un autre joueur pourrait le changer. Validez aussi le bloc de données, comme le fait le gestionnaire en écartant les valeurs hors de l’intervalle `1..sides`. Utilisez le mode `Reliable` pour les événements ponctuels tels que les lancers et envoyez un seul message par lancer déclenché par le joueur, sans en envoyer à chaque appel d’`Update`. Lors d’une synchronisation à la demande, limitez la réponse au demandeur avec `new short[] { sender.GetNetworkId() }`.

Comme `prop.Destroy()` exige le contexte de propriétaire `Self`, seule la VM du joueur qui a fait apparaître le prop peut effectuer l’appel. Sur le client de tout autre joueur, l’appel lève une exception.

Vérifiez les bornes de `Random.Range`, dont la surcharge pour les entiers inclut `min` et exclut `max`. Par exemple, `Random.Range(1, 7)` renvoie une valeur de 1 à 6, d’où la borne supérieure `sides + 1` dans le script.

## Validateur [#validator]

Dans le [validateur](../../validator.mdx), sélectionnez le contexte **Prop** et collez le contenu de `DiceRoller.cs`. La validation réussit aussi dans le contexte **World**, puisque le script n’utilise aucune API réservée aux mondes.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Lancer de plusieurs dés | Lancez N dés et envoyez les résultats dans un `byte[]`. `BufferWriter.Write(byte[])` ajoute la longueur automatiquement. |
| Dé simulé par la physique | Remplacez le lancer au clic par un dé physique et lisez la face du dessus quand le dé s’immobilise. |
| Animation du lancer | Faites défiler les valeurs dans le libellé pendant 200 ms avant d’afficher le résultat. |
| Historique des lancers | Conservez les 10 derniers résultats dans un tampon circulaire et affichez-les dans un second libellé. |

## Code source complet [#full-source]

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

## Voir aussi [#related]

Pour connaître les possibilités offertes aux scripts de prop, consultez la page [Scripts WASM sur les props](/wasm/examples/prop/) et, pour les signatures des événements propres aux props, la page [Événements](../../events.md#prop-events). L’usage de `SendType` et le choix des destinataires sont détaillés dans la page [Réseau](../../networking.md).
