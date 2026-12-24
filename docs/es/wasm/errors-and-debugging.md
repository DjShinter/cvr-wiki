---
title: Errores de compilación y depuración
description: Diagnóstico de scripts de WASM en ChilloutVR a partir de los identificadores del validador, los errores de compilación en Unity y los mensajes del registro del juego.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "6f0f56cc9bef"
---

Los fallos de un script de WASM se pueden detectar en tres etapas. El validador de cvr.wiki identifica los diagnósticos del compilador de C# (`CS` y `WASM`) y de ChilloutVR (`CVR`), la ventana Console de Unity muestra los errores que encuentra el CCK al compilar el módulo y el archivo `Player.log` recoge lo que sucede en el juego durante la ejecución. Primero se corrigen todos los errores del validador y después, si falla la compilación, se revisa la ventana Console. Si el script compila pero no funciona en el juego, conviene guardar `Player.log` antes de reiniciarlo.

## Etapas del diagnóstico [#where-errors-come-from]

Entre la validación del script y su ejecución en el juego hay tres etapas de comprobación, cada una con su propia fuente de diagnóstico.

| Etapa | Fuente del diagnóstico | ID o texto de búsqueda | Problemas detectados |
| --- | --- | --- | --- |
| 1. Validador | [Validador de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` o herramienta MCP `validate_script` | `CS####`, `WASM####` (origen `roslyn`) y `CVR####` (origen `cvr`) | Errores de C# detectados al compilar con el módulo WASM 0.0.86 del CCK y su generador de código fuente, e incumplimientos de las reglas de ChilloutVR, como API sin enlace, llamadas exclusivas de mundos en props y avatares, componentes que el juego elimina y declaraciones sin `partial` o `[ExternallyVisible]`. |
| 2. Compilación del CCK en Unity | Ventana Console de Unity, seguida del cuadro de diálogo «Script Compilation Failed» | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Los mismos errores del compilador, esta vez en el conjunto de scripts que recopila el CCK, además de los problemas de descarga e instalación de las herramientas de compilación. |
| 3. Ejecución en el juego | `Player.log`, en la carpeta de datos del juego | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` y otros | Fallos de comprobación de acceso, llamadas que exceden el presupuesto de cómputo, protecciones, módulos ausentes, permisos del mundo, fallos de red y mensajes de `Debug.Log` del propio script. |

Conviene revisar las etapas en ese orden, porque un script que falla en el validador también falla al compilar con el CCK. Incluso si supera ambas etapas, puede no hacer nada al ejecutarse. En ese caso, el registro del juego es el único lugar donde buscar la causa.

## Comprobaciones de ChilloutVR (ID de CVR) [#chilloutvr-checks-cvr-ids]

El validador devuelve estos ID con `source: "cvr"`, y cada uno conserva el mismo significado. En modo automático se aplica la primera gravedad que figura en la tabla. Si se selecciona un tipo de contenido (`world`, `prop` o `avatar`), las comprobaciones específicas del tipo de contenido (de `CVR0101` a `CVR0104`) pasan a tener la segunda gravedad indicada.

| ID | Gravedad | Significado | Corrección |
| --- | --- | --- | --- |
| `CVR0001` | Error | Una llave `{`, un paréntesis `(` o un corchete `[` sin su pareja, o una cadena, una cadena interpolada, un literal de carácter o un comentario de bloque sin cerrar. | Se cierra el delimitador o el literal que señala el mensaje. Con ello suelen desaparecer también los errores posteriores. |
| `CVR0002` | Error | Una directiva `using` hace referencia a un espacio de nombres que no está disponible en el entorno aislado, como `System.IO`, `System.Net` o `System.Runtime.InteropServices`. | Se elimina la directiva `using` junto con el código que depende de ella. [API no expuesta](api/not-exposed.md) recoge las alternativas. |
| `CVR0003` | Error | El tipo no está disponible en el entorno aislado, como ocurre con `UnityEngine.Application` o `System.IO.File`. | Se sustituye por un tipo expuesto por la API, por ejemplo, `FileStorage` en lugar de `File` en un mundo. |
| `CVR0004` | Error | El código usa `[DllImport]`, pero el módulo no puede cargar bibliotecas nativas. | Se elimina el atributo, ya que no hay interoperabilidad con código nativo. |
| `CVR0005` | Advertencia | El código recurre a la reflexión mediante `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` o `dynamic`. La configuración de compilación predeterminada activa `IlcDisableReflection`. | Se puede sustituir la reflexión por un `switch` o una tabla de delegados. Otra opción es activar `enableReflection` en el `CCKWasmProjectDescriptor`, lo que aumenta el tamaño del módulo. |
| `CVR0006` | Error | La clase usa `MonoBehaviour` como base. | La clase debe heredar de `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Advertencia | El CCK no encuentra nada que ejecutar al examinar el archivo, porque ninguna clase hereda de `WasmBehaviour`. | El aviso se puede ignorar en un archivo de código auxiliar. En los demás casos, la clase del script debe heredar de `WasmBehaviour`. |
| `CVR0008` | Advertencia | Una clase `WasmBehaviour` o un tipo marcado con `[WasmSerialized]` se ha declarado sin el modificador `partial`. | La declaración debe usar `public partial class`. En el caso de `WasmBehaviour`, también se produce el error de compilación `CS0260`. |
| `CVR0009` | Advertencia | WASM nunca despacha este evento de Unity, como ocurre con `OnGUI` y `OnApplicationQuit`, que tienen una implementación vacía en `WasmBehaviour`. | La lógica se traslada a un evento que WASM sí despache. La lista figura en [Eventos](events.md). |
| `CVR0010` | Información | Lista de eventos de Unity que implementa el script. | El diagnóstico no requiere corrección, pero permite comprobar que figuren todos los eventos previstos, ya que un nombre mal escrito deja el evento fuera de la lista. |
| `CVR0011` | Información | Lista de eventos del juego que implementa el script. | Se aplica la misma comprobación que para `CVR0010`. |
| `CVR0012` | Error | La llamada va dirigida a un miembro de un tipo de la API de CVR que no figura en las implementaciones vacías del CCK. El diagnóstico enumera los métodos disponibles y señala el que más se parece al indicado. | Se usa uno de los métodos de la lista, sin dar por supuesta la existencia de funciones auxiliares. |
| `CVR0013` | Advertencia | La clase de enlace del juego expone el tipo de Unity, pero no el miembro indicado. El diagnóstico propone el miembro más parecido. | Se corrige el nombre o se elige un miembro disponible en [Enlaces de la API](api/bindings-surface.mdx). |
| `CVR0014` | Advertencia | El tipo de una variable local carece de enlace en la API y tampoco está disponible en el CCK ni declarado en el script. | Se añade la directiva `using` que falte o se comprueba el tipo con todos los scripts juntos, como se indica más abajo para `CS0246`. |
| `CVR0015` | Advertencia | El mismo problema, esta vez con el tipo de un campo. | Se aplica la misma corrección que para `CVR0014`. |
| `CVR0016` | Información | Si un campo privado carece de `[WasmSerialized]`, su valor no se conserva al serializar el objeto. | Solo hace falta añadir `[WasmSerialized]` si se debe conservar el valor. Las reglas se detallan en [Serialización](serialization.md). |
| `CVR0017` | Advertencia | Un tipo de interfaz, como `UnityEngine.UI.Button` o `TMP_InputField`, carece de clase de enlace propia. | En el Inspector, la interfaz se conecta al script mediante llamadas persistentes de UnityEvent. Desde el script se evita llamar a los métodos de la interfaz. |
| `CVR0018` | Información | El método es público, de instancia, con retorno `void` y como máximo un argumento, y no corresponde a un evento. Si lo invoca un UnityEvent, necesita `[ExternallyVisible]`. | Se añade `[ExternallyVisible]` a cada método al que llame un Button, un Toggle o un `CVRInteractable`. |
| `CVR0019` | Advertencia | El atributo `[ExternallyVisible]` está aplicado a un método que no es público. | El método debe declararse `public`. |
| `CVR0020` | Advertencia | El método marcado con `[ExternallyVisible]` tiene más de un parámetro, pero las llamadas persistentes pasan cero o un argumento. | El método debe aceptar un solo argumento de tipo `int`, `float`, `string`, `bool` u `Object`. |
| `CVR0021` | Advertencia | El sistema no encuentra por nombre el método indicado en `TriggerScriptEvent("Name")` o `SendCustomEvent("Name")` porque le falta `[ExternallyVisible]`. | Se añade el atributo `[ExternallyVisible]`. |
| `CVR0101` | Advertencia, error | Un prop o un avatar usa una API exclusiva de mundos. La API llega a cargarse, pero la llamada no tiene efecto y devuelve valores predeterminados. | Se delimita el código con `#if CVR_SCRIPTING_CONTEXT_WORLD` o se traslada la lógica a un mundo. |
| `CVR0102` | Advertencia, error | Como el juego elimina ese tipo de componente al cargar este tipo de contenido, `GetComponent` nunca lo encuentra. | Se usa un componente que figure en la lista de componentes permitidos para ese tipo de contenido. |
| `CVR0103` | Información, error | La API lanza una excepción en este tipo de contenido. En la versión actual del juego, esto afecta a todos los miembros con comprobaciones de acceso cuando se invocan desde un script de avatar. | Se evita la llamada en ese tipo de contenido. Las comprobaciones se explican en [Permisos](permissions.md). |
| `CVR0104` | Información, advertencia | El juego solo conserva el componente en el avatar local. | El componente faltará en las copias del avatar que ven los demás jugadores. |
| `CVR0105` | Información, advertencia | El miembro solo tiene enlaces para algunas de sus sobrecargas en props y avatares. Ningún miembro presenta esta limitación en la versión actual del juego, por lo que el aviso no debería aparecer. | Se usa la sobrecarga que indica la página del tipo o se traslada la llamada a un script de mundo. |

En cuanto se genera un diagnóstico con gravedad de error, sea cual sea su origen, la respuesta devuelve `success` con valor falso. Como las comprobaciones de CVR procesan los archivos de uno en uno, un tipo declarado en otro script da lugar a `CVR0014` o `CVR0015`, a menos que se envíen todos los archivos juntos en `files`.

## Errores del compilador de C# [#c-compiler-errors]

Los diagnósticos de `roslyn` proceden de compilar el script con el módulo WASM del CCK, por lo que coinciden con los errores que muestra Unity al compilar con el CCK. La tabla reúne los que aparecen con más frecuencia, con mensajes reales del validador y su causa en ChilloutVR.

| ID | Mensaje abreviado | Causa en ChilloutVR | Corrección |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | El generador de código fuente del CCK añade una segunda declaración `partial` a cada `WasmBehaviour` para encargarse de la serialización y del despacho de eventos. | La declaración se escribe como `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | El nombre está mal escrito o el miembro no existe en los ensamblados adaptadores. El error aparece junto a `CVR0013`, que propone un miembro. | Se usa el miembro sugerido o se busca uno disponible en [Enlaces de la API](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | El miembro estático no existe en ese tipo de la API de CVR. El diagnóstico `CVR0012`, que aparece junto al error, enumera los métodos disponibles. | Se elige uno de los métodos de la lista. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Falta una directiva `using` o el tipo se declara en otro script que quedó fuera de la compilación. | Se añade la directiva `using` si falta. En el validador, se envían todos los scripts en `files`. En Unity, el otro script debe estar asociado a un `WasmBehaviour` de la jerarquía o figurar en `includedScripts` del `CCKWasmProjectDescriptor`. Las clases auxiliares que no son comportamientos deben figurar en esa lista. |
| `CS0103` | The name 'Application' does not exist in the current context | La variable no está declarada o el ensamblado adaptador no incluye ese tipo de Unity. En este último caso, el compilador del editor acepta el tipo, pero el de WASM lo rechaza. Si el tipo falta en el entorno aislado, también aparece `CVR0003`. | Se declara la variable o se sustituye el tipo por uno expuesto por la API. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Es un error de tipos que suele deberse a una suposición incorrecta sobre el tipo de retorno de un método de CVR. | Se consulta la firma en [Funciones del anfitrión de CVR](api/cvr-bindings.md) y se convierte el valor de forma explícita. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Los métodos de evento de Unity en `WasmBehaviour` se detectan por su nombre y no se sobrescriben. | Se quita `override` y se declara `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | La clase hereda de `MonoBehaviour`, cuyo ensamblado adaptador carece de constructor sin parámetros, y el error aparece junto a `CVR0006`. También se produce si el único constructor de un tipo marcado con `[WasmSerialized]` requiere parámetros, ya que el código generado llama a `new T()`. | La clase debe heredar de `WasmBehaviour` o, si se trata del tipo serializado, ofrecer un constructor público sin parámetros. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | El constructor sin parámetros de un tipo con `[WasmSerialized]` es privado, y el error aparece junto con `WASM0001`. | El constructor debe ser público. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | El generador de código fuente del CCK informa de que el constructor sin parámetros de un `WasmBehaviour` o de un tipo con `[WasmSerialized]` no es accesible. El juego crea los comportamientos mediante `new T()`. | Se elimina el constructor o se declara público. El código de inicialización se coloca en `Awake` o `Start`, fuera del constructor. |

Una advertencia como `CS0169`, que indica que un campo nunca se usa, no detiene la compilación. `WASM0001` es el único identificador que el módulo WASM 0.0.86 del CCK define para el generador.

## Errores de compilación en Unity [#build-errors-in-unity]

Al compilar o subir contenido, el CCK recopila los scripts, instala las herramientas de compilación si hacen falta y ejecuta `dotnet publish`. [Proceso de compilación](build-pipeline.md) explica los pasos y el proyecto generado. Los mensajes que aparecen si alguno de esos pasos falla se describen a continuación.

La barra de progreso indica la etapa en curso. «Installing .NET SDK», «Installing WASI SDK» e «Installing CCK Wasm Module» corresponden a descargas que se realizan una sola vez en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta local de datos de aplicaciones. «Compiling Wasm», acompañado de «Compiling Scripts», identifica la compilación en curso, y «Importing Compiled Wasm Module» indica que ya terminó.

`WasmBuildUtility`, en `Assembly-CSharp-Editor.dll`, lee línea por línea tanto la salida estándar como la salida de error estándar del compilador. Registra como advertencia cualquier línea que contenga `: warning `, y como error cualquiera que contenga `: error `, con independencia del ID. Esto incluye `error CS`, `error NETSDK` y `error WASM0001` del generador de código fuente. Si aparece una línea de error o `dotnet publish` termina con un código distinto de 0, la compilación falla y el CCK lanza `WasmCompilationException` con el código de salida y todas las líneas que no sean advertencias. A continuación, el cuadro «Script Compilation Failed» muestra «Check logs for more info.». La causa se encuentra en las líneas rojas de Console y en el texto de la excepción.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

El ID se puede buscar en las tablas anteriores. Si se pega el script en el validador, este muestra el mismo error con su línea y columna.

La ventana Console solo muestra la salida que no corresponde a advertencias ni errores si está activada la opción «Verbose Wasm Build», en la pestaña Settings del panel de control del CCK. Si la compilación falla, el texto de la excepción incluye esas líneas aunque la opción esté desactivada. Si termina correctamente pero falta `Assets/WasmModule.wasm` o el archivo no se puede importar, el proceso se detiene con una `FileNotFoundException` que indica el nombre del archivo.

Antes de CCK 4.0.3-Preview.2-WASM, el CCK solo reconocía como errores las líneas con `error CS` o `error NETSDK` e ignoraba el código de salida. Un error `WASM0001` dejaba que el proceso continuara con el archivo `Assets/WasmModule.wasm` que hubiera, de modo que el contenido compilado con un CCK anterior puede llevar un módulo desactualizado o incluso quedar sin módulo. Si un cambio en el script no surte efecto en el juego o el registro muestra `No WasmModuleAsset found`, es necesario volver a compilar con el CCK actual.

Los problemas de descarga se señalan con `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module`, seguidos de la excepción, normalmente un error de red durante la descarga, y del mismo cuadro de diálogo. Antes de volver a compilar, conviene comprobar que el editor tenga acceso a `dot.net`, `github.com` y `files.chilloutvr.net`. El CCK comprueba el código de salida del script de instalación de .NET y el de la llamada a `tar` que desempaqueta el SDK de WASI. Si alguno falla, la excepción incluye el comando, su código de salida y el texto que produjo. Si tras la instalación queda dañada la carpeta `local-dotnet` dentro de `CVRBuildTools`, se elimina antes de volver a compilar. Se procede del mismo modo si la carpeta afectada es `wasi-sdk` o `CCKWasmModule`. El CCK solo instala las herramientas de compilación en los editores de Windows y Linux. Si la primera compilación se bloquea o aparece `NETSDK1005`, el caso se trata en la [sección de compilación de Solución de problemas](troubleshooting.md#build-time).

Durante la compilación, el CCK registra una línea `[RewireUnityEvents]` por cada llamada persistente de UnityEvent que tiene como destino un script, por ejemplo, `Door.Open() -> TriggerScriptEvent`. Si un botón no responde, se puede buscar su método de destino entre esas líneas. Una línea que termine en `-> no-op (disabled)` o una advertencia `Unhandled argument mode` indica el motivo. El mecanismo se explica en [Reconexión de eventos de Unity](unity-events-rewiring.md).

En el modo de prueba del CCK, el módulo se ejecuta en el editor y los mensajes de `Debug.Log` aparecen en la ventana Console de Unity. Esto permite hacer comprobaciones rápidas, aunque el resultado debe confirmarse en el juego, donde la propiedad y las comprobaciones de acceso funcionan de otra manera, sobre todo en los scripts de avatar. [Permisos](permissions.md) explica el motivo.

## Depuración en el juego [#runtime-debugging-in-the-game]

Una vez cargado el contenido en el juego, todos los mensajes del anfitrión y del script se escriben en el registro del reproductor de Unity. [Registros del juego](/logs/) describe el registro en general. Aquí se recogen los mensajes que dejan los scripts de WASM.

### Ubicación del registro [#where-the-log-is]

En la versión actual del juego, Unity escribe `Player.log` en la ruta de datos persistentes, que en ChilloutVR corresponde a la carpeta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`. En los mensajes de error del juego, la ruta figura como `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`, en la biblioteca de Steam que contiene el juego |

Cada vez que se inicia el juego, Unity crea un nuevo `Player.log` y renombra el anterior como `Player-prev.log`, por lo que conviene guardar el registro antes de reiniciar. Tras un primer reinicio, el registro de la sesión en la que ocurrió el fallo queda en `Player-prev.log`. Al reiniciar por segunda vez, ese registro se pierde.

### Acceso a la carpeta de registros [#opening-the-logs-folder]

En el menú principal, se abre Settings, se selecciona la categoría Support y se pulsa «Open Logs Folder». En Windows se abre el Explorador de archivos con `Player.log` seleccionado. En Proton, el botón abre el explorador de Wine, que puede no llegar a abrir el gestor de archivos del escritorio. Por eso resulta más sencillo acceder directamente a la carpeta indicada arriba.

### Formato de los mensajes del registro [#what-the-log-looks-like]

Las líneas del sistema de registro del juego incluyen una marca de tiempo y el método que emitió el mensaje, como en `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Los mensajes de la clase `Debug` de Unity carecen de marca de tiempo y suelen ir seguidos de algunas líneas de la traza de pila.

`Debug.Log`, `Debug.LogWarning` y `Debug.LogError` están disponibles en todos los tipos de contenido y pasan el texto intacto a `Debug.Log`, `LogWarning` y `LogError` de Unity. Como la línea no identifica el script que la escribió, conviene empezar cada mensaje con una etiqueta que facilite la búsqueda, como `[Door]`. También ayuda registrar los valores de los que depende el script (el contexto de propietario, los ID de jugador o el resultado de `WorldPermissions.CurrentPermissions`) en lugar de limitarse a «llegué hasta aquí».

Cuando una llamada a través de un enlace de la API lanza una excepción, el anfitrión registra `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` junto con la excepción completa y después la pasa al script, que puede capturarla. El nombre de la importación, por ejemplo, `FileStorage_fn_FileExists_1`, permite identificar qué API falló. Si el script no captura la excepción, el mensaje suele repetirse justo después, precedido de una dirección hexadecimal.

### Mensajes del registro para el diagnóstico [#log-lines-to-search-for]

| Texto de búsqueda | Significado | Medida |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | El anfitrión está preparando el módulo del mundo. | Si el mensaje no aparece para un mundo con scripts, el mundo carece de `WasmVMAnchor` y se debe volver a compilar. |
| `Registering wasm for` | El anfitrión está preparando un prop o un avatar con módulo. | Si no aparece el mensaje, el prop o el avatar se subió sin módulo. |
| `No WasmModuleAsset found on` | El contenido tiene un `WasmVMAnchor` pero carece de módulo, por lo que no se ejecuta ninguno de sus scripts. | Se vuelve a compilar con el CCK actual y se corrigen todos los errores que indique, según lo descrito arriba. |
| `World processing was done late, WASM will not be available for this world.` | El anfitrión ha omitido por completo la configuración de WASM para el mundo. | El script no es la causa. Hace falta volver a entrar al mundo. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` indica un intento de modificar un objeto fuera de la raíz de contenido del script. | El script solo debe modificar objetos bajo su propia raíz. Las restricciones se explican en [Permisos](permissions.md). |
| `requires Self owner context, this script runs as Other` | La llamada solo funciona en el cliente del propietario, por ejemplo, en el de quien generó el prop. | Se comprueba primero `WasmUtils.GetOwnerContext()` o se envía un mensaje de red al propietario. |
| `this script runs as None` | Un script de avatar ha encontrado una comprobación de acceso. En la versión actual del juego, todas fallan para los avatares. | La lógica del avatar se limita a llamadas sin comprobaciones de acceso o se traslada a un prop o a un mundo. |
| `File Storage API is currently not permitted.` | Un mundo llamó a `FileStorage` antes de que el usuario concediera el permiso. | Se solicita el permiso con `WorldPermissions.Request` y se espera a `OnWorldPermissionsChanged`, como se indica en [Permisos del mundo](world-permissions.md). |
| `only https protocol is allowed in http api` | Una solicitud de permisos del mundo contiene una dirección que no usa HTTPS. | Solo se admiten direcciones `https://`. |
| `WasmVM threw a trap exception:` | Un fallo de WASM (trap) al crear o cargar un comportamiento hace que la VM quede marcada como fallida y deje de recibir eventos. | El mensaje indica qué falló. Conviene limitar el trabajo que se hace en `Awake`, `Start` y los inicializadores de campos, y capturar allí las excepciones. |
| `TrapException` | Fallo de WASM durante un evento. La llamada superó su [presupuesto de cómputo](limits.md#compute-budget) o el módulo encontró una excepción sin capturar o un acceso no válido a memoria. Como la VM sigue en ejecución, el fallo puede repetirse. | Se reparte el trabajo costoso entre varios fotogramas y se capturan las excepciones previstas. |
| `WasmInvalidHandleException` con `is stale` | El script intentó usar un objeto que ya se había destruido. | Antes de usar una referencia guardada, se comprueba `obj.IsDestroyed()`. |
| `InvalidOperationException` con `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` o `Global shader properties must use an id` | Los argumentos no superaron una comprobación de protección. | Los argumentos deben ajustarse a los límites de las [protecciones](limits.md#guards). |
| `NotImplementedException` | El enlace de la API existe, pero no está implementado en esta versión. | Hace falta recurrir a otro método. Véase [Funciones del anfitrión de CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | El script ha llamado a `WasmUtils.CrashVM()`. | Es el resultado esperado si la llamada fue deliberada. |
| `No WasmBehaviour Exists With Id:` | El contenido solicitó un comportamiento que el módulo no incluye, normalmente porque el módulo es anterior a la escena. | Se vuelve a compilar para que el módulo y el contenido coincidan. |
| `Destroying the wrapper.` | El anfitrión eliminó un objeto con scripts tras fallar su instanciación. | La causa se indica en la excepción que aparece a continuación. |
| `Failed to stub unresolved import` | El módulo importa una función que el anfitrión no pudo sustituir por una implementación vacía. | Hace falta volver a compilar con el CCK actual. |
| `Failed to load cached Wasm module` o `Failed to cache Wasm module for asset` | Solo falló la caché, así que el módulo se compila a partir del paquete de recursos. | Por sí solo, este fallo no afecta a la ejecución. |
| `[Outbound] Dropped` | Se perdieron los mensajes de un lote porque el envío lanzó una excepción. | Se reduce el número de mensajes enviados. Los detalles se explican en [Red](networking.md). |

Algunos fallos no dejan rastro en el registro. Una API exclusiva de mundos no tiene efecto si se llama desde un prop o un avatar, y los mensajes de red que superan los 8113 bytes o desbordan la cola de 256 KB se descartan sin registrarse. Tampoco se llega a invocar el método de destino de un UnityEvent si le falta `[ExternallyVisible]`. Para investigar estos casos solo se dispone del validador y de los mensajes de `Debug.Log` etiquetados en el script.

## Procedimiento para asistentes de IA [#for-ai-assistants]

Los asistentes de IA que escriben scripts de ChilloutVR deben aplicar este procedimiento en cada encargo.

1. Preguntar o determinar si el script es para un mundo, un prop o un avatar, ya que de ello dependen las API que funcionan.
2. Limitar el script a las API documentadas y comprobar cada miembro de CVR y Unity en el explorador de [Enlaces de la API](api/bindings-surface.mdx), en [Funciones del anfitrión de CVR](api/cvr-bindings.md) o en el validador. El código debe prescindir de API, sobrecargas y funciones auxiliares que no se hayan podido verificar.
3. Validar el script si se dispone de acceso a cvr.wiki. Para ello se puede llamar a la herramienta `validate_script` del servidor MCP en `https://cvr.wiki/api/mcp` o enviar una solicitud `POST https://cvr.wiki/api/validate` con un `User-Agent` que identifique al cliente. Se indica el tipo de contenido en `target` y se envían juntos en `files` los scripts que se referencian entre sí. Hay que corregir todos los diagnósticos con gravedad de error y repetir la validación hasta que `success` sea verdadero. Si `compiler` vale `unavailable`, se informa de que no se pudo comprobar la compilación de C#.
4. Evitar los reintentos si no hay acceso a cvr.wiki. Muchos entornos aislados para IA solo permiten una lista fija de sitios, por lo que la solicitud falla antes de salir del entorno. En ese caso, se entrega el script a la persona y se le pide que lo pegue en el [Validador de scripts](validator.mdx) y envíe los errores que aparezcan. En claude.ai, también puede añadir `cvr.wiki` a los dominios permitidos en los ajustes o configurar `https://cvr.wiki/api/mcp` como conector personalizado.
5. Revisar también las advertencias. `CVR0101`, `CVR0102` y `CVR0103` significan que el script se compila, pero no surte efecto o falla en algún tipo de contenido. `CVR0018` y `CVR0021` señalan que falta `[ExternallyVisible]`.
6. Indicar, a partir de `summary`, en qué tipos de contenido funciona el script y qué configuración necesita en el Inspector (conexiones de UnityEvent, `includedScripts` y permisos del mundo).

Si la persona indica que el script compila pero no funciona en el juego, se solicita el registro para determinar la causa sin hacer suposiciones.

1. Preguntar en qué tipo de contenido se ejecuta el script (mundo, prop o avatar), si la persona es propietaria del contenido (si generó el prop o subió el mundo), qué esperaba que ocurriera y qué ocurrió en la práctica.
2. Enviar a la persona el mensaje que figura a continuación con los pasos para obtener el registro.
3. Buscar en el registro las líneas de la [tabla anterior](#log-lines-to-search-for), las etiquetas de los mensajes de `Debug.Log` del script y los nombres de sus clases y métodos.
4. Añadir mensajes de `Debug.Log` con etiquetas alrededor del fragmento que falla si el registro no contiene pistas. A continuación, se vuelve a validar el script y se solicita un nuevo registro.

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

Una compilación correcta por sí sola no demuestra que el script funcione, ya que el validador no tiene acceso a la escena, a las conexiones del Inspector ni a los demás jugadores. Solo se recomiendan las API que figuren en el explorador de enlaces de la API o en el validador. Al responder, se citan únicamente las líneas pertinentes del registro.

## Páginas relacionadas [#related]

El [Validador de scripts](validator.mdx) incluye el editor y la referencia de su API, mientras que [Solución de problemas](troubleshooting.md) agrupa los fallos frecuentes por síntoma y [Proceso de compilación](build-pipeline.md) describe cómo se genera el módulo. Las reglas de ejecución que explican los mensajes del registro se recogen en [Límites](limits.md), [Permisos](permissions.md), [Ciclo de vida durante la ejecución](runtime-lifecycle.md) y [Red](networking.md). [Creación de scripts con ayuda de IA](ai-assisted-authoring.md) reúne las instrucciones para las herramientas de IA.
