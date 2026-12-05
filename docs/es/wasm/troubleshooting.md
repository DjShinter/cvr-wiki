---
title: Solución de problemas
description: Cómo reconocer y resolver los problemas de compilación y ejecución más comunes al escribir scripts de WASM para CVR.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Aquí encontrarás los fallos más comunes al escribir scripts de WASM para CVR, cómo reconocerlos, por qué ocurren y qué debes cambiar. Están agrupados según el momento en que aparecen, ya sea durante la compilación en Unity y la publicación con el CCK, durante la ejecución en CVR o al usar permisos, serialización, red y almacenamiento.

Consulta [Errores de compilación y depuración](errors-and-debugging.md) para ver todos los ID del validador, los errores del compilador de C# y sus causas en ChilloutVR, y dónde está el registro del juego y qué líneas debes buscar.

## Durante la compilación

### La primera compilación con el CCK se queda en «Installing...»

La barra de progreso se queda en «Installing .NET SDK» o «Installing WASI SDK» durante más de unos minutos en la primera compilación. En esa compilación se descargan el SDK de .NET, el SDK de WASI y el módulo WASM del CCK en `ChilloutVR/CVRBuildTools/`, dentro de tu carpeta local de datos de aplicaciones. Es normal que tarde un poco. Deja que termine para que las siguientes compilaciones reutilicen lo descargado. Si la descarga se ha quedado atascada, borra las carpetas incompletas `local-dotnet/` / `wasi-sdk/` y vuelve a intentarlo. `WasmBuildUtility.EnsureDotnetInstalled` las descargará de nuevo.

### `error CS0103` en una subclase de WasmBehaviour

La ventana Console de Unity muestra `The name 'Foo' does not exist in the current context` para un tipo que ya importaste. La publicación de WASM usa `Microsoft.NET.Sdk` con los ensamblados adaptadores del módulo WASM del CCK. Los tipos que solo están en la DLL completa de `UnityEngine`, como `UnityEngine.Application`, fallan al publicar con dotnet aunque Unity los acepte al compilar en el editor. Deja de usar ese tipo o sustitúyelo por uno que tenga enlace. En [API no expuesta](api/not-exposed.md) puedes ver qué tipos faltan.

### `error NETSDK1005`: No matching frameworks

Si dotnet da un error de publicación sobre el framework de destino, la versión instalada de dotnet no coincide con la que fija `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` en la versión actual del CCK). Borra la carpeta `local-dotnet` dentro de `CVRBuildTools` y deja que la compilación reinstale la versión exacta.

### `WasmCompilationException: Failed To Compile Wasm`

La compilación del CCK falla con esta excepción y una o más líneas de `error` justo encima, normalmente `error CS*`. El texto de la excepción también indica el código de salida de `dotnet publish` y repite todas las líneas de salida salvo las advertencias. Tu script tiene errores al compilar para WASM. Busca esas líneas más arriba en la ventana Console de Unity y corrige los errores. Los más comunes son el uso de una API sin enlace (consulta el apartado anterior), un método genérico que queda sin resolver porque requiere reflexión con `IlcDisableReflection=true`, y métodos `async void` que devuelven un `Task` fuera del ámbito de `Update` o de un manejador de eventos.

### ILC da errores de reflexión

Aparecen las advertencias `IL2026` / `IL3050` / `IL3002` sobre «Using dynamic code» y se tratan como errores. Alguna parte de tu código necesita reflexión durante la ejecución y el csproj predeterminado contiene `<IlcDisableReflection>true</IlcDisableReflection>`. Lo más práctico es eliminar la reflexión, porque los enlaces de la API de Unity casi nunca la necesitan. También puedes establecer `CCKWasmProjectDescriptor.enableReflection = true`, aunque el módulo aumenta bastante de tamaño.

## Durante la ejecución: errores visibles en el registro de CVR

El anfitrión registra cada excepción que un enlace de la API reenvía a tu script con el mensaje `<import> threw <Type>, dispatching to the wasm module to handle.`. Así puedes ver en el registro de CVR el nombre de la importación, por ejemplo `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Intentaste modificar un objeto que está fuera de tu raíz de contenido, como el avatar de otro jugador o un objeto del mundo desde un objeto generable. Puedes leer objetos externos, pero para escribir necesitas una referencia a un descendiente de tu propia raíz. Si el alcance del destino es `None`, el objeto forma parte de un recurso prefab. Necesitas usar una instancia en la escena.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

La llamada solo funciona en el cliente propietario del contenido. En un objeto generable, es el cliente de quien lo generó. Un ejemplo es `Prop.Destroy`. Comprueba `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` antes de llamar, o envíale un mensaje de red al propietario para que haga la llamada.

### Todas las llamadas a Unity lanzan una excepción en un script de avatar

Un script de avatar lanza `WasmAccessDeniedException` con el mensaje «this script runs as None» incluso al leer un valor como `transform.position`. El mismo script funciona en el modo de prueba del CCK y en objetos generables. El cliente asigna a las raíces de avatar el contexto de objeto y de propietario `None`, y ninguna máscara de acceso admite `None` (consulta [Permisos y control de acceso](permissions.md#layer-2-the-script-context)). Esta versión no permite corregirlo desde el script. Limita la lógica del avatar a llamadas sin comprobaciones de acceso o trasládala a un objeto generable o a un mundo.

### El script no hace nada y no da errores

La llamada no surte efecto y no aparece nada en el registro. Estas son las causas más comunes.

| Causa | Qué comprobar |
| --- | --- |
| La función es exclusiva de mundos y estás en un objeto generable o un avatar. El enlazador de objetos generables no la incluye, así que la importación se resolvió con una implementación vacía. | Consulta [Enlaces de la API](api/bindings-surface.mdx) y [Arquitectura](architecture.md#what-only-the-world-linker-has). |
| La función carece de enlace en este cliente. | Busca en el juego la clase de enlace del tipo, por ejemplo `WasmScripting.Bindings.UnityEngine.TransformLinks`, o las clases de enlace de CVR, como `PlayerBindings`. |
| Solo algunas sobrecargas tienen enlace para objetos generables y avatares, y tú llamaste a otra. En la versión actual del juego ningún miembro hace esa distinción. Solo te afectaría si se añade en una versión futura. | La etiqueta del miembro en la [referencia de tipos](api/types/) indica qué sobrecarga funciona. |
| El módulo del CCK declara la API, pero el juego no proporciona ningún enlace para ella (`CVR.CVRClone`). | Consulta [API no expuesta](api/not-exposed.md#in-the-module-but-not-callable). |
| Una llamada con implementación vacía devolvió un objeto. La implementación devuelve el identificador `0`, que pasa la comprobación de nulidad. La siguiente llamada falla o actúa sobre otro objeto. | Comprueba el tipo de contenido antes de hacer la llamada. |
| El nombre del método de evento no coincide exactamente con el de `UnityEvents` o `GameEvents`. | Usa `OnWorldPermissionsChanged` en lugar de `OnPermissionsResult`. |
| No se reconectó una llamada persistente de UnityEvent. | Asegúrate de que el destino sea una subclase de `WasmBehaviour` y vuelve a compilar. |
| Una protección limitó el valor. Por ejemplo, `Light.cullingMask` descarta las capas 13 a 15 y la distancia de las sombras tiene un límite. | Consulta [Límites](limits.md#guards). |

Comprueba los nombres de tus eventos en las enumeraciones `WasmScripting.Enums.UnityEvents` y `GameEvents`, y tus llamadas en las listas de enlaces de la API. Encierra el código exclusivo de mundos en `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` en el registro

La llamada agotó su presupuesto de cómputo o se produjo un fallo de WASM en el módulo, por ejemplo un acceso fuera de los límites de la memoria, una instrucción inalcanzable o una excepción sin capturar. Si ocurre durante la carga o al crear un comportamiento, la VM se marca como averiada y deja de ejecutar eventos. Si el fallo ocurre en un evento posterior, queda registrado y la VM sigue ejecutándose. Por eso, si `Update` se pasa del presupuesto, el fallo se repite en cada fotograma.

Reparte el trabajo pesado entre varios fotogramas, evita los bucles largos sobre jugadores u objetos de la escena y captura las excepciones previsibles en tus manejadores. Los objetos generables y los avatares tienen un máximo de 50 ms por llamada y 50 ms de cómputo por segundo. Los mundos tienen 200 ms por llamada y 200 ms por segundo (consulta [Límites](limits.md#compute-budget)).

### `InvalidOperationException` en una llamada de texturas, shaders o física

Una protección rechazó los argumentos. Las protecciones rechazan las texturas de más de 16384 píxeles o de más de 1 GiB, las texturas sin inicializar, las propiedades globales de shader sin el prefijo `_CCK`, `_AudioTexture` o `_Udon`, los valores de gravedad superiores a 1000 y los valores no finitos. Respeta los valores de [Límites](limits.md#guards).

### `OnWorldPermissionsChanged` nunca se ejecuta

El usuario activa o desactiva un permiso en la interfaz de CVR y tu script no reacciona. El nombre del método puede no coincidir exactamente con el de la enumeración, o el método puede ser estático o tener parámetros. El método puede ser privado porque la búsqueda usa `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, pero este evento exige que no tenga parámetros. Comprueba que la firma sea exactamente `void OnWorldPermissionsChanged()`.

## Durante la ejecución: cambios de comportamiento sin aviso tras recompilar

### Un campo público vuelve a su valor predeterminado al recompilar

Un valor que asignaste en el Inspector de Unity vuelve al predeterminado después de compilar con el CCK. El campo es `public` pero su tipo no es compatible, o a la clase que lo contiene le falta `[WasmSerialized]`. Usa un tipo compatible (consulta [Serialización](serialization.md)) o añade `[WasmSerialized]` a la clase si es un tipo personalizado.

### Un campo privado se reinicia cada vez que se carga el script

Un contador privado o una caché que debería conservarse entre recargas del script vuelve a empezar en 0. Los campos privados quedan fuera de la serialización predeterminada. Añade `[WasmSerialized]` al campo.

### Un campo público conserva su valor cuando debería reiniciarse

Un valor de la interfaz o un contador de depuración conserva su valor porque los campos públicos se serializan de forma predeterminada. Añade `[NonWasmSerialized]` al campo.

## Red

### `Networking.SendMessage` falla sin dar ningún error

Llamas a `Networking.SendMessage(...)` y ningún cliente remoto recibe el mensaje. Puede que los datos del mensaje superen los 8113 bytes o que la cola supere los 256 KB. En ambos casos, `Networking.WillMessageBeDropped(size)` devuelve verdadero. También puedes haber alcanzado el límite de ráfaga. Consulta `Networking.NetworkCloggedPercentage()` y reduce la frecuencia de envío mientras el porcentaje sea alto. Puede que todos los ID de `playerIds` correspondan a jugadores que ya se fueron o solo a ti. Si querías recibir un mensaje que tú mismo difundiste, necesitas `loopback: true`.

Según la causa, divide los datos del mensaje en fragmentos, envía mensajes con menor frecuencia o actualiza la lista de jugadores. En [Red](networking.md) están todas las reglas de descarte.

### Los manejadores se ejecutan en el cliente equivocado

La lógica que querías ejecutar en un solo cliente se ejecuta en todos o en ninguno. Cada cliente ejecuta el mismo script, y tu código decide quién tiene autoridad. Si condicionas la ejecución a `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, la lógica no se ejecuta en ningún cliente. En la versión actual del juego, `GetInstanceOwner()` es una implementación provisional que no devuelve ningún jugador real, así que la comparación es falsa en todos los clientes.

Elige tú el jugador con autoridad. Cada cliente busca en `Player.GetAllPlayers()` al jugador con el ID de red más bajo. Todos obtienen el mismo resultado y salen del método de inmediato salvo que ese jugador sea `LocalPlayer.PlayerObject`. Al recibir mensajes, acepta actualizaciones del estado solo de ese jugador. En [Red](networking.md#authority-patterns) encontrarás la función auxiliar y cómo gestionar las entradas y salidas de jugadores. En un objeto generable, comprueba `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para que la autoridad recaiga en quien lo generó.

## Almacenamiento de archivos

### Las llamadas a `FileStorage` lanzan una excepción o no hacen nada

En un objeto generable o un avatar, las llamadas tienen implementaciones vacías y no lanzan excepciones. En un mundo, lanzan una excepción con el mensaje «File Storage API is currently not permitted.» hasta que el usuario aprueba `FileStorageApiAllowed`.

Si estás escribiendo un script de avatar o de objeto generable, traslada el almacenamiento de archivos a un script de mundo y deja que ese script decida qué cliente guarda. En un script de mundo, llama a `WorldPermissions.Request(...)` una vez en `Start` y llama a `FileStorage` solo si `CurrentPermissions.FileStorageApiAllowed` está habilitado.

### El primer guardado lanza `ArgumentNullException`

El usuario concedió el permiso de almacenamiento de archivos, pero al escribir en un archivo que aún no existe se lanza `ArgumentNullException`. Lo mismo ocurre si llamas a `ReadFile`, `GetFileSize` o `DeleteFile` con un nombre que no existe. En la versión actual del juego, la búsqueda de un nombre sin archivo devuelve un resultado vacío salvo que también se haya concedido `FileStorageReadRawFiles`. Solicita `FileStorageReadRawFiles = true` junto con `FileStorageApiAllowed` y comprueba `FileExists` antes de leer. El problema no aparece en el modo de prueba del CCK en el editor, porque CCK 4.0.3-Preview.2-WASM incluye código de almacenamiento más reciente que el de la versión del juego. En [Almacenamiento de archivos](file-storage.md#differences-in-the-current-game-build) se detallan todas las diferencias.

### Se supera la cuota de almacenamiento

Las escrituras empiezan a fallar cuando el mundo se acerca a su cuota. La escritura haría que el total de bytes de la carpeta `LocalStorage` del mundo superara `FileStorageStorageLimit`, o el mundo ya tiene 1000 archivos. Borra archivos antes de escribir o solicita una cuota mayor volviendo a llamar a `WorldPermissions.Request` con un `FileStorageStorageLimit` más alto.

## Reconexión de UnityEvent

### Una llamada persistente no llega al script

El botón de Unity dispara el evento, pero el método no se ejecuta en WASM. Suele deberse a una de estas causas.

| Causa | Solución |
| --- | --- |
| El destino de la llamada persistente sigue siendo del tipo `WasmBehaviour`. Compruébalo en el Inspector después de compilar. El destino debería aparecer como `WasmRuntimeBehaviour`. | Vuelve a compilar con el CCK para reconectar las llamadas. |
| El método del script no es `public`. El código que reconecta las llamadas da por hecho que los métodos son públicos. | Haz público el método. |
| El método tiene varios parámetros. Solo se pueden reconectar métodos de un argumento (o sin argumentos). | Empaqueta los argumentos en una estructura y pásala en un único argumento de texto o bytes. |

## Cómo pedir ayuda

Cuando informes de un problema, incluye las versiones del CCK y Unity, los ajustes que usaste en `CCKWasmProjectDescriptor` y la línea de error exacta. Para los problemas de compilación, toma la línea de la ventana Console de Unity. Para los de ejecución, tómala de `Player.log` (en [Errores de compilación y depuración](errors-and-debugging.md#where-the-log-is) se indica dónde encontrarlo). Incluye un script mínimo que reproduzca el problema. Si partiste de uno de los [ejemplos](/wasm/examples/), muestra los cambios que hiciste.

## Páginas relacionadas

[Permisos y control de acceso](permissions.md) explica las diferencias entre enlazadores y las comprobaciones de acceso. [Permisos de mundo](world-permissions.md) describe cómo se solicitan y conceden. [Reconexión de eventos de Unity](unity-events-rewiring.md) explica cómo se reconectan las llamadas persistentes.
