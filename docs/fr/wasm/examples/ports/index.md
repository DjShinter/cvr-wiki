---
title: Portages UdonSharp
description: Cinq packages UdonSharp de la communauté VRChat adaptés à CVR WASM, avec les éléments conservés et les modifications propres à chaque portage.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Chaque portage reprend un package UdonSharp de la communauté VRChat et s’accompagne de son code source, avec des explications sur les éléments conservés et les adaptations nécessaires. Pour passer d’UdonSharp à CVR WASM, consultez d’abord les [correspondances entre UdonSharp et CVR WASM](/wasm/udonsharp-mapping/) pour repérer les équivalents dans les API, puis reportez-vous aux pages des portages pour voir comment les employer.

## Extraits de code [#snippets]

Pour transposer une technique précise sans porter tout un package, consultez les [portages d’extraits UdonSharp](/wasm/examples/ports/snippets/). Six courts exemples de la documentation de VRChat y figurent à côté de leur version CVR WASM, notamment la rotation d’un cube, la téléportation, la récupération de la liste des joueurs et la communication entre comportements.

## Packages portés [#the-packages]

| Package | Fonction principale | Étendue du portage |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Siège qui s’ajuste automatiquement à l’avatar | Partiel. Le siège du CCK remplace la station et l’ajustement se fait d’après la taille de l’avatar. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vol avec des ailes et détection des battements | Fonctions de base. Le vol par battements dépend du suivi des mains. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalade de murs par préhension | Partiel. Le point de vue sert à estimer le déplacement de la main. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Saisie et déplacement d’autres joueurs | Adapté. CVR utilise des messages explicites. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat dans le monde avec clavier | Contrôleur du chat uniquement. L’interface du clavier reste à réaliser. |

## Limites communes aux portages [#what-doesnt-translate-regardless-of-package]

Certains mécanismes d’Udon n’ont aucun équivalent direct dans CVR WASM. Les packages qui en dépendent demandent donc une adaptation de leur fonctionnement qui va au-delà du remplacement de noms.

| Mécanisme Udon | Équivalent dans CVR WASM |
| --- | --- |
| Stations VRChat | WASM ne fournit aucune API pour les stations. Utilisez le composant `CVRSeat` du CCK et ses UnityEvents `onEnterSeat` et `onExitSeat`. |
| Transform et données de suivi des mains | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` n’a pas d’équivalent. Utilisez le point de vue de la tête fourni par `Player.GetViewPoint()` ou pilotez le mouvement à partir des axes de `CVRInput`. |
| Positions des os | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` n’a pas d’équivalent. Utilisez la valeur scalaire renvoyée par `Player.GetCurrentHeight()` ou retirez la fonctionnalité. |
| Champs `UdonSynced` | En WASM, vous gérez toute la synchronisation explicitement. Utilisez `Networking.SendMessage` et `Networking.OnReceiveMessage` avec `BufferWriter` et `BufferReader` pour sérialiser et lire les données. |
| `OnDeserialization` / `RequestSerialization` | Aucun équivalent. Diffusez de nouveau l’état à chaque changement. |
| Utilitaires de téléchargement de VRChat | Les autorisations des mondes CVR comprennent un indicateur HTTP (`HttpApiAllowed` avec `HttpAllowedDomains`) que l’utilisateur doit approuver. Aucun composant ne télécharge directement de chaînes ou d’images. |

Le tableau complet figure sur la page des correspondances.

## Installation des portages dans Unity [#running-the-ports]

Le code source de chaque portage est accessible sous `/assets/examples/ports/<package>/`. Copiez les fichiers `.cs` nécessaires dans le dossier `Assets/` du projet Unity configuré pour CVR WASM, puis renseignez les champs qui référencent des GameObjects comme indiqué sur la page du package.
