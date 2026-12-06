---
title: "Bascule des accessoires de l’avatar"
description: "Deux façons d’afficher ou de masquer les accessoires d’un avatar dans la version actuelle du jeu, avec une bascule sans script dans Advanced Settings ou un script sur un prop à porter qui fait défiler les accessoires et synchronise la sélection sur tous les clients."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Dans la version actuelle du jeu, un script placé sur l’avatar ne peut agir sur la visibilité de ses objets. Cet exemple présente deux façons de gérer l’affichage des accessoires. Sans script, une bascule dans la section Advanced Settings du composant `CVR Avatar` commande l’affichage de l’accessoire et le jeu en synchronise l’état. Avec un script, les accessoires font partie d’un prop fixé à l’avatar. Le joueur qui a fait apparaître le prop fait défiler les accessoires avec le bouton de sprint et diffuse sa sélection en mode `Reliable`. Si un autre client charge le prop plus tard, il lui demande la sélection en cours.

## Limites des scripts placés sur l’avatar [#why-the-script-is-not-on-the-avatar]

Dans la version actuelle du jeu, chacune des trois limites suivantes suffit à empêcher un script d’avatar de modifier la visibilité des accessoires.

La racine de l’avatar ne reçoit aucun contexte de propriétaire. Tout membre soumis à un contrôle d’accès lève donc une `WasmAccessDeniedException`. Ce contrôle s’applique à `GameObject.SetActive`, `Renderer.enabled` et `transform`, de sorte que le script ne peut modifier aucun objet enfant de l’avatar.

Comme `WasmUtils.GetOwnerContext()` renvoie `None` sur tous les clients, le contexte de propriétaire ne permet pas de distinguer le joueur qui porte l’avatar des autres. La comparaison de `Avatar.GetCurrentAvatar().GetWearer()` avec `LocalPlayer.PlayerObject` le permet, puisque ni l’un ni l’autre ne fait l’objet d’un contrôle d’accès.

Les messages du joueur qui porte l’avatar ne parviennent jamais aux autres copies de l’avatar. Chaque VM reçoit un identifiant réseau calculé à partir du nom de son objet racine. Sur les clients distants, l’avatar est rattaché à un objet joueur nommé d’après l’identifiant utilisateur du joueur qui le porte. Sur le client de ce joueur, l’objet s’appelle `_PLAYERLOCAL`, ce qui donne à sa copie un identifiant réseau différent. Les clients distants écartent les lots de messages qui portent cet identifiant ou les transmettent au script de leur propre avatar, si celui-ci en contient un. Les copies distantes peuvent toutefois communiquer entre elles puisqu’elles ont le même identifiant réseau.

La page [Exemples dans le contexte d’un avatar](index.md#current-state-on-402-preview3-wasm44) recense les appels qui fonctionnent dans un script d’avatar.

## Bascule sans script dans Advanced Settings [#without-a-script-advanced-settings-toggle]

Cette méthode suffit pour afficher ou masquer des objets sans écrire de code, quel que soit le nombre d’accessoires.

Sélectionnez le GameObject racine de l’avatar, puis ouvrez le composant `CVR Avatar`. Dépliez la section **Advanced Settings** et ajoutez une entrée de type **Toggle**. Nommez-la, par exemple `Hat`, et laissez l’option **Default Value** désactivée si le chapeau doit être masqué au départ. Dans **Autogeneration Options**, ajoutez le chapeau à **GameObject Targets**. Répétez l’opération pour chaque accessoire, puis cliquez sur **Create Controller** pour que le CCK génère les couches et les paramètres de l’Animator.

En jeu, la bascule figure dans la section Advanced Settings de l’avatar, accessible depuis le Quick Menu. Comme le jeu synchronise le paramètre, tous les joueurs voient le même état, y compris ceux qui rejoignent l’instance plus tard. Pour afficher un seul accessoire à la fois, choisissez le type **Dropdown** et prévoyez une option par accessoire.

## Bascule par script sur un prop à porter [#with-a-script-a-wearable-accessory-prop]

Utilisez un script pour faire défiler les accessoires à l’aide d’un bouton ou d’un minuteur, ou pour réagir aux actions d’autres joueurs. Le contexte de propriétaire du prop vaut `Self` sur le client du joueur qui l’a fait apparaître et `Other` sur les autres clients. Sur chacun d’eux, `SetActive` peut agir sur les GameObjects enfants du prop, et toutes les copies partagent le même identifiant réseau.

### Configuration de la hiérarchie du prop [#scene-setup-prop-hierarchy]

Créez un GameObject racine vide muni d’un composant `CVR Spawnable` et placez-y les accessoires (chapeaux, lunettes, queue) comme enfants. Laissez-les inactifs au moment de l’envoi du contenu, puisque le script active celui qui correspond à l’indice sélectionné. Ajoutez le composant `CVR Attachment` à la racine, choisissez Bone dans le champ **Attachment Type** et Head dans **Bone Type**, ou sélectionnez l’os auquel correspondent les accessoires. Ajoutez un collider et un composant `CVR Pickup Object` afin que le joueur puisse saisir le prop et le déposer sur cet os. Ajoutez enfin le composant `AccessoryToggle` à la racine et renseignez `accessories[]`.

Après avoir fait apparaître le prop, saisissez-le et maintenez-le au niveau de l’os pour le fixer. Le prop suit alors l’avatar sur tous les clients.

### Extrait du script [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Détection de l’appui dans le script [#why-the-press-is-detected-by-hand]

Dans le module actuel du CCK, `WasPressedThisFrame` et `WasReleasedThisFrame` renvoient tous deux vrai dès que l’état du bouton change, aussi bien à l’appui qu’au relâchement. La sélection avancerait donc deux fois pour un seul appui. Le script mémorise l’état du bouton à l’image précédente dans `_wasDown` et ne change la sélection qu’au moment où le bouton passe à l’état enfoncé. La section sur les [limites de la lecture des commandes](/wasm/api/cvr-input/#caveats-in-module-0086) détaille ce comportement.

### Lecture des commandes sur le client à l’origine du prop [#why-only-the-spawner-reads-input]

Dans chaque VM, `CVRInput` représente les commandes du joueur local. Sur un client distant, un appui sur le bouton de sprint provient donc du joueur de ce client. `Update` s’arrête aussitôt si le contexte de propriétaire ne vaut pas `Self`, ce qui réserve le contrôle des accessoires au joueur qui a fait apparaître le prop.

### Vérification de l’expéditeur [#why-verify-the-sender]

Tous les clients peuvent envoyer `MSG_SET_INDEX`, mais une copie du prop ne l’accepte que si l’expéditeur correspond au joueur renvoyé par `Prop.GetCurrentProp().GetSpawner()`. Les autres joueurs ne peuvent donc pas modifier la sélection.

### Synchronisation à la demande des copies distantes [#why-viewers-ask-for-the-state]

La copie d’un joueur qui rejoint l’instance après la dernière diffusion a manqué la mise à jour. Elle lance donc elle-même la synchronisation en envoyant `MSG_REQUEST` depuis `Start` au joueur qui a fait apparaître le prop, lequel répond uniquement au demandeur. Comme la requête part de la VM du demandeur, elle ne peut arriver qu’une fois cette VM en mesure de recevoir la réponse.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Lisez le contexte de propriétaire une seule fois, dans `Start`, et servez-vous-en pour déterminer si le script doit traiter les commandes du joueur. Choisissez le mode `Reliable`, car une mise à jour d’apparence manquée se remarque et coûte peu à retransmettre. À chaque `MSG_SET_INDEX`, vérifiez l’expéditeur et ramenez l’indice dans les limites permises avant de l’utiliser. L’attribut `[WasmSerialized]` de `activeIndex` permet au script de retrouver en jeu l’accessoire de départ choisi dans l’Inspector. Le marquage de `Cycle` par `[ExternallyVisible]` permet aussi à un composant `CVR Interactable` ou à un bouton d’interface du prop d’appeler la méthode. L’appel ne prend effet que sur le client du joueur qui a fait apparaître le prop.

Dans la version actuelle du jeu, gardez ce script sur le prop, car sur la racine d’un avatar, `SetActive` lève une exception, la vérification du contexte de propriétaire échoue systématiquement et les messages du joueur qui porte l’avatar sont écartés. Le contrôle de portée interdit également d’activer ou de désactiver des objets extérieurs au prop. Limitez les envois aux appels de `Cycle` et aux réponses à une demande, sans envoi systématique à chaque `Update`, et évitez `Debug.Log` dans les parties du script qui s’exécutent fréquemment, puisque chaque message du journal entraîne un appel à l’hôte.

## Vérification dans le validateur [#validator]

Collez le script dans le [validateur](../../validator.mdx) et sélectionnez le contexte **Prop**, puisque le script n’utilise aucun appel réservé aux mondes. Dans le contexte **Avatar**, le validateur signale que `GameObject.SetActive` lève une exception, ce qui explique le choix d’un prop.

## Variantes de la bascule [#extending-it]

Pour gérer des tenues nommées, remplacez `int activeIndex` par un numéro de tenue associé à un groupe de GameObjects enfants. Pour changer d’accessoire d’un geste, lisez `CVRInput.GripLeft` et `CVRInput.GripRight`, puis appelez `Cycle` lorsque les commandes correspondent à la combinaison choisie. Pour associer un son à chaque accessoire, utilisez le composant `AudioSource` d’un GameObject enfant pour jouer un son ponctuel lors de l’appel d’`Apply`.

## Code source complet [#full-source]

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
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
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Documentation connexe [#related]

La page [Exemples dans le contexte d’un avatar](/wasm/examples/avatar/) répertorie les appels possibles depuis un avatar dans la version actuelle du jeu, tandis que le [guide des scripts de props](/wasm/prop-scripting/) décrit les commandes et la gestion de la propriété des props. L’exemple [Lancer de dés](/wasm/examples/prop/dice-roller/) reprend le même mécanisme de synchronisation à la demande. Les règles de lecture et d’écriture des commandes figurent dans [Commandes de CVR](../../api/cvr-input.md), et le modèle d’accès est décrit dans [Autorisations](../../permissions.md).
