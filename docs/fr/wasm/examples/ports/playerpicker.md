---
title: PlayerPicker dans CVR WASM
description: Dans ce portage de PickingAvatarsUp de Reimajo (VRChat Udon), des messages réseau permettent au joueur saisi de suivre celui qui le tient sans que ce dernier le déplace directement.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Pour saisir un autre joueur, le script d’origine mesure la distance entre les mains du joueur qui effectue la prise et les os de sa cible, puis téléporte à chaque image le point d’origine du joueur saisi. Comme CVR WASM limite chaque client au déplacement de son joueur local, le portage confie ce mouvement au client du joueur saisi. Le joueur qui effectue la prise la signale par un message réseau pour que le script du destinataire déplace le joueur saisi vers lui. En jeu, l’effet reste celui d’une prise et respecte les limites du modèle de sécurité.

## Fonctionnalités et limites du portage [#what-ports-and-what-doesnt]

| Fonctionnalité | Prise en charge |
| --- | --- |
| Recherche du joueur le plus proche dans un rayon donné | Oui, avec `Player.GetRemotePlayers()` et `GetViewPoint().GetPointPosition()` |
| Déplacement du joueur saisi | Oui, par message. Le joueur saisi se déplace lui-même avec `LocalPlayer.CharacterController.SetPosition()` |
| Liste d’autorisation | Oui, sous forme d’identifiants utilisateur séparés par des virgules |
| Mesure de la distance entre les mains et les os | Non, les os des joueurs distants ne sont pas exposés. Le point de vue sert d’approximation |
| Ancienne gestion d’un sol factice | Non, inutile dans CVR |
| Journalisation et envoi répété d’événements | Non, absents du portage |

## Protocole réseau [#port-strategy]

Deux messages réseau signalent le début et la fin de la prise.

| Marqueur | Bloc de données | Sens | Effet à la réception |
| --- | --- | --- | --- |
| `MSG_HOLD` | Identifiant réseau de la cible | Du joueur qui saisit vers la cible | La cible passe à `beingHeld = true` et commence à se déplacer sur son propre client |
| `MSG_RELEASE` | Identifiant réseau de la cible | Du joueur qui saisit vers la cible | La cible passe à `beingHeld = false` et cesse ce déplacement |

À chaque image, `LateUpdate` amène le joueur saisi à la position du Transform du joueur qui le tient. Le script remet d’abord la vitesse à zéro, puis appelle `SetPosition` et `SignalDiscontinuity`. Tout se passe sur le client du joueur saisi, qui garde l’autorité sur son déplacement.

## Autorité sur le déplacement [#why-the-inversion-matters]

Le script d’origine déplace le joueur saisi depuis le client du joueur qui le tient. Dans CVR, `LocalPlayer.CharacterController` agit uniquement sur le joueur local du client qui effectue l’appel. Tout portage où un joueur en déplace un autre doit donc confier le mouvement au client du joueur à déplacer. Le modèle de messagerie est détaillé dans la page [Réseau](../../networking.md).

## Configuration [#wiring]

1. Placez `PlayerPicker` sur le volume de déclenchement de la saisie ou à la racine d’un prop tenu en main.
2. Configurez un bouton du CCK ou un volume de déclenchement pour appeler `OnGrabClicked()` à la saisie et `OnReleaseClicked()` au relâchement.
3. Aucune configuration supplémentaire à la réception. Le script de monde s’exécute sur chaque client, de sorte que la copie de `PlayerPicker` du joueur saisi reçoit le message et déplace son joueur local.
4. Pour autoriser tous les joueurs, laissez `whitelist` vide. Pour limiter l’accès, renseignez les identifiants des utilisateurs autorisés en les séparant par des virgules. La liste d’autorisation fait appel à `GetUserId()`, qui renvoie un GUID composé uniquement de zéros tant que l’utilisateur n’a pas accordé l’autorisation de monde `AccessUserIdentity`. Demandez cette autorisation une seule fois au démarrage si la liste est renseignée (voir [Autorisations des mondes](../../world-permissions.md)).

## Code source [#source]

Le script complet figure dans le fichier [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
