---
title: "Prop : lancer de dé"
description: Un dé sous forme de prop que seul le joueur qui l’a fait apparaître peut lancer, avec le même résultat affiché pour tous les joueurs de l’instance.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Ce prop représente un dé au nombre de faces réglable. Il illustre de façon concise la synchronisation de l’état d’un prop entre tous les clients. Seul le joueur qui l’a fait apparaître peut lancer le dé. Le résultat est diffusé par un message `Reliable`. Toutes les copies du prop acceptent uniquement les résultats qui proviennent de ce joueur, et un client qui charge sa copie plus tard lui demande la face actuellement affichée.

## Configuration de la scène [#scene-setup]

1. Créez le GameObject racine du prop avec un composant `CVR Spawnable` et ajoutez-y le composant `DiceRoller`.
2. Ajoutez sous la racine un `Canvas` en mode World Space avec un composant `TextMeshProUGUI` pour afficher le résultat, puis faites glisser celui-ci dans le champ `Face Label`. Un second libellé pour `Status Label` est facultatif.
3. Réglez `Sides` (valeur par défaut : `6`).
4. Ajoutez une commande qui permet au joueur de lancer le dé. Utilisez un `Button` sur le Canvas dont l’événement On Click () appelle `Roll()`, ou un `CVR Interactable` sur un collider avec une action dont l’opération Method Call appelle `DiceRoller.Roll`. La méthode `Roll` doit être à la fois `public` et `[ExternallyVisible]` (voir [Redirection des événements Unity](../../unity-events-rewiring.md)).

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

Le nom complet `UnityEngine.Random` évite toute ambiguïté, puisque `using System;` rend également `System.Random` accessible.

## Protocole des messages [#message-protocol]

| Marqueur | Nom | Expéditeur et destinataires | Bloc de données |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Du joueur qui a fait apparaître le prop vers tous les joueurs ou vers un seul demandeur | Face sous forme d’`int` |
| 2 | `MSG_REQUEST` | Du joueur qui voit le prop vers celui qui l’a fait apparaître | Aucun |

## Autorité du joueur qui a fait apparaître le prop [#why-the-spawner-decides]

Chaque joueur dispose d’une copie du prop dans sa scène, mais seul celui qui l’a fait apparaître doit en modifier l’état. Si chaque client lançait le dé indépendamment, les nombres affichés seraient différents. En confiant le lancer à un seul joueur et en diffusant le résultat, tous les clients affichent la même valeur. Le contrôle de l’expéditeur à la réception empêche les autres joueurs de falsifier un lancer. L’identité de l’expéditeur est fournie par le jeu lui-même, indépendamment du contenu du message, ce qui la rend fiable.

## Synchronisation des nouveaux arrivants [#late-viewers]

Lorsqu’un joueur rejoint l’instance après un lancer, il charge le prop après le joueur qui l’a fait apparaître. Le résultat a donc été envoyé avant que sa copie existe. Pour éviter d’avoir à deviner à quel moment ce client est prêt, le script procède par demande. Dans `Start`, toute copie autre que celle du joueur qui a fait apparaître le prop envoie `MSG_REQUEST` à l’identifiant réseau de ce dernier. Il répond par un message `MSG_RESULT` adressé uniquement au demandeur. Puisque la demande provient de la copie du destinataire, elle ne peut être reçue qu’une fois le script de cette copie en cours d’exécution.

## Contextes compatibles [#where-it-works]

Le script est conçu pour un prop. Il n’utilise aucune API réservée aux mondes et peut donc aussi être compilé et exécuté dans un monde. Toutefois, dans ce contexte, `WasmUtils.GetOwnerContext()` renvoie `Any` et `IsSpawner()` est faux sur tous les clients. Pour permettre les lancers, remplacez le contrôle du joueur qui a fait apparaître le prop par un mécanisme d’autorité propre au script, comme dans [06 : Compteur synchronisé sur le réseau](../06-networked-counter.md). Sur un avatar, le script échoue dans le build actuel du jeu (voir [Exemples de scripts WASM pour les avatars](../avatar/index.md)). Dans un prop, il s’exécute uniquement chez les joueurs dont le filtre de contenu Scripts autorise les scripts du prop, par défaut le joueur qui l’a fait apparaître et ses amis. Les autres voient le dé sans son script et ne voient jamais les lancers.

## Essai en jeu [#test-it]

Dans le build actuel du jeu, Build & Test ne fait pas apparaître les props (ChilloutVR affiche « Loading local test prop », puis rien n’apparaît). Envoyez donc le prop. Il suffit de le faire apparaître sur un client pour vérifier le fonctionnement du lancer. Pour tester la synchronisation, rejoignez la même instance avec un deuxième client dont le compte est ami avec celui du premier, ou dont le filtre Scripts des props est réglé sur Show. Sinon, le second client ne dispose pas d’une copie du script.

1. Faites apparaître le dé sur le premier client et lancez-le. Les deux clients affichent la même face.
2. Lancez le dé depuis le second client. Le libellé d’état affiche « only the spawner can roll » et rien ne change.
3. Faites rejoindre à nouveau l’instance au second client. Sa copie affiche la dernière face dès son chargement.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Identifiez le joueur qui a fait apparaître le prop avec `WasmUtils.GetOwnerContext()` et, pour chaque message `MSG_RESULT` reçu, vérifiez que l’expéditeur correspond au joueur renvoyé par `Prop.GetCurrentProp().GetSpawner()`. Omettre ce contrôle sur un message qui modifie l’état permet aux autres joueurs de le modifier. Validez aussi le contenu du message. La méthode de traitement écarte les faces hors de l’intervalle `1..sides`. Le mode `Reliable` convient aux événements ponctuels comme les lancers, qui sont déclenchés par le joueur. Envoyez un message par lancer, sans en diffuser à chaque `Update`. Pour répondre à une demande, adressez la réponse avec `new short[] { sender.GetNetworkId() }` uniquement au demandeur.

`Prop.Destroy()` fonctionne uniquement sur le client du joueur qui a fait apparaître le prop. Sur celui de tout autre joueur, l’appel lève une exception.

Attention aux bornes de `Random.Range`. La surcharge pour les entiers inclut `min` et exclut `max`. Ainsi, `Random.Range(1, 7)` renvoie un entier de 1 à 6, d’où l’utilisation de `sides + 1` dans cet exemple.

## Validateur [#validator]

Collez le script dans le [validateur](../../validator.mdx) et sélectionnez le contexte Prop. Comme il n’utilise aucune API réservée aux mondes, la validation réussit également dans le contexte World.

## Pistes d’extension [#extending-it]

| Extension | Mise en œuvre |
| --- | --- |
| Lancer de plusieurs dés | Lancez N dés et envoyez les résultats sous forme de `byte[]`. `BufferWriter.Write(byte[])` ajoute automatiquement la longueur. |
| Dé simulé par la physique | Remplacez le lancer au clic par un dé physique et lisez la face supérieure quand il s’immobilise. |
| Animation du lancer | Faites défiler les valeurs dans le libellé pendant 200 ms avant d’afficher le résultat. |
| Historique des lancers | Conservez les 10 derniers résultats dans un tampon circulaire et affichez-les dans un second libellé. |

## Code source complet [#full-source]

Le script est prévu pour un prop. Il est également disponible en téléchargement sous le nom [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

La page [Scripts WASM pour les props](/wasm/examples/prop/) présente les possibilités offertes dans ce contexte, la page [Événements](../../events.md#prop-events) détaille les signatures des événements des props et la page [Réseau](../../networking.md) explique l’utilisation de `SendType` et le choix des destinataires.
