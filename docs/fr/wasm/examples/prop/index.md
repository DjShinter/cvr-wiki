---
title: Exemples de scripts WASM pour les props
description: "Les possibilités et les limites des scripts WASM sur les props, ainsi que les techniques adaptées à ce contexte."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Un script de prop s’exécute sur chaque client qui a chargé le prop et autorise ses scripts, par défaut celui du joueur qui l’a fait apparaître et ceux de ses amis. Il peut modifier les objets de son propre prop, à l’exclusion de ceux qui se trouvent en dehors. Il peut également déterminer s’il s’exécute sur le client du joueur qui a fait apparaître le prop. La suppression du prop entraîne la perte de tout son état.

## Possibilités des scripts de prop [#what-prop-scripts-can-do]

Un script de prop peut lire et modifier les objets situés sous la racine de son prop. Il reçoit les événements du cycle de vie et de la simulation physique de Unity, ainsi que des événements de jeu tels que `OnPlayerJoined`, `OnPropSpawned` et `OnPropDespawned`. Ses propres colliders lui transmettent `OnPlayerTriggerEnter(Player)` et les autres événements de déclenchement et de collision liés aux joueurs.

Pour obtenir le joueur qui a fait apparaître le prop, appelez `Prop.GetCurrentProp().GetSpawner()`. Pour déterminer si la copie actuelle s’exécute sur le client de ce joueur, testez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Le contexte vaut `Self` sur son client et `Other` partout ailleurs. Sa copie peut supprimer son propre prop avec `Prop.Destroy()`.

`LocalPlayer` et `LocalPlayer.CharacterController` sont également accessibles aux props. Un prop tel qu’une plateforme de saut peut donc propulser le joueur local. Un prop peut envoyer et recevoir des messages réseau avec `Networking`. Toutes les copies d’un même prop apparu en jeu reçoivent les messages envoyés par les autres copies. Le script peut lire `CVR.CVRInput`, dont les valeurs décrivent toujours les commandes du joueur local. Le [guide des scripts de prop](../../prop-scripting.md) détaille chaque possibilité et montre comment viser, détecter les clics et lancer un rayon.

## Limites des scripts de prop [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` et `World` sont réservés aux mondes. Dans un prop, les appels correspondants compilent, mais restent sans effet et renvoient des valeurs par défaut, sans erreur. La création d’objets est également réservée aux mondes. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` et la plupart des constructeurs de `Texture2D` sont sans effet dans un prop. Un appel censé renvoyer un objet retourne alors un objet différent de celui demandé, qui n’est pourtant pas `null`. Préparez dans Unity tous les objets nécessaires au prop, puis activez et désactivez ses éléments avec `SetActive`. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` et les appels à `Graphics` sont eux aussi réservés aux mondes. Lisez donc les commandes du joueur avec `CVRInput` à la place de `Input`. Les exceptions utilisables dans les props sont `new PhysicMaterial(...)`, le constructeur à huit arguments `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` et la surcharge de `Graphics.DrawMeshInstanced` à douze arguments qui se termine par un `LightProbeProxyVolume`. Chaque page de la [Référence des types](/wasm/api/types/) indique les membres utilisables dans les props.

`Prop.Destroy()` fonctionne uniquement sur le client du joueur qui a fait apparaître le prop. Sur tout autre client, l’appel lève une exception dont le message indique que le contexte de propriétaire `Self` est requis. Un script de prop ne peut pas non plus modifier les objets extérieurs à son propre prop (le monde, les avatars ou les autres props). `CVRInput.Set*` reste sans effet dans un prop, puisque seuls les scripts de monde peuvent modifier les commandes du joueur.

## Techniques adaptées aux props [#patterns-that-work]

Lisez `WasmUtils.GetOwnerContext()` une seule fois dans `Start` pour déterminer si le joueur local a fait apparaître le prop. Placez `[SerializeField]` sur les champs privés à renseigner dans l’Inspector. Avec le seul attribut `[WasmSerialized]`, le champ conserve la valeur définie dans le code, car Unity ne l’affiche pas et ne l’enregistre pas. Mettez les résultats de `prop.GetRootTransform()` et de `prop.GetRootObject()` en cache dans `Start` pour éviter d’effectuer ces appels à chaque image.

Pour un état qui doit être identique chez tous les joueurs, confiez l’autorité au joueur qui a fait apparaître le prop et faites en sorte que les autres copies appliquent les messages reçus uniquement après avoir vérifié l’expéditeur. La copie d’un autre joueur peut se charger bien après celle du joueur qui a fait apparaître le prop. Faites-lui demander l’état actuel à ce dernier depuis son propre `Start`.

## Erreurs courantes [#common-mistakes]

L’état du prop disparaît avec sa suppression. Lorsqu’un prop est de nouveau créé, il repart de zéro et ne dispose d’aucune API de stockage.

`OnPropSpawned` ne signifie pas que le prop auquel appartient le script vient d’apparaître. Cet événement se déclenche pour chaque prop qui apparaît pendant l’exécution du script. Utilisez donc `Start` pour réagir à l’apparition du prop lui-même.

Les appels réservés aux mondes ne lèvent pas d’exception dans un prop. Ils renvoient des valeurs par défaut sans signaler d’erreur, ce qui peut masquer un bogue. Consultez la liste des possibilités dans les [scripts WASM pour les mondes](../world/index.md) avant de porter du code de monde. De plus, `[DefaultExecutionOrder]` compile mais reste sans effet dans le CCK actuel. Appelez explicitement un script depuis l’autre lorsque l’ordre d’exécution importe.

## Essai en jeu [#test-it]

Build & Test ne fait pas apparaître les props dans le build actuel du jeu. ChilloutVR affiche « Loading local test prop », puis rien n’apparaît. Envoyez le prop et faites-le apparaître. Un seul client suffit pour tester les mécanismes visibles uniquement par le joueur qui a fait apparaître le prop. Toute synchronisation exige un deuxième client. Rejoignez la même instance depuis un autre client, faites apparaître le prop sur l’un et vérifiez ce que voit l’autre, y compris après qu’il a rejoint à nouveau l’instance. Utilisez un compte ami de celui du premier client ou réglez le filtre Scripts des props de ce deuxième client sur Show, sans quoi il n’exécutera pas du tout le script.

## Exemples de cette section [#examples-in-this-section]

Dans l’exemple du [lancer de dé](/wasm/examples/prop/dice-roller/), le joueur qui a fait apparaître le prop lance le dé, tous les joueurs voient le même résultat et les nouveaux arrivants demandent la face actuelle.

## Voir aussi [#related]

La page [Autorisations](/wasm/permissions/) décrit le modèle d’accès, la page [Événements](/wasm/events/#prop-events) les signatures des événements des props, la page [Réseau](/wasm/networking/) les mécanismes qui confient l’autorité au joueur qui a fait apparaître le prop et la page [API CVR](/wasm/api/cvr-bindings/#prop) les membres de `Prop`.
