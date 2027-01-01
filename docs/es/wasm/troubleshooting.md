---
title: Solución de problemas
description: "Cuando un script no funciona: los fallos más frecuentes al compilar y ejecutar scripts de WASM para CVR, cómo reconocerlos y cómo corregirlos."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Esta guía describe los problemas más habituales al escribir scripts de WASM para CVR, los síntomas que permiten identificarlos, sus causas y los cambios necesarios para resolverlos. Los fallos se agrupan según el momento en que aparecen, durante la compilación en Unity o durante la ejecución, con o sin mensajes en el registro. También se tratan los problemas de permisos, almacenamiento, red y UnityEvent.

En [Errores del compilador y depuración de scripts](errors-and-debugging.md) se recogen todos los ID del validador, los errores del compilador de C# y sus causas en ChilloutVR, además de la ubicación del registro del juego y las líneas que conviene buscar.

## Errores de compilación [#build-time]

### ¿Por qué la primera compilación con el CCK se queda en «Installing...»? [#first-cck-build-hangs-at-installing]

La barra de progreso permanece en «Installing .NET SDK» o «Installing WASI SDK» durante varios minutos en la primera compilación. En esta se descargan el SDK de .NET, el SDK de WASI y el módulo WASM del CCK en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta local de datos de aplicaciones, por lo que es normal que tarde un poco. Una vez completada la descarga, las compilaciones posteriores reutilizan los archivos descargados. Si la descarga se ha bloqueado, se puede borrar la carpeta incompleta `local-dotnet` o `wasi-sdk` y volver a compilar. En la siguiente compilación se descargará de nuevo.

### ¿Por qué aparece `error CS0103` si el tipo ya está importado? [#error-cs0103-for-a-type-that-is-clearly-imported]

La ventana Console de Unity muestra `The name 'Foo' does not exist in the current context`, aunque Unity haya compilado el script sin errores. El CCK vuelve a compilar los scripts con el módulo WASM del CCK, que contiene solo las partes de Unity que pueden usar los scripts. Los tipos que no incluye, como `UnityEngine.Application`, producen errores en esta segunda compilación. Para solucionarlo, se elimina del código el uso de ese tipo o se sustituye por otro disponible. En [API no expuesta](api/not-exposed.md) se enumeran los tipos que faltan.

### `error CS0104`: 'Object' is an ambiguous reference [#error-cs0104-object-is-an-ambiguous-reference]

Al compilar, el CCK añade `using System;` y otros espacios de nombres a todos los scripts, de modo que `Object` sin calificar puede referirse a `System.Object` o a `UnityEngine.Object`. Se debe escribir `UnityEngine.Object` con su nombre completo.

### `error NETSDK1005`: No matching frameworks [#error-netsdk1005-no-matching-frameworks]

El SDK de .NET instalado no coincide con la versión fijada por el CCK (`10.0.100-preview.5.25277.114` en la versión actual del CCK). Al borrar la carpeta `local-dotnet` dentro de `CVRBuildTools`, el proceso de compilación vuelve a instalar la versión exacta.

### `WasmCompilationException: Failed To Compile Wasm` [#wasmcompilationexception-failed-to-compile-wasm]

La compilación con el CCK falla con esta excepción y una o varias líneas de `error` justo encima, normalmente `error CS`. El texto de la excepción incluye también el código de salida de `dotnet publish` y reproduce todas las líneas de la salida salvo las advertencias. Para corregir el fallo, hay que localizar las líneas de error más arriba en la ventana Console de Unity y resolver los problemas que indican. Las causas habituales son el uso de un miembro que los scripts no pueden utilizar, código que necesita reflexión cuando esta se encuentra desactivada (el valor predeterminado) y la ausencia de `partial` en un `WasmBehaviour` (`CS0260`).

### ¿Por qué aparecen advertencias o errores de reflexión? [#reflection-warnings-or-errors]

Aparecen `IL2026`, `IL3050` o `IL3002` en relación con la reflexión o con «Using dynamic code». Alguna parte del código necesita reflexión durante la ejecución, pero la compilación predeterminada la desactiva. Lo más recomendable es prescindir de la reflexión, ya que los scripts casi nunca la necesitan. También se puede activar `enableReflection` en `CCKWasmProjectDescriptor`, aunque el módulo aumenta considerablemente de tamaño.

## Errores durante la ejecución con mensajes en el registro [#runtime-an-error-in-the-log]

Cuando el juego rechaza una llamada, el registro indica qué llamada falló y el tipo de excepción. El script recibe la excepción con el mismo mensaje (véase [Excepciones en el script](errors-and-debugging.md#exceptions-in-your-script)).

### ¿Por qué un `catch` de un tipo de excepción concreto nunca se ejecuta o no compila? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

En una build de tipo Release (Build & Test y las subidas, de forma predeterminada), todas las excepciones que el juego lanza en el script llegan como `WasmScripting.WasmRemoteException`, independientemente del tipo indicado en el registro. En una build de tipo Debug (modo de prueba del CCK o Enable Debugging en `CCKWasmProjectDescriptor`), cada excepción llega al `catch` envuelta en otra excepción. Tampoco funciona indicar los tipos concretos. `WasmRemoteException` no figura en la copia del CCK con la que Unity compila los scripts, y `catch (WasmAccessDeniedException)` hace que la compilación con el CCK falle con `CS0246`. Se debe capturar `Exception` y leer `e.GetBaseException().Message` (véase [Excepciones en el script](errors-and-debugging.md#exceptions-in-your-script)).

### `requires Self scope, the target object is ExternalContent.` [#requires-self-scope-the-target-object-is-externalcontent]

El script ha intentado escribir en un objeto ajeno al contenido propio, como el avatar de otro jugador o, desde un prop, un objeto del mundo. Los scripts pueden leer objetos de contenido ajeno, pero para escribir necesitan un objeto que pertenezca al mismo mundo, prop o avatar que el script. Si el alcance del destino figura como `None`, el objeto es un recurso de tipo prefab y hace falta una instancia en la escena.

### `requires Self owner context, this script runs as Other.` [#requires-self-owner-context-this-script-runs-as-other]

La llamada solo funciona en el cliente del propietario del contenido, que para un prop es quien lo generó. Un ejemplo es `Prop.Destroy`. Antes de hacer la llamada se comprueba `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, o se envía un mensaje de red para que el cliente de quien generó el prop haga la llamada.

### ¿Por qué todas las llamadas a Unity lanzan una excepción en un script de avatar? [#every-unity-call-throws-in-an-avatar-script]

Un script de avatar lanza excepciones con el mensaje «this script runs as None», incluso al leer propiedades como `transform.position`, mientras que el mismo script funciona en el modo de prueba del CCK y en props. En la versión actual del juego, los scripts de avatar no tienen propietario, por lo que se rechazan todas las llamadas que comprueban a qué puede acceder el script. No hay forma de resolverlo desde el propio script (véase [Permisos y control de acceso](permissions.md#avatar-scripts)). La lógica del avatar puede limitarse a las llamadas que funcionan en ese tipo de contenido (los métodos de lectura de CVR, `Networking`, `Debug.Log`) o trasladarse a un prop o un mundo.

### ¿Por qué aparece `TrapException` en el registro? [#trapexception-in-the-log]

El juego ha interrumpido una llamada porque superó su presupuesto de cómputo o porque el script sufrió un error fatal. Si la interrupción ocurre durante la creación de los comportamientos del contenido, los scripts quedan marcados como fallidos y dejan de ejecutarse. Una interrupción por superar el presupuesto en mitad de la ejecución del código de un evento posterior tiene el mismo efecto definitivo. El juego sigue intentando hacer llamadas, pero todas las llamadas posteriores a ese contenido fallan de inmediato. El registro muestra una `TrapException` en cada fotograma y ninguno de sus scripts vuelve a ejecutarse hasta que se carga de nuevo el contenido. Si una excepción sale de `OnWorldPermissionsChanged` sin capturarse, también se registra una `TrapException`, pero en ese caso los scripts siguen funcionando.

Conviene repartir las operaciones costosas entre varios fotogramas y evitar los bucles largos que recorren jugadores u objetos de la escena. Los props y los avatares disponen de un máximo de 50 ms por llamada y unos 50 ms de cómputo por segundo, y los mundos de 200 ms por llamada y unos 200 ms por segundo (véase [Límites](limits.md#compute-budget)).

### ¿Por qué una llamada de texturas, shaders o física lanza una excepción? [#an-exception-from-a-texture-shader-or-physics-call]

Una protección ha rechazado los argumentos. Las protecciones rechazan las texturas de más de 16 384 píxeles por lado o 1 GiB, las texturas sin inicializar, las propiedades globales de shader sin los prefijos `_CCK`, `_AudioTexture` o `_Udon`, los valores de gravedad superiores a 1000 y los valores numéricos no finitos. Los argumentos deben respetar los valores admitidos en [Límites](limits.md#guards).

### ¿Por qué un error en un script impide que se ejecute `Update` en otros scripts? [#one-scripts-error-stops-other-scripts-update]

Todos los comportamientos habilitados de un contenido reciben `Update` y los demás eventos de fotograma en una misma pasada, uno tras otro en un orden que no se puede controlar (`[DefaultExecutionOrder]` no tiene efecto, véase [Orden de ejecución](events.md#execution-order)). Si una excepción sale del `Update` de un comportamiento sin capturarse, se interrumpe la pasada de ese fotograma. Los comportamientos a los que aún no les había llegado el turno tampoco reciben su `Update`, y la excepción aparece en el registro en cada fotograma. Para resolverlo, se corrige el error o se captura la excepción dentro del `Update` que falla.

## Fallos durante la ejecución sin mensajes en el registro [#runtime-nothing-in-the-log]

### ¿Por qué el script no surte efecto ni deja mensajes en el registro? [#the-script-silently-does-nothing]

Una llamada no produce ningún efecto y tampoco aparece nada en el registro. Estas son las causas más habituales.

| Causa | Comprobación |
| --- | --- |
| La llamada es exclusiva de mundos y el script está en un prop o avatar, donde compila pero no tiene efecto. | La etiqueta del miembro en su página de la [referencia de tipos](api/types/) o el catálogo de [Enlaces de la API](api/bindings-surface.mdx). |
| El módulo del CCK contiene la API, pero el juego no hace nada al llamarla (`CVR.CVRClone`). | [API no expuesta](api/not-exposed.md#in-the-module-but-not-callable). |
| Una llamada exclusiva de mundos ha devuelto un objeto. Como no es `null`, supera la comprobación de nulidad, y la siguiente llamada sobre ese objeto falla o actúa sobre un objeto ajeno. | Se debe comprobar el tipo de contenido antes de hacer la llamada, sin depender del resultado. |
| El nombre de un método de evento está mal escrito y el juego nunca lo llama. | Comparar el nombre con [Eventos](events.md). El evento de permisos es `OnWorldPermissionsChanged`. Los comentarios del propio CCK todavía mencionan un nombre anterior, `OnPermissionsResult`, que nunca se invoca. |
| Al método de destino de un UnityEvent le falta `[ExternallyVisible]`. | Véase [Las llamadas de UnityEvent no llegan al script](#unityevent-calls-do-not-reach-the-script). |
| Una protección ha ajustado el valor al límite. Por ejemplo, `Light.cullingMask` descarta las capas 13 a 15 y la distancia de las sombras se restringe. | [Límites](limits.md#guards). |
| El código se ejecuta en una copia en la que la comprobación de propietario hace que el método termine de inmediato. | Registrar `WasmUtils.GetOwnerContext()` en cada cliente. |

El código que solo tiene sentido en un mundo se puede proteger con `#if CVR_SCRIPTING_CONTEXT_WORLD`. Así se excluye de las builds de props o avatares y se evitan llamadas sin efecto.

### ¿Por qué deja de responder un prop cuando sale de la instancia quien lo generó? [#a-prop-stops-responding-after-its-spawner-leaves]

El propietario de un prop se determina al cargar cada copia y no cambia. Si el prop sigue en la instancia después de que salga quien lo generó, todas las copias restantes se ejecutan como `Other`, por lo que el código condicionado a `Self` no se ejecuta en ningún cliente y `Prop.GetCurrentProp().GetSpawner()` se compara como igual a `null`. El prop se puede inmovilizar al recibir `OnPlayerLeft` para quien lo generó, como se muestra en [Scripts de props](prop-scripting.md#when-the-spawner-leaves).

## Serialización después de recompilar [#serialization-after-a-rebuild]

### ¿Por qué un campo público vuelve a su valor predeterminado al recompilar? [#public-field-reset-after-rebuild]

Un valor asignado en el Inspector de Unity vuelve al predeterminado tras compilar con el CCK. El campo es `public`, pero de un tipo no admitido, o es de un tipo definido en el script cuya clase o estructura contiene algún campo no admitido (basta un campo privado sin `[SerializeField]`, una propiedad automática o un campo de tipo no admitido para omitir el tipo entero). Se debe usar un tipo compatible, marcar el tipo personalizado con `[Serializable]` y `partial`, y corregir sus campos (véase [Serialización](serialization.md#your-own-classes-and-structs)).

### ¿Por qué un campo privado pierde el valor del Inspector? [#private-field-loses-its-inspector-value]

Un campo privado se inicializa en el juego con su valor predeterminado en lugar del asignado en el Inspector. Al añadirle `[SerializeField]`, como en Unity, el campo aparece en el Inspector y su valor se incluye en la build. `[WasmSerialized]` por sí solo no muestra el campo en el Inspector. Solo incluye el valor que tenga el campo en el editor en el momento de compilar. Ninguno de los dos atributos guarda los valores que el script modifica durante la ejecución. El campo recupera el valor de la build cada vez que se carga el contenido, por lo que los datos que se deban conservar entre visitas se guardan mediante el [almacenamiento de archivos](file-storage.md).

### ¿Por qué un campo público conserva un valor inesperadamente? [#public-field-unexpectedly-keeps-a-value]

También puede darse el caso inverso. Un campo público destinado al estado durante la ejecución conserva el valor que tenía en el editor porque los campos públicos se serializan de forma predeterminada. Para excluirlo de la serialización se añade `[NonWasmSerialized]` al campo.

## Permisos de mundo [#world-permissions]

### ¿Por qué nunca aparece la solicitud de permisos? [#the-permission-prompt-never-appears]

El juego muestra como máximo un cuadro de solicitud por cada carga del mundo, y ninguno si la solicitud coincide con lo que el jugador ya tiene guardado para ese mundo. Las comprobaciones se realizan en este orden.

1. Comprobar que el script es de mundo. En un prop o avatar, `WorldPermissions.Request` no tiene efecto.
2. Comprobar que la solicitud se hace en `Start` o más tarde. Una solicitud desde `Awake` o desde la llamada a `OnWorldPermissionsChanged` que recibe el mundo mientras se carga puede descartarse.
3. Comprobar que no se haya hecho otra solicitud antes durante la misma visita. Solo cuenta la primera solicitud que abre el cuadro.
4. Comprobar que el jugador no haya respondido ya con exactamente los permisos solicitados. Para probar de nuevo la solicitud, borrar `WasmPermissions.json` de la carpeta de datos del mundo (en [Permisos de mundo](world-permissions.md#testing) se indica su ubicación).
5. Comprobar que `Request` no haya lanzado una excepción. Un dominio de `HttpAllowedDomains` que no empiece por `https://` provoca el error `only https protocol is allowed in http api`.

### ¿Por qué aparece la solicitud en cada visita? [#the-prompt-appears-on-every-visit]

La respuesta guardada por el jugador difiere de la solicitud, por lo que esta vuelve a aparecer en cada visita. Puede que el jugador haya desactivado algún permiso o que `FileStorageStorageLimit` no coincida con ninguno de los valores del deslizador, de modo que el valor guardado nunca puede coincidir con el solicitado. Conviene solicitar uno de los valores del deslizador, como 64 KB, 1 MB o 4 MB. En [Permisos de mundo](world-permissions.md#asking) se explica cómo hacer la solicitud una sola vez.

### ¿Por qué no se ejecuta `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Puede que el nombre del método esté mal escrito (es `OnWorldPermissionsChanged`) o que el script esté en un prop o en la copia del avatar de otro jugador, donde el método no se ejecuta. La copia local de quien lleva el avatar sí recibe el evento del mundo (véase [Permisos de mundo](world-permissions.md#props-and-avatars)). Tampoco se ejecuta cuando el jugador pulsa Ignore en el cuadro de solicitud. Tanto `void OnWorldPermissionsChanged()` como `void OnWorldPermissionsChanged(WorldPermissions granted)` funcionan, sean privados o públicos, y el método se ejecuta una vez durante la carga del mundo, aunque no se haya solicitado nada. Debe tener cero parámetros o exactamente uno de tipo `WorldPermissions`. Con cualquier otro tipo de parámetro la compilación se completa, pero la llamada falla por una conversión de tipo no válida cada vez que llega el evento.

### ¿Por qué `Player.GetUserId()` devuelve `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

El jugador no ha concedido User Identity para ese mundo, o la lectura se ha hecho dentro de la llamada a `OnWorldPermissionsChanged` que sigue a la pulsación de Apply, cuando todavía se devuelve la elección anterior. El valor se debe leer un fotograma después.

## Almacenamiento de archivos [#file-storage]

### ¿Por qué las llamadas a `FileStorage` lanzan excepciones o no surten efecto? [#filestorage-calls-throw-or-do-nothing]

En un prop o avatar, las llamadas no tienen efecto y devuelven valores vacíos sin errores. En un mundo, lanzan excepciones con el mensaje «File Storage API is currently not permitted.» hasta que el jugador concede File Storage.

El almacenamiento se debe trasladar a un script de mundo que determine qué cliente guarda los archivos. En ese script, se llama a `WorldPermissions.Request(...)` en `Start` y solo se utiliza `FileStorage` una vez que `OnWorldPermissionsChanged` indica que se ha concedido `FileStorageApiAllowed`.

### ¿Por qué el primer guardado lanza `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

El jugador ha concedido File Storage, pero al escribir un archivo que todavía no existe se lanza `ArgumentNullException`, al igual que al llamar a `ReadFile`, `GetFileSize` o `DeleteFile` con un nombre que no existe. En la versión actual del juego, esto ocurre a menos que también se haya concedido Read User Files (`FileStorageReadRawFiles`). Se deben solicitar ambos permisos y llamar a `FileExists` antes de leer. El problema no se manifiesta en el modo de prueba del CCK en el editor, ya que CCK 4.0.3-Preview.2-WASM incluye una implementación de almacenamiento más reciente que la del juego. En [Almacenamiento de archivos](file-storage.md#differences-in-the-current-game-build) se recogen todas las diferencias.

### ¿Por qué dejan de funcionar los guardados al cabo de un tiempo? [#saves-stop-working-after-a-while]

Una escritura lanza una excepción con el mensaje «The directory size limit was reach...» o «The max file limit was reached...». Los archivos guardados del mundo, sus encabezados y el archivo de índice del propio juego superarían en conjunto la cuota elegida por el jugador, o el mundo ya tiene 1000 archivos. Se pueden sobrescribir los archivos que ya no se necesitan con menos datos y reutilizar los nombres existentes en lugar de crear nuevos archivos (al sobrescribir solo se contabiliza la diferencia de tamaño, y `DeleteFile` no puede eliminar un archivo guardado en la versión actual del juego), guardar los datos en un formato compacto o solicitar una cuota mayor con `WorldPermissions.Request`. También puede ocurrir que el jugador haya reducido la cuota en la página Permissions del mundo.

### ¿Por qué no se encuentra un archivo que ya se ha guardado? [#a-saved-file-cannot-be-found-again]

El nombre contiene caracteres ajenos a ASCII, que la versión actual del juego permite guardar pero que no puede localizar después. También puede ocurrir que dos nombres solo difieran en caracteres que Windows no permite en los nombres de archivos (como `/`), los cuales se eliminan, de modo que ambos nombres corresponden al mismo archivo. Los nombres de archivo deben ser cortos y contener solo caracteres ASCII.

## Red [#networking]

### ¿Por qué falla `Networking.SendMessage` sin indicar ningún error? [#networkingsendmessage-silently-fails]

Se envía un mensaje y ningún otro cliente lo recibe. Puede que los datos del mensaje superen los 8113 bytes o que la cola supere los 256 KB. En ambos casos, `Networking.WillMessageBeDropped(size)` devuelve verdadero (el tamaño se mide con `BufferWriter.Position`, sin usar `Length`). Los mensajes pueden estar en espera porque se ha agotado el presupuesto de envío en ráfaga, algo que indica `Networking.NetworkCloggedPercentage()`. Puede que todos los ID de `playerIds` correspondan a jugadores que ya salieron de la instancia o solo al propio remitente. Para que el remitente también reciba el mensaje, hace falta `loopback: true`. Otra posibilidad es que la copia del contenido del destinatario aún no se hubiera cargado cuando llegó el mensaje.

Según la causa, se pueden dividir los datos en fragmentos, espaciar los envíos, actualizar la lista de jugadores o hacer que las copias que se carguen más tarde soliciten el estado. En [Red](networking.md) se detallan todas las reglas.

### ¿Por qué nunca llegan los mensajes de un avatar? [#messages-from-an-avatar-never-arrive]

En la versión actual del juego, la copia del avatar de quien lo lleva no puede intercambiar mensajes con las demás copias porque acaba con una dirección de red diferente. La lógica de red se puede trasladar a un prop generado por el avatar. En [Red](networking.md#avatar-scripts) se explica la causa.

### ¿Por qué se ejecutan los manejadores en el cliente equivocado? [#handlers-run-on-the-wrong-client]

La lógica destinada a ejecutarse en un solo cliente se ejecuta en todos los clientes o en ninguno. Todos ejecutan el mismo script y es el código el que determina quién tiene la autoridad. Si se condiciona la ejecución a `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, el código no se ejecuta en ningún cliente. En la versión actual del juego, `GetInstanceOwner()` devuelve un objeto que no representa a un jugador real, por lo que la comparación da falso en todos los clientes.

La autoridad se puede asignar desde el script. Cada cliente selecciona al jugador con el ID de red más bajo de `Player.GetAllPlayers()`, con lo que todos obtienen el mismo resultado. El método termina de inmediato salvo cuando ese jugador es `LocalPlayer.PlayerObject`. Al recibir mensajes, solo se acepta el estado enviado por ese jugador. En [Red](networking.md#authority-patterns) se incluye la función auxiliar y se explica cómo gestionar las entradas y salidas de jugadores. En un prop, se condiciona la ejecución a `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para que la autoridad corresponda a quien lo generó.

## UnityEvent [#unityevents]

### ¿Por qué las llamadas de UnityEvent no llegan al script? [#unityevent-calls-do-not-reach-the-script]

Un botón invoca el evento, pero no se ejecuta el método del script. El problema suele deberse a alguna de estas causas.

| Causa | Solución |
| --- | --- |
| Al método le falta `[ExternallyVisible]`. | Añadir el atributo. Sin él, la compilación reconecta la llamada, pero el script nunca encuentra el método. |
| El método no es `public`. | Declarar el método como público. |
| El método recibe más de un parámetro. Las llamadas persistentes pasan cero o un argumento. | Usar un solo argumento de tipo `int`, `float`, `string`, `bool` u `Object`, o ninguno. |
| La llamada no se reconectó durante la compilación. | Volver a compilar con el CCK y buscar el destino entre las líneas de `[RewireUnityEvents]` en la ventana Console. |

En [Reconexión de eventos de Unity](unity-events-rewiring.md) se explica cómo se reconectan los eventos y qué significan las líneas de la consola.

## Información para solicitar ayuda [#asking-for-help]

Un informe de error debe incluir las versiones del CCK y de Unity, las opciones modificadas de `CCKWasmProjectDescriptor` y la línea exacta del error en la ventana Console de Unity si se trata de un problema de compilación, o en `Player.log` si ocurre durante la ejecución (en [Errores del compilador y depuración de scripts](errors-and-debugging.md#where-the-log-is) se indica dónde encontrarlo). Un script mínimo que reproduzca el problema facilita mucho el diagnóstico, sobre todo si se compara con alguno de los [ejemplos](/wasm/examples/).

## Páginas relacionadas [#related]

En [Permisos y control de acceso](permissions.md) se explica a qué puede acceder un script, en [Permisos de mundo](world-permissions.md) se describe la solicitud y sus respuestas, en [Almacenamiento de archivos](file-storage.md) se detallan las particularidades del almacenamiento, y en [Reconexión de eventos de Unity](unity-events-rewiring.md) se explica cómo llegan las llamadas persistentes al script.
