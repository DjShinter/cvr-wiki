---
title: Errores de compilación y depuración
description: Cómo localizar los errores de un script de WASM en ChilloutVR a partir de los ID del validador, los fallos de compilación en Unity y el registro del juego.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Un script de WASM puede fallar en tres etapas. El validador de cvr.wiki muestra los ID del compilador de C# (`CS` y `WASM`) y los de ChilloutVR (`CVR`), la consola de Unity indica qué falló cuando el CCK compiló el módulo y el archivo `Player.log` del juego recoge lo que sucede durante la ejecución. Corrige primero todos los errores del validador y consulta después la consola de Unity si falla la compilación. Si el script compila pero no funciona, guarda una copia de `Player.log` antes de reiniciar el juego.

## De dónde vienen los errores

Antes de funcionar en el juego, un script pasa por tres comprobaciones. Cada una informa de los problemas en un lugar distinto.

| Etapa | Dónde aparece | ID o textos que puedes buscar | Qué detecta |
| --- | --- | --- | --- |
| 1. Validador | [Validador de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` o la herramienta MCP `validate_script` | `CS####`, `WASM####` (fuente `roslyn`) y `CVR####` (fuente `cvr`) | Errores de C# que detecta al compilar con el módulo WASM 0.0.86 del CCK y su generador de código fuente. También comprueba las reglas de ChilloutVR para detectar API sin enlace, llamadas exclusivas de mundos en objetos generables y avatares, componentes que se eliminan y declaraciones a las que les falta `partial` o `[ExternallyVisible]`. |
| 2. Compilación del CCK en Unity | Consola de Unity, seguida del cuadro de diálogo «Script Compilation Failed» | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Los mismos errores del compilador en todos los scripts que recopila el CCK, además de problemas al descargar o instalar las herramientas de compilación. |
| 3. Ejecución en el juego | `Player.log` en la carpeta de datos del juego | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` y otros | Comprobaciones de acceso, excesos del presupuesto de cómputo, protecciones, módulos que faltan, permisos del mundo, fallos de red y tus propios mensajes de `Debug.Log`. |

Revisa las etapas en ese orden. Si un script falla en el validador, también falla al compilar con el CCK. Un script que compila puede seguir sin hacer nada durante la ejecución. Si las dos primeras etapas pasan sin errores, busca la causa en el registro del juego.

## Comprobaciones de ChilloutVR (ID de CVR)

El validador devuelve estos ID con `source: "cvr"`. Cada ID conserva siempre el mismo significado. En modo automático se aplica la primera gravedad de la tabla. Si eliges un tipo de contenido (`world`, `prop` o `avatar`), las comprobaciones del tipo de contenido (de `CVR0101` a `CVR0104`) pasan a tener la segunda gravedad indicada.

| ID | Gravedad | Qué significa | Cómo corregirlo |
| --- | --- | --- | --- |
| `CVR0001` | Error | Hay una llave `{`, un paréntesis `(` o un corchete `[` sin su pareja, o quedó sin cerrar una cadena, una cadena interpolada, un literal de carácter o un comentario de bloque. | Cierra el delimitador o el literal que señala el mensaje. A menudo, los errores posteriores desaparecen al corregirlo. |
| `CVR0002` | Error | Una directiva `using` hace referencia a un espacio de nombres que el entorno aislado no tiene, como `System.IO`, `System.Net` o `System.Runtime.InteropServices`. | Quita la directiva `using` y el código que la necesita. Consulta [API no expuesta](api/not-exposed.md) para ver las alternativas. |
| `CVR0003` | Error | El entorno aislado no tiene ese tipo, como `UnityEngine.Application` o `System.IO.File`. | Usa una alternativa que tenga un enlace. Por ejemplo, en un mundo usa `FileStorage` en lugar de `File`. |
| `CVR0004` | Error | Se usa `[DllImport]`. El módulo no puede cargar bibliotecas nativas. | Quita el atributo. El módulo carece de interoperabilidad con código nativo. |
| `CVR0005` | Advertencia | Se usa reflexión mediante `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` o `dynamic`. La compilación predeterminada establece `IlcDisableReflection`. | Usa un `switch` o una tabla de delegados. También puedes activar `enableReflection` en `CCKWasmProjectDescriptor`, a costa de aumentar el tamaño del módulo. |
| `CVR0006` | Error | Una clase hereda de `MonoBehaviour`. | Cambia la clase base a `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Advertencia | Ninguna clase del archivo hereda de `WasmBehaviour`, así que el CCK no encuentra nada que ejecutar al examinar el archivo. | Si el archivo solo contiene código auxiliar, puedes ignorar el aviso. En los demás casos, haz que la clase del script herede de `WasmBehaviour`. |
| `CVR0008` | Advertencia | A una clase `WasmBehaviour` o a un tipo con `[WasmSerialized]` le falta el modificador `partial`. | Declara la clase con `public partial class`. En el caso de `WasmBehaviour`, la compilación también falla con `CS0260`. |
| `CVR0009` | Advertencia | WASM nunca despacha ese evento de Unity, como ocurre con `OnGUI` y `OnApplicationQuit`. En `WasmBehaviour` tiene una implementación vacía. | Mueve la lógica a un evento que WASM sí despache. Consulta [Eventos](events.md). |
| `CVR0010` | Información | Enumera los eventos de Unity que implementa el script. | Comprueba que aparezcan todos los eventos que esperas. Si escribiste mal un nombre, el evento no aparecerá. |
| `CVR0011` | Información | Enumera los eventos del juego que implementa el script. | Aplica la misma comprobación que en `CVR0010`. |
| `CVR0012` | Error | La llamada usa un miembro de un tipo de la API de CVR que no figura en las implementaciones vacías del CCK. El diagnóstico enumera los métodos disponibles y señala el más parecido. | Usa uno de los métodos de la lista. Evita inventar funciones auxiliares. |
| `CVR0013` | Advertencia | La clase de enlace del juego expone el tipo de Unity, pero el miembro indicado no está disponible. El diagnóstico señala el miembro más parecido. | Corrige el nombre o elige un miembro que tenga enlace en [Enlaces de la API](api/bindings-surface.mdx). |
| `CVR0014` | Advertencia | El tipo de una variable local carece de enlace y tampoco aparece en el CCK ni en el script. | Añade la directiva `using` que falte o comprueba el tipo con todos tus scripts juntos (consulta `CS0246` más abajo). |
| `CVR0015` | Advertencia | El mismo problema, pero en un campo. | Aplica la misma corrección que en `CVR0014`. |
| `CVR0016` | Información | Un campo privado carece de `[WasmSerialized]`. Su valor no se conserva al serializar. | Añade `[WasmSerialized]` si necesitas conservar el valor. Si no, puedes ignorar el aviso. Consulta [Serialización](serialization.md). |
| `CVR0017` | Advertencia | Un tipo de interfaz carece de clase de enlace propia, como `UnityEngine.UI.Button` o `TMP_InputField`. | Conecta la interfaz al script mediante UnityEvents persistentes en el Inspector. Evita llamar a los métodos de la interfaz desde el script. |
| `CVR0018` | Información | Un método público de tipo `void` es de instancia, acepta como máximo un argumento y no es un evento. Si un UnityEvent llama al método, este necesita `[ExternallyVisible]`. | Añade `[ExternallyVisible]` a cada método al que llame un Button, un Toggle o un `CVRInteractable`. |
| `CVR0019` | Advertencia | Se aplica `[ExternallyVisible]` a un método que no es público. | Decláralo como `public`. |
| `CVR0020` | Advertencia | Se aplica `[ExternallyVisible]` a un método con más de un argumento. Las llamadas persistentes pasan como máximo uno. | Haz que el método acepte un solo argumento de tipo `int`, `float`, `string`, `bool` u `Object`. |
| `CVR0021` | Advertencia | Al método indicado en `TriggerScriptEvent("Name")` o `SendCustomEvent("Name")` le falta `[ExternallyVisible]`. Por eso, el despachador no lo encuentra por nombre. | Añade `[ExternallyVisible]`. |
| `CVR0101` | Advertencia, error | Un objeto generable o un avatar usa una API exclusiva de mundos. La API se carga, pero no hace nada y devuelve valores predeterminados. | Protege la llamada con `#if CVR_SCRIPTING_CONTEXT_WORLD` o mueve la lógica a un mundo. |
| `CVR0102` | Advertencia, error | El juego elimina ese tipo de componente del contenido, así que `GetComponent` nunca lo encuentra. | Usa un componente que figure en la lista de elementos permitidos para ese tipo de contenido. |
| `CVR0103` | Información, error | Una API lanza una excepción en este tipo de contenido. En la versión actual del juego, esto ocurre con todos los miembros que realizan una comprobación de acceso en un script de avatar. | Evita esa llamada en ese tipo de contenido. Consulta [Permisos](permissions.md). |
| `CVR0104` | Información, advertencia | El juego conserva el componente solo en tu propio avatar. | Ten en cuenta que el componente faltará en las copias que ven los demás jugadores. |
| `CVR0105` | Información, advertencia | Solo algunas sobrecargas de un miembro tienen enlace en objetos generables y avatares. En la versión actual del juego ningún miembro tiene esta limitación, así que no deberías ver el aviso. | Usa la sobrecarga que indica la página del tipo o mueve la llamada a un script de mundo. |

El valor de `success` en la respuesta es falso en cuanto cualquiera de las dos fuentes devuelve un diagnóstico con gravedad de error. Las comprobaciones de CVR leen un archivo a la vez. Si el tipo está declarado en otro de tus scripts, verás `CVR0014` o `CVR0015` a menos que envíes todos los archivos juntos en `files`.

## Errores del compilador de C#

Los diagnósticos de `roslyn` se generan al compilar el script con el módulo WASM del CCK. Son los mismos errores que muestra Unity durante la compilación del CCK. La tabla recoge los más frecuentes, con mensajes reales del validador y sus causas en ChilloutVR.

| ID | Mensaje (abreviado) | Causa en ChilloutVR | Cómo corregirlo |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | El generador de código fuente del CCK añade una segunda declaración `partial` a cada `WasmBehaviour` para serializarlo y despachar eventos. | Escribe `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | El nombre está mal escrito o el miembro no existe en los ensamblados adaptadores. Aparece junto a `CVR0013` y una sugerencia. | Usa el miembro que sugiere el diagnóstico o consulta [Enlaces de la API](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | El tipo de la API de CVR carece de ese miembro estático. Aparece junto a `CVR0012`, que enumera los métodos disponibles. | Elige un método de la lista. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Falta una directiva `using` o el tipo está declarado en otro de tus scripts y ese archivo quedó fuera de la compilación. | Añade la directiva `using`. En el validador, envía todos los scripts en `files`. En Unity, comprueba que el otro script esté asignado a un `WasmBehaviour` de la jerarquía o figure en `includedScripts` del `CCKWasmProjectDescriptor`. Las clases auxiliares que no son comportamientos deben figurar en esa lista. |
| `CS0103` | The name 'Application' does not exist in the current context | La variable no está declarada o el adaptador carece de ese tipo de Unity. El compilador del editor de Unity acepta el tipo, pero el de WASM lo rechaza. Para tipos que faltan en el entorno aislado, también aparece `CVR0003`. | Declara la variable o sustituye el tipo por uno que tenga enlace. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Es un error de tipos común, a menudo por dar por hecho el tipo de retorno de un método de CVR. | Comprueba la firma en [Funciones del anfitrión de CVR](api/cvr-bindings.md) y haz una conversión explícita. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | En `WasmBehaviour`, Unity busca los métodos de evento por nombre. | Quita `override` y escribe `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | La clase hereda de `MonoBehaviour`, cuyo adaptador carece de constructor sin parámetros. Aparece junto a `CVR0006`. También aparece si el único constructor de un tipo con `[WasmSerialized]` tiene parámetros, porque el código generado llama a `new T()`. | Hereda de `WasmBehaviour` o añade un constructor público sin parámetros al tipo serializado. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | El constructor sin parámetros de un tipo con `[WasmSerialized]` es privado. Aparece junto a `WASM0001`. | Cambia el constructor a público. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | El generador de código fuente del CCK emite este diagnóstico si el constructor sin parámetros de un `WasmBehaviour` o de un tipo con `[WasmSerialized]` no es accesible. El juego crea los comportamientos con `new T()`. | Quita el constructor o hazlo público. Pon el código de inicialización en `Awake` o `Start`. |

Advertencias como `CS0169` (un campo nunca se usa) permiten que la compilación continúe. `WASM0001` es el único ID del generador que define el módulo WASM 0.0.86 del CCK.

## Errores de compilación en Unity

Cuando compilas o subes contenido, el CCK recopila los scripts, instala las herramientas de compilación si hacen falta y ejecuta `dotnet publish`. En [Proceso de compilación](build-pipeline.md) puedes consultar los pasos y el proyecto generado. Aquí puedes identificar los mensajes que aparecen si algo falla.

La barra de progreso indica el paso en curso. «Installing .NET SDK», «Installing WASI SDK» e «Installing CCK Wasm Module» son descargas que se hacen una sola vez en `ChilloutVR/CVRBuildTools/`, dentro de tu carpeta local de datos de aplicaciones. «Compiling Wasm» y «Compiling Scripts» indican que se está compilando. «Importing Compiled Wasm Module» indica que la compilación terminó.

`WasmBuildUtility` en `Assembly-CSharp-Editor.dll` lee la salida estándar y la salida de error del compilador línea por línea. Si una línea contiene `: warning `, la registra como advertencia. Si contiene `: error `, la registra como error sea cual sea su ID, incluidos `error CS`, `error NETSDK` y `error WASM0001` del generador de código fuente. La compilación falla si aparece una línea de error o si `dotnet publish` termina con un código distinto de 0. Entonces lanza `WasmCompilationException` con el código de salida y todas las líneas de salida que no sean advertencias. A continuación aparece el cuadro de diálogo «Script Compilation Failed» con el mensaje «Check logs for more info.» Busca la causa en las líneas rojas de la consola y en el texto de la excepción.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Busca el ID en las tablas anteriores o pega el script en el validador, que muestra el mismo error con su línea y columna.

Para ver en la consola las líneas de salida que no son advertencias ni errores, activa «Verbose Wasm Build» en la pestaña Settings del panel de control del CCK. Si falla la compilación, esas líneas aparecen en el texto de la excepción aunque el ajuste esté desactivado. Si la compilación termina pero falta `Assets/WasmModule.wasm` o no se puede importar, el proceso se detiene con una `FileNotFoundException` que indica el nombre del archivo.

Antes de CCK 4.0.3-Preview.2-WASM, el CCK solo trataba como errores las líneas con `error CS` o `error NETSDK` e ignoraba el código de salida. Un error `WASM0001` permitía que el proceso siguiera con el archivo `Assets/WasmModule.wasm` que ya hubiera. Por eso, el contenido compilado con una versión anterior del CCK puede acabar con un módulo desactualizado o sin módulo. Si un cambio del script no surte efecto en el juego o aparece `No WasmModuleAsset found` en el registro, vuelve a compilar con el CCK actual.

Los problemas de descarga aparecen como `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module`. Después verás la excepción, normalmente un error de red durante la descarga, y el mismo cuadro de diálogo. Comprueba que el editor pueda conectarse a `dot.net`, `github.com` y `files.chilloutvr.net`, y vuelve a compilar. El CCK comprueba los códigos de salida del script de instalación de .NET y de la llamada a `tar` que desempaqueta el WASI SDK. Si alguno falla, lanza una excepción con el comando, su código de salida y su salida. Si la instalación deja la carpeta `local-dotnet` dañada, bórrala de `CVRBuildTools` y vuelve a compilar. Haz lo mismo con `wasi-sdk` o `CCKWasmModule` si alguna de esas carpetas es la que quedó dañada. El CCK solo instala las herramientas de compilación en editores de Windows y Linux. Si la primera compilación se queda bloqueada o aparece `NETSDK1005`, consulta [la sección sobre compilación de Solución de problemas](troubleshooting.md#build-time).

Durante la compilación, el CCK también registra una línea `[RewireUnityEvents]` por cada llamada persistente de UnityEvent que apunta a un script, por ejemplo `Door.Open() -> TriggerScriptEvent`. Si un botón no hace nada, busca aquí el método al que apunta. Una línea que termina en `-> no-op (disabled)` o una advertencia `Unhandled argument mode` te indica la causa. Consulta [Reconexión de eventos de Unity](unity-events-rewiring.md) para ver cómo se reconectan las llamadas.

En el modo de prueba del CCK, el módulo se ejecuta dentro del editor y sus mensajes de `Debug.Log` aparecen en la consola de Unity. Puedes usarlo para pruebas rápidas. Confirma el resultado en el juego, porque el contexto de propietario y las comprobaciones de acceso funcionan de otra manera, sobre todo en scripts de avatar. En [Permisos](permissions.md) se explica por qué.

## Depuración durante la ejecución en el juego

Cuando el contenido está en el juego, el anfitrión y tu script escriben sus mensajes en el registro del reproductor de Unity. En [Registros del juego](/logs/) puedes consultar cómo funciona el registro en general. Aquí se describen los mensajes de los scripts de WASM.

### Dónde está el registro

La versión actual del juego escribe `Player.log` en la ruta de datos persistentes de Unity. Para ChilloutVR es la carpeta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`. Los mensajes de error del juego indican la ruta `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dentro de la biblioteca de Steam donde está instalado el juego |

Cada vez que inicias el juego, Unity crea un `Player.log` nuevo y cambia el nombre del anterior a `Player-prev.log`. Guarda el registro antes de reiniciar. Si ya reiniciaste una vez, la sesión en la que ocurrió el problema está en `Player-prev.log`. Si reinicias por segunda vez, la pierdes.

### Cómo abrir la carpeta de registros

En el menú principal, abre Settings, elige la categoría Support y pulsa «Open Logs Folder». En Windows, se abre el Explorador de archivos con `Player.log` seleccionado. Con Proton, el botón abre el explorador de Wine, que puede no llegar a abrir el gestor de archivos de tu escritorio. En ese caso, es más fácil ir directamente a la carpeta indicada arriba.

### Cómo se lee el registro

Las líneas del sistema de registro del juego incluyen la fecha y hora, y el método que emitió el mensaje, como en `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Las líneas de la clase `Debug` de Unity carecen de fecha y hora y suelen ir seguidas de unas líneas de la traza de pila.

`Debug.Log`, `Debug.LogWarning` y `Debug.LogError` tienen enlace en todos los tipos de contenido y pasan tu texto tal como lo escribiste a `Debug.Log`, `LogWarning` y `LogError` de Unity. Para identificar qué script escribió una línea, empieza cada mensaje con una etiqueta que puedas buscar, como `[Door]`. Si te limitas a registrar «llegué hasta aquí», es difícil saber qué ocurrió. Incluye los valores de los que depende el script (el contexto de propietario, los ID de jugador o el resultado de `WorldPermissions.CurrentPermissions`).

Cuando una llamada a través de un enlace lanza una excepción, el anfitrión registra `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` junto con la excepción completa. Después se la pasa a tu script, donde puedes capturarla. El nombre de la importación (por ejemplo, `FileStorage_fn_FileExists_1`) indica qué API falló. Si el script no captura la excepción, el mensaje suele aparecer de nuevo justo después, precedido de una dirección hexadecimal.

### Líneas que puedes buscar en el registro [#log-lines-to-search-for]

| Busca este texto | Qué significa | Qué puedes hacer |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Se está preparando el módulo del mundo. | Si falta el mensaje en un mundo con scripts, el mundo carece de `WasmVMAnchor`. Vuelve a compilarlo. |
| `Registering wasm for` | Se está preparando un objeto generable o un avatar con módulo. | Si falta el mensaje, el objeto generable o el avatar se subió sin módulo. |
| `No WasmModuleAsset found on` | El contenido tiene un `WasmVMAnchor` pero carece de módulo. Ninguno de sus scripts se ejecuta. | Vuelve a compilar con el CCK actual y corrige todos los errores que indique, como se explica arriba. |
| `World processing was done late, WASM will not be available for this world.` | El anfitrión omitió la configuración de WASM para todo el mundo. | Vuelve a entrar al mundo. El fallo ocurrió antes de que se ejecutara el script. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` indica que el script intentó modificar un objeto fuera de su propia raíz de contenido. | Modifica únicamente los objetos bajo tu propia raíz. Consulta [Permisos](permissions.md). |
| `requires Self owner context, this script runs as Other` | La llamada solo funciona en el cliente del propietario, por ejemplo, en el de quien generó el objeto. | Comprueba primero `WasmUtils.GetOwnerContext()` o envía un mensaje de red al propietario. |
| `this script runs as None` | Un script de avatar llegó a una comprobación de acceso. En la versión actual del juego, todas esas comprobaciones fallan en avatares. | Limita la lógica del avatar a llamadas sin comprobaciones de acceso o muévela a un objeto generable o a un mundo. |
| `File Storage API is currently not permitted.` | Un mundo llamó a `FileStorage` antes de que el usuario le concediera permiso. | Solicita el permiso con `WorldPermissions.Request` y espera a `OnWorldPermissionsChanged`. Consulta [Permisos del mundo](world-permissions.md). |
| `only https protocol is allowed in http api` | Una solicitud de permisos del mundo incluyó una dirección que no usa HTTPS. | Usa solo direcciones `https://`. |
| `WasmVM threw a trap exception:` | Ocurrió un fallo de WASM (trap) al crear o cargar un comportamiento. La VM se marca como fallida y deja de recibir eventos. | Lee el mensaje. Evita el trabajo prolongado en `Awake`, `Start` y los inicializadores de campos, y captura las excepciones que puedan surgir ahí. |
| `TrapException` | Ocurrió un fallo de WASM durante un evento. La llamada superó su [presupuesto de cómputo](limits.md#compute-budget), o el módulo encontró una excepción sin capturar o un acceso no válido a memoria. La VM sigue funcionando y el fallo puede repetirse. | Reparte el trabajo costoso entre varios fotogramas y captura las excepciones previstas. |
| `WasmInvalidHandleException` con `is stale` | El script usó un objeto que ya se había destruido. | Comprueba `obj.IsDestroyed()` antes de usar una referencia guardada. |
| `InvalidOperationException` con `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` o `Global shader properties must use an id` | Una protección rechazó los argumentos. | Usa argumentos que cumplan las condiciones de las [protecciones](limits.md#guards). |
| `NotImplementedException` | El enlace existe, pero esta versión aún carece de su implementación. | Usa otro método. Consulta [Funciones del anfitrión de CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | El script llamó a `WasmUtils.CrashVM()`. | Es el resultado esperado si lo hiciste a propósito. |
| `No WasmBehaviour Exists With Id:` | El contenido pidió un comportamiento que el módulo no contiene. Suele ocurrir cuando el módulo es anterior a la escena. | Vuelve a compilar para que coincidan el módulo y el contenido. |
| `Destroying the wrapper.` | Falló la creación de una instancia de un objeto con scripts y el anfitrión lo eliminó. | Lee la excepción que aparece a continuación. |
| `Failed to stub unresolved import` | El módulo importa una función que el anfitrión no pudo suplir con una implementación vacía. | Vuelve a compilar con el CCK actual. |
| `Failed to load cached Wasm module` o `Failed to cache Wasm module for asset` | Falló la caché del módulo. El módulo se compila a partir del paquete de recursos. | Por sí solo, el fallo no afecta a la ejecución. |
| `[Outbound] Dropped` | El envío de un lote de mensajes de red lanzó una excepción y los mensajes se perdieron. | Envía menos mensajes y consulta [Red](networking.md). |

Algunos fallos no dejan rastro en el registro. Una llamada exclusiva de mundos no hace nada en un objeto generable o un avatar. Los mensajes de red que superan los 8113 bytes o desbordan la cola de 256 KB se descartan sin dejar una línea. Si al método de destino de un UnityEvent le falta `[ExternallyVisible]`, el evento nunca lo llama. Para investigar estos casos, usa el validador y tus propios mensajes de `Debug.Log` con etiquetas.

## Para asistentes de IA

Si eres un asistente de IA y escribes scripts de ChilloutVR para alguien, sigue estos pasos cada vez.

1. Pregunta o averigua para qué tipo de contenido es el script, si es para un mundo, un objeto generable o un avatar. De eso depende qué API funcionan.
2. Usa solo las API documentadas. Comprueba cada miembro de CVR y Unity en el explorador de [Enlaces de la API](api/bindings-surface.mdx), en [Funciones del anfitrión de CVR](api/cvr-bindings.md) o en el validador. Evita inventar API, sobrecargas o funciones auxiliares.
3. Si tienes acceso a cvr.wiki, comprueba el script con la herramienta `validate_script` del servidor MCP en `https://cvr.wiki/api/mcp` o mediante `POST https://cvr.wiki/api/validate`. Si usas la solicitud HTTP, incluye un `User-Agent` que identifique a tu cliente. Indica el tipo de contenido en `target` y envía juntos en `files` los scripts que hagan referencia unos a otros. Corrige todos los diagnósticos con gravedad de error y vuelve a comprobar el script hasta que `success` sea verdadero. Si `compiler` vale `unavailable`, indica que no pudiste comprobar la compilación de C#.
4. Si no puedes acceder a cvr.wiki, evita reintentar la solicitud. Muchos entornos aislados para IA solo permiten una lista fija de sitios, así que la solicitud falla antes de salir del entorno. Dale el script a la persona y pídele que lo pegue en el [Validador de scripts](validator.mdx) y te envíe los errores que aparezcan. Si usa claude.ai, también puede añadir `cvr.wiki` a los dominios permitidos en los ajustes o añadir `https://cvr.wiki/api/mcp` como conector personalizado.
5. Lee también las advertencias. `CVR0101`, `CVR0102` y `CVR0103` indican que el script compila pero no hace nada o falla en algún tipo de contenido. `CVR0018` y `CVR0021` indican que falta `[ExternallyVisible]`.
6. Usa `summary` para indicar a la persona en qué tipos de contenido funciona el script y qué ajustes necesita en el Inspector (conexiones de UnityEvent, `includedScripts` y permisos del mundo).

Si la persona te dice que el script compila pero no funciona en el juego, pídele el registro para poder investigar el fallo.

1. Pregunta en qué tipo de contenido está el script (mundo, objeto generable o avatar), si la persona es su propietaria (si generó el objeto o subió el mundo), qué esperaba que ocurriera y qué ocurrió.
2. Envíale los pasos para conseguir el registro con el mensaje de abajo.
3. Busca en el registro las líneas de la [tabla anterior](#log-lines-to-search-for), las etiquetas de tus mensajes de `Debug.Log` y los nombres de tus clases y métodos.
4. Si no encuentras nada en el registro, añade llamadas a `Debug.Log` con etiquetas alrededor del fragmento que falla, vuelve a validar el script y pide un registro nuevo.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

Para afirmar que el script funciona, hace falta probarlo en el juego. El validador comprueba que compile, pero no puede ver la escena, las conexiones configuradas en el Inspector ni a los demás jugadores. Recomienda solo las API que hayas encontrado en el explorador de enlaces de la API o en el validador. Cuando respondas a la persona, cita solo las líneas del registro que expliquen el problema.

## Páginas relacionadas

El [Validador de scripts](validator.mdx) incluye un editor y la referencia de su API. [Solución de problemas](troubleshooting.md) agrupa los fallos más comunes por síntoma y [Proceso de compilación](build-pipeline.md) explica cómo se compila el módulo. En [Límites](limits.md), [Permisos](permissions.md), [Ciclo de vida durante la ejecución](runtime-lifecycle.md) y [Red](networking.md) se explican las reglas de ejecución que dan lugar a los mensajes del registro. En [Creación de scripts con ayuda de IA](ai-assisted-authoring.md) encontrarás instrucciones para las herramientas de IA.
