---
title: Ejemplos de scripts para props
description: "Funciones, límites y patrones de implementación de los scripts de WASM en props."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

El script de un prop se ejecuta en cada cliente que lo carga. La comprobación de alcance permite modificar la jerarquía del propio prop y bloquea las escrituras en el mundo, los avatares y los demás props. El cliente de quien generó el prop ejecuta el script con el contexto de propietario `Self`, lo que le permite destruirlo. Cuando el prop desaparece, se pierde todo el estado del script.

## Funciones disponibles para los scripts de props [#what-prop-scripts-can-do]

El script de un prop puede leer y modificar su propia jerarquía. Recibe los eventos de ciclo de vida y de física de Unity, además de eventos del juego como `OnPlayerJoined`, `OnPropSpawned` y `OnPropDespawned`. En los colisionadores del prop recibe `OnPlayerTriggerEnter(Player)` y los demás eventos de activación y de colisión con jugadores.

`Prop.GetCurrentProp().GetSpawner()` identifica a quien generó el prop, mientras que `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` permite comprobar si fue el jugador local. En el cliente de ese jugador, el script puede destruir su propio prop con `Prop.Destroy()`.

Los props y los mundos comparten los enlaces de la API para `LocalPlayer` y `LocalPlayer.CharacterController`, de modo que un prop como una plataforma de salto puede impulsar al jugador local. El script también puede intercambiar mensajes de red mediante `WasmScripting.Networking` y leer las entradas del usuario de ese cliente mediante `CVR.CVRInput`. La [Guía de scripts para props](../../prop-scripting.md) detalla todos los miembros disponibles y muestra cómo apuntar, detectar clics y lanzar rayos.

## Límites de los scripts de props [#what-prop-scripts-cannot-do]

Como `FileStorage`, `WorldPermissions`, `WorldSettings` y `World` solo tienen enlaces para mundos, las llamadas correspondientes tienen implementaciones vacías en un módulo de prop. Tampoco están disponibles los tipos de Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), salvo una sobrecarga de `Graphics.DrawMeshInstanced` y `RenderParams.lightProbeProxyVolume`. Las operaciones de creación de objetos también están restringidas: `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` y los constructores de texturas se resuelven con implementaciones vacías. Las excepciones son `new PhysicMaterial(...)` y la sobrecarga de ocho argumentos de `new Texture2D(...)`, que el juego enlaza para props mediante las importaciones de compatibilidad con Unity 2022.

Como el enlace de `Prop.Destroy()` exige el contexto de propietario `Self`, solo pueden hacer la llamada la VM de quien generó el prop y los scripts de mundo. El script de un prop tampoco puede modificar transformaciones fuera de la raíz del prop ni escribir valores de entrada, ya que `CVRInput.Set*` solo surte efecto en las VM de mundo.

## Patrones de implementación [#patterns-that-work]

`WasmUtils.GetOwnerContext()` indica si el jugador local generó el prop. Devuelve `Self` en el cliente de ese jugador y `Other` en los demás. Para trasladar los valores de un prop del Inspector al entorno de ejecución, se marcan los campos de estado correspondientes con `[WasmSerialized]`. Como `prop.GetRootTransform()` y `prop.GetRootObject()` son llamadas al anfitrión, conviene guardar sus resultados en `Start` para reutilizarlos.

Para sincronizar el estado en red, se da la autoridad a quien generó el prop y los demás clientes comprueban el remitente de cada mensaje antes de aplicar los cambios. Como la copia de otro cliente puede cargarse mucho después, esa copia solicita el estado actual a quien generó el prop en `Start`.

## Errores comunes [#common-mistakes]

Cuando un prop desaparece, su estado se pierde. Al volver a generar el prop, se crea una VM nueva. Los props carecen de una API de almacenamiento.

`OnPropSpawned` se emite cada vez que aparece cualquier prop en el cliente. Para ejecutar código al iniciarse el propio prop, se usa `Start`.

En un prop, las llamadas exclusivas de mundos devuelven valores predeterminados sin lanzar una excepción, lo que puede ocultar errores. Antes de adaptar código de un mundo, conviene consultar la lista del [contexto de mundo](../world/index.md). El atributo `[DefaultExecutionOrder]` solo ordena los comportamientos de WASM dentro de la misma VM, así que no permite cambiar su orden de ejecución con respecto a Unity.

## Ejemplos incluidos [#included-in-this-book]

En el ejemplo del [prop de dado](/wasm/examples/prop/dice-roller/), solo tira el dado quien lo generó. Todos ven el mismo resultado y los clientes que cargan el prop más tarde solicitan el número que muestra en ese momento.

## Páginas relacionadas [#related]

[Permisos](/wasm/permissions/) explica el modelo de acceso y [Eventos](/wasm/events/#prop-events) recoge las firmas de los eventos de props. [Red](/wasm/networking/) describe los patrones en los que el propietario tiene la autoridad y [Funciones del anfitrión de CVR](/wasm/api/cvr-bindings/#prop) enumera los nombres exactos de los enlaces de la API.
