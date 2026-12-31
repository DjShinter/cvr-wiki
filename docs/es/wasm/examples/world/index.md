---
title: Ejemplos para el contexto de mundo
description: "Posibilidades y límites de los scripts WASM de mundo frente a los de props, y colección completa de ejemplos de juegos."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

El contexto de mundo es el que más posibilidades ofrece a los scripts. Además de todas las funciones disponibles en props, admite `FileStorage` (con el permiso del jugador), `WorldPermissions`, `WorldSettings`, la creación de objetos durante la ejecución y los tipos de Unity exclusivos de mundos. También permite modificar cualquier objeto de la propia escena del mundo. La mayoría de los juegos se crean en mundos, puesto que necesitan guardar el progreso y compartir el estado entre todos los jugadores.

## Funciones disponibles para los scripts de mundo [#what-world-scripts-can-do]

Los scripts de mundo tienen todas las capacidades de los scripts de props, que ya permiten desplazar al jugador local y ajustar su movimiento mediante `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision`, entre otros). También permiten hacer reaparecer al jugador con `LocalPlayer.Respawn()` y mover portales con `Portal.SetPosition` y `SetRotation`. Las siguientes funciones son exclusivas de mundos.

Para guardar datos por jugador y por mundo existe `FileStorage`. El jugador debe conceder el permiso `FileStorageApiAllowed` y, en la versión actual del juego, también `FileStorageReadRawFiles` para que se pueda crear un archivo. `WorldPermissions.Request(...)` solicita al jugador acceso a la identidad de usuario, al almacenamiento de archivos o a HTTPS, y `OnWorldPermissionsChanged` permite conocer las opciones elegidas. Los métodos `WorldSettings.SetPropVisibility` y `WorldSettings.SetPlayerVisibility` funcionan. En la implementación de `WorldSettings` del CCK, `SetPropUsability`, `SetPenVisibility` y `SetPenUsability` solo aparecen en un comentario, por lo que no existen ni en Unity ni en el módulo del script. Un script que los invoque no compila. `World.GetCurrentWorld()` existe, pero en la versión actual del juego lanza una excepción (el registro del juego muestra `NotImplementedException`), al igual que `Name` y `ContentId`.

Un script de mundo puede leer y modificar cualquier objeto de la escena del mundo, crear objetos con `Instantiate`, `AddComponent`, `new GameObject()` y `new Material(...)`, y utilizar `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` y `RenderParams`.

También puede modificar las entradas del jugador. Dentro de un método llamado `OnInputReady()`, los valores establecidos con `CVRInput.Set*` sustituyen las entradas del jugador durante ese fotograma. Fuera de `OnInputReady`, así como en props y avatares, las escrituras no tienen efecto.

## Límites de los scripts de mundo [#what-world-scripts-still-cannot-do]

Un script de mundo no puede modificar props ni avatares, aunque estén presentes en el mundo, porque son contenido ajeno. Intentar escribir en ellos lanza una excepción que indica que el destino no es contenido propio. La eliminación de props es una excepción. `prop.Destroy()` elimina un prop generado por el jugador local y oculta los props de otros jugadores solo en ese cliente, igual que la opción Hide del menú. Un script de mundo se ejecuta en cada cliente, por lo que, si todos realizan la llamada, el prop desaparece para todos ([API de CVR](/wasm/api/cvr-bindings/#prop)). Tampoco puede desplazar a otro jugador. Cada cliente solo puede mover a su jugador local, por lo que es necesario enviar un mensaje para que el cliente del otro jugador se encargue de moverlo.

El script tampoco puede crear portales ni generar props, ni acceder al sistema de archivos o a la red fuera de `FileStorage` y `Networking`. Los permisos del mundo incluyen HTTPS Requests, pero el módulo actual del CCK carece de una API con la que los scripts puedan realizar esas solicitudes. `[DefaultExecutionOrder]` compila, pero no tiene efecto en el CCK actual, por lo que no establece el orden de ejecución de los scripts propios ni de ningún otro elemento. Si el orden importa, un script puede llamar a otro.

## Patrones de implementación [#patterns-that-work]

Los permisos se solicitan una sola vez en `Start` y se gestionan en `OnWorldPermissionsChanged`, que se ejecuta con las opciones guardadas al cargar el mundo y de nuevo cada vez que el jugador aplica otras opciones.

Para un estado compartido, como la puntuación, el turno o la fase de la partida, se asigna la autoridad a un solo jugador. En la versión actual del juego, `Networking.GetInstanceOwner()` no sirve para elegirlo porque no devuelve ningún jugador real. Por ello, cada cliente selecciona al jugador con el ID de red más bajo de `Player.GetAllPlayers()` y todos coinciden en la elección (la función auxiliar se encuentra en [Red](/wasm/networking#authority-patterns)). Cada vez que llega un mensaje se comprueba que el remitente sea el jugador con autoridad esperado. Los mensajes se empaquetan con `BufferWriter` y se leen con `BufferReader`. Una etiqueta de un byte seguida de unos pocos valores ocupa menos espacio que JSON y ofrece una representación más predecible.

`FileStorage.WriteFile` reescribe el archivo completo, por lo que el guardado se reserva para eventos relevantes o se programa con un temporizador, nunca en cada fotograma. Lo mismo se aplica al HUD, cuyo texto solo se actualiza cuando cambia el estado. Al terminar la partida, se revierten los cambios aplicados al jugador con `LocalPlayer.CharacterController.Reset()` o `ResetOverrideGravity()`.

## Errores comunes [#common-mistakes]

Dentro de un mismo evento conviene evitar el trabajo sin límite, como recorrer listas largas de jugadores o crear objetos temporales de gran tamaño en cada fotograma. Cada llamada al script dispone de un presupuesto de tiempo de entre 10 y 200 ms en mundos. Si se supera, la llamada se interrumpe y aparece un error en el registro del juego. En [Límites](/wasm/limits/) figuran las cifras y en [Rendimiento](/wasm/performance/) se explica cómo respetarlas.

Nunca se llama a `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` ni `OnGUI`. Los atributos `[RuntimeInitializeOnLoadMethod]` de Unity y `[WasmRuntimeInitializeOnLoadMethod]` del CCK no están disponibles para los scripts y no compilan, por lo que el código de inicialización se coloca en `Awake` o `Start`.

`Time.time` cuenta los segundos desde el inicio del juego, por lo que no sirve para medir el tiempo entre sesiones ni para comparar tiempos entre clientes. Para ello se usa `DateTimeOffset.UtcNow`, que proporciona la hora UTC real dentro de los scripts.

## Pruebas de scripts de mundo [#testing-world-scripts]

Build & Test, en la herramienta de compilación del CCK, carga el mundo en el cliente local. Esto permite comprobar la lógica para un jugador, el guardado y la solicitud de permisos. Para probar funciones sincronizadas en red, es necesario subir el mundo y entrar a la misma instancia desde un segundo cliente (otro jugador u otra cuenta). Para restablecer los archivos guardados y los permisos de un mundo, se elimina su carpeta en `%LOCALAPPDATA%\ChilloutVR\WorldData\`, como se describe en [05: Bloc de notas con almacenamiento de archivos](../05-file-storage-notepad.md). Build & Test utiliza su propio ID de mundo, por lo que su carpeta es distinta de la del mundo publicado.

## Ejemplos de esta sección [#examples-in-this-section]

| Ejemplo | Mecánica ilustrada |
|---------|---------------|
| [Juego incremental de clics](/wasm/examples/world/clicker/) | Juego incremental con un solo botón y umbrales de desbloqueo. |
| [Juego incremental pasivo](/wasm/examples/world/idle/) | Generación de recursos con el tiempo, incluido el progreso sin conexión. |
| [Novela visual](/wasm/examples/world/visual-novel/) | Árbol de diálogo con ramificaciones y aparición gradual del texto. |
| [Juego por turnos](/wasm/examples/world/turn-based/) | Partida en una cuadrícula entre dos jugadores, con un jugador con autoridad que valida cada jugada. |
| [RPG](/wasm/examples/world/rpg/) | Estadísticas, subida de nivel, guardado y carga para un solo jugador. |
| [RPG sincronizado en red](/wasm/examples/world/networked-rpg/) | Versión multijugador en la que un jugador con autoridad dirige el grupo. |

## Páginas relacionadas [#related]

[Permisos](/wasm/permissions/) explica el modelo de acceso y [Permisos del mundo](/wasm/world-permissions/) describe las opciones que elige el jugador. En [Almacenamiento de archivos](/wasm/file-storage/) se explica cómo guardar datos y en [Red](/wasm/networking/) cómo enviar mensajes entre clientes.
