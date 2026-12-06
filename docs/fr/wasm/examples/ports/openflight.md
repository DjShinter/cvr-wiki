---
title: Portage d’OpenFlight
description: Ce portage d’OpenFlight de Mattshark89 (VRChat Udon) vers CVR WASM conserve la gestion des modes de vol et remplace le modèle de vol par battements d’ailes fondé sur la vitesse des mains.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

Dans OpenFlight, le script suit les variations de position des mains pour détecter un battement d’ailes et produire une impulsion vers le haut proportionnelle à leur vitesse. CVR WASM ne fournit pas aux scripts les Transform des mains, ce qui empêche de reproduire cette forme de portance. Le portage conserve la logique qui détermine quels joueurs peuvent voler et à quel moment, avec la machine à états `FlightMode`, la vérification de la liste d’autorisation des avatars et les méthodes `CanFly` et `CannotFly`. Le composant `SimpleHoverFlight` fournit un mode de vol de remplacement piloté par les axes de `CVRInput`.

## Prise en charge des fonctionnalités [#what-ports-and-what-doesnt]

| Élément | Prise en charge | Détails |
| --- | --- | --- |
| Énumération `FlightMode` et machine à états | Oui | Identiques à l’original. |
| Liste d’autorisation de `AvatarDetection` | Oui | Utilise `Player.GetWornAvatar().GetContentId()` pour obtenir l’identifiant de l’avatar dans CVR. |
| Activation et désactivation d’un GameObject enfant par `SwitchFlight(bool)` | Oui | Même appel à `SetActive(bool)`. |
| Portance par battements dans `WingFlightPlusGlide` | Non | Nécessite la vitesse des mains, que l’API n’expose pas. |
| Vol réservé à la VR | Partielle | Faute d’équivalent direct à `IsUserInVR()`, utilisez `LocalPlayer.GetPlaySpaceOffset()` comme indice. En mode bureau, le résultat vaut toujours `Vector3.zero`. En VR, le décalage de l’espace de jeu est généralement non nul. La méthode renvoie aussi zéro si le joueur en VR se trouve exactement au centre du suivi, jusqu’à ce qu’il bouge. |
| Liste d’autorisation des avatars en JSON téléchargée en jeu | Non | Les autorisations des mondes prévoient un indicateur HTTP (`HttpApiAllowed`). À vous d’implémenter le téléchargement. |

## Adaptations du portage [#port-strategy]

Le package d’origine comprend trois scripts nécessaires au vol en jeu (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), ainsi que divers utilitaires d’interface, d’intégration et de journalisation. Le portage comprend lui aussi trois scripts. `OpenFlight` garde la même structure pour la machine à états et les liens entre composants, tandis que `AvatarDetection` conserve le point d’entrée public `ReevaluateFlight()`. La liste d’autorisation est fixe et se définit dans l’Inspector sous forme de tableau `string[]`. `SimpleHoverFlight` prend la place de `WingFlightPlusGlide`. Il lit `CVRInput.Movement` et les boutons `Jump` et `Sprint`, puis applique la vitesse au moyen de `LocalPlayer.CharacterController.SetVelocity()` en l’orientant d’après `LocalPlayer.CharacterController.GetRotation()`.

Le portage laisse de côté `PoolController`, `PlayerInfoStore`, les composants d’interface et l’intégration de `CyanPlayerObjectPool`, car ces éléments servent à synchroniser les réserves d’objets associés aux joueurs de VRChat, un mécanisme sans équivalent direct dans CVR.

## Configuration du vol [#wiring]

1. Ajoutez `OpenFlight` à un GameObject racine vide dont l’échelle dans le monde vaut 1.
2. Ajoutez le composant `SimpleHoverFlight` à un GameObject enfant, puis assignez cet objet au champ `OpenFlight.wingedFlight`.
3. Placez le composant `AvatarDetection` sur un autre GameObject, assignez-le au champ `OpenFlight.avatarDetection` et renseignez `flightWhitelist` avec les identifiants de contenu des avatars.
4. Appelez `avatarDetection.ReevaluateFlight()` lorsque le joueur change d’avatar. Comme les scripts ne reçoivent aucun événement de changement d’avatar, déclenchez cet appel depuis un bouton, à l’aide d’un minuteur ou dans `OnPlayerRespawned`.

## Code source [#source]

Les trois scripts du portage sont [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) et [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
