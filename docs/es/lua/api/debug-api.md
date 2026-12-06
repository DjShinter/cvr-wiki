---
title: "DebugAPI"
description: "La variable global DebugAPI y el objeto RuntimeGizmos, que dibuja líneas, flechas, formas, colisionadores, mallas y texto desde el evento OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` permite ver qué hace un script mientras el juego está en marcha, ya que dibuja elementos de depuración como líneas, esferas y texto. Sus métodos de dibujo solo se pueden llamar desde una función `OnDrawRuntimeGizmos()`. Para que los gizmos se vean, deben estar activadas tanto la opción experimental de gizmos como la categoría de Lua en los ajustes del juego.

## Condiciones de dibujo de los gizmos [#when-gizmos-are-drawn]

El componente registra un gizmo durante la ejecución si está habilitado y el script define la función global `OnDrawRuntimeGizmos()`. El juego llama a esa función cada vez que dibuja los gizmos, algo que solo ocurre si el jugador ha activado tanto los gizmos experimentales como la categoría de Lua en sus ajustes. Como quienes dejen esas opciones desactivadas no verán los gizmos del script, la jugabilidad debe funcionar sin ellos.

Las llamadas a los métodos de dibujo fuera de `OnDrawRuntimeGizmos()` provocan un error.

## DebugAPI [#debugapi]

| Propiedad | Descripción |
| --- | --- |
| `RuntimeGizmos` | Objeto de dibujo de gizmos que se describe en el apartado siguiente. |

## RuntimeGizmos [#runtimegizmos]

### Propiedades [#properties]

| Nombre | Descripción |
| --- | --- |
| `Color : Color` | Color que se usa si la llamada de dibujo no especifica ninguno. |
| `Opacity : float` | Opacidad que se usa si la llamada de dibujo no especifica ninguna. |

### Métodos [#methods]

Cada método admite dos sobrecargas adicionales. Una recibe un `Color` como último argumento y la otra recibe un `Color` y un `opacity` en las dos últimas posiciones.

| Método | Descripción |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Una línea. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Una flecha con origen en `from` y destino en `to`. |
| `DrawSphere(Vector3 position, float radius)` | Una esfera. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | Una caja. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | Un cilindro. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | Un cono. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | Una malla. |
| `DrawCollider(Collider collider)` | La forma de un colisionador. |
| `DrawColliders(Collider[] colliders)` | Las formas de varios colisionadores. |
| `DrawText(Vector3 position, string text, float size)` | Una etiqueta de texto. |

## Ejemplo [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
