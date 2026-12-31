---
title: "BodyControl"
description: "Comportement d’état qui permet d’activer ou de désactiver l’IK de la tête, du bassin, des bras, des jambes et de la locomotion du joueur local à l’entrée ou à la sortie d’un état de l’Animator."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

BodyControl permet à l’animation d’un avatar de prendre le contrôle d’une partie du corps à la place du suivi. À l’entrée ou à la sortie d’un état, le comportement règle le poids de l’IK de cette partie sur le joueur local. Une emote peut ainsi faire bouger les bras, une pose assise immobiliser les jambes et une danse empêcher la locomotion de déplacer les pieds. Rétablissez le poids dans un état ultérieur ou dans les tâches de sortie pour rendre le contrôle au suivi.

## Champs [#fields]

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | Vide | Tâches exécutées à l’entrée dans l’état. |
| `ExitTasks` | `List<BodyControlTask>` | Vide | Tâches exécutées à la sortie de l’état. |

Une partie du corps ne peut figurer qu’une fois dans chaque liste. L’éditeur propose uniquement les parties qui n’y figurent pas encore et supprime les doublons.

## Champs des tâches [#task-fields]

Chaque entrée des deux listes contient les champs suivants.

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Partie du corps (`Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` ou `Locomotion`). |
| `targetWeight` | `float` (de 0 à 1) | `1` | Poids à appliquer à l’IK. Dans le menu déroulant de l’Inspector, Enabled écrit `1` et Disabled écrit `0`. |
| `transitionDuration` | `float` | `0` | Champ inutilisé dans la version actuelle du jeu. |
| `isBlend` | `bool` | `false` | Champ réservé à un mode de mélange masqué dans l’éditeur. Dans la version actuelle du jeu, une tâche avec `isBlend` activé reste sans effet. |

## Effet sur les parties du corps [#what-each-part-controls]

Les poids sont conservés pour le joueur local et le système d’IK les lit à chaque image. Une partie du corps suit son tracker si le suivi de cette partie est actif et si son poids est supérieur à zéro. À `0`, l’animation prend le contrôle de cette partie.

| Cible | Effet avec un poids de `0` |
| --- | --- |
| `Head` | La tête cesse de suivre les mouvements du casque par IK. |
| `Pelvis` | Le bassin cesse de suivre son tracker. |
| `LeftArm`, `RightArm` | L’IK ne déplace plus le bras vers la manette. |
| `LeftLeg`, `RightLeg` | La jambe cesse de suivre le tracker du pied. |
| `Locomotion` | Les pas procéduraux sont désactivés, ce qui maintient les pieds à la position prévue par l’animation. |

## Entrée et sortie d’état [#enter-and-exit]

À l’entrée ou à la sortie de l’état, les tâches s’exécutent dans l’ordre de la liste et appliquent immédiatement leur poids. Les poids persistent après la fin de l’état. Une partie désactivée le reste jusqu’à sa réactivation par une autre tâche ou un script. Quand le jeu retire l’avatar, lors d’un changement d’avatar par exemple, il remet tous les poids à `1`. Un poids resté bloqué ne peut donc pas affecter l’avatar suivant.

Les scripts Lua peuvent également régler ces poids grâce aux méthodes `SetBodyControl...Weight` de l’[API Player](/lua/api/player-api). La dernière valeur écrite prévaut.

## Règles de synchronisation [#sync-rules]

BodyControl agit exclusivement lorsque son Animator se trouve dans la hiérarchie du joueur local, sur l’avatar du porteur et sur son propre client. Sur les autres clients, la première exécution vérifie cette condition et le comportement reste ensuite sans effet. Les autres joueurs voient tout de même le résultat, puisqu’ils reçoivent la pose modifiée de l’avatar depuis le client du porteur. BodyControl est toujours local, ce qui explique l’absence de l’option Local Only.

## Avatars, props et mondes [#avatars-props-and-worlds]

| Contenu | Prise en charge |
| --- | --- |
| Avatars | Oui, pour le porteur, sur l’Animator principal ou n’importe quel autre Animator de l’avatar. |
| Props | Non. L’Animator d’un prop se trouve en dehors de la hiérarchie du joueur local. |
| Mondes | Non. Pour agir sur ces poids depuis un monde, utilisez l’[API Player](/lua/api/player-api) de Lua. |
