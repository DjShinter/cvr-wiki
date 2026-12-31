---
title: Portage de PlayerPicker
description: "PickingAvatarsUp de Reimajo (VRChat Udon) porté en ChilloutVR WASM : le joueur saisi suit celui qui le tient via des messages réseau."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

Le script d’origine permet de soulever un autre joueur en mesurant la distance entre les mains et les os de la cible, puis en téléportant l’origine de ce joueur à chaque image. CVR WASM autorise chaque client à déplacer uniquement son joueur local. Le portage inverse donc le fonctionnement de la prise. Le joueur qui saisit diffuse un message signalant la prise, puis le script du destinataire déplace son propre joueur en direction de celui qui le tient. L’effet de prise reste le même en jeu, dans les limites du modèle de sécurité.

## Fonctionnalités conservées et limites du portage [#what-ports-and-what-doesnt]

| Fonctionnalité | Portage possible ? |
| --- | --- |
| Recherche du joueur le plus proche dans un rayon donné | Oui, avec `Player.GetRemotePlayers()` et `GetViewPoint().GetPointPosition()` |
| Déplacement du joueur saisi | Oui, par message. La cible se déplace elle-même avec `LocalPlayer.CharacterController.SetPosition()` |
| Liste d’autorisation | Oui, sous forme d’une liste d’identifiants utilisateur séparés par des virgules |
| Mesure de la distance entre la main et les os | Non, les os des joueurs distants ne sont pas accessibles. Le point de vue sert d’approximation |
| Ancienne gestion du sol factice | Non, superflue dans CVR |
| Journalisation et envoi massif d’événements | Non, ces fonctions n’ont pas été portées |

## Protocole du portage [#port-strategy]

Le portage repose sur deux messages réseau.

| Marqueur | Bloc de données | Sens | Effet à la réception |
| --- | --- | --- | --- |
| `MSG_HOLD` | Identifiant réseau de la cible | Du joueur qui saisit vers la cible | La cible passe à `beingHeld = true` et commence à se déplacer elle-même |
| `MSG_RELEASE` | Identifiant réseau de la cible | Du joueur qui saisit vers la cible | La cible passe à `beingHeld = false` et s’arrête de se déplacer elle-même |

Sur le client de la cible, `LateUpdate` amène à chaque image le joueur local à la position de l’objet `PlayerPicker`. Le script annule sa vitesse, puis appelle `SetPosition` et `SignalDiscontinuity`. Ce client est le seul à effectuer le déplacement et conserve ainsi l’autorité sur son propre joueur.

## Autorité sur le déplacement [#why-the-inversion-matters]

Le script d’origine déplace le joueur saisi depuis le client de celui qui le tient. Dans CVR, `LocalPlayer.CharacterController` agit exclusivement sur le joueur local du client qui effectue l’appel. Toute mécanique dans laquelle un joueur en déplace un autre doit donc être adaptée sur ce principe. La page [Réseau](../../networking.md) détaille le modèle de messagerie.

## Configuration [#wiring]

1. Ajoutez `PlayerPicker` à un objet du monde que le joueur peut transporter, par exemple un `CVR Pickup Object` équipé d’un `CVR Object Sync`. À chaque image, le joueur saisi est déplacé sur son propre client jusqu’à la position de cet objet. Il faut donc que celui-ci se déplace sur tous les clients, ce que garantit Object Sync tant qu’un joueur le tient.
2. Ajoutez un `CVR Interactable` au même objet (ou utilisez un `Button` dans l’interface). Configurez l’opération Method Call d’une action pour appeler `PlayerPicker.OnGrabClicked` et celle d’une autre pour appeler `OnReleaseClicked`, par exemple avec les déclencheurs On Pickup Use Down et On Pickup Use Up. Laissez le champ Broadcast Type sur Local Not Networked afin que seul le client du joueur qui saisit les exécute.
3. Aucune configuration supplémentaire n’est nécessaire à la réception. Le script du monde s’exécute sur tous les clients. La copie de `PlayerPicker` du destinataire reçoit donc le message et déplace son joueur local.
4. Laissez `whitelist` vide pour donner l’accès à tous les joueurs, ou renseignez les identifiants utilisateur séparés par des virgules. Le contrôle de la liste appelle `GetUserId()`, qui renvoie un GUID entièrement composé de zéros tant que l’utilisateur n’a pas accordé l’autorisation de monde `AccessUserIdentity`. Demandez-la une seule fois au démarrage (voir [Autorisations des mondes](../../world-permissions.md)) ou laissez la liste vide.

## Essai en jeu [#test-it]

PlayerPicker est un script de monde qui nécessite deux joueurs. Envoyez le monde et rejoignez-le avec deux clients. Approchez l’objet `PlayerPicker` de la tête de l’autre joueur à une distance inférieure à `Grab Radius` (1 m par défaut), puis appuyez sur le bouton de prise. La distance est mesurée depuis l’objet lui-même. Sur l’autre client, le joueur est amené à la position de l’objet à chaque image et suit ainsi ses déplacements. Appuyez sur le bouton de relâchement pour interrompre le mouvement. Si `whitelist` est renseigné, vérifiez qu’un joueur absent de la liste ne peut saisir personne.

## Code source [#source]

Le script complet est disponible dans [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
