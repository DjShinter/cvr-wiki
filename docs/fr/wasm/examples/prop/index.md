---
title: Exemples de scripts WASM pour les props
description: "Les possibilités et les limites des scripts de prop, avec des exemples et des techniques adaptés à leur périmètre d’action."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Chaque client qui charge un prop exécute son script, et le contrôle de portée limite les modifications à la hiérarchie du prop. Les objets du monde, les avatars et les autres props sont donc hors de portée. Seul le client du joueur qui a fait apparaître le prop exécute le script avec le contexte de propriétaire `Self`, qui lui permet de détruire le prop. À la disparition du prop, le script perd tout son état.

## Possibilités des scripts de prop [#what-prop-scripts-can-do]

Un script de prop peut lire et modifier les objets de la hiérarchie du prop. Il reçoit les événements du cycle de vie et de la simulation physique de Unity, ainsi que des événements de jeu tels que `OnPlayerJoined`, `OnPropSpawned` et `OnPropDespawned`. Ses colliders lui transmettent `OnPlayerTriggerEnter(Player)` et les autres événements de déclenchement et de collision liés aux joueurs.

Appelez `Prop.GetCurrentProp().GetSpawner()` pour obtenir le joueur qui a fait apparaître le prop, ou testez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` pour savoir s’il s’agit du joueur local. Sur le client de ce joueur, le script peut détruire le prop auquel il appartient en appelant `Prop.Destroy()`.

Comme les props partagent les liaisons `LocalPlayer` et `LocalPlayer.CharacterController` avec les mondes, une plateforme de saut peut, par exemple, propulser le joueur local. Un script de prop peut aussi envoyer et recevoir des messages réseau avec `WasmScripting.Networking` et lire dans `CVR.CVRInput` les commandes de l’utilisateur sur ce client. Toutes les possibilités sont détaillées membre par membre, avec des exemples pour viser, détecter les clics et lancer un rayon, dans le [guide des scripts de prop](../../prop-scripting.md).

## Limites des scripts de prop [#what-prop-scripts-cannot-do]

Comme les liaisons de `FileStorage`, `WorldPermissions`, `WorldSettings` et `World` sont réservées aux mondes, les appels correspondants aboutissent à des implémentations vides dans un module de prop. Les types Unity réservés aux mondes (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) y sont également indisponibles, à l’exception d’une surcharge de `Graphics.DrawMeshInstanced` et de `RenderParams.lightProbeProxyVolume`. Dans un prop, les appels de création d’objets (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` et les constructeurs de textures) aboutissent aussi à des implémentations vides, à deux exceptions près. Les imports de compatibilité du jeu avec Unity 2022 rendent `new PhysicMaterial(...)` et la surcharge à huit arguments de `new Texture2D(...)` utilisables dans les props.

La liaison `Prop.Destroy()` exige le contexte de propriétaire `Self`, ce qui réserve l’appel à la VM du joueur qui a fait apparaître le prop ainsi qu’aux scripts de monde. Un script de prop peut modifier uniquement les composants Transform de sa propre hiérarchie. Il ne peut pas non plus écrire les valeurs des commandes, puisque `CVRInput.Set*` prend effet uniquement dans les VM des mondes.

## Techniques adaptées aux props [#patterns-that-work]

`WasmUtils.GetOwnerContext()` indique si le joueur local a fait apparaître le prop en renvoyant `Self` sur le client de ce joueur et `Other` sur tous les autres. Appliquez l’attribut `[WasmSerialized]` aux champs d’état propres au prop dont les valeurs définies dans l’Inspector doivent être disponibles à l’exécution. Comme `prop.GetRootTransform()` et `prop.GetRootObject()` font appel à l’hôte, mettez leurs résultats en cache dans `Start`.

Pour synchroniser l’état sur le réseau, confiez l’autorité au joueur qui a fait apparaître le prop et vérifiez, sur les autres clients, que chaque message reçu provient bien de ce joueur avant d’en appliquer le contenu. Comme les autres clients peuvent charger leur copie du prop beaucoup plus tard, faites en sorte que leur script demande l’état actuel au joueur qui fait autorité dans `Start`.

## Erreurs courantes [#common-mistakes]

Le prop perd son état lorsqu’il disparaît. S’il réapparaît, il reçoit une nouvelle VM et ne dispose d’aucune API de stockage pour retrouver l’état précédent.

`OnPropSpawned` se déclenche à l’apparition de n’importe quel prop sur le client. Pour réagir à l’apparition du prop auquel appartient le script, utilisez `Start`.

Dans un prop, les appels réservés aux mondes peuvent masquer un bogue, car ils renvoient des valeurs par défaut sans lever d’exception. Avant de porter du code de monde, vérifiez la liste des possibilités offertes aux [scripts WASM dans les mondes](../world/index.md). L’attribut `[DefaultExecutionOrder]` règle l’ordre d’exécution des comportements WASM au sein d’une même VM et reste sans effet sur leur ordre d’exécution par rapport à Unity.

## Exemple de lancer de dé [#included-in-this-book]

Le joueur qui fait apparaître le prop lance le dé, puis le résultat s’affiche pour tous les joueurs. Les nouveaux arrivants demandent quelle face est affichée au moment où ils chargent le prop. Ce fonctionnement est illustré dans l’exemple du [lancer de dé avec un prop](/wasm/examples/prop/dice-roller/).

## Voir aussi [#related]

Le modèle d’accès est décrit dans la page [Autorisations](/wasm/permissions/), et les signatures des événements des props figurent dans la page [Événements](/wasm/events/#prop-events). Les mécanismes qui confient l’autorité au propriétaire sont détaillés dans la page [Réseau](/wasm/networking/). Les noms exacts des liaisons figurent dans la référence des [fonctions hôtes de CVR](/wasm/api/cvr-bindings/#prop).
