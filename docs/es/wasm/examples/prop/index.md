---
title: Ejemplos de scripts para props
description: "Funciones, límites y patrones de implementación de los scripts de WASM en props."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

El script de un prop se ejecuta en todos los clientes que han cargado el prop y permiten ejecutar sus scripts (de forma predeterminada, quien lo generó y sus amigos). Puede modificar objetos dentro de su propio prop, pero ninguno fuera de él, y determinar si se ejecuta en el cliente de quien lo generó. Al eliminar el prop, se pierde todo el estado del script.

## Funciones disponibles para los scripts de props [#what-prop-scripts-can-do]

El script de un prop puede leer y modificar los objetos bajo la raíz de su propio prop. Recibe los eventos de ciclo de vida y de física de Unity, eventos del juego como `OnPlayerJoined`, `OnPropSpawned` y `OnPropDespawned`, así como `OnPlayerTriggerEnter(Player)` y los demás eventos de activación y colisión con jugadores en sus propios colisionadores.

Para identificar a quien generó el prop, se llama a `Prop.GetCurrentProp().GetSpawner()`. La comprobación `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` permite determinar si esa copia se ejecuta en el cliente de ese jugador, donde el contexto es `Self`, y en los demás es `Other`. La copia de quien generó el prop puede eliminarlo con `Prop.Destroy()`.

Los props también disponen de `LocalPlayer` y `LocalPlayer.CharacterController`, de modo que un prop como una plataforma de salto puede impulsar al jugador local. Un prop puede enviar y recibir mensajes de red mediante `Networking`, y cada copia de ese mismo prop generado recibe lo que envían las demás. También puede leer `CVR.CVRInput`, cuyos valores siempre corresponden a las entradas del jugador de ese cliente. La [Guía de scripts para props](../../prop-scripting.md) detalla las funciones disponibles y muestra cómo apuntar, detectar clics y lanzar rayos.

## Límites de los scripts de props [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` y `World` son exclusivos de mundos. En un prop, las llamadas se compilan, pero no hacen nada y devuelven valores predeterminados sin emitir ningún error. La creación de objetos también es exclusiva de mundos. En un prop, `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` y la mayoría de los constructores de `Texture2D` no hacen nada. Una llamada que debería devolver un objeto devuelve uno que no es `null`, pero que no corresponde al objeto solicitado. En Unity se prepara el prop con todo lo necesario y se activan o desactivan sus partes con `SetActive`. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` y las llamadas de `Graphics` también son exclusivos de mundos, por lo que para leer los controles del jugador se usa `CVRInput` en lugar de `Input`. Las excepciones que sí funcionan en props son `new PhysicMaterial(...)`, el constructor de ocho argumentos `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` y la sobrecarga de doce argumentos de `Graphics.DrawMeshInstanced` que termina con un `LightProbeProxyVolume`. Cada página de la [referencia de tipos](/wasm/api/types/) indica qué miembros funcionan en props.

`Prop.Destroy()` solo funciona en el cliente de quien generó el prop. En cualquier otro cliente lanza una excepción cuyo mensaje indica que requiere el contexto de propietario `Self`. El script de un prop tampoco puede modificar objetos fuera de su propio prop (el mundo, los avatares u otros props), y `CVRInput.Set*` no surte efecto en un prop, ya que solo los scripts de mundo pueden modificar las entradas del jugador.

## Patrones de implementación [#patterns-that-work]

Se lee `WasmUtils.GetOwnerContext()` una vez en `Start` para saber si el jugador local generó el prop. Los campos privados que se quieran configurar en el Inspector se marcan con `[SerializeField]`. Si solo llevan `[WasmSerialized]`, conservan el valor del código porque Unity no los muestra ni los guarda. Se guardan los resultados de `prop.GetRootTransform()` y `prop.GetRootObject()` en `Start` para reutilizarlos en lugar de consultarlos en cada fotograma.

Cuando todos los jugadores deben ver el mismo estado, se da la autoridad a quien generó el prop y las demás copias solo aplican los mensajes recibidos después de comprobar el remitente. Como la copia del prop de otro jugador puede cargarse mucho después de la original, esa copia solicita el estado actual a quien generó el prop desde su propio `Start`.

## Errores comunes [#common-mistakes]

El estado de un prop se pierde al eliminarlo. Si se vuelve a generar, empieza desde cero. Los props carecen de una API de almacenamiento.

`OnPropSpawned` no indica que acaba de generarse el propio prop. Se ejecuta por cada prop que se genera mientras el script está en funcionamiento. Para ejecutar código al iniciarse el propio prop, se usa `Start`.

Las llamadas exclusivas de mundos no lanzan excepciones en un prop. Devuelven valores predeterminados sin avisar, lo que puede ocultar errores. Conviene consultar la lista del [contexto de mundo](../world/index.md) antes de adaptar código de mundo. Además, `[DefaultExecutionOrder]` se compila, pero no surte efecto en el CCK actual, así que cuando el orden importa, se llama a un script desde otro.

## Pruebas [#test-it]

Build & Test no genera props en la versión actual del juego. ChilloutVR muestra «Loading local test prop» y no aparece nada. Para probar un prop, se sube y se genera en el juego. El cliente local basta para probar la lógica cuyo efecto solo ve quien lo generó. Para cualquier función sincronizada, hace falta un segundo cliente. Se entra a la misma instancia desde otro cliente, se genera el prop en uno y se comprueba qué ve el otro, incluso después de que vuelva a entrar. Para que el segundo cliente ejecute el script del prop, debe utilizar una cuenta amiga de quien lo generó o tener el filtro Scripts para props configurado en Show.

## Ejemplos de esta sección [#examples-in-this-section]

En el [prop de dado](/wasm/examples/prop/dice-roller/), quien lo generó tira el dado, todos ven el mismo resultado y los jugadores que cargan el prop más tarde solicitan el número que muestra en ese momento.

## Páginas relacionadas [#related]

[Permisos](/wasm/permissions/) explica el modelo de acceso, [Eventos](/wasm/events/#prop-events) recoge las firmas de los eventos de props, [Red](/wasm/networking/) describe los patrones en los que quien generó el prop tiene la autoridad y [API de CVR](/wasm/api/cvr-bindings/#prop) recoge los miembros de `Prop`.
