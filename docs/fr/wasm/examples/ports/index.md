---
title: Portages UdonSharp
description: Cinq paquets UdonSharp de la communauté VRChat portés vers CVR WASM, avec des explications sur les fonctionnalités conservées et les adaptations nécessaires.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Ces cinq portages adaptent des paquets UdonSharp de la communauté VRChat à CVR WASM. Chacun comprend le code source et explique les fonctionnalités conservées ainsi que celles qui ont nécessité des modifications. Pour passer d’UdonSharp à CVR WASM, consultez d’abord les [correspondances entre UdonSharp et CVR WASM](/wasm/udonsharp-mapping/) pour les équivalences entre API, puis reportez-vous aux portages pour des exemples concrets.

## Extraits de code [#snippets]

Les [portages d’extraits UdonSharp](/wasm/examples/ports/snippets/) permettent de transposer rapidement une technique sans porter un paquet entier. Six courts extraits de la documentation de VRChat y côtoient leur équivalent CVR WASM (rotation d’un cube, téléportation, récupération de la liste des joueurs, communication entre comportements, etc.).

## Paquets portés [#the-packages]

| Paquet | Mécanisme principal | Portage direct possible ? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Chaise qui s’adapte automatiquement à l’avatar | Partiel, la station disparaît et la taille remplace les calculs à partir des os |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vol avec des ailes et détection des battements | Logique principale uniquement, le vol par battements dépend du suivi des mains |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalade en s’agrippant aux murs | Partiel, le point de vue sert à approximer le Transform de la main |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Saisie et déplacement d’autres joueurs | Adaptation, CVR passe par des messages explicites |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat dans un monde avec clavier | Contrôleur uniquement, interface du clavier laissée en exercice |

## Limites communes aux portages [#what-doesnt-translate-regardless-of-package]

Certaines notions d’Udon n’ont aucun équivalent direct dans CVR WASM. Les paquets qui en dépendent nécessitent des modifications de fond, au-delà d’un simple remplacement de noms.

| Notion Udon | Adaptation dans CVR WASM |
| --- | --- |
| Stations de VRChat | WASM ne fournit aucune API de station. Ajoutez un composant CVR Interactable avec une action Sit At Position et reliez les événements On Enter Seat et On Exit Seat aux méthodes `[ExternallyVisible]` du script. |
| Transform des mains et données de suivi | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` n’a aucun équivalent. Utilisez le point de vue de la tête obtenu avec `Player.GetViewPoint()` ou pilotez les déplacements à partir des axes de `CVRInput`. |
| Position des os | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` n’a aucun équivalent. Utilisez la valeur scalaire renvoyée par `Player.GetCurrentHeight()` ou abandonnez la fonctionnalité. |
| Champs `UdonSynced` | Toute synchronisation en WASM est explicite. Remplacez ces champs par `Networking.SendMessage` et `Networking.OnReceiveMessage`, avec `BufferWriter` / `BufferReader` pour encoder et décoder les données. |
| `OnDeserialization` / `RequestSerialization` | Aucun équivalent. Diffusez à nouveau l’état à chaque modification. |
| Utilitaires de téléchargement de VRChat | Aucune API de téléchargement de chaînes ou d’images. Les autorisations de monde comprennent une autorisation HTTPS Requests (`HttpApiAllowed` avec `HttpAllowedDomains`), mais le module actuel du CCK ne fournit aucune API permettant aux scripts d’effectuer ces requêtes. |

Le tableau complet figure sur la page des correspondances.

## Installation des portages dans Unity [#running-the-ports]

Toutes les sources des portages sont disponibles sous `/assets/examples/ports/<package>/`. Placez les scripts du paquet dans le dossier `Assets/` du projet Unity et renseignez les champs décrits sur la page correspondante. Les cinq portages sont destinés aux mondes.

Dans le panneau de compilation du CCK, Build & Test charge le monde sur le client local, ce qui suffit pour OpenFlight et HnFClimbing. AAChair, PlayerPicker et UdonChat transmettent des messages entre joueurs. Envoyez donc le monde et testez-les avec un second client dans la même instance (un autre joueur ou un second compte). Chaque page indique les points à vérifier.
