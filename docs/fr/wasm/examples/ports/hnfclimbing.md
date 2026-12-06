---
title: Portage de HnFClimbing
description: Ce portage de HnFClimbing de HeroesNFools (VRChat Udon) vers CVR WASM utilise les axes de préhension de CVRInput et le point de vue de la tête pour permettre aux joueurs de grimper en s’agrippant aux murs.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing permet aux joueurs en VR de grimper en s’agrippant aux murs. Lorsqu’il détecte un appui sur la commande de préhension de la manette, le script déplace le joueur en prenant pour point d’appui la main qui a saisi le mur. CVR WASM expose les axes de préhension (`CVRInput.GripLeft`, `CVRInput.GripRight`), mais les Transform des mains restent inaccessibles. Le portage utilise donc le point de vue de la tête (`Player.GetViewPoint()`) pour estimer le mouvement de la main et déplace le joueur avec `LocalPlayer.CharacterController`. La possibilité de saisir un autre joueur n’a pas été portée, car elle nécessite l’accès aux os de son avatar.

## Prise en charge des fonctionnalités [#what-ports-and-what-doesnt]

| Fonctionnalité | Prise en charge |
| --- | --- |
| Détection de la préhension | Oui, avec `CVRInput.GripLeft` et `GripRight` |
| Détection du volume de déclenchement du mur | Oui, avec `OnPlayerTriggerEnter` et `OnPlayerTriggerExit` |
| Déplacement du joueur agrippé | Partielle. Le point de vue de la tête sert de repère et `LocalPlayer.CharacterController.SetPosition` déplace le joueur. |
| Barre d’endurance et récupération | Oui, le calcul est purement numérique. |
| HUD fixé à la main | Partielle. Le HUD est fixé à la tête, car l’API n’expose pas les Transform des mains. |
| Synchronisation de l’échelle du joueur | Partielle. CVR ne fournit aucun événement de changement d’échelle de l’avatar. |
| Saisie d’autres joueurs par les os | Impossible sans accès aux os des avatars distants. |
| Réglage de la hauteur de saut | Possible avec `LocalPlayer.CharacterController.SetJumpImpulse`. Absent du portage. |

## Adaptations du portage [#port-strategy]

Le script du mur reçoit `OnPlayerTriggerEnter(Player player)` lorsqu’un joueur entre dans son volume de déclenchement. Il ne retient que le joueur local (`LocalPlayer.PlayerObject`) et mémorise sa présence dans `insideTrigger`. Dans `Update`, si `insideTrigger` indique que le joueur est dans le volume et que l’un des axes de préhension dépasse le seuil, le script mesure le décalage entre le point de vue de la tête et la position renvoyée par `LocalPlayer.CharacterController.GetPosition()`. Il applique au joueur un déplacement égal à la variation de ce décalage, dans le sens opposé. Mesurer le décalage par rapport à la position du joueur permet d’exclure du calcul les déplacements précédemment appliqués par le script.

À chaque image où le joueur reste agrippé, le script ramène sa vitesse à zéro pour éviter que la gravité ne le fasse décrocher, puis appelle `LocalPlayer.CharacterController.SetPosition(..., false)` et `SignalDiscontinuity()`. L’endurance diminue tant que le joueur tient le mur et se rétablit lorsqu’il lâche prise.

L’affichage tête haute (`HnFStaminaBar`) se recale sur la tête à chaque `LateUpdate`, à la position donnée par `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Le portage omet l’option `renderOnLeftHand` de l’original, faute d’accès au Transform de la main sur lequel ancrer l’affichage.

## Configuration du mur et de l’affichage [#wiring]

1. Sur le mur à escalader, ajoutez un collider avec `IsTrigger = true` et le composant `HnFClimbing`.
2. Créez un GameObject racine distinct pour l’affichage tête haute et ajoutez-y le composant `HnFStaminaBar`. Assignez aux champs `currentStaminaOutput` et `maxStaminaOutput` les composants `Text` affichés dans le repère du monde, puis renseignez `staminaGraphicAnimator` si l’affichage utilise un Animator. Faites ensuite glisser le composant de la barre d’endurance dans le champ `HnFClimbing.staminaBar`.
3. Réglez `GripThreshold`, pour lequel 0,75 constitue une bonne valeur de départ, ainsi que `MaxStamina`, qui fixe la durée maximale de préhension continue en secondes, et `StaminaRecoveryRate`.

## Code source [#source]

Le portage répartit la logique d’escalade et l’affichage de l’endurance entre [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) et [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
