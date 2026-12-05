---
title: Portage d’OpenFlight
description: Le portage d’OpenFlight de Mattshark89 (VRChat Udon) vers CVR WASM conserve la gestion des modes de vol et remplace le vol par battements d’ailes.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

Dans OpenFlight, la portance dépend des variations de position des mains. Le script détecte un battement d’ailes et applique une impulsion vers le haut proportionnelle à la vitesse des mains. CVR WASM n’expose pas les Transform des mains, ce qui empêche de reproduire ce modèle. Le portage conserve la logique qui détermine qui peut voler et à quel moment (la machine à états `FlightMode`, la vérification de la liste d’autorisation des avatars et les points d’appel `CanFly` et `CannotFly`). Il utilise `SimpleHoverFlight` pour piloter le vol à partir des axes de `CVRInput`.

## Fonctionnalités portées

| Élément | Prise en charge | Détails |
| --- | --- | --- |
| Énumération `FlightMode` et machine à états | Oui | Identiques à l’original. |
| Liste d’autorisation de `AvatarDetection` | Oui | Utilise `Player.GetWornAvatar().GetContentId()` pour obtenir l’identifiant de l’avatar dans CVR. |
| Activation et désactivation d’un GameObject enfant par `SwitchFlight(bool)` | Oui | Même appel à `SetActive(bool)`. |
| Portance par battements dans `WingFlightPlusGlide` | Non | Nécessite la vitesse des mains, que l’API n’expose pas. |
| Vol réservé à la VR | Partielle | Faute d’équivalent direct à `IsUserInVR()`, utilisez `LocalPlayer.GetPlaySpaceOffset()` comme indice. En mode bureau, le résultat vaut toujours `Vector3.zero`. En VR, le décalage de l’espace de jeu est généralement non nul. La méthode renvoie aussi zéro si le joueur en VR se trouve exactement au centre du suivi, jusqu’à ce qu’il bouge. |
| Liste d’autorisation des avatars en JSON téléchargée en jeu | Non | Les autorisations des mondes prévoient un indicateur HTTP (`HttpApiAllowed`). À vous d’implémenter le téléchargement. |

## Adaptations du portage

L’original comprend trois scripts qui gèrent le vol en jeu (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), accompagnés d’utilitaires d’interface, d’intégration et de journalisation. Le portage contient lui aussi trois scripts. `OpenFlight` conserve la structure de sa machine à états et de ses branchements. `AvatarDetection` garde le point d’entrée public `ReevaluateFlight()`, avec la liste d’autorisation définie dans l’Inspector sous forme de `string[]` statique. `SimpleHoverFlight` remplace `WingFlightPlusGlide`. Il lit `CVRInput.Movement` et les boutons `Jump` et `Sprint`, applique la vitesse avec `LocalPlayer.CharacterController.SetVelocity()` et l’oriente d’après `LocalPlayer.CharacterController.GetRotation()`.

Les autres éléments (`PoolController`, `PlayerInfoStore`, les composants d’interface et l’intégration de `CyanPlayerObjectPool`) ont été retirés. Ils servent à synchroniser les réserves d’objets associés aux joueurs de VRChat, un mécanisme sans équivalent direct dans CVR.

## Configuration

1. Ajoutez `OpenFlight` à un objet racine vide. Son échelle dans le monde doit être de 1.
2. Ajoutez `SimpleHoverFlight` à un GameObject enfant et assignez cet enfant à `OpenFlight.wingedFlight`.
3. Ajoutez `AvatarDetection` à un autre GameObject, reliez-le à `OpenFlight.avatarDetection` et renseignez `flightWhitelist` avec les identifiants de contenu des avatars.
4. Appelez `avatarDetection.ReevaluateFlight()` quand le joueur change d’avatar. Les scripts ne reçoivent aucun événement de changement d’avatar. Déclenchez l’appel depuis un bouton, à intervalles réguliers ou dans `OnPlayerRespawned`.

## Code source

Le portage comprend [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) et [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
