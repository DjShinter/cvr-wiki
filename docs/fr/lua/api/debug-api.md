---
title: "DebugAPI"
description: "La variable globale DebugAPI et son outil de dessin RuntimeGizmos permettent de tracer des lignes, des flèches, des formes, des colliders, des maillages et du texte lors de l’événement OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` trace des lignes ou des sphères et affiche du texte en jeu pour vous aider à voir ce que fait votre script. Appelez ses méthodes de dessin uniquement dans une fonction `OnDrawRuntimeGizmos()`. Pour voir les tracés, activez les gizmos expérimentaux dans les paramètres du jeu, puis la catégorie Lua.

## Quand les gizmos sont dessinés

Si votre script définit une fonction globale `OnDrawRuntimeGizmos()`, le composant enregistre un gizmo en jeu tant qu’il est activé. Le jeu appelle cette fonction chaque fois qu’il dessine les gizmos, à condition que le joueur ait activé les gizmos expérimentaux et la catégorie Lua dans ses paramètres. Les joueurs qui laissent ces options désactivées ne verront jamais vos gizmos. Faites en sorte que le déroulement du jeu n’en dépende pas.

Tout appel à une méthode de dessin en dehors de `OnDrawRuntimeGizmos()` provoque une erreur.

## DebugAPI

| Propriété | Description |
| --- | --- |
| `RuntimeGizmos` | L’outil de dessin de gizmos décrit ci-dessous. |

## RuntimeGizmos

### Propriétés

| Nom | Description |
| --- | --- |
| `Color : Color` | Couleur utilisée lorsqu’un appel de dessin ne précise pas de couleur. |
| `Opacity : float` | Opacité utilisée lorsqu’un appel de dessin ne précise pas d’opacité. |

### Méthodes

Chaque méthode propose aussi deux surcharges. L’une ajoute un dernier argument `Color`, l’autre ajoute deux arguments, `Color` et `opacity`.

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

## Exemple

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
