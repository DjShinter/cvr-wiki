---
title: Portage de HnFClimbing
description: Le portage de HnFClimbing de HeroesNFools (VRChat Udon) vers CVR WASM utilise les axes de préhension de CVRInput et le point de vue de la tête pour l’escalade.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing permet aux joueurs en VR de grimper en s’agrippant aux murs. Le script détecte la préhension sur la manette et prend pour point d’appui la main qui a saisi le mur. CVR WASM expose les axes de préhension (`CVRInput.GripLeft`, `CVRInput.GripRight`), mais pas les Transform des mains. Le portage se sert donc du point de vue de la tête (`Player.GetViewPoint()`) pour estimer le mouvement de la main, puis déplace le joueur via `LocalPlayer.CharacterController`. La saisie d’un autre joueur a été retirée, car elle nécessite l’accès aux os des avatars distants.

## Fonctionnalités portées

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

## Adaptations du portage

`OnPlayerTriggerEnter(Player player)` se déclenche sur le comportement du mur chaque fois qu’un joueur entre dans son volume de déclenchement. Le script ne retient que le joueur local (`LocalPlayer.PlayerObject`) et mémorise sa présence dans `insideTrigger`. Dans `Update`, si `insideTrigger` est actif et qu’un axe de préhension dépasse le seuil, le script mesure le décalage entre le point de vue de la tête et `LocalPlayer.CharacterController.GetPosition()`. Il déplace le joueur dans le sens opposé à la variation de ce décalage. La mesure relative au joueur exclut du calcul les déplacements que le script applique lui-même.

À chaque image où le joueur s’agrippe, le script annule sa vitesse pour que la gravité ne le fasse pas décrocher, puis appelle `LocalPlayer.CharacterController.SetPosition(..., false)` et `SignalDiscontinuity()`. L’endurance baisse tant que le joueur reste agrippé et remonte quand il lâche prise.

Le HUD (`HnFStaminaBar`) se fixe à la tête à chaque `LateUpdate` avec `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. L’option `renderOnLeftHand` de l’original a été retirée, faute de Transform de main auquel fixer le HUD.

## Configuration

1. Placez un collider avec `IsTrigger = true` sur le mur à escalader et ajoutez-lui `HnFClimbing`.
2. Créez une racine distincte pour le HUD et ajoutez-lui `HnFStaminaBar`. Renseignez `currentStaminaOutput` et `maxStaminaOutput` (des composants `Text` affichés dans le repère du monde), ainsi que `staminaGraphicAnimator` si vous en utilisez un. Faites ensuite glisser le composant du HUD dans `HnFClimbing.staminaBar`.
3. Réglez `GripThreshold` (0,75 est une bonne valeur de départ), `MaxStamina` (durée maximale de préhension continue en secondes) et `StaminaRecoveryRate`.

## Code source

Le portage se compose de [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) et de [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
