---
title: "DebugAPI"
description: "La variable globale DebugAPI expose RuntimeGizmos pour afficher des lignes, des flèches, des formes, des colliders, des maillages et du texte lors de l’événement OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` permet de visualiser ce que fait un script à l’aide de gizmos de débogage, par exemple des lignes, des sphères ou du texte affichés en jeu. Appelez ses méthodes de dessin uniquement dans une fonction `OnDrawRuntimeGizmos()`. Pour afficher les gizmos, activez les gizmos expérimentaux et la catégorie Lua dans les paramètres du jeu.

## Conditions d’affichage des gizmos [#when-gizmos-are-drawn]

Tant qu’il est activé, le composant enregistre un gizmo en jeu si le script définit la fonction globale `OnDrawRuntimeGizmos()`. Le jeu appelle cette fonction chaque fois qu’il dessine les gizmos, à condition que le joueur ait activé les gizmos expérimentaux et la catégorie Lua dans ses paramètres. Comme ces tracés restent invisibles aux joueurs qui laissent ces options désactivées, veillez à ce que le déroulement du jeu ne dépende pas de leur affichage.

Le jeu signale une erreur si le script appelle une méthode de dessin en dehors de `OnDrawRuntimeGizmos()`.

## DebugAPI [#debugapi]

| Propriété | Description |
| --- | --- |
| `RuntimeGizmos` | L’outil de dessin de gizmos décrit ci-dessous. |

## RuntimeGizmos [#runtimegizmos]

### Propriétés [#properties]

| Nom | Description |
| --- | --- |
| `Color : Color` | Couleur utilisée lorsqu’un appel de dessin ne précise pas de couleur. |
| `Opacity : float` | Opacité utilisée lorsqu’un appel de dessin ne précise pas d’opacité. |

### Méthodes [#methods]

Chaque méthode existe aussi sous deux formes surchargées, qui ajoutent en fin de liste soit un argument `Color`, soit les arguments `Color` et `opacity`.

| Méthode | Description |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Trace une ligne. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Trace une flèche de `from` à `to`. |
| `DrawSphere(Vector3 position, float radius)` | Dessine une sphère. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Dessine une boîte. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Dessine un cylindre. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Dessine un cône. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Dessine un maillage. |
| `DrawCollider(Collider collider)` | Dessine la forme d’un collider. |
| `DrawColliders(Collider[] colliders)` | Dessine la forme de plusieurs colliders. |
| `DrawText(Vector3 position, string text, float size)` | Affiche un libellé. |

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
