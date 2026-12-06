---
title: Ejemplos de scripts para mundos
description: "Funciones, límites y catálogo de ejemplos de juegos con scripts de WASM para mundos, con las diferencias respecto a los props."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Los scripts de mundo disponen del conjunto completo de enlaces de la API. A los enlaces disponibles para props se suman `FileStorage` (con permiso), `WorldPermissions`, `WorldSettings`, `World` y los tipos de Unity exclusivos de mundos. La comprobación de alcance permite modificar un objeto de la escena siempre que forme parte de la escena del mundo cargado. La mayoría de los juegos se implementan en mundos porque requieren almacenamiento persistente y un estado compartido que controle un jugador con autoridad.

## Funciones disponibles para los scripts de mundo [#what-world-scripts-can-do]

Además de todas las funciones de los scripts de props, los scripts de mundo pueden mover al jugador local y ajustar su movimiento mediante `LocalPlayer.CharacterController`, con métodos como `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` e `IgnoreCollision`, entre otros. `LocalPlayer.Respawn()` hace reaparecer al jugador.

`FileStorage` permite guardar datos por mundo y requiere `FileStorageApiAllowed`, además de `FileStorageReadRawFiles` para crear archivos en la versión actual del juego. `WorldPermissions.Request(...)` solicita al usuario permiso para acceder a su identidad, usar HTTP o acceder al almacenamiento. La API permite usar `WorldSettings.SetPropVisibility` y `WorldSettings.SetPlayerVisibility`. Los demás métodos de `WorldSettings` que declara el CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) aún carecen de un enlace con el anfitrión, por lo que las llamadas no tienen efecto. El script de mundo también puede leer `World.GetCurrentWorld().Name` y `ContentId`.

El script puede leer y modificar transformaciones en la escena del mundo (alcance `Self`), mover portales con `Portal.SetPosition` y `SetRotation`, y utilizar `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` y `RenderParams`.

Para escribir valores de entrada con `CVRInput.Set*`, la llamada se hace dentro de un método `OnInputReady()`. Las VM de mundo devuelven esos valores al juego justo después del evento. Si el método falta, no se copia ningún valor.

## Límites de los scripts de mundo [#what-world-scripts-still-cannot-do]

La comprobación de alcance impide que un script de mundo modifique la jerarquía de un avatar remoto, ya que el avatar es contenido externo. Cada cliente solo puede mover a su jugador local. Para desplazar a otro jugador, el script envía un mensaje para que el cliente receptor mueva a su propio jugador.

El script tampoco puede crear portales ni generar props. El acceso al sistema de archivos y a la red está limitado a `FileStorage`, `Networking` y lo que autorice el permiso de HTTP. Como `[DefaultExecutionOrder]` solo ordena los comportamientos dentro de una VM, tampoco permite cambiar cuándo se ejecutan los scripts con respecto a los sistemas de Unity o CVR.

## Patrones de implementación [#patterns-that-work]

Los permisos se solicitan una sola vez en `Start` y se vuelven a comprobar en `OnWorldPermissionsChanged`.

Para gestionar un estado compartido, como la puntuación, el turno o la fase de la partida, se asigna la autoridad a un solo jugador. En la versión actual del juego, `Networking.GetInstanceOwner()` no sirve para elegirlo, porque no devuelve un jugador real. Si cada cliente elige de `Player.GetAllPlayers()` al jugador con el ID de red más bajo, todos eligen al mismo. La función auxiliar se encuentra en [Red](/wasm/networking#authority-patterns). Cada mensaje recibido se comprueba para confirmar que el remitente sea el jugador con autoridad esperado, ya se trate del elegido con ese patrón o de un jugador concreto. Los mensajes se empaquetan con `BufferWriter` y se leen con `BufferReader`. Una etiqueta de un byte seguida de unos pocos valores primitivos ocupa menos que JSON y ofrece una representación más determinista.

Como `FileStorage.WriteFile` reescribe el archivo completo, el guardado se reserva para eventos relevantes o se programa con un temporizador que espera a que dejen de llegar cambios. El texto de TMP del HUD también se actualiza solo cuando cambia el estado. Así se evita guardar o actualizar el texto en cada fotograma. Al terminar la partida, los cambios aplicados al jugador se revierten con `LocalPlayer.CharacterController.Reset()` o `ResetOverrideGravity()`.

## Errores comunes [#common-mistakes]

Conviene evitar el trabajo sin límite en cada fotograma, como recorrer listas de jugadores o crear objetos temporales. Cada llamada del anfitrión al módulo está sujeta a un presupuesto de tiempo controlado por épocas, que en la versión actual del juego es de 50 ms para las VM de mundo. Si se agota, la VM sufre un fallo de WASM. En [Rendimiento](/wasm/performance/) se explica cómo respetar ese límite.

El juego nunca emite `OnApplicationQuit` ni los demás eventos no permitidos. El atributo `[RuntimeInitializeOnLoadMethod]` de Unity tampoco hace que se ejecute el código del script. Para inicializarlo se usa `Start` o el atributo `[WasmRuntimeInitializeOnLoadMethod]` del CCK.

Como `Time.time` se reinicia con la escena, no sirve para medir el tiempo real transcurrido. Para medirlo entre sesiones se usa `DateTimeOffset.UtcNow`.

## Ejemplos incluidos [#included-in-this-book]

| Ejemplo | Mecánica ilustrada |
|---------|---------------|
| [Juego incremental de clics](/wasm/examples/world/clicker/) | Un solo botón y umbrales que desbloquean objetos. |
| [Juego incremental pasivo](/wasm/examples/world/idle/) | Acumulación de recursos con el tiempo, incluso sin conexión. |
| [Novela visual](/wasm/examples/world/visual-novel/) | Árbol de diálogo con ramificaciones y aparición gradual del texto. |
| [Juego por turnos](/wasm/examples/world/turn-based/) | Partida en una cuadrícula entre dos jugadores, con un jugador con autoridad que valida cada jugada. |
| [RPG](/wasm/examples/world/rpg/) | Estadísticas, subida de nivel, guardado y carga para partidas de un jugador. |
| [RPG sincronizado en red](/wasm/examples/world/networked-rpg/) | Versión multijugador en la que el jugador con autoridad gestiona el grupo. |

## Páginas relacionadas [#related]

[Permisos](/wasm/permissions/) explica el modelo de acceso y [Permisos del mundo](/wasm/world-permissions/) describe las funciones que requieren la autorización del usuario. [Almacenamiento de archivos](/wasm/file-storage/) explica cómo guardar los datos y [Red](/wasm/networking/) describe el envío de mensajes entre clientes.
