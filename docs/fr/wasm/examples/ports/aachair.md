---
title: Portage d’AAChair
description: Ce portage d’AAChair de Kamishiro (VRChat Udon) vers CVR WASM remplace la station par un siège du CCK. La taille de l’avatar se substitue à la position de ses os pour le réglage de l’assise.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

Dans VRChat, AAChair adapte automatiquement la hauteur de l’assise à l’avatar en relevant la position des os des pieds, du bas des jambes et des cuisses. Faute d’API pour les stations et d’accès aux os des avatars distants dans CVR WASM, le portage remplace la station par un composant `CVRSeat` du CCK, relié au script par ses événements Unity. Le script calcule le décalage de l’assise par une relation linéaire à partir de la taille du joueur local renvoyée par `Player.GetCurrentHeight()`.

## Fonctionnement dans VRChat [#what-the-original-does]

1. Lorsque le joueur clique sur le siège, `Interact()` déclenche `UseAttachedStation()`.
2. Dans `OnStationEntered`, le client devient propriétaire du siège, diffuse le message de désactivation du collider et active un paramètre booléen de l’`Animator`.
3. Tant que le joueur est assis, le script calcule à chaque `LateUpdate` la plus petite coordonnée `y` parmi quatre os du bas des jambes et la plus petite coordonnée `z` parmi quatre os des pieds. Il en déduit le décalage de l’assise et ajuste le point d’entrée de la station.
4. Le décalage est transmis aux clients distants par `[UdonSynced]`, de sorte que le siège s’affiche à la même position sur tous les clients.

## Adaptations du portage [#port-strategy]

| Original | Portage |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | `CVRSeat` du CCK, `onEnterSeat` et `onExitSeat` appellent `OnSitClicked()` et `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (valeur scalaire uniquement) |
| Ajustement d’après les os | Décalage linéaire `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` et `BufferReader` avec `Networking.SendMessage(..., Reliable)` |
| Resynchronisation à chaque `OnPlayerJoined` | Même nom d’événement en WASM (méthode ordinaire) |

## Configuration du siège [#wiring]

1. Ajoutez le composant `AutoAdjustSeat` au GameObject racine du siège.
2. Ajoutez un composant `CVRSeat` du CCK au même GameObject, puis reliez l’événement Unity **On Enter Seat** à `AutoAdjustSeat.OnSitClicked` et **On Exit Seat** à `OnStandClicked`. Comme `CVRSeat` émet ces événements uniquement sur le client du joueur qui s’assoit ou se lève, c’est ce client qui calcule et diffuse le décalage.
3. Assignez le composant `Animator` et le Transform `enterPoint` du GameObject enfant qui sert de point d’ancrage au siège.
4. Donnez à `referenceHeight` la taille d’avatar qui sert de référence en position assise. Le champ `verticalGain` règle l’amplitude de l’abaissement du siège pour les avatars plus petits.

## Code source [#source]

Le fichier [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) contient le script du portage. Le client qui fait autorité rediffuse l’état du siège dans `OnPlayerJoined` pour que les nouveaux arrivants voient la même position. Comme `Networking.GetInstanceOwner()` ne renvoie aucun joueur dans la version actuelle du jeu, chaque client désigne le joueur qui fait autorité. Tous retiennent celui dont l’identifiant réseau est le plus petit dans `Player.GetAllPlayers()`.
