---
title: Portage de HnFClimbing
description: Portage de HnFClimbing de HeroesNFools (VRChat Udon) vers CVR WASM, où les axes de préhension de CVRInput et le point de vue de la tête pilotent l’escalade à la force des mains.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing permet aux joueurs en VR de grimper aux murs en s’y agrippant. Le script détecte la préhension sur la manette et prend pour point d’appui la main avec laquelle le joueur a saisi le mur. CVR WASM expose les axes de préhension (`CVRInput.GripLeft`, `CVRInput.GripRight`) mais pas les Transform des mains. Le portage estime donc le mouvement de la main à partir du point de vue de la tête (`Player.GetViewPoint()`) et déplace le joueur avec `LocalPlayer.CharacterController`. La possibilité de saisir un autre joueur a été supprimée, car elle nécessite l’accès aux os des avatars distants.

## Prise en charge des fonctionnalités [#what-ports-and-what-doesnt]

| Fonctionnalité | Portage possible ? |
| --- | --- |
| Détection de la préhension | Oui, avec `CVRInput.GripLeft` / `GripRight` |
| Détection du déclencheur du mur | Oui, avec `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Déplacement du joueur lorsqu’il s’agrippe | Partiel, le point de vue de la tête remplace la main et le déplacement passe par `LocalPlayer.CharacterController.SetPosition` |
| Jauge d’endurance et récupération | Oui, calculs numériques uniquement |
| Affichage tête haute fixé à la main | Partiel, il est fixé à la tête car les Transform des mains sont inaccessibles |
| Synchronisation de l’échelle du joueur | Partiel, CVR ne fournit aucun événement de changement d’échelle de l’avatar |
| Saisie des autres joueurs à partir de leurs os | Non, aucun accès aux os des avatars distants |
| Réglage de la hauteur de saut | Possible avec `LocalPlayer.CharacterController.SetJumpImpulse`, absent du portage |

## Adaptations du portage [#port-strategy]

`OnPlayerTriggerEnter(Player player)` se déclenche sur le comportement du mur lorsqu’un joueur entre dans son volume de déclenchement. Le script retient uniquement le joueur local (`LocalPlayer.PlayerObject`) et mémorise sa présence dans `insideTrigger`. Dans `Update`, tant que `insideTrigger` est actif et qu’un axe de préhension dépasse le seuil, le script mesure la position du point de vue de la tête par rapport à `LocalPlayer.CharacterController.GetPosition()`. Il déplace ensuite le joueur dans le sens opposé à la variation de ce décalage. La mesure relative au joueur permet d’exclure de la variation le déplacement provoqué par le script lui-même.

À chaque image où le joueur s’agrippe, le script met sa vitesse à zéro pour empêcher la gravité de le faire tomber, puis appelle `LocalPlayer.CharacterController.SetPosition(..., false)` et `SignalDiscontinuity()`. L’endurance diminue tant que le joueur s’agrippe et se reconstitue lorsqu’il lâche prise.

L’affichage tête haute (`HnFStaminaBar`) se positionne par rapport à la tête à chaque `LateUpdate` avec `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. L’option `renderOnLeftHand` de l’original a disparu, faute de Transform de main auquel fixer l’affichage.

## Configuration du mur et de l’affichage [#wiring]

1. Placez un collider avec `IsTrigger = true` sur le mur à escalader et ajoutez-y `HnFClimbing`.
2. Créez une racine distincte pour l’affichage tête haute avec `HnFStaminaBar`. Assignez `currentStaminaOutput` et `maxStaminaOutput` (composants `Text` dans le repère du monde), ainsi que `staminaGraphicAnimator` si nécessaire, puis glissez cet affichage dans `HnFClimbing.staminaBar`.
3. Réglez `GripThreshold` (0,75 convient comme valeur par défaut), `MaxStamina` (durée maximale de préhension continue en secondes) et `StaminaRecoveryRate`.

## Essai en jeu [#test-it]

Le script d’escalade est destiné aux mondes. Utilisez Build & Test dans le panneau de compilation du CCK et effectuez l’essai en VR. Entrez dans le volume de déclenchement du mur, maintenez la commande de préhension au-delà du seuil et baissez la tête pour monter le long du mur. La jauge d’endurance se vide tant que la prise est maintenue et se remplit lorsqu’elle est relâchée. Le joueur tombe dès que son endurance est épuisée.

## Code source [#source]

Le portage se compose de [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) et [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
