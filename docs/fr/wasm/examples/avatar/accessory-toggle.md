---
title: "Avatar : afficher ou masquer les accessoires"
description: "Deux façons de gérer les accessoires d’un avatar dans la version actuelle du jeu, avec une bascule Advanced Settings sans script ou un prop équipé d’un script qui synchronise l’accessoire affiché."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Dans la version actuelle du jeu, un script placé sur un avatar ne peut afficher ni masquer ses objets. Cet exemple présente deux solutions qui fonctionnent. Sans script, une bascule dans les Advanced Settings du composant `CVR Avatar` change l’état de l’accessoire et le jeu le synchronise. Avec un script, vous placez les accessoires dans un prop qui se fixe à l’avatar. Le joueur qui a fait apparaître le prop fait défiler les accessoires avec le bouton de sprint, le choix est envoyé en mode `Reliable` et chaque client qui charge le prop plus tard lui demande l’état actuel.

## Pourquoi le script est placé sur un prop

Dans la version actuelle du jeu, trois limites empêchent un script d’avatar d’afficher ou de masquer les accessoires. Chacune suffit à bloquer le changement.

Une racine d’avatar ne reçoit aucun contexte de propriétaire. Chaque membre qui effectue un contrôle d’accès lève donc une `WasmAccessDeniedException`. `GameObject.SetActive`, `Renderer.enabled` et `transform` font tous ce contrôle, ce qui empêche le script de modifier ses propres enfants.

Ensuite, `WasmUtils.GetOwnerContext()` renvoie `None` sur tous les clients. Le script ne peut donc pas s’en servir pour reconnaître le joueur qui porte l’avatar. Il peut en revanche comparer `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject`, puisque ces deux appels ne font aucun contrôle d’accès.

Enfin, les messages du joueur qui porte l’avatar n’atteignent jamais les autres copies de l’avatar. Chaque VM reçoit un identifiant réseau qui dépend du nom de son objet racine. Pour les autres clients, votre avatar se trouve sous un objet joueur qui porte votre identifiant utilisateur. Sur votre client, l’objet s’appelle `_PLAYERLOCAL`. Votre copie obtient donc un identifiant réseau différent de celui des autres copies. Les lots de messages émis par votre client portent cet identifiant. Les autres clients les ignorent ou les transmettent au script de leur propre avatar, s’il en a un. Les copies distantes de votre avatar peuvent tout de même communiquer entre elles, car elles partagent un identifiant.

La page [Exemples dans le contexte d’un avatar](index.md#current-state-on-402-preview3-wasm44) répertorie les appels disponibles dans un avatar.

## Sans script, avec une bascule Advanced Settings

Si vous voulez simplement afficher ou masquer des objets, utilisez cette méthode. Elle fonctionne quel que soit le nombre d’accessoires et ne demande aucun code.

Sélectionnez la racine de l’avatar et ouvrez le composant `CVR Avatar`. Dépliez **Advanced Settings** et ajoutez une entrée de type **Toggle**. Donnez-lui un nom, par exemple `Hat`, et laissez **Default Value** désactivé si le chapeau doit être masqué au départ. Sous **Autogeneration Options**, ajoutez le chapeau à **GameObject Targets**. Répétez l’opération pour chaque accessoire, puis cliquez sur **Create Controller** pour que le CCK crée les couches et les paramètres de l’Animator.

En jeu, la bascule apparaît dans les Advanced Settings de l’avatar, dans le Quick Menu. Le jeu synchronise le paramètre pour que tous les joueurs voient le même état, y compris ceux qui arrivent plus tard. Si vous souhaitez afficher un seul accessoire à la fois, utilisez une entrée **Dropdown** avec une option par accessoire.

## Avec un script sur un prop à porter

Utilisez un script si vous voulez faire défiler les accessoires avec un bouton ou à intervalles réguliers, ou réagir à d’autres joueurs. Le prop reçoit le contexte de propriétaire `Self` sur le client du joueur qui l’a fait apparaître et `Other` ailleurs. `SetActive` fonctionne sur les enfants du prop sur chaque client, et toutes les copies du prop partagent le même identifiant réseau.

### Configuration de la scène (hiérarchie du prop)

Créez une racine vide avec un composant `CVR Spawnable`, puis placez les accessoires (chapeaux, lunettes ou queue) sous cette racine. Laissez-les inactifs à l’envoi du contenu. Le script active l’accessoire correspondant à l’indice sélectionné. Ajoutez un `CVR Attachment` à la racine et réglez **Attachment Type** sur Bone et **Bone Type** sur Head (ou sur l’os qui convient). Ajoutez un collider et un `CVR Pickup Object` pour pouvoir saisir le prop et le déposer sur cet os. Ajoutez ensuite le composant `AccessoryToggle` à la racine et renseignez `accessories[]`.

Une fois le prop apparu, saisissez-le et maintenez-le au niveau de l’os pour le fixer. Il suit ensuite votre avatar sur tous les clients.

### Extraits du code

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

### Pourquoi détecter l’appui dans le script

Dans le module CCK actuel, `WasPressedThisFrame` et `WasReleasedThisFrame` renvoient tous deux vrai à chaque changement d’état du bouton, à l’appui puis au relâchement. Un seul appui ferait donc avancer la sélection de deux crans. Le script conserve l’état de l’image précédente dans `_wasDown` et agit seulement à l’image où vous appuyez. La section sur les [limites des commandes de CVR](/wasm/api/cvr-input/#caveats-in-module-0086) donne plus de détails.

### Pourquoi seul le joueur qui a fait apparaître le prop lit les commandes

Dans chaque VM, `CVRInput` contient les commandes de l’utilisateur local. Sur un client distant, un appui sur le bouton de sprint correspond donc au joueur de ce client. `Update` se termine aussitôt si le contexte de propriétaire diffère de `Self`. Seul le joueur qui a fait apparaître le prop peut ainsi changer les accessoires avec ses commandes.

### Pourquoi vérifier l’expéditeur

N’importe quel client peut envoyer `MSG_SET_INDEX`. Chaque copie accepte ce message uniquement de `Prop.GetCurrentProp().GetSpawner()`, ce qui empêche les autres joueurs de changer vos accessoires.

### Pourquoi les autres clients demandent l’état

Si un autre joueur charge le prop après votre dernier envoi, son client ne reçoit pas cette mise à jour. Sa copie envoie `MSG_REQUEST` au joueur qui a fait apparaître le prop dès que `Start` s’exécute. Ce dernier répond uniquement au joueur qui en a fait la demande. La requête part de la VM du demandeur, donc celle-ci est déjà prête à recevoir la réponse.

## Conseils et erreurs courantes

Lisez le contexte de propriétaire une seule fois dans `Start` et utilisez-le pour filtrer les commandes. Envoyez les mises à jour en mode `Reliable`. Une mise à jour d’apparence manquée se remarque facilement et sa retransmission coûte peu. Vérifiez l’expéditeur de chaque `MSG_SET_INDEX` et bornez l’indice avant de l’utiliser. L’attribut `[WasmSerialized]` sur `activeIndex` conserve en jeu le choix de l’accessoire initial dans l’Inspector. Comme `Cycle` est marqué `[ExternallyVisible]`, un `CVR Interactable` ou un bouton d’interface sur le prop peut l’appeler. L’appel n’a d’effet que sur le client du joueur qui a fait apparaître le prop.

Dans la version actuelle du jeu, laissez ce script sur le prop. Sur la racine d’un avatar, `SetActive` lève une exception, le contrôle du propriétaire échoue systématiquement et les messages émis par le joueur qui porte l’avatar sont ignorés. Le contrôle de portée empêche aussi d’activer ou de désactiver des objets en dehors du prop. Espacez les envois. Le script envoie des messages depuis `Cycle` ou en réponse à une demande et n’envoie rien à chaque `Update`. Évitez `Debug.Log` dans le code exécuté fréquemment, car chaque message du journal est un appel à l’hôte.

## Validateur

Collez le script dans le [validateur](../../validator.mdx) et sélectionnez le contexte **Prop**. Le script ne fait aucun appel réservé aux mondes. Si vous passez au contexte **Avatar**, le validateur signale que `GameObject.SetActive` lève une exception. C’est pour cette raison que le script se trouve sur un prop.

## Aller plus loin

Pour gérer des tenues nommées, remplacez `int activeIndex` par un numéro de tenue qui désigne un groupe d’objets enfants. Pour changer d’accessoire par geste, lisez `CVRInput.GripLeft` et `CVRInput.GripRight` et appelez `Cycle` sur la combinaison de votre choix. Pour associer un son à chaque accessoire, déclenchez un son ponctuel sur un enfant doté d’un `AudioSource` dans `Apply`.

## Code source complet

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

## Voir aussi

La page [Exemples dans le contexte d’un avatar](/wasm/examples/avatar/) répertorie les appels disponibles dans la version actuelle du jeu. Le [guide des scripts de props](/wasm/prop-scripting/) explique les commandes et la propriété des props. L’exemple [Lancer de dés](/wasm/examples/prop/dice-roller/) utilise le même mécanisme de synchronisation à la demande. Pour les règles de lecture et d’écriture des commandes, consultez [Commandes de CVR](../../api/cvr-input.md). Pour le modèle d’accès, consultez [Autorisations](../../permissions.md).
