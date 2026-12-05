---
title: Ejemplos en el contexto de objeto generable
description: "Qué puede hacer un script de WASM en un objeto generable, qué límites tiene y qué patrones funcionan en ese contexto."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Un script de objeto generable se ejecuta en cada cliente que carga el objeto. La comprobación de alcance permite escribir en la propia jerarquía del objeto y rechaza las escrituras en el mundo, los avatares y otros objetos generables. El cliente de quien lo generó ejecuta el script con el contexto de propietario `Self` y puede destruir el objeto. Cuando el objeto desaparece, se pierde todo el estado del script.

## Qué pueden hacer los scripts de objetos generables

Un script de objeto generable puede leer y escribir en su propia jerarquía. Recibe eventos de ciclo de vida y de física de Unity, eventos del juego como `OnPlayerJoined`, `OnPropSpawned` y `OnPropDespawned`, y `OnPlayerTriggerEnter(Player)` junto con los demás eventos de activación y colisión de jugadores en sus propios colisionadores.

Para saber quién generó el objeto, llama a `Prop.GetCurrentProp().GetSpawner()`. Para saber si lo generó el jugador local, comprueba `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. En el cliente de ese jugador, el script puede llamar a `Prop.Destroy()` sobre su propio objeto generable.

Los objetos generables y los mundos comparten los enlaces de la API para `LocalPlayer` y `LocalPlayer.CharacterController`. Así, un objeto generable como una plataforma de salto puede impulsar al jugador local. El script también puede enviar y recibir mensajes de red con `WasmScripting.Networking` y leer `CVR.CVRInput`, cuyos valores representan las entradas del usuario en ese cliente. La [Guía de scripts para objetos generables](../../prop-scripting.md) describe las funciones disponibles miembro por miembro y muestra cómo apuntar, detectar clics y lanzar rayos.

## Qué no pueden hacer los scripts de objetos generables

`FileStorage`, `WorldPermissions`, `WorldSettings` y `World` solo tienen enlaces para mundos. En un módulo de objeto generable, esas llamadas tienen implementaciones vacías. Lo mismo ocurre con los tipos de Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) y con las operaciones de creación de objetos. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` y todos los constructores de texturas tienen implementaciones vacías en los objetos generables.

El enlace de `Prop.Destroy()` exige el contexto de propietario `Self`. Solo puede llamarlo la VM de quien generó el objeto, además de los scripts de mundo. Un script de objeto generable tampoco puede cambiar transformaciones fuera de la raíz del objeto ni escribir valores de entrada, ya que `CVRInput.Set*` solo surte efecto en las VM de mundo.

## Patrones que funcionan

Usa `WasmUtils.GetOwnerContext()` para saber si el jugador local generó el objeto. Devuelve `Self` en el cliente de ese jugador y `Other` en los demás. Marca con `[WasmSerialized]` los campos de cada objeto cuyos valores quieras trasladar del Inspector al entorno de ejecución. `prop.GetRootTransform()` y `prop.GetRootObject()` hacen llamadas al anfitrión, así que guarda sus resultados en `Start`.

Para sincronizar el estado en red, dale la autoridad a quien generó el objeto. Haz que los demás clientes verifiquen el remitente antes de aplicar los cambios que reciban. Su copia del objeto puede cargarse mucho después que la de quien lo generó. Haz que cada copia solicite el estado actual a ese jugador en `Start`.

## Errores comunes

El estado se pierde cuando el objeto generable desaparece. Si vuelves a generar el objeto, este recibe una VM nueva. Los objetos generables carecen de una API de almacenamiento.

`OnPropSpawned` se dispara cada vez que aparece cualquier objeto generable en el cliente. Usa `Start` para ejecutar código al iniciar tu propio objeto generable.

Las llamadas exclusivas de mundos devuelven valores predeterminados sin lanzar excepciones en un objeto generable. Eso puede ocultar errores, así que consulta la lista del [contexto de mundo](../world/index.md) antes de adaptar un script de mundo. `[DefaultExecutionOrder]` solo cambia el orden de los comportamientos de WASM dentro de una misma VM. El orden con respecto a Unity queda fuera de su alcance.

## Ejemplos incluidos

En el ejemplo del [dado generable](/wasm/examples/prop/dice-roller/), quien genera el dado hace la tirada. Todos ven el mismo resultado y los clientes que lo cargan más tarde solicitan el valor de la cara actual.

## Páginas relacionadas

[Permisos](/wasm/permissions/) explica el modelo de acceso. En [Eventos](/wasm/events/#prop-events) encontrarás las firmas de los eventos de objetos generables, en [Red](/wasm/networking/) los patrones que dan autoridad al propietario y en [Funciones del anfitrión de CVR](/wasm/api/cvr-bindings/#prop) los nombres exactos de los enlaces de la API.
