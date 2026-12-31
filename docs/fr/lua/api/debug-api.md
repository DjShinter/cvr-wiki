---
title: "DebugAPI"
description: "Variable globale DebugAPI et outil de dessin RuntimeGizmos pour afficher des lignes, des flèches, des formes, des colliders, des maillages et du texte lors de l’événement OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` affiche en jeu des formes de débogage, comme des lignes, des sphères et du texte. Ces tracés permettent de visualiser les actions d’un script, par exemple la trajectoire d’un lancer de rayon, les dimensions d’un volume de déclenchement ou la cible retenue par le script. Appelez les méthodes de dessin exclusivement dans une fonction `OnDrawRuntimeGizmos()` et activez les gizmos expérimentaux du jeu pour les voir.

## Conditions d’affichage des gizmos [#when-gizmos-are-drawn]

Définissez une fonction globale `OnDrawRuntimeGizmos()` au niveau principal du script. Tant que le composant est activé, le jeu appelle cette fonction à chaque dessin des gizmos. Comme tous les événements, elle dispose d’une seconde au maximum. Le jeu affiche les gizmos uniquement pour les joueurs qui ont activé les gizmos expérimentaux dans les paramètres (désactivés par défaut) et laissé la catégorie de gizmos Lua activée (elle l’est par défaut). Les autres joueurs ne les voient jamais. Veillez donc à ce qu’aucune mécanique de jeu ne dépende de ces tracés.

Un appel à une méthode de dessin ailleurs dans le script, par exemple dans `Update`, déclenche l’erreur `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` et arrête le script.

## DebugAPI [#debugapi]

| Propriété | Description |
| --- | --- |
| `RuntimeGizmos` | Outil de dessin de gizmos présenté ci-dessous. |

## RuntimeGizmos [#runtimegizmos]

### Propriétés [#properties]

| Nom | Description |
| --- | --- |
| `Color : Color` | Couleur par défaut des appels de dessin sans argument de couleur. |
| `Opacity : float` | Opacité par défaut des appels de dessin sans argument d’opacité. |

### Méthodes [#methods]

Chaque méthode propose également deux surcharges qui ajoutent à la fin des arguments soit une valeur `Color`, soit une valeur `Color` et une valeur `opacity`.

| Méthode | Description |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Une ligne. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Une flèche de `from` à `to`. |
| `DrawSphere(Vector3 position, float radius)` | Une sphère. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Un parallélépipède. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Un cylindre. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Un cône. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Un maillage. |
| `DrawCollider(Collider collider)` | La forme d’un collider. |
| `DrawColliders(Collider[] colliders)` | Les formes de plusieurs colliders. |
| `DrawText(Vector3 position, string text, float size)` | Un libellé de texte. |

## Exemple [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
