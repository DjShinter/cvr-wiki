---
title: Exemples dans le contexte d’un prop
description: "Les possibilités et les limites des scripts WASM sur les props, et les techniques adaptées à ce contexte."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Un script de prop s’exécute sur chaque client qui charge le prop. Le contrôle de portée autorise les modifications à l’intérieur de sa propre hiérarchie et les refuse sur le monde, les avatars et les autres props. Le client du joueur qui a fait apparaître le prop s’exécute avec le contexte de propriétaire `Self` et peut détruire le prop. Tout l’état du script est réinitialisé quand le prop disparaît.

## Possibilités des scripts de prop

Un script de prop peut lire et modifier sa propre hiérarchie. Il reçoit les événements du cycle de vie et de la physique de Unity, les événements de jeu comme `OnPlayerJoined`, `OnPropSpawned` et `OnPropDespawned`, et `OnPlayerTriggerEnter(Player)` ainsi que les autres événements de déclenchement et de collision avec les joueurs sur ses propres colliders.

Pour identifier le joueur qui a fait apparaître le prop, appelez `Prop.GetCurrentProp().GetSpawner()`. Pour savoir s’il s’agit du joueur local, testez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Sur le client de ce joueur, le script peut appeler `Prop.Destroy()` sur son propre prop.

`LocalPlayer` et `LocalPlayer.CharacterController` font partie des liaisons communes aux props et aux mondes. Un prop comme une plateforme de saut peut donc propulser le joueur local. Un prop peut aussi échanger des messages réseau avec `WasmScripting.Networking` et lire les commandes de l’utilisateur local avec `CVR.CVRInput`. Le [guide des scripts de prop](../../prop-scripting.md) répertorie les membres disponibles et montre comment viser, détecter les clics et lancer un rayon.

## Limites des scripts de prop

Les liaisons de `FileStorage`, `WorldPermissions`, `WorldSettings` et `World` sont réservées aux mondes. Dans un module de prop, ces appels sont des implémentations vides. Les types Unity réservés aux mondes (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) et la création d’objets sont également indisponibles. Dans un prop, `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` et tous les constructeurs de textures sont des implémentations vides.

La liaison de `Prop.Destroy()` exige le contexte de propriétaire `Self`. Seuls la VM du joueur qui a fait apparaître le prop et les scripts de monde peuvent appeler cette méthode. Un script de prop ne peut pas modifier un Transform en dehors de la racine du prop ni écrire les commandes, car `CVRInput.Set*` prend effet uniquement dans les VM de monde.

## Techniques adaptées aux props

`WasmUtils.GetOwnerContext()` renvoie `Self` sur le client du joueur qui a fait apparaître le prop et `Other` sur les autres clients. Marquez avec `[WasmSerialized]` les champs d’état propres au prop que vous voulez transmettre de l’Inspector à l’environnement d’exécution. `prop.GetRootTransform()` et `prop.GetRootObject()` sont des appels hôtes. Mettez leurs résultats en cache dans `Start`.

Pour synchroniser un état, donnez l’autorité au joueur qui a fait apparaître le prop. Sur les autres clients, vérifiez l’expéditeur avant d’appliquer tout message reçu. La copie du prop d’un autre joueur peut se charger bien plus tard. Dans `Start`, demandez au joueur qui fait autorité de vous envoyer l’état actuel.

## Erreurs courantes

L’état du prop disparaît avec lui. À sa prochaine apparition, le prop reçoit une nouvelle VM et ne dispose d’aucune API de stockage.

`OnPropSpawned` se déclenche chaque fois qu’un prop apparaît sur ce client. Pour réagir au chargement de votre propre prop, utilisez `Start`.

Dans un prop, les appels réservés aux mondes renvoient des valeurs par défaut sans lever d’exception. Cela peut masquer un bogue. Consultez la liste du [contexte d’un monde](../world/index.md) avant de porter un script de monde. De plus, `[DefaultExecutionOrder]` règle uniquement l’ordre des comportements WASM dans une même VM. Il ne change pas leur ordre d’exécution par rapport à Unity.

## Exemple inclus

Dans l’exemple du [prop pour lancer un dé](/wasm/examples/prop/dice-roller/), le joueur qui a fait apparaître le prop lance le dé, tous les joueurs voient le même résultat et les nouveaux arrivants demandent la face affichée.

## Voir aussi

La page [Autorisations](/wasm/permissions/) décrit le modèle d’accès, la page [Événements](/wasm/events/#prop-events) donne les signatures des événements des props et la page [Réseau](/wasm/networking/) explique comment donner l’autorité à un propriétaire. Les noms exacts des liaisons figurent dans les [fonctions hôtes de CVR](/wasm/api/cvr-bindings/#prop).
