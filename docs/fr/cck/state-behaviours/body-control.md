---
title: "BodyControl"
description: "Comportement d’état qui active ou désactive l’IK de la tête, du bassin, des bras, des jambes et de la locomotion du joueur local à l’entrée ou à la sortie d’un état de l’Animator."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl permet à une animation d’avatar de prendre le relais du suivi sur une partie du corps. À l’entrée ou à la sortie d’un état, il règle le poids de l’IK de cette partie pour le joueur local. Une emote peut ainsi animer les bras, une position assise maintenir les jambes ou une danse empêcher la locomotion de déplacer les pieds. Rétablissez le poids dans un état ultérieur ou dans les tâches de sortie pour rendre la main au suivi.

## Champs [#fields]

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | Vide | Tâches exécutées dans `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | Vide | Tâches exécutées dans `OnStateExit`. |

Chaque liste ne peut contenir qu’une entrée par partie du corps. L’éditeur propose uniquement les parties absentes de la liste et `OnValidate` supprime les doublons.

## Champs des tâches [#task-fields]

Chaque entrée est un `ABI.CCK.Components.BodyControlTask`.

| Nom | Type | Valeur par défaut | Description |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Partie du corps : `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` ou `Locomotion`. |
| `targetWeight` | `float` (de 0 à 1) | `1` | Poids de l’IK à appliquer. L’Inspector propose une liste déroulante. Enabled écrit `1` et Disabled écrit `0`. |
| `transitionDuration` | `float` | `0` | Inutilisé dans la version actuelle du jeu. |
| `isBlend` | `bool` | `false` | Réservé à un mode de mélange masqué dans l’éditeur. Dans la version actuelle du jeu, une tâche dont `isBlend` est activé est sans effet. |

## Effet sur les parties du corps [#what-each-part-controls]

Les poids sont enregistrés pour le joueur local et lus par le système d’IK à chaque image. Une partie suit sa balise de suivi uniquement si ce suivi est actif et si son poids est supérieur à zéro. À `0`, l’animation prend le relais.

| Cible | Effet avec un poids de `0` |
| --- | --- |
| `Head` | La tête ne suit plus le casque via l’IK. |
| `Pelvis` | Le bassin ne suit plus sa balise de suivi. |
| `LeftArm`, `RightArm` | Le bras ne suit plus la manette. |
| `LeftLeg`, `RightLeg` | La jambe ne suit plus la balise de suivi du pied. |
| `Locomotion` | Les pas procéduraux sont désactivés. Les pieds restent là où l’animation les place. |

## Entrée et sortie d’état [#enter-and-exit]

Les tâches s’exécutent dans l’ordre de la liste à l’entrée ou à la sortie et fixent immédiatement le poids. La fin de l’état ne réinitialise aucun poids. Une partie désactivée le reste jusqu’à ce qu’une autre tâche ou un script la réactive. Le jeu rétablit tous les poids à `1` quand il retire l’avatar, par exemple lors d’un changement d’avatar. Un poids laissé à zéro ne se propage donc pas à l’avatar suivant.

Les scripts Lua peuvent écrire les mêmes poids avec les méthodes `SetBodyControl...Weight` de l’[API Player](/lua/api/player-api). La dernière écriture s’applique.

## Règles de synchronisation [#sync-rules]

BodyControl agit uniquement si son Animator se trouve sous le joueur local, donc sur l’avatar du porteur et sur son propre client. Les autres clients font cette vérification à la première exécution, puis ignorent le comportement. Les autres joueurs voient tout de même le résultat, car ils reçoivent la pose modifiée sur le client du porteur. Le comportement étant toujours local, il n’a pas d’option Local Only.

## Avatars, props et mondes [#avatars-props-and-worlds]

| Contenu | Prise en charge |
| --- | --- |
| Avatars | Oui, pour le porteur, sur l’Animator principal ou tout autre Animator de l’avatar. |
| Props | Non. L’Animator d’un prop ne se trouve pas sous le joueur local. |
| Mondes | Non. Pour modifier ces poids depuis un monde, utilisez l’[API Player](/lua/api/player-api) de Lua. |
