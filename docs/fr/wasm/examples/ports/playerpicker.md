---
title: Portage de PlayerPicker
description: Dans ce portage de PickingAvatarsUp de Reimajo (VRChat Udon) vers CVR WASM, le joueur saisi suit celui qui le tient grâce à des messages réseau.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Le script d’origine permet de saisir un autre joueur. Il mesure la distance entre les mains et les os de l’autre joueur, puis téléporte le point d’origine de ce dernier à chaque image. Dans CVR WASM, chaque client peut uniquement déplacer son joueur local. Le portage inverse donc les rôles. Le joueur qui saisit l’autre diffuse un message pour lui signaler qu’il est tenu. Le script du joueur saisi le déplace alors vers celui qui le tient, sur son propre client. La prise reste visible tout en respectant les limites de sécurité.

## Fonctionnalités portées

| Fonctionnalité | Prise en charge |
| --- | --- |
| Recherche du joueur le plus proche dans un rayon donné | Oui, avec `Player.GetRemotePlayers()` et `GetViewPoint().GetPointPosition()` |
| Déplacement du joueur saisi | Oui, par message. Le joueur saisi se déplace lui-même avec `LocalPlayer.CharacterController.SetPosition()` |
| Liste d’autorisation | Oui, sous forme d’identifiants utilisateur séparés par des virgules |
| Mesure de la distance entre les mains et les os | Non, les os des joueurs distants ne sont pas exposés. Le point de vue sert d’approximation |
| Ancienne gestion d’un sol factice | Non, inutile dans CVR |
| Journalisation et envoi répété d’événements | Non, absents du portage |

## Adaptations du portage

Le portage utilise deux messages réseau.

| Marqueur | Bloc de données | Sens | Effet à la réception |
| --- | --- | --- | --- |
| `MSG_HOLD` | Identifiant réseau de la cible | Du joueur qui saisit vers la cible | La cible passe à `beingHeld = true` et commence à se déplacer sur son propre client |
| `MSG_RELEASE` | Identifiant réseau de la cible | Du joueur qui saisit vers la cible | La cible passe à `beingHeld = false` et cesse ce déplacement |

Sur le client du joueur saisi, `LateUpdate` déplace le joueur local vers le Transform de celui qui le tient à chaque image. Le script remet sa vitesse à zéro, puis appelle `SetPosition` et `SignalDiscontinuity`. Le déplacement relève entièrement de ce client.

## Pourquoi inverser les rôles

Dans le script d’origine, le joueur qui saisit l’autre le déplace depuis son propre client. Dans CVR, `LocalPlayer.CharacterController` agit uniquement sur le joueur local du client qui effectue l’appel. Si vous portez un mécanisme où un joueur en déplace un autre, faites appliquer le déplacement par le client du joueur concerné. La page [Réseau](../../networking.md) détaille le fonctionnement des messages.

## Configuration

1. Ajoutez `PlayerPicker` à un volume de déclenchement pour la saisie ou à la racine d’un prop tenu en main.
2. Reliez un bouton du CCK (ou un volume de déclenchement) à `OnGrabClicked()` et à `OnReleaseClicked()`.
3. Laissez la configuration telle quelle côté réception. Le script de monde s’exécute sur chaque client. La copie de `PlayerPicker` du joueur saisi reçoit donc le message et déplace son joueur local.
4. Laissez `whitelist` vide pour autoriser tout le monde, ou renseignez des identifiants utilisateur séparés par des virgules. La liste d’autorisation utilise `GetUserId()`, qui renvoie un GUID composé uniquement de zéros tant que l’utilisateur n’a pas accordé l’autorisation de monde `AccessUserIdentity`. Si vous utilisez la liste, demandez cette autorisation une seule fois au démarrage (voir [Autorisations des mondes](../../world-permissions.md)).

## Code source

Retrouvez le script complet dans [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
