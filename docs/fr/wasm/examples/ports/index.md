---
title: Portages UdonSharp
description: Cinq packages communautaires UdonSharp pour VRChat portés vers CVR WASM, avec les choix d’adaptation pour chacun.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Ces cinq packages communautaires UdonSharp pour VRChat ont été portés vers CVR WASM. Pour chaque portage, vous trouverez le code source et les adaptations apportées à l’original. Si vous venez d’UdonSharp, commencez par les [correspondances entre UdonSharp et CVR WASM](/wasm/udonsharp-mapping/) pour repérer les équivalents dans l’API, puis consultez ces pages pour voir comment les utiliser.

## Extraits de code

Pour adapter une technique précise, consultez les [portages d’extraits UdonSharp](/wasm/examples/ports/snippets/). Ils présentent côte à côte six extraits courts de la documentation de VRChat et leurs versions CVR WASM, notamment un cube qui tourne, une téléportation, la récupération de la liste des joueurs et la communication entre comportements.

## Les packages

| Package | Fonction principale | Étendue du portage |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Siège qui s’ajuste automatiquement à l’avatar | Partiel. Le siège du CCK remplace la station et l’ajustement se fait d’après la taille de l’avatar. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vol avec des ailes et détection des battements | Fonctions de base. Le vol par battements dépend du suivi des mains. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalade de murs par préhension | Partiel. Le point de vue sert à estimer le déplacement de la main. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Saisie et déplacement d’autres joueurs | Adapté. CVR utilise des messages explicites. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat dans le monde avec clavier | Contrôleur du chat uniquement. L’interface du clavier reste à réaliser. |

## Limites communes aux portages

Certains mécanismes d’Udon n’ont pas d’équivalent direct dans CVR WASM. Si votre package s’appuie sur eux, prévoyez d’adapter son fonctionnement.

| Mécanisme Udon | Équivalent dans CVR WASM |
| --- | --- |
| Stations VRChat | WASM ne fournit aucune API pour les stations. Utilisez le composant `CVRSeat` du CCK et ses UnityEvents `onEnterSeat` et `onExitSeat`. |
| Transform et données de suivi des mains | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` n’a pas d’équivalent. Utilisez le point de vue de la tête fourni par `Player.GetViewPoint()` ou pilotez le mouvement à partir des axes de `CVRInput`. |
| Positions des os | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` n’a pas d’équivalent. Utilisez la valeur scalaire renvoyée par `Player.GetCurrentHeight()` ou retirez la fonctionnalité. |
| Champs `UdonSynced` | En WASM, vous gérez toute la synchronisation explicitement. Utilisez `Networking.SendMessage` et `Networking.OnReceiveMessage` avec `BufferWriter` et `BufferReader` pour sérialiser et lire les données. |
| `OnDeserialization` / `RequestSerialization` | Aucun équivalent. Diffusez de nouveau l’état à chaque changement. |
| Utilitaires de téléchargement de VRChat | Les autorisations des mondes CVR comprennent un indicateur HTTP (`HttpApiAllowed` avec `HttpAllowedDomains`) que l’utilisateur doit approuver. Aucun composant ne télécharge directement de chaînes ou d’images. |

La page des correspondances contient le tableau complet.

## Utiliser les portages

Le code source des portages se trouve sous `/assets/examples/ports/<package>/`. Copiez les fichiers `.cs` nécessaires dans le dossier `Assets/` de votre projet Unity CVR WASM et assignez les références aux GameObjects indiquées sur la page du package.
