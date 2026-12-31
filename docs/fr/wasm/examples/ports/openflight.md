---
title: Portage d’OpenFlight
description: Portage d’OpenFlight de Mattshark89 (VRChat Udon) vers CVR WASM, qui conserve la gestion des modes de vol et abandonne le modèle de battement d’ailes fondé sur la vitesse des mains.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

Dans OpenFlight, la portance provient des variations de position des mains. Le script détecte un battement d’ailes et applique une impulsion vers le haut proportionnelle à la vitesse des mains. CVR WASM ne donne pas accès aux Transform des mains, ce qui empêche de reproduire ce modèle de vol. Le portage conserve la logique qui détermine qui peut voler et à quel moment (la machine à états `FlightMode`, la vérification de la liste d’autorisation des avatars et les points d’entrée `CanFly` / `CannotFly`). Le script `SimpleHoverFlight` fournit un mode de vol de remplacement piloté par les axes de `CVRInput`.

## Prise en charge des fonctionnalités [#what-ports-and-what-doesnt]

| Élément | Portage possible ? | Remarques |
| --- | --- | --- |
| Énumération `FlightMode` + machine à états | Oui | Identique |
| Liste d’autorisation d’`AvatarDetection` | Oui | Utilise `Player.GetWornAvatar().GetContentId()` à la place de l’identifiant de l’avatar VRChat |
| Bascule d’un GameObject enfant avec `SwitchFlight(bool)` | Oui | Même utilisation de `SetActive(bool)` |
| Portance par battement d’ailes de `WingFlightPlusGlide` | Non | Nécessite la vitesse des mains, inaccessible aux scripts |
| Vol réservé à la VR | Partiel | Aucun équivalent direct à `IsUserInVR()`, mais `LocalPlayer.GetPlaySpaceOffset()` renvoie toujours `Vector3.zero` en mode bureau (en VR, le décalage de l’espace de jeu est non nul). Servez-vous de cette valeur comme indice. Cas particulier : un joueur en VR situé exactement au centre de la zone de suivi obtient également zéro jusqu’à ce qu’il bouge. |
| Liste d’autorisation des avatars au format JSON téléchargée en jeu | Non | Les autorisations de monde comprennent une autorisation HTTPS Requests, mais le module actuel du CCK ne fournit aucune API permettant aux scripts d’effectuer ces requêtes |

## Adaptations du portage [#port-strategy]

L’original comprend trois scripts nécessaires en jeu (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), accompagnés de nombreux utilitaires d’interface, d’intégration et de journalisation. Le portage comporte lui aussi trois scripts. `OpenFlight` conserve la structure de la machine à états et les liaisons entre composants. `AvatarDetection` garde la méthode publique `ReevaluateFlight()`, avec une liste d’autorisation fixe sous forme de `string[]` dans l’Inspector. `SimpleHoverFlight` remplace `WingFlightPlusGlide`. Il lit `CVRInput.Movement` et les boutons `Jump` / `Sprint`, puis applique avec `LocalPlayer.CharacterController.SetVelocity()` une vitesse orientée selon `LocalPlayer.CharacterController.GetRotation()`.

Les autres éléments (`PoolController`, `PlayerInfoStore`, les scripts d’interface et l’intégration avec `CyanPlayerObjectPool`) ont été écartés. Ces scripts servent à synchroniser les réserves d’objets des joueurs de VRChat et n’ont aucun équivalent direct dans CVR.

## Configuration du vol [#wiring]

1. Placez `OpenFlight` sur un objet racine vide (son échelle dans le repère du monde doit être de 1).
2. Placez `SimpleHoverFlight` sur un GameObject enfant et assignez cet enfant à `OpenFlight.wingedFlight`.
3. Placez `AvatarDetection` sur un autre GameObject, reliez-le à `OpenFlight.avatarDetection` et remplissez `flightWhitelist` avec les identifiants de contenu des avatars. Glissez l’objet `OpenFlight` dans le champ Open Flight d’`AvatarDetection`, car `ReevaluateFlight` reste sans effet tant que ce champ est vide.
4. Appelez `avatarDetection.ReevaluateFlight()` lorsque le joueur change d’avatar. Les scripts ne reçoivent aucun événement de changement d’avatar. Déclenchez donc cet appel depuis un bouton, un minuteur ou `OnPlayerRespawned`.

## Essai en jeu [#test-it]

OpenFlight est un script de monde qui autorise le vol uniquement en VR. Au démarrage, il interprète un décalage nul de l’espace de jeu comme le mode bureau et passe en mode Off. `ReevaluateFlight` reste alors sans effet. Pour utiliser Build & Test en mode bureau, cochez d’abord Ignore VR Check dans `OpenFlight`. Portez ensuite un avatar dont l’identifiant de contenu figure dans `flightWhitelist` et appelez `ReevaluateFlight` (depuis un bouton, par exemple). Le vol s’active. Les commandes de saut et de sprint permettent de monter et de descendre, et les touches de déplacement permettent de se diriger. Passez à un avatar absent de la liste et rappelez `ReevaluateFlight`. Le vol se désactive.

## Code source [#source]

Les scripts du portage sont [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) et [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
