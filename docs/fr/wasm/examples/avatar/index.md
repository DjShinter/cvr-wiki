---
title: Exemples dans le contexte d’un avatar
description: "Les appels WASM disponibles dans les scripts d’avatar avec la version actuelle du jeu et les techniques à employer lorsque ces appels ne suffisent pas."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Un script d’avatar s’exécute sur tous les clients qui chargent l’avatar, y compris celui du joueur qui le porte. Comme les modules d’avatar partagent les liaisons des props, `FileStorage`, `WorldPermissions`, `WorldSettings` et `World` y sont des implémentations vides. La principale limite, dans la version actuelle du jeu, tient à l’absence de contexte de script à la racine des avatars. Tout appel soumis à un contrôle d’accès lève donc une exception. Consultez la section suivante avant d’écrire un script pour un avatar.

## Prise en charge dans la version 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

Dans la version actuelle du jeu (build 27217775 du 8 décembre 2026, branche public-scripting, version stable 2026.4.0 avec prise en charge des scripts), `CVRScriptContext` attribue des contextes aux racines `CVRSpawnable` (props) et `CVRWorld` (mondes) uniquement. À la racine d’un avatar (`CVRAvatar`), le contexte d’objet comme le contexte de propriétaire vaut `None`. Toute liaison soumise à un contrôle d’accès lève donc une `WasmAccessDeniedException`, puisque `None` ne correspond à aucun contexte de propriétaire exigé, même `Any`.

Tous les membres Unity sont soumis à ce contrôle, à l’exception de `Debug.Log*`, `Object.ToString` et `Object.GetHashCode`. Des appels comme `transform.position`, `Time.time` et `GetComponent` lèvent donc une exception, tout comme les appels CVR contrôlés tels que `Player.GetUsername`, `LocalPlayer.Respawn` et `Avatar.SetCollisionExcludeLayers`. Comme les objets de l’avatar ne relèvent pas de la portée `Self`, une écriture sur un de ses propres GameObjects enfants, par exemple avec `GameObject.SetActive`, est refusée. `WasmUtils.GetOwnerContext()` renvoie `None` sur tous les clients, à la place de `Self` sur le client du joueur qui porte l’avatar ou de `Other` sur les clients distants.

Les appels qui échappent au contrôle d’accès restent utilisables. Cela comprend `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, les autres méthodes de lecture de `Player`, `Avatar`, `AvatarPoint`, `Prop` et `Portal`, l’accès à `LocalPlayer.PlayerObject`, les méthodes de lecture de `LocalPlayer.CharacterController` et la lecture de `CVRInput`. En comparant `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject`, le script peut déterminer si le joueur local porte l’avatar, puisque ces deux accès ne font l’objet d’aucun contrôle.

Les appels à `Networking` s’exécutent, mais leur portée est limitée par le calcul de l’identifiant réseau, qui dépend du nom de l’objet racine. L’objet joueur s’appelle `_PLAYERLOCAL` sur le client du joueur qui porte l’avatar et porte son identifiant utilisateur sur les autres clients. Sa copie de l’avatar a donc un identifiant réseau différent de celui des copies distantes, ce qui bloque les messages dans les deux sens entre sa copie et les autres. La page [Réseau](/wasm/networking/#batching-and-flushing) détaille l’utilisation de cet identifiant.

Chaque fiche de la [référence des types](/wasm/api/types/) précise quels membres fonctionnent dans un script d’avatar. Vérifiez le fonctionnement des scripts d’avatar sur le client actuel avant de vous en servir. La suite de la page et les exemples décrivent le comportement prévu lorsque le jeu attribuera des contextes aux avatars.

## Fonctionnement prévu des scripts d’avatar [#what-avatar-scripts-are-meant-to-do]

Le fonctionnement décrit ici suppose que les avatars disposent d’un contexte de script. Dans la version actuelle du jeu, ces appels sur la hiérarchie lèvent une exception et `WasmUtils.GetOwnerContext()` renvoie `None` sur chaque client.

Dans le fonctionnement prévu, un script d’avatar peut lire et modifier sa propre hiérarchie, de `transform` aux objets enfants de type `GameObject` et à leurs composants. Il peut réagir aux événements du cycle de vie d’Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`), ainsi qu’aux déclenchements et aux collisions de ses propres colliders. Parmi les événements de jeu auxquels il peut s’abonner figurent `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (émis lorsque l’instance change de propriétaire, même si `Networking.GetInstanceOwner()` ne renvoie aucun joueur dans la version actuelle du jeu) et `OnInputReady`.

Le script reconnaît le joueur qui porte l’avatar grâce à `WasmUtils.GetOwnerContext()`, qui est censé renvoyer `Self` sur le client de ce joueur et `Other` sur les clients distants. Le script envoie et reçoit ses messages réseau par `WasmScripting.Networking`, même si, dans la version actuelle du jeu, la copie du joueur qui porte l’avatar ne peut pas communiquer avec les copies distantes. Les commandes lues par `CVR.CVRInput` sont toujours celles du joueur local, tandis que les écritures via `CVRInput.Set*` ne prennent effet que dans les VM de monde.

## Limites des scripts d’avatar [#what-avatar-scripts-cannot-do]

Faute de liaisons pour `FileStorage`, `WorldPermissions`, `WorldSettings` et `World` dans les avatars, les appels correspondants restent sans effet sans signaler d’erreur. Les scripts d’avatar n’ont pas non plus accès aux types Unity réservés aux mondes (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). La seule surcharge de `Graphics.DrawMeshInstanced` présente dans l’éditeur de liens des props et le membre `RenderParams.lightProbeProxyVolume` sont soumis à un contrôle d’accès. Ils lèvent donc une exception dans les avatars, comme les membres portant les noms de Unity 2022 (`Rigidbody.velocity`, `PhysicMaterial` et les autres) qui fonctionnent désormais dans les props.

Un script d’avatar ne peut modifier que les objets qui relèvent de sa propre racine, car les autres échouent au contrôle de portée. Il ne reçoit jamais `OnWorldPermissionsChanged`, puisque l’événement n’est émis que dans les VM de monde.

## Solutions de contournement [#working-with-these-limits]

Dans la version actuelle du jeu, `WasmUtils.GetOwnerContext()` renvoie `None` dans un script d’avatar, ce qui rend la condition `== Self` toujours fausse. Pour déterminer si le joueur local porte l’avatar, comparez `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject` une seule fois, dans `Start`, puis mémorisez le résultat.

Confiez de préférence à un prop tout ce qui doit modifier l’apparence ou se synchroniser entre clients. Une fois fixé à l’avatar par le composant `CVR Attachment`, le prop peut appeler `SetActive` sur ses propres GameObjects enfants et synchroniser son état entre clients. Pour une simple bascule, la section Advanced Settings de l’avatar suffit, sans script.

Le code qui gère l’apparence s’exécute sur tous les clients, mais les opérations qui doivent avoir lieu une seule fois relèvent du joueur qui porte l’avatar. Servez-vous de la comparaison ci-dessus pour réserver les opérations coûteuses ou celles qui font autorité au client de ce joueur. Appliquez le même principe aux commandes. Sur un client distant, `CVRInput` lit les commandes d’un autre joueur, de sorte que seul le client du joueur qui porte l’avatar doit agir sur ces valeurs.

Reliez l’interface à des méthodes `public` marquées `[ExternallyVisible]` au moyen d’appels persistants d’événements Unity. Appliquez `[WasmSerialized]` aux champs privés dont la valeur est réglée dans l’Inspector, par exemple l’état d’une bascule ou l’indice d’un accessoire.

## Erreurs courantes [#common-mistakes]

Les contrôles de portée empêchent un script d’avatar de modifier l’état d’un monde. Garder une référence aux Transform d’un autre contenu ne permet pas de les modifier, pour la même raison. Même leur lecture reste soumise au masque de portée de chaque liaison.

En l’absence d’API de stockage pour les avatars, l’état subsiste seulement tant que l’avatar reste chargé. Le jeu ne transmet pas non plus `OnApplicationQuit`, `OnGUI` ni `OnApplicationFocus` à ces scripts. La page [Événements](/wasm/events/) indique à quels événements un script d’avatar peut s’abonner.

## Exemple de bascule d’accessoires [#included-in-this-book]

La page [Bascule des accessoires de l’avatar](/wasm/examples/avatar/accessory-toggle/) montre comment afficher ou masquer des accessoires dans la version actuelle du jeu, soit avec une bascule sans script dans la section Advanced Settings, soit avec un script sur un prop fixé à l’avatar qui synchronise la sélection sur tous les clients.

## Documentation connexe [#related]

La page [Autorisations](/wasm/permissions/) décrit le modèle d’accès. La page [Réseau](/wasm/networking/) explique comment joindre les autres clients, et la page [Commandes de CVR](/wasm/api/cvr-input/) détaille les règles de lecture et d’écriture des commandes.
