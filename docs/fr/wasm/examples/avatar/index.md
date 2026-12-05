---
title: Exemples dans le contexte d’un avatar
description: "Les possibilités et les limites des scripts WASM sur les avatars dans la version actuelle du jeu, et les solutions de contournement."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Un script d’avatar s’exécute sur tous les clients qui chargent l’avatar, y compris celui du joueur qui le porte. Les modules d’avatar utilisent les mêmes liaisons que les props. `FileStorage`, `WorldPermissions`, `WorldSettings` et `World` y sont donc des implémentations vides. Dans la version actuelle du jeu, les racines d’avatar n’ont aucun contexte de script et tout appel qui effectue un contrôle d’accès lève une exception. Lisez la section suivante avant de compiler un script pour un avatar.

## État actuel dans la version 4.0.3-Preview.2-WASM

Dans la version actuelle du jeu, `CVRScriptContext` attribue des contextes uniquement aux racines `CVRSpawnable` (props) et `CVRWorld` (mondes). Une racine d’avatar (`CVRAvatar`) reçoit `None` à la fois comme contexte d’objet et comme contexte de propriétaire. Toute liaison qui effectue un contrôle d’accès lève donc une `WasmAccessDeniedException`, car `None` ne satisfait aucune exigence de propriétaire, pas même `Any`.

Ce contrôle concerne tous les membres Unity à l’exception de `Debug.Log*`, `Object.ToString` et `Object.GetHashCode`. Ainsi, `transform.position`, `Time.time` et `GetComponent` lèvent tous une exception, de même que les appels CVR soumis au contrôle, comme `Player.GetUsername`, `LocalPlayer.Respawn` et `Avatar.SetCollisionExcludeLayers`. Les objets dans l’avatar n’entrent pas dans la portée `Self`, donc les écritures sur ses propres enfants, comme `GameObject.SetActive`, sont refusées. `WasmUtils.GetOwnerContext()` renvoie `None` sur le client du joueur qui porte l’avatar comme sur les clients distants, là où les valeurs prévues sont respectivement `Self` et `Other`.

Les appels sans contrôle d’accès fonctionnent. C’est le cas de `Debug.Log`, de `Networking.*`, de `Avatar.GetCurrentAvatar()`, de `Avatar.GetWearer()`, des autres méthodes de lecture de `Player`, `Avatar`, `AvatarPoint`, `Prop` et `Portal`, de `LocalPlayer.PlayerObject`, des méthodes de lecture de `LocalPlayer.CharacterController` et de la lecture de `CVRInput`. Vous pouvez identifier le joueur qui porte l’avatar en comparant `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject`, car aucun des deux appels ne fait de contrôle d’accès.

Les appels à `Networking` s’exécutent, mais l’identifiant réseau dépend du nom de l’objet racine. Le joueur qui porte l’avatar voit son objet joueur sous le nom `_PLAYERLOCAL`. Tous les autres clients utilisent son identifiant utilisateur comme nom. Sa copie de l’avatar reçoit donc un identifiant réseau différent de celui des autres copies. Les messages ne circulent dans aucun sens entre sa copie et les autres. La page [Réseau](/wasm/networking/#batching-and-flushing) explique le rôle de cet identifiant.

Chaque fiche de la [référence des types](/wasm/api/types/) indique les membres disponibles sur les avatars. Testez vos scripts d’avatar avec le client actuel avant de vous en servir. Le reste de cette page et les exemples décrivent le fonctionnement prévu une fois les contextes d’avatar pris en charge.

## Fonctionnement prévu des scripts d’avatar

Les opérations sur la hiérarchie décrites ci-dessous lèvent encore une exception dans la version actuelle du jeu, et `WasmUtils.GetOwnerContext()` renvoie `None` sur tous les clients.

Un script d’avatar peut lire et modifier sa propre hiérarchie, c’est-à-dire `transform`, les enfants de type `GameObject` et leurs composants. Il réagit aux événements du cycle de vie Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) ainsi qu’aux événements de déclenchement et de collision de ses propres colliders. Il peut aussi écouter des événements de jeu CVR comme `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (déclenché quand l’instance change de propriétaire, même si `Networking.GetInstanceOwner()` ne renvoie aucun joueur dans la version actuelle du jeu) et `OnInputReady`.

Pour distinguer le joueur qui porte l’avatar des autres, le script appelle `WasmUtils.GetOwnerContext()`, qui doit renvoyer `Self` sur le client de ce joueur et `Other` sur les clients distants. Il échange des messages réseau avec `WasmScripting.Networking`. Dans la version actuelle du jeu, ces messages ne circulent pas entre la copie du joueur qui porte l’avatar et les autres. Le script lit les commandes avec `CVR.CVRInput`. Les valeurs correspondent toujours aux commandes de l’utilisateur local, et les écritures via `CVRInput.Set*` prennent effet uniquement dans les VM de monde.

## Limites des scripts d’avatar

Les avatars n’ont pas de liaisons pour `FileStorage`, `WorldPermissions`, `WorldSettings` et `World`. Les appels correspondants restent sans effet et ne signalent aucune erreur. Les types Unity réservés aux mondes (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) sont également indisponibles.

Le contrôle de portée empêche un script d’avatar de modifier les objets situés en dehors de sa propre racine. Le script ne reçoit jamais `OnWorldPermissionsChanged`, qui se déclenche uniquement dans les VM de monde.

## Travailler avec ces limites

Dans la version actuelle du jeu, `WasmUtils.GetOwnerContext()` renvoie `None` sur un avatar. La condition `== Self` échoue donc toujours. Pour savoir qui porte l’avatar, comparez `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject` une seule fois dans `Start` et conservez le résultat.

Pour modifier l’apparence ou synchroniser un état, utilisez de préférence un prop. Un prop fixé à l’avatar avec `CVR Attachment` peut appeler `SetActive` sur ses propres enfants et se synchroniser entre clients. Pour une simple bascule, les Advanced Settings de l’avatar suffisent sans script.

Le code qui gère l’apparence s’exécute sur chaque client. Réservez les opérations coûteuses ou qui doivent s’exécuter une seule fois au client du joueur qui porte l’avatar, en utilisant le test ci-dessus. Faites de même pour les commandes. Sur un client distant, `CVRInput` correspond aux commandes de l’utilisateur de ce client. Seul le joueur qui porte l’avatar doit donc pouvoir agir sur lui avec ses commandes.

Reliez l’interface à des méthodes `public` marquées `[ExternallyVisible]` via des appels persistants de UnityEvents. Marquez avec `[WasmSerialized]` les champs privés qui contiennent un état réglé dans l’Inspector, comme un état de bascule ou un indice d’accessoire.

## Erreurs courantes

Les contrôles de portée empêchent un script d’avatar de modifier l’état d’un monde. Conserver des références aux Transform d’un autre contenu ne permet pas non plus de les modifier. Même leur lecture dépend du masque de portée de chaque liaison.

Les avatars n’ont pas d’API de stockage. Leur état est conservé seulement tant que l’avatar reste chargé. Les événements `OnApplicationQuit`, `OnGUI` et `OnApplicationFocus` ne sont pas transmis non plus. La page [Événements](/wasm/events/) répertorie ceux que vous pouvez écouter depuis un avatar.

## Exemple inclus

La page [Afficher ou masquer les accessoires](/wasm/examples/avatar/accessory-toggle/) explique comment gérer des accessoires dans la version actuelle du jeu. Vous pouvez utiliser une bascule Advanced Settings sans script ou un prop scripté fixé à l’avatar qui se synchronise chez tous les joueurs.

## Voir aussi

La page [Autorisations](/wasm/permissions/) décrit le modèle d’accès, la page [Réseau](/wasm/networking/) les échanges entre clients, et la page [Commandes de CVR](/wasm/api/cvr-input/) les règles de lecture et d’écriture des commandes.
