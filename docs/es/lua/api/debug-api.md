---
title: "DebugAPI"
description: "La variable global DebugAPI y su objeto de dibujo RuntimeGizmos, con el que se dibujan líneas, flechas, formas, colisionadores, mallas y texto desde el evento OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` dibuja formas de depuración, como líneas, esferas y texto, mientras el juego está en marcha. Sirve para visualizar lo que hace un script, como la trayectoria de un rayo, el tamaño de un volumen de activación o el objetivo seleccionado. Sus métodos de dibujo solo deben invocarse desde una función `OnDrawRuntimeGizmos()` y es necesario activar los gizmos experimentales del juego para verlos.

## Condiciones de dibujo de los gizmos [#when-gizmos-are-drawn]

La función global `OnDrawRuntimeGizmos()` se define en el nivel superior del script. Mientras el componente esté habilitado, el juego invoca la función cada vez que dibuja los gizmos. Al igual que los demás eventos, tiene un límite de 1 segundo. El juego solo dibuja los gizmos para los jugadores que tienen activada la opción experimental de gizmos en los ajustes (desactivada de forma predeterminada) y mantienen activa la categoría de gizmos de Lua (activada de forma predeterminada). Los demás jugadores nunca los ven, por lo que ningún elemento de la jugabilidad debe depender de ellos.

Invocar un método de dibujo en cualquier otro lugar, por ejemplo, en `Update`, genera el error `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` y detiene el script.

## DebugAPI [#debugapi]

| Propiedad | Descripción |
| --- | --- |
| `RuntimeGizmos` | Objeto de dibujo de gizmos descrito a continuación. |

## RuntimeGizmos [#runtimegizmos]

### Propiedades [#properties]

| Nombre | Descripción |
| --- | --- |
| `Color : Color` | Color predeterminado para las llamadas de dibujo que no lo especifican. |
| `Opacity : float` | Opacidad predeterminada para las llamadas de dibujo que no la especifican. |

### Métodos [#methods]

Cada método cuenta además con dos sobrecargas que añaden un `Color`, o un `Color` y un `opacity`, como últimos argumentos.

| Método | Descripción |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | Una línea. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | Una flecha desde `from` hasta `to`. |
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
