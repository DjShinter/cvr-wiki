---
title: "DebugAPI"
description: "La variable global DebugAPI y los gizmos que RuntimeGizmos dibuja desde el evento OnDrawRuntimeGizmos, como líneas, flechas, formas, colisionadores, mallas y texto."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` dibuja figuras de depuración, como líneas, esferas y texto, mientras el juego está en marcha. Úsalo para ver qué está haciendo un script. Llama a sus métodos de dibujo solo desde una función `OnDrawRuntimeGizmos()`. Para ver los gizmos, activa la opción experimental de gizmos y la categoría de Lua en los ajustes del juego.

## Cuándo se dibujan los gizmos

Si tu script define una función global `OnDrawRuntimeGizmos()`, el componente registra un gizmo mientras está habilitado. El juego llama a esa función cada vez que dibuja los gizmos, siempre que el jugador haya activado tanto los gizmos experimentales como la categoría de Lua en sus ajustes. Quien deje esas opciones desactivadas no verá tus gizmos, así que evita que la jugabilidad dependa de ellos.

Si llamas a un método de dibujo fuera de `OnDrawRuntimeGizmos()`, se produce un error.

## DebugAPI

| Propiedad | Descripción |
| --- | --- |
| `RuntimeGizmos` | Objeto que dibuja los gizmos y cuyos miembros se describen a continuación. |

## RuntimeGizmos

### Propiedades

| Nombre | Descripción |
| --- | --- |
| `Color : Color` | Color predeterminado cuando la llamada no especifica uno. |
| `Opacity : float` | Opacidad predeterminada cuando la llamada no especifica una. |

### Métodos

Cada método tiene además dos sobrecargas que aceptan al final un argumento `Color` o dos argumentos, `Color` y `opacity`.

| Método | Descripción |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Dibuja una línea. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Dibuja una flecha que va de `from` a `to`. |
| `DrawSphere(Vector3 position, float radius)` | Dibuja una esfera. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Dibuja una caja. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Dibuja un cilindro. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Dibuja un cono. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Dibuja una malla. |
| `DrawCollider(Collider collider)` | Dibuja la forma de un colisionador. |
| `DrawColliders(Collider[] colliders)` | Dibuja las formas de varios colisionadores. |
| `DrawText(Vector3 position, string text, float size)` | Dibuja una etiqueta de texto. |

## Ejemplo

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
