---
title: "Avatar : bascule des accessoires"
description: "Deux façons d’afficher ou de masquer les accessoires d’un avatar dans la version actuelle du jeu : une bascule sans script dans Advanced Settings ou un prop à porter dont le script fait défiler les accessoires et synchronise les clients qui l’exécutent."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Cet exemple permet d’afficher ou de masquer des accessoires sur un avatar, comme un chapeau, des lunettes ou une queue. Dans la version actuelle du jeu, un script placé sur l’avatar lui-même ne peut pas le faire. Deux solutions fonctionnent néanmoins : une bascule dans Advanced Settings sur l’avatar, sans aucune ligne de code, ou un prop à porter sur l’avatar dont le script fait défiler les accessoires avec le bouton de sprint et synchronise les clients qui l’exécutent.

## Limites des scripts placés sur l’avatar [#why-the-script-is-not-on-the-avatar]

Dans la version actuelle du jeu, trois restrictions empêchent un script d’avatar de basculer l’affichage des accessoires. Chacune suffirait à elle seule.

Premièrement, tous les appels qui lisent ou modifient un objet Unity échouent dans un script d’avatar, y compris sur les propres enfants de l’avatar. `GameObject.SetActive`, `Renderer.enabled` et `transform` lèvent tous une exception dont le message précise la cause, par exemple `requires Self scope, the target object is ExternalContent.` pour une écriture ou `requires Any owner context, this script runs as None.` pour une lecture.

Deuxièmement, `WasmUtils.GetOwnerContext()` renvoie `None` sur tous les clients et ne permet donc pas de distinguer le joueur qui porte l’avatar des autres joueurs. La comparaison d’`Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject` fonctionne, en revanche.

Troisièmement, les messages réseau échangés entre la copie de l’avatar sur le client du joueur qui le porte et toutes les autres copies n’arrivent jamais, dans les deux sens. Les copies présentes sur les clients de deux autres joueurs peuvent communiquer entre elles, mais le joueur qui porte l’avatar et qui devrait choisir les accessoires ne le peut pas.

Les [exemples dans le contexte d’un avatar](index.md#what-runs-on-an-avatar-today) répertorient les appels encore disponibles dans un script d’avatar.

## Bascule sans script dans Advanced Settings [#without-a-script-advanced-settings-toggle]

Pour simplement afficher ou masquer des objets, utilisez cette méthode. Elle convient à un nombre quelconque d’accessoires, ne nécessite aucun code et fonctionne aussi sur la branche par défaut du jeu.

1. Sélectionnez la racine de l’avatar et ouvrez le composant `CVR Avatar`.
2. Développez Advanced Settings et ajoutez une entrée. Choisissez le type Toggle, donnez-lui un nom comme `Hat` et laissez Default Value désactivé si le chapeau doit être masqué au départ.
3. Sous Autogeneration Options, ajoutez le chapeau à GameObject Targets.
4. Répétez l’opération pour chaque accessoire, puis cliquez sur Create Controller afin que le CCK génère les couches et les paramètres de l’Animator.

En jeu, la bascule apparaît dans la rubrique Advanced Settings de l’avatar, dans le menu rapide. Le jeu synchronise le paramètre pour que tous les joueurs voient le même état, y compris ceux qui rejoignent l’instance plus tard. Si un seul accessoire doit apparaître à la fois, utilisez plutôt une entrée Dropdown avec une option par accessoire.

## Bascule par script sur un prop à porter [#with-a-script-a-wearable-accessory-prop]

Utilisez un script pour ajouter une logique particulière, par exemple faire défiler les accessoires avec un bouton, un minuteur ou réagir aux autres joueurs. Le prop dispose ici de toutes les fonctionnalités qui font défaut à l’avatar. `WasmUtils.GetOwnerContext()` renvoie `Self` sur le client du joueur qui a fait apparaître le prop et `Other` partout ailleurs. `SetActive` fonctionne sur les propres enfants du prop sur chaque client, et toutes les copies du même prop reçoivent les messages envoyés par les autres.

Seuls les joueurs dont le filtre de contenu Scripts autorise le script du prop voient la sélection. Avec le filtre par défaut, cela concerne le joueur qui a fait apparaître le prop et ses amis. Les autres clients ne disposent d’aucune copie du script et affichent le prop tel qu’il a été compilé, avec tous les accessoires inactifs. Pour que les joueurs qui ne figurent pas parmi les amis voient l’accessoire, utilisez la bascule dans Advanced Settings décrite plus haut.

### Configuration de la scène du prop [#scene-setup-prop]

1. Créez un GameObject vide à la racine du prop et ajoutez un composant `CVR Spawnable`.
2. Placez les accessoires parmi ses enfants et laissez-les inactifs. Le script active celui qui est sélectionné.
3. Ajoutez un composant `CVR Attachment` à la racine. Réglez Attachment Type sur Bone, Bone Type sur Head (ou sur l’os auquel les accessoires sont destinés) et choisissez une faible valeur pour Max Attachment Distance, afin que le prop ne se fixe à l’avatar que lorsqu’il est tenu près de cet os.
4. Ajoutez un collider et un composant `CVR Pickup Object` à la racine pour rendre le prop saisissable.
5. Ajoutez un composant `CVR Interactable` avec une action pour le déclencheur `OnPickupDrop` dont l’opération Method Call appelle `CVRAttachment.Attach`, ainsi qu’une action pour `OnPickupGrab` qui appelle `CVRAttachment.DeAttach`. La page [CVR Attachment](/cck/components/cvr-attachment) explique les champs.
6. Ajoutez le composant `AccessoryToggle` à la racine et glissez les accessoires dans `Accessories`. Le champ `Active Index` désigne l’accessoire affiché lors de l’apparition du prop, avec `-1` pour ne rien afficher.

Une fois le prop apparu en jeu, saisissez-le, tenez-le près de la tête et relâchez-le. Il suit ensuite l’avatar sur tous les clients.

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

`CVRInput.GetButtonDown` renvoie vrai tant que le bouton est maintenu enfoncé, alors que `Input.GetButtonDown` de Unity ne renvoie vrai que sur l’image où le bouton est enfoncé. Dans le module actuel du CCK, `CVRInput.WasPressedThisFrame` et `WasReleasedThisFrame` renvoient tous deux vrai à chaque changement d’état du bouton, à l’appui puis au relâchement. Un seul appui bref ferait donc défiler deux accessoires. Le script conserve l’état de l’image précédente dans `_wasDown` et agit uniquement sur l’image de l’appui. L’expression `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` produit le même résultat sans champ supplémentaire. La rubrique [Limites de CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) détaille ce comportement.

### Lecture des commandes sur le client à l’origine du prop [#why-only-the-spawner-reads-input]

`CVRInput` contient toujours les commandes du joueur local sur le client considéré. Ainsi, sur le client d’un autre joueur, un appui sur le bouton de sprint correspond à un appui de cet autre joueur. `Update` s’interrompt immédiatement sauf si le script s’exécute sur le client du joueur qui a fait apparaître le prop, de sorte que lui seul commande les accessoires.

### Vérification de l’expéditeur [#why-verify-the-sender]

N’importe quel client peut envoyer `MSG_SET_INDEX`. Chaque copie accepte ce message uniquement s’il provient du joueur renvoyé par `Prop.GetCurrentProp().GetSpawner()`, ce qui empêche les autres joueurs de modifier les accessoires.

### Synchronisation à la demande des copies distantes [#why-viewers-ask-for-the-state]

Un joueur qui rejoint l’instance plus tard charge le prop après la dernière diffusion et n’a donc pas reçu le message. Pour éviter d’avoir à deviner quand son client est prêt, sa copie envoie `MSG_REQUEST` au joueur qui a fait apparaître le prop depuis `Start`. Celui-ci répond uniquement au demandeur. Comme la demande provient de la copie du nouvel arrivant elle-même, elle ne peut arriver qu’une fois cette copie en cours d’exécution et en mesure de recevoir la réponse.

## Essai en jeu [#test-it]

Dans la version actuelle du jeu, Build & Test ne fait pas apparaître les props (ChilloutVR affiche « Loading local test prop », puis rien n’apparaît). Envoyez donc le prop. Le faire apparaître et le fixer à l’avatar sur le client local suffit pour vérifier que le bouton de sprint fait défiler les accessoires. Pour tester la synchronisation, rejoignez une instance avec un second client (un autre joueur ou un second compte), puis faites apparaître le prop et fixez-le à l’avatar sur le premier client. Pour que le deuxième client exécute le script du prop, son joueur doit être ami avec celui qui l’a fait apparaître ou avoir réglé le filtre Scripts des props sur Show.

1. Appuyez sur le bouton de sprint sur le client qui a fait apparaître le prop. L’accessoire change sur les deux clients.
2. Appuyez sur le bouton de sprint sur le second client. Rien ne change, car seules les commandes du joueur qui a fait apparaître le prop sont prises en compte.
3. Faites quitter puis rejoindre l’instance au second client. Sa copie demande l’accessoire actuel et l’affiche.

Si rien ne se produit, ouvrez le journal du jeu (voir [Journaux du jeu](/logs/)) et recherchez les exceptions levées par le script.

## Conseils et erreurs courantes [#tips-and-common-mistakes]

Lisez le contexte de propriétaire une seule fois dans `Start` et utilisez-le comme condition pour lire les commandes. Envoyez les messages en mode `Reliable`, car la perte d’une mise à jour cosmétique se remarque facilement et son renvoi coûte peu. Vérifiez l’expéditeur de chaque `MSG_SET_INDEX` et bornez l’indice avant de l’utiliser. L’attribut `[WasmSerialized]` sur `activeIndex` permet de retrouver en jeu l’accessoire de départ choisi dans l’Inspector. La méthode `Cycle` porte l’attribut `[ExternallyVisible]`. Un composant `CVR Interactable` ou un bouton d’interface sur le prop peut donc également l’appeler, mais seul l’appel du joueur qui a fait apparaître le prop prend effet.

Dans la version actuelle du jeu, évitez de déplacer ce script à la racine de l’avatar. `SetActive` lève une exception, la vérification du propriétaire ne réussit jamais et les messages du joueur qui porte l’avatar n’atteignent personne. Les bascules d’objets situés en dehors du prop échouent également, car un script de prop ne peut modifier que les objets de son propre prop. Limitez la fréquence des envois (le script envoie des messages uniquement depuis `Cycle` et en réponse à une demande, jamais à chaque `Update`) et évitez `Debug.Log` dans le code exécuté à chaque image.

## Vérification dans le validateur [#validator]

Collez le script dans le [validateur](../../validator.mdx) et sélectionnez le contexte Prop, car aucun appel du script n’est réservé aux mondes. Si le contexte Avatar est sélectionné, le validateur signale que `GameObject.SetActive` lève une exception, ce qui explique justement la présence du script sur un prop.

## Variantes de la bascule [#extending-it]

Pour des tenues portant un nom, remplacez `int activeIndex` par un numéro de tenue associé à des groupes d’enfants. Pour une bascule par geste, lisez `CVRInput.GripLeft` et `CVRInput.GripRight`, puis appelez `Cycle` lorsque la combinaison choisie est détectée. Pour associer un son à chaque accessoire, jouez un son unique depuis un composant enfant `AudioSource` dans `Apply`.

## Code source complet [#full-source]

Le script est destiné aux props. Il est également disponible au téléchargement sous [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

Les [exemples dans le contexte d’un avatar](/wasm/examples/avatar/) répertorient les appels actuellement disponibles dans les scripts d’avatar. Le [guide des scripts de props](/wasm/prop-scripting/) décrit les commandes et la propriété des props. L’exemple de [lancer de dés](/wasm/examples/prop/dice-roller/) utilise la même synchronisation à la demande. Pour les règles de lecture et d’écriture des commandes, consultez [CVR Input](../../api/cvr-input.md), et pour le modèle d’accès, la page [Autorisations](../../permissions.md).
