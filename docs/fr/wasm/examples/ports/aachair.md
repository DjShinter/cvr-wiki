---
title: Portage d’AAChair
description: Le portage d’AAChair de Kamishiro (VRChat Udon) vers CVR WASM utilise un siège du CCK dont la position s’ajuste à la taille de l’avatar.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair est un siège VRChat qui adapte sa hauteur à l’avatar d’après la position des os de ses jambes (pieds, bas des jambes et cuisses). CVR WASM ne donne accès ni aux stations ni aux os des avatars distants. Le portage utilise un `CVRSeat` du CCK relié par ses UnityEvents et calcule un décalage linéaire à partir de la taille du joueur local, donnée par `Player.GetCurrentHeight()`.

## Fonctionnement de l’original

1. Le joueur clique sur le siège. `Interact()` déclenche `UseAttachedStation()`.
2. Dans `OnStationEntered`, le client prend possession du siège, diffuse le message « disable collider » et active un paramètre booléen de l’`Animator`.
3. Tant que le joueur reste assis, à chaque `LateUpdate`, le script relève la plus petite coordonnée `y` parmi quatre os du bas des jambes et la plus petite coordonnée `z` parmi quatre os des pieds. Il en déduit le décalage du siège et règle le point d’entrée de la station.
4. `[UdonSynced]` transmet le décalage aux clients distants pour que le siège soit à la même position chez tout le monde.

## Adaptations du portage

| Original | Portage |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | `CVRSeat` du CCK, `onEnterSeat` et `onExitSeat` appellent `OnSitClicked()` et `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (valeur scalaire uniquement) |
| Ajustement d’après les os | Décalage linéaire `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` et `BufferReader` avec `Networking.SendMessage(..., Reliable)` |
| Resynchronisation à chaque `OnPlayerJoined` | Même nom d’événement en WASM (méthode ordinaire) |

## Configuration

1. Ajoutez `AutoAdjustSeat` à la racine du siège.
2. Ajoutez un `CVRSeat` du CCK au même GameObject. Reliez son UnityEvent **On Enter Seat** à `AutoAdjustSeat.OnSitClicked` et **On Exit Seat** à `OnStandClicked`. `CVRSeat` déclenche ces événements uniquement sur le client du joueur qui s’assoit ou se lève. Ce client calcule donc le décalage et le diffuse.
3. Assignez l’`Animator` et le Transform `enterPoint` (l’enfant qui sert de point d’ancrage au siège).
4. Réglez `referenceHeight` sur la taille de référence d’un avatar assis. `verticalGain` détermine de combien le siège descend pour les petits avatars.

## Code source

Le script se trouve dans [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Le joueur qui fait autorité rediffuse l’état du siège dans `OnPlayerJoined` pour synchroniser les nouveaux arrivants. Comme `Networking.GetInstanceOwner()` ne renvoie aucun joueur dans la version actuelle du jeu, chaque client désigne lui-même le joueur qui fait autorité. Tous retiennent le même, celui dont l’identifiant réseau est le plus bas dans `Player.GetAllPlayers()`.
