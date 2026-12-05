---
title: Ejemplos en el contexto de mundo
description: "Qué puede hacer un script de WASM en un mundo que no puede hacer en un objeto generable, qué límites tiene y qué ejemplos de juegos puedes probar."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Los scripts de mundo disponen de todos los enlaces de la API de los objetos generables, además de `FileStorage` (con permiso), `WorldPermissions`, `WorldSettings`, `World` y los tipos de Unity exclusivos de mundos. La comprobación de alcance permite escribir en los objetos que forman parte de la escena del mundo cargado. La mayoría de los juegos requieren almacenamiento persistente y un estado compartido que gestione un jugador con autoridad, así que suelen hacerse en mundos.

## Qué pueden hacer los scripts de mundo

Un script de mundo puede hacer todo lo que hace uno de objeto generable. También puede mover al jugador local y ajustar sus parámetros de movimiento mediante `LocalPlayer.CharacterController`, con métodos como `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` e `IgnoreCollision`. `LocalPlayer.Respawn()` hace que el jugador reaparezca.

Para guardar datos por mundo, usa `FileStorage`. Requiere `FileStorageApiAllowed` y, en la versión actual del juego, también `FileStorageReadRawFiles` para crear archivos. Con `WorldPermissions.Request(...)` puedes solicitar al usuario acceso a su identidad, a HTTP o al almacenamiento. `WorldSettings.SetPropVisibility` y `WorldSettings.SetPlayerVisibility` funcionan. Los demás métodos de `WorldSettings` que declara el CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) aún carecen de un enlace con el anfitrión y no hacen nada. Un script de mundo también puede leer `World.GetCurrentWorld().Name` y `ContentId`.

El script puede leer y escribir transformaciones en la escena del mundo (alcance `Self`), mover portales con `Portal.SetPosition` y `SetRotation`, y usar `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` y `RenderParams`.

Para escribir valores de entrada con `CVRInput.Set*`, haz la llamada dentro de un método `OnInputReady()`. Las VM de mundo copian los valores al juego justo después de ese evento. Sin el método, el juego no recibe los valores.

## Qué no pueden hacer los scripts de mundo

Un script de mundo no puede cambiar la jerarquía de un avatar remoto. Los avatares son contenido externo y la comprobación de alcance rechaza el acceso. Cada cliente solo puede mover a su jugador local. Para mover a otro jugador, envía un mensaje y deja que su cliente mueva al jugador.

El script tampoco puede crear portales ni generar objetos generables. El acceso al sistema de archivos y a la red se limita a `FileStorage`, `Networking` y lo que permite el permiso de HTTP. `[DefaultExecutionOrder]` solo ordena los comportamientos dentro de una VM, así que no cambia cuándo se ejecutan tus scripts respecto a los sistemas de Unity o CVR.

## Patrones que funcionan

Solicita los permisos una vez en `Start` y vuelve a comprobarlos en `OnWorldPermissionsChanged`.

Para el estado compartido, como la puntuación, el turno o la fase de la partida, da la autoridad a un solo jugador. En la versión actual del juego, `Networking.GetInstanceOwner()` no devuelve un jugador real. Haz que cada cliente elija al jugador con el ID de red más bajo de `Player.GetAllPlayers()`. Todos elegirán al mismo (en [Red](/wasm/networking#authority-patterns) encontrarás la función auxiliar). Comprueba en cada mensaje recibido que el remitente sea el jugador con autoridad que esperas, ya sea el que elegiste con este patrón o uno específico. Empaqueta los mensajes con `BufferWriter` y léelos con `BufferReader`. Una etiqueta de un byte seguida de unos pocos valores primitivos ocupa menos que JSON y tiene una representación determinista.

`FileStorage.WriteFile` reescribe el archivo entero. Guarda al producirse un evento importante o con un temporizador que espere a que dejen de llegar cambios. Evita guardar en cada fotograma. Para el HUD, actualiza el texto de TMP cuando cambie el estado. Cuando termine la partida, deshaz los cambios aplicados al jugador con `LocalPlayer.CharacterController.Reset()` o `ResetOverrideGravity()`.

## Errores comunes

Evita el trabajo sin límite en cada fotograma, como recorrer listas de jugadores o crear objetos temporales. Cada llamada del anfitrión al módulo tiene un presupuesto de tiempo controlado por épocas (50 ms para las VM de mundo en la versión actual del juego). Si se agota, se produce un fallo de WASM. En [Rendimiento](/wasm/performance/) se explica cómo mantenerte dentro de ese límite.

`OnApplicationQuit` y los demás eventos no permitidos nunca se despachan. El atributo `[RuntimeInitializeOnLoadMethod]` de Unity tampoco ejecutará tu código. Usa `Start` o `[WasmRuntimeInitializeOnLoadMethod]` del CCK.

`Time.time` se reinicia con la escena. Para medir el tiempo transcurrido entre sesiones, consulta el reloj con `DateTimeOffset.UtcNow`.

## Ejemplos incluidos

| Ejemplo | Qué muestra |
|---------|---------------|
| [Juego incremental de clics](/wasm/examples/world/clicker/) | Un botón que suma clics y desbloquea objetos al alcanzar ciertos umbrales. |
| [Juego incremental pasivo](/wasm/examples/world/idle/) | Generación de recursos con el paso del tiempo, incluso sin conexión. |
| [Novela visual](/wasm/examples/world/visual-novel/) | Árbol de diálogos con ramificaciones y aparición gradual del texto. |
| [Juego por turnos](/wasm/examples/world/turn-based/) | Juego de cuadrícula para dos jugadores en el que uno tiene la autoridad y valida cada jugada. |
| [RPG](/wasm/examples/world/rpg/) | Estadísticas, subida de nivel y guardado y carga para un solo jugador. |
| [RPG sincronizado en red](/wasm/examples/world/networked-rpg/) | Versión multijugador en la que un jugador con autoridad gestiona el grupo. |

## Páginas relacionadas

[Permisos](/wasm/permissions/) explica el modelo de acceso y [Permisos del mundo](/wasm/world-permissions/) describe las funciones que requieren aprobación del usuario. Consulta [Almacenamiento de archivos](/wasm/file-storage/) para guardar datos y [Red](/wasm/networking/) para enviar mensajes entre clientes.
