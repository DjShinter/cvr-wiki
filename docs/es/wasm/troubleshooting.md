---
title: Solución de problemas
description: Síntomas, causas y soluciones de los fallos más frecuentes al compilar y ejecutar scripts de WASM para CVR.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Esta guía describe los fallos más frecuentes al escribir scripts de WASM para CVR y explica cómo reconocerlos, por qué se producen y qué cambios los corrigen. Abarca los fallos de compilación en Unity y de publicación con el CCK, los que aparecen al ejecutar el script en CVR y los problemas de lógica relacionados con los permisos, la serialización, la red y el almacenamiento.

[Errores del compilador y depuración de scripts](errors-and-debugging.md) recoge todos los ID del validador y los errores del compilador de C# con sus causas en ChilloutVR. También indica dónde se encuentra el registro del juego y qué líneas conviene buscar.

## Errores de compilación [#build-time]

### ¿Por qué la primera compilación con el CCK se queda en «Installing...»? [#first-cck-build-hangs-at-installing]

Si en la primera compilación la barra de progreso sigue mostrando «Installing .NET SDK» o «Installing WASI SDK» al cabo de unos minutos, la espera puede ser normal. En esa primera compilación se descargan el SDK de .NET, el SDK de WASI y el módulo WASM del CCK en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta local de datos de aplicaciones. Una vez completada la descarga, las siguientes compilaciones reutilizan los archivos de la caché. Si la descarga se ha detenido, se pueden eliminar las carpetas incompletas `local-dotnet/` / `wasi-sdk/` y volver a compilar para que `WasmBuildUtility.EnsureDotnetInstalled` las descargue de nuevo.

### ¿Por qué aparece `error CS0103` en una subclase de WasmBehaviour? [#error-cs0103-inside-a-wasmbehaviour-subclass]

La ventana Console de Unity muestra `The name 'Foo' does not exist in the current context` aunque el tipo ya esté importado. Al publicar el módulo WASM, `Microsoft.NET.Sdk` usa los ensamblados adaptadores del módulo WASM del CCK en lugar de la DLL completa de `UnityEngine`. Por eso, un tipo que no figure en esos ensamblados, como `UnityEngine.Application`, causa un error al publicar con dotnet aunque Unity lo acepte al compilar en el editor. Para corregir el error, se puede retirar del script el uso de ese tipo o sustituirlo por una alternativa que sí tenga enlace. [API no expuesta](api/not-exposed.md) enumera los tipos que faltan.

### ¿Por qué aparece `error NETSDK1005` con el mensaje «No matching frameworks»? [#error-netsdk1005-no-matching-frameworks]

Cuando dotnet señala este problema con el framework de destino al publicar, la versión instalada no coincide con la que fija `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` en la versión actual del CCK). Al eliminar la carpeta `local-dotnet` de `CVRBuildTools`, la siguiente compilación reinstala la versión exacta que requiere el CCK.

### `WasmCompilationException: Failed To Compile Wasm` [#wasmcompilationexception-failed-to-compile-wasm]

Cuando el CCK no consigue compilar el script para WASM, muestra esta excepción precedida por una o más líneas de `error`, por lo general `error CS*`. El mensaje incluye el código de salida de `dotnet publish` y reproduce todas las líneas de la salida salvo las advertencias. Para resolver el fallo, hay que localizar esas líneas en la ventana Console de Unity y corregir los errores que indican. Entre los más habituales están las llamadas a una API sin enlace, descritas más arriba, los métodos genéricos que quedan sin resolver porque requieren reflexión y `IlcDisableReflection=true` la desactiva, y los métodos `async void` que devuelven un `Task` fuera del ámbito de `Update` o de un manejador de eventos.

### ¿Por qué ILC señala errores relacionados con la reflexión? [#ilc-complains-about-reflection]

ILC trata como errores las advertencias `IL2026` / `IL3050` / `IL3002` sobre «Using dynamic code» cuando el código necesita reflexión durante la ejecución y el archivo csproj predeterminado la desactiva con `<IlcDisableReflection>true</IlcDisableReflection>`. Conviene prescindir de la reflexión, ya que la API disponible de Unity casi nunca la requiere. También se puede establecer `CCKWasmProjectDescriptor.enableReflection = true`, aunque el módulo aumenta considerablemente de tamaño.

## Errores de ejecución en el registro de CVR [#runtime-errors-visible-in-the-cvr-log]

Por cada excepción que un enlace de la API reenvía al script, el anfitrión escribe en el registro de CVR el mensaje `<import> threw <Type>, dispatching to the wasm module to handle.`, que identifica la función importada, por ejemplo `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.` [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

El script intentó modificar un objeto situado fuera de su raíz de contenido, como el avatar de otro jugador o, desde un prop, un objeto del mundo. El script puede leer objetos externos, pero para modificarlos necesita una referencia a un objeto que descienda de su propia raíz. Si el alcance del destino es `None`, el objeto pertenece a un recurso de tipo prefab y se necesita una instancia en la escena.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.` [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

La llamada, por ejemplo `Prop.Destroy`, solo funciona en el cliente del propietario del contenido, que en el caso de un prop es quien lo generó. El script puede comprobar `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` antes de hacer la llamada o enviar un mensaje de red para que la haga el cliente del propietario.

### ¿Por qué todas las llamadas a Unity lanzan una excepción desde un script de avatar? [#every-unity-call-throws-in-an-avatar-script]

Aunque el mismo script funcione en el modo de prueba del CCK y en props, en un avatar lanza `WasmAccessDeniedException` con el mensaje «this script runs as None» incluso al leer un valor como `transform.position`. El cliente asigna `None` a los contextos de objeto y de propietario de la raíz del avatar, y ninguna máscara de acceso admite `None`, como se explica en [Permisos y control de acceso](permissions.md#layer-2-the-script-context). En esta versión no hay forma de corregirlo desde el script, por lo que la lógica del avatar debe limitarse a llamadas sin comprobaciones de acceso o trasladarse a un prop o a un mundo.

### ¿Por qué el script no surte efecto ni deja mensajes en el registro? [#the-script-silently-does-nothing]

Si una llamada no tiene efecto y el registro no muestra ningún mensaje, la causa suele estar en la disponibilidad de la API, en la configuración del evento o en los límites que aplica el juego.

| Causa | Comprobación |
| --- | --- |
| Un script de prop o de avatar llama a una función exclusiva de mundos. Como el enlazador de props no la incluye, la importación se resuelve con una implementación vacía. | Disponibilidad de la función en [Enlaces de la API](api/bindings-surface.mdx) y [Arquitectura](architecture.md#what-only-the-world-linker-has). |
| La función no tiene enlace en este cliente. | En el juego, la clase de enlace del tipo, como `WasmScripting.Bindings.UnityEngine.TransformLinks`, la clase de enlace de compatibilidad `WasmScripting.Bindings.Legacy2022.Legacy2022Links` o las clases de enlace de CVR, como `PlayerBindings`. |
| El script llama a una sobrecarga que no está enlazada para props ni avatares, aunque otras sobrecargas del mismo miembro sí lo están. En la versión actual, esto ocurre con `new Texture2D(...)` y `Graphics.DrawMeshInstanced`. En cada caso, los props solo disponen de la sobrecarga que añaden las importaciones de compatibilidad con Unity 2022. | La etiqueta del miembro en la [referencia de tipos](api/types/) identifica la sobrecarga disponible. |
| El módulo del CCK declara la API, pero el juego no la enlaza (`CVR.CVRClone`). | API declaradas a las que no se puede llamar en [API no expuesta](api/not-exposed.md#in-the-module-but-not-callable). |
| Una llamada con implementación vacía parece devolver un objeto porque entrega el identificador `0`, que no es nulo y pasa la comprobación de nulidad. La siguiente llamada sobre ese resultado puede fallar o actuar sobre un objeto ajeno. | La comprobación del tipo de contenido debe hacerse antes de la llamada, sin depender del valor devuelto. |
| El nombre del manejador no coincide exactamente con el del evento en `UnityEvents` o `GameEvents`. | El nombre correcto es `OnWorldPermissionsChanged` en lugar de `OnPermissionsResult`. |
| Una llamada persistente de UnityEvent ha quedado sin reconectar. | El destino debe ser una subclase de `WasmBehaviour`. Una vez comprobado, se vuelve a compilar. |
| Una protección limitó el valor. Por ejemplo, `Light.cullingMask` descarta las capas 13 a 15 y el juego limita la distancia de las sombras. | Valores admitidos en [Límites](limits.md#guards). |

En general, conviene cotejar los nombres de los eventos con las enumeraciones `WasmScripting.Enums.UnityEvents` y `GameEvents`, y las llamadas con el catálogo de enlaces de la API. El código exclusivo de mundos se protege con `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### ¿Por qué aparece `TrapException` en el registro? [#trapexception-in-the-log]

La llamada superó su presupuesto de cómputo o el módulo sufrió un fallo de WASM, por ejemplo por un acceso fuera de los límites de la memoria, una instrucción inalcanzable o una excepción sin capturar. Si el fallo ocurre durante la carga o al crear un comportamiento, el entorno de ejecución marca la máquina virtual (VM) como detenida por un error, por lo que esta deja de ejecutar eventos. Si ocurre en un evento posterior, el fallo queda registrado y la VM sigue funcionando. Por eso, cuando `Update` supera el presupuesto, el fallo se repite en cada fotograma.

Para evitar estos fallos, conviene repartir las operaciones costosas entre varios fotogramas, evitar los bucles largos que recorren jugadores u objetos de la escena y capturar las excepciones previsibles dentro de los manejadores. Según [Límites](limits.md#compute-budget), los props y los avatares disponen de hasta 50 ms por llamada y 50 ms de cómputo por segundo, frente a 200 ms por llamada y 200 ms por segundo en los mundos.

### ¿Por qué una llamada de texturas, shaders o física lanza `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

La excepción indica que una protección rechazó los argumentos. Esto ocurre con texturas que superan los 16 384 píxeles o 1 GiB, texturas sin inicializar, propiedades globales de shader que no empiezan por `_CCK`, `_AudioTexture` o `_Udon`, valores de gravedad superiores a 1000 y valores no finitos. Los argumentos deben ajustarse a los valores que se detallan en [Límites](limits.md#guards).

### ¿Por qué no se ejecuta `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Si el script no reacciona cuando el usuario activa o desactiva un permiso en la interfaz de CVR, puede que el nombre del método no coincida exactamente con el del evento en la enumeración o que el método sea estático o tenga parámetros. El método puede ser privado, ya que la búsqueda usa `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, pero debe ser de instancia y no recibir parámetros. La firma debe coincidir exactamente con `void OnWorldPermissionsChanged()`.

## Cambios de comportamiento sin aviso tras recompilar [#runtime-silent-behaviour-changes-after-rebuild]

### ¿Por qué un campo público vuelve a su valor predeterminado al recompilar? [#public-field-reset-after-rebuild]

Si un valor asignado en el Inspector de Unity vuelve al predeterminado tras compilar con el CCK, es posible que el campo sea `public`, pero de un tipo que no se puede serializar, o que falte `[WasmSerialized]` en la clase que lo contiene. Para conservar el valor, se puede usar uno de los tipos compatibles que recoge [Serialización](serialization.md) o añadir `[WasmSerialized]` a la clase si es un tipo personalizado.

### ¿Por qué se reinicia un campo privado cada vez que se carga el script? [#private-field-resets-on-every-load]

Si un contador privado o una caché que debería conservarse entre recargas vuelve a 0, se debe a que los campos privados no se serializan de forma predeterminada. Para conservar el valor, hay que añadir `[WasmSerialized]` al campo.

### ¿Por qué un campo público conserva su valor cuando debería reiniciarse? [#public-field-unexpectedly-persists]

También puede ocurrir que el estado de la interfaz o un contador de depuración conserve su valor, ya que los campos públicos se serializan de forma predeterminada. Para excluir el campo de la serialización, se le añade `[NonWasmSerialized]`.

## Red [#networking]

### ¿Por qué falla `Networking.SendMessage` sin indicar ningún error? [#networkingsendmessage-silently-fails]

Si ningún cliente remoto recibe el mensaje enviado con `Networking.SendMessage(...)`, puede que los datos superen los 8113 bytes o que la cola supere los 256 KB. En ambos casos, `Networking.WillMessageBeDropped(size)` devuelve verdadero. También es posible que se haya alcanzado el límite de ráfaga. El valor de `Networking.NetworkCloggedPercentage()` permite comprobarlo y, mientras el porcentaje sea alto, conviene reducir el ritmo de envío. Otra posibilidad es que en `playerIds` solo figuren ID de jugadores que ya salieron de la instancia o el ID del propio remitente. Para que el remitente reciba un mensaje que ha difundido, hace falta `loopback: true`.

Según la causa, se pueden enviar los datos en fragmentos, espaciar los envíos o actualizar la lista de jugadores. [Red](networking.md) detalla todas las reglas de descarte.

### ¿Por qué los manejadores se ejecutan en el cliente equivocado? [#handlers-fire-on-the-wrong-client]

La lógica prevista para un solo cliente puede ejecutarse en todos o en ninguno, ya que todos ejecutan el mismo script y es el código el que determina quién tiene autoridad. Si la ejecución depende de `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, la lógica no se ejecuta en ningún cliente. En la versión actual del juego, `GetInstanceOwner()` es una implementación provisional que no devuelve ningún jugador real, por lo que la comparación siempre da falso.

Para asignar la autoridad desde el script, cada cliente busca al jugador con el ID de red más bajo en `Player.GetAllPlayers()`. Todos obtienen el mismo resultado y el método termina de inmediato salvo en el cliente para el que ese jugador es `LocalPlayer.PlayerObject`. Al recibir mensajes, el script solo acepta el estado que envíe ese jugador. En [Red](networking.md#authority-patterns) se muestra la función auxiliar y cómo gestionar la entrada y salida de jugadores. En un prop, la comprobación `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` limita la ejecución al cliente de quien lo generó, que pasa a tener la autoridad.

## Almacenamiento de archivos [#file-storage]

### ¿Por qué las llamadas a `FileStorage` lanzan una excepción o no surten efecto? [#filestorage-calls-throw-or-do-nothing]

Los scripts de props y avatares solo disponen de implementaciones vacías de estas funciones, por lo que las llamadas no tienen efecto ni lanzan excepciones. En los scripts de mundo, las llamadas lanzan una excepción con el mensaje «File Storage API is currently not permitted.» hasta que el usuario concede `FileStorageApiAllowed`.

Si el almacenamiento se gestiona desde un script de avatar o de prop, debe trasladarse a un script de mundo que decida qué cliente escribe los archivos. El script de mundo llama una sola vez a `WorldPermissions.Request(...)` en `Start` y solo hace llamadas a `FileStorage` si `CurrentPermissions.FileStorageApiAllowed` está habilitado.

### ¿Por qué el primer guardado lanza `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Aunque el usuario haya concedido el permiso de almacenamiento de archivos, al escribir un archivo que aún no existe se lanza `ArgumentNullException`. Lo mismo ocurre al llamar a `ReadFile`, `GetFileSize` o `DeleteFile` con un nombre que no corresponde a ningún archivo. En la versión actual del juego, la búsqueda de un nombre sin archivo devuelve un resultado vacío a menos que también se haya concedido `FileStorageReadRawFiles`. Para evitar el fallo, hay que solicitar `FileStorageReadRawFiles = true` junto con `FileStorageApiAllowed` y comprobar `FileExists` antes de leer. El problema no se reproduce en el modo de prueba del CCK en el editor, porque el CCK 4.0.3-Preview.2-WASM incluye una implementación de almacenamiento más reciente que la del juego. [Almacenamiento de archivos](file-storage.md#differences-in-the-current-game-build) recoge todas las diferencias.

### ¿Por qué se rechaza una escritura por superar la cuota de almacenamiento? [#quota-exceeded]

Los fallos de escritura aparecen cuando el mundo se acerca a su cuota. El juego rechaza la escritura si con ella el tamaño total de la carpeta `LocalStorage` superaría `FileStorageStorageLimit` o si el mundo ya tiene 1000 archivos. Se pueden eliminar archivos antes de escribir o volver a llamar a `WorldPermissions.Request` con un valor mayor de `FileStorageStorageLimit` para solicitar más espacio.

## Reconexión de eventos de Unity [#unityevent-rewiring]

### ¿Por qué una llamada persistente no llega al script? [#persistent-call-doesnt-reach-the-script]

Si el botón de Unity invoca el evento pero el método no se ejecuta en WASM, el problema suele estar en el destino de la llamada o en la firma del método.

| Causa | Solución |
| --- | --- |
| El destino de la llamada persistente sigue siendo del tipo `WasmBehaviour`. En el Inspector, tras compilar, debería aparecer como `WasmRuntimeBehaviour`, el tipo que lo sustituye durante la ejecución. | Al volver a compilar con el CCK se reconectan las llamadas. |
| El método del script no es `public`, pero el código que reconecta las llamadas solo contempla métodos públicos. | El método debe declararse público. |
| El método tiene varios parámetros, pero la reconexión solo funciona con métodos que reciben un argumento o ninguno. | Los argumentos se pueden empaquetar en una estructura y pasar como un único argumento de texto o bytes. |

## Información para solicitar ayuda [#asking-for-help]

Un informe de error debe incluir las versiones del CCK y de Unity, las opciones activadas o desactivadas en `CCKWasmProjectDescriptor` y la línea exacta del error. Para un fallo de compilación, esa línea se obtiene de la ventana Console de Unity. Para un fallo de ejecución, se obtiene de `Player.log`, cuya ubicación se indica en [Errores del compilador y depuración de scripts](errors-and-debugging.md#where-the-log-is). Un script mínimo que reproduzca el problema facilita el diagnóstico, sobre todo si se muestran sus diferencias respecto de uno de los [ejemplos](/wasm/examples/).

## Páginas relacionadas [#related]

[Permisos y control de acceso](permissions.md) describe qué ofrece cada enlazador y qué comprobaciones se aplican. En [Permisos de mundo](world-permissions.md) se explica cómo se solicitan y se conceden esos permisos, y en [Reconexión de eventos de Unity](unity-events-rewiring.md), cómo se reconectan las llamadas persistentes.
