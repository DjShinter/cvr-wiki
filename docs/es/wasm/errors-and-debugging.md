---
title: Errores de compilación y depuración
description: Cómo identificar y diagnosticar los fallos de los scripts de WASM en ChilloutVR a través de los ID del validador, los errores de compilación en Unity y el registro del juego.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Un script de WASM puede fallar en tres etapas. El validador de cvr.wiki informa de los errores del compilador de C# (ID `CS` y `WASM`) y de los diagnósticos propios de ChilloutVR (`CVR`), la ventana Console de Unity indica qué ha fallado al compilar el módulo con el CCK y el archivo `Player.log` del juego recoge lo que ocurre durante la ejecución. Primero se resuelven todos los errores del validador y después se consulta la ventana Console si falla la compilación. Si el script compila pero no funciona, conviene guardar `Player.log` antes de reiniciar el juego.

## Origen de los errores [#where-errors-come-from]

Antes de funcionar en el juego, el script pasa por tres etapas de comprobación, cada una con una fuente de diagnóstico distinta.

| Etapa | Fuente del diagnóstico | ID o texto de búsqueda | Problemas detectados |
| --- | --- | --- | --- |
| 1. Validador | [Validador de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` o la herramienta MCP `validate_script` | `CS####`, `WASM####` (origen `roslyn`) y `CVR####` (origen `cvr`) | Errores de C# detectados mediante una compilación real con el módulo WASM 0.0.86 del CCK y su generador de código fuente, así como infracciones de las reglas de ChilloutVR: API sin enlace, llamadas exclusivas de mundos en props y avatares, componentes que se eliminan y declaraciones sin `partial` o `[ExternallyVisible]`. |
| 2. Compilación con el CCK en Unity | Ventana Console de Unity y, a continuación, el cuadro de diálogo «Script Compilation Failed» | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Los mismos errores del compilador en el conjunto de scripts recopilados para la compilación, además de problemas al descargar e instalar las herramientas de compilación. |
| 3. Ejecución en el juego | `Player.log` en la carpeta de datos del juego | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` y otros | Llamadas que el juego rechaza, excesos del presupuesto de cómputo, protecciones, módulos ausentes, permisos del mundo, fallos de red y mensajes de `Debug.Log` del propio script. |

Conviene seguir ese orden. Un error `CS` o `WASM` del validador también impide compilar con el CCK, ya que ambos proceden de la misma compilación (salvo que falte un script del que dependan los demás, como se explica más abajo en `CS0246`). Las comprobaciones de `CVR` son más estrictas que las de compilación: una llamada exclusiva de mundos validada para un prop compila y no tiene efecto, y `System.IO.Path` provoca `CVR0003` aunque compile. Un script puede compilar correctamente y no hacer nada al ejecutarse. Si las dos primeras etapas no presentan problemas, solo queda consultar el registro del juego.

## Comprobaciones de ChilloutVR (ID de CVR) [#chilloutvr-checks-cvr-ids]

El validador emite estos ID con `source: "cvr"` y su significado es siempre el mismo. En el modo automático, cada comprobación tiene la primera gravedad indicada en la tabla. Al seleccionar un tipo de contenido (`world`, `prop` o `avatar`), las comprobaciones del tipo de contenido (de `CVR0101` a `CVR0104`) adoptan la segunda gravedad indicada.

| ID | Gravedad | Significado | Corrección |
| --- | --- | --- | --- |
| `CVR0001` | Error | Una llave `{`, un paréntesis `(` o un corchete `[` sin su pareja, o una cadena, cadena interpolada, literal de carácter o comentario de bloque sin terminar. | Se completa el delimitador o literal que señala el mensaje. A menudo desaparecen también los errores posteriores. |
| `CVR0002` | Error | Una directiva `using` de un espacio de nombres que el entorno aislado no admite, por ejemplo, `System.IO`, `System.Net` o `System.Runtime.InteropServices`. | Se quita la directiva `using` y el código que la necesita. En [API no expuesta](api/not-exposed.md) figuran las alternativas. |
| `CVR0003` | Error | Un tipo que no existe en el entorno aislado, como `UnityEngine.Application` o `System.IO.File`. | Se usa una alternativa expuesta por la API, por ejemplo, `FileStorage` en un mundo en lugar de `File`. |
| `CVR0004` | Error | `[DllImport]`. El módulo no puede cargar bibliotecas nativas. | Se quita el atributo, ya que no se admite la interoperabilidad con código nativo. |
| `CVR0005` | Advertencia | Uso de reflexión: `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` o `dynamic`. La compilación predeterminada activa `IlcDisableReflection`. | Se sustituye por un `switch` o una tabla de delegados, o se activa `enableReflection` en el `CCKWasmProjectDescriptor` a costa de aumentar el tamaño del módulo. |
| `CVR0006` | Error | Una clase hereda de `MonoBehaviour`. | La clase debe heredar de `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Advertencia | Ninguna clase del archivo hereda de `WasmBehaviour`, de modo que el CCK no encuentra código que ejecutar durante la recopilación de scripts. | Es normal en los archivos de código auxiliar. En los demás casos, la clase del script debe heredar de `WasmBehaviour`. |
| `CVR0008` | Advertencia | Una clase `WasmBehaviour` o un tipo con `[WasmSerialized]` carece del modificador `partial`. | Se declara con `public partial class`. Si se trata de un `WasmBehaviour`, la compilación también falla con `CS0260`. |
| `CVR0009` | Advertencia | Un evento de Unity que WASM nunca despacha, como `OnGUI` u `OnApplicationQuit`. Tiene una implementación vacía en `WasmBehaviour`. | Se traslada la lógica a un evento que sí se despache. Véase [Eventos](events.md). |
| `CVR0010` | Información | Enumera los eventos de Unity que implementa el script. | No requiere corrección. Conviene comprobar que figuran todos los eventos previstos, puesto que un evento cuyo nombre esté mal escrito no aparece en la lista. |
| `CVR0011` | Información | Enumera los eventos del juego que implementa el script. | Igual que en `CVR0010`. |
| `CVR0012` | Error | Una llamada a un miembro de un tipo de la API de CVR ausente en las implementaciones vacías del CCK. Se indican los métodos existentes y el que más se parece. | Se usa uno de los métodos de la lista. No se deben dar por supuestas funciones auxiliares. |
| `CVR0013` | Advertencia | El juego permite usar un tipo de Unity en scripts, pero no ofrece el miembro indicado. Se propone el miembro más parecido. | Se corrige el nombre o se elige un miembro disponible en [Enlaces de la API](api/bindings-surface.mdx). |
| `CVR0014` | Advertencia | El tipo de una variable local carece de enlace, no está en el CCK ni se ha declarado en el script. | Se añade la directiva `using` que falte o se comprueba el tipo incluyendo todos los scripts (véase `CS0246` más abajo). |
| `CVR0015` | Advertencia | El mismo problema en un campo. | Igual que en `CVR0014`. |
| `CVR0016` | Información | Un campo privado sin `[SerializeField]` ni `[WasmSerialized]` no recibe ningún valor del editor. En el juego parte del valor de su inicializador. | Para asignarle un valor en el Inspector, se añade `[SerializeField]`. Si solo almacena el estado durante la ejecución, no hace falta cambiarlo. Véase [Serialización](serialization.md). |
| `CVR0017` | Advertencia | El script hace referencia a `UnityEngine.UI.Button`. El tipo `Button` no existe en el módulo WASM del CCK, por lo que un campo o una variable de tipo `Button` también impide compilar con el CCK y provoca `CS0246`. | En el Inspector se conecta On Click del botón a un método con `[ExternallyVisible]`. Para modificar `interactable` desde el script, se declara el campo con el tipo `Selectable` y se arrastra el botón hasta él. |
| `CVR0018` | Información | Un método público de instancia con retorno `void` y como máximo un argumento que no corresponde a un evento. Si lo invoca un UnityEvent, necesita `[ExternallyVisible]`. | Se añade `[ExternallyVisible]` a cada método que invoque un Button, un Toggle o un `CVRInteractable`. |
| `CVR0019` | Advertencia | Un método no público con `[ExternallyVisible]`. | Se declara `public`. |
| `CVR0020` | Advertencia | Un método con `[ExternallyVisible]` y más de un argumento. Las llamadas persistentes pasan cero o un argumento. | El método debe recibir un argumento de tipo `int`, `float`, `string`, `bool` u `Object`. |
| `CVR0021` | Advertencia | Un método indicado en `TriggerScriptEvent("Name")` o `SendCustomEvent("Name")` carece de `[ExternallyVisible]`, por lo que no se encuentra al invocarlo por nombre. | Se añade `[ExternallyVisible]`. |
| `CVR0101` | Advertencia, error | Un prop o un avatar usa una API exclusiva de mundos. Se carga, pero no tiene efecto y devuelve valores predeterminados. | Se delimita la llamada con `#if CVR_SCRIPTING_CONTEXT_WORLD` o se traslada la lógica a un mundo. |
| `CVR0102` | Advertencia, error | El juego elimina ese tipo de componente en el tipo de contenido seleccionado, de modo que `GetComponent` nunca lo encuentra. | Se usa un componente de la lista de componentes permitidos para ese tipo de contenido. |
| `CVR0103` | Información, error | Una API que lanza una excepción en ese tipo de contenido. En la versión actual del juego, esto ocurre con todos los miembros que realizan comprobaciones de acceso al invocarlos desde un script de avatar. | Se evita la llamada en ese tipo de contenido. Véase [Permisos](permissions.md). |
| `CVR0104` | Información, advertencia | Solo funciona una parte de la API en ese tipo de contenido: el componente se conserva únicamente en el avatar local o solo funcionan algunas sobrecargas de un miembro en props y avatares (en un prop, solo funciona el constructor `new Texture2D(...)` de ocho argumentos). | Se usa la sobrecarga indicada en el mensaje o se tiene en cuenta que el componente faltará en las copias de los demás jugadores. |

El campo `success` de la respuesta es falso en cuanto existe un diagnóstico con gravedad de error, independientemente de su origen. Las comprobaciones de CVR leen un archivo a la vez, por lo que un tipo declarado en otro script provoca `CVR0014` o `CVR0015` si no se envían todos los archivos juntos en `files`.

## Errores del compilador de C# [#c-compiler-errors]

Los diagnósticos de `roslyn` se obtienen al compilar el script con el módulo WASM del CCK y coinciden con los errores que muestra Unity durante la compilación con el CCK. La tabla recoge los más frecuentes entre los creadores, con mensajes reales del validador y el motivo de cada uno en ChilloutVR.

| ID | Mensaje abreviado | Causa en ChilloutVR | Corrección |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | El generador de código fuente del CCK añade a cada `WasmBehaviour` otra declaración `partial` para serializarlo y despachar eventos. | Se escribe `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Un error al escribir el nombre o un miembro que el módulo WASM del CCK no contiene. Aparece junto a `CVR0013` y una sugerencia. | Se usa el miembro propuesto o se consulta [Enlaces de la API](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Un miembro estático que no existe en el tipo de la API de CVR. Aparece junto a `CVR0012`, que enumera los métodos existentes. | Se elige un método de la lista. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Falta una directiva `using` o el tipo se declara en otro script que no se incluyó en la compilación. | Se añade la directiva `using`. En el validador se envían todos los scripts en `files`. En Unity, el otro script debe estar asociado a un `WasmBehaviour` en la jerarquía o figurar en `includedScripts` del `CCKWasmProjectDescriptor`. Las clases auxiliares que no son comportamientos deben incluirse en esta lista. |
| `CS0103` | The name 'Application' does not exist in the current context | Una variable sin declarar o un tipo de Unity que falta en el adaptador. El compilador del editor de Unity acepta el tipo, pero el de WASM no. En el caso de los tipos ausentes del entorno aislado, aparece junto a `CVR0003`. | Se declara la variable o se sustituye el tipo por uno expuesto en la API. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Un error de tipos común, a menudo debido a una suposición errónea sobre el tipo de retorno de un método de CVR. | Se consulta la firma en la página de la [API de CVR](api/cvr-bindings.md) y se realiza la conversión de forma explícita. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | En `WasmBehaviour`, los eventos de Unity se identifican por nombre sin necesidad de sobrescribir los métodos. | Se elimina `override` y se escribe `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | La clase hereda de `MonoBehaviour`, cuyo adaptador no tiene constructor sin parámetros. Aparece junto a `CVR0006`. También se produce cuando el único constructor de un tipo con `[WasmSerialized]` exige parámetros, porque el código generado llama a `new T()`. | Se hereda de `WasmBehaviour` o se añade un constructor público sin parámetros al tipo serializado. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Un constructor privado sin parámetros en un tipo con `[WasmSerialized]`. Aparece junto a `WASM0001`. | Se declara público el constructor. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | El generador de código fuente del CCK detecta un `WasmBehaviour` o un tipo con `[WasmSerialized]` cuyo constructor sin parámetros no es accesible. El juego crea los comportamientos con `new T()`. | Se quita el constructor o se declara público. El código de inicialización se coloca en `Awake` o `Start` en vez de en un constructor. |

Las advertencias como `CS0169` (un campo no se usa nunca) no detienen la compilación. `WASM0001` es el único ID del generador que define el módulo WASM 0.0.86 del CCK.

## Errores de compilación en Unity [#build-errors-in-unity]

Al compilar o subir contenido, el CCK reúne los scripts, instala las herramientas de compilación si es necesario y ejecuta `dotnet publish`. [Proceso de compilación](build-pipeline.md) describe las etapas y el proyecto generado. Este apartado recoge qué mensajes aparecen cuando algo falla.

La barra de progreso indica la etapa. «Installing .NET SDK», «Installing WASI SDK» e «Installing CCK Wasm Module» corresponden a descargas que se hacen una sola vez en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta local de datos de aplicaciones. Durante la compilación aparecen «Compiling Wasm» y «Compiling Scripts». «Importing Compiled Wasm Module» indica que ya ha terminado.

El CCK lee línea por línea la salida del compilador, tanto la salida estándar como la salida de error estándar. Registra como advertencia cualquier línea que contenga `: warning ` y como error cualquier línea que contenga `: error `, independientemente de su ID. Esto incluye `error CS`, `error NETSDK` y `error WASM0001` del generador de código fuente. Si se detecta una línea de error o `dotnet publish` termina con un código distinto de 0, la compilación falla. El CCK lanza entonces `WasmCompilationException` con el código de salida y todas las líneas de salida que no son advertencias. Después aparece el cuadro de diálogo «Script Compilation Failed» con el mensaje «Check logs for more info.». Para conocer la causa hay que consultar las líneas en rojo y el texto de la excepción, ya que el cuadro de diálogo no la indica.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Se puede buscar el ID en las tablas anteriores o pegar el script en el validador, que muestra el mismo error con su línea y columna.

Las líneas de salida que no son advertencias ni errores solo aparecen en la ventana Console si está activa la opción «Verbose Wasm Build» en la pestaña Settings del panel de control del CCK. Sin embargo, si falla la compilación, también se incluyen en el texto de la excepción. Si la compilación termina correctamente, pero falta `Assets/WasmModule.wasm` o no se puede importar, el proceso se detiene con una `FileNotFoundException` que indica el nombre del archivo.

Antes de CCK 4.0.3-Preview.2-WASM, el CCK solo consideraba errores las líneas con `error CS` y `error NETSDK` e ignoraba el código de salida. Un error `WASM0001` permitía continuar la compilación con el archivo `Assets/WasmModule.wasm` que hubiera en ese momento. Por eso, el contenido compilado con un CCK anterior puede incluir un módulo desactualizado o carecer de él. Si un cambio en el script no tiene efecto en el juego o el registro contiene `No WasmModuleAsset found`, se debe volver a compilar con el CCK actual.

Los problemas de descarga se indican con `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module`, seguidos de la excepción (normalmente un error de red durante la descarga) y del mismo cuadro de diálogo. Antes de volver a compilar, se comprueba que el editor pueda acceder a `dot.net`, `github.com` y `files.chilloutvr.net`. El CCK comprueba el código de salida del script de instalación de .NET y de la llamada a `tar` que desempaqueta el SDK de WASI. Si alguno de los dos falla, se lanza una excepción con el comando, su código de salida y la salida que ha producido. Si la instalación deja una carpeta dañada, se borra la carpeta `local-dotnet` dentro de `CVRBuildTools` y se vuelve a compilar. Se hace lo mismo con `wasi-sdk` o `CCKWasmModule` si son las carpetas afectadas. El CCK solo instala las herramientas de compilación en los editores de Windows y Linux. Si la primera compilación se queda bloqueada o aparece `NETSDK1005`, véase el [apartado de compilación de Solución de problemas](troubleshooting.md#build-time).

Durante la compilación, el CCK también registra una línea `[RewireUnityEvents]` por cada llamada persistente de UnityEvent dirigida a un script, por ejemplo, `Door.Open() -> TriggerScriptEvent`. Si un botón no responde, conviene buscar aquí el método de destino. Una línea que termine con `-> no-op (disabled)` o una advertencia `Unhandled argument mode` explica la causa. El proceso se describe en [Reconexión de eventos de Unity](unity-events-rewiring.md).

En el modo de prueba del CCK, el módulo se ejecuta dentro del editor y los mensajes de `Debug.Log` aparecen en la ventana Console de Unity. Esto permite hacer comprobaciones rápidas, pero es necesario confirmar el resultado en el juego, porque allí las comprobaciones de propiedad y acceso se comportan de otra manera, en particular en los scripts de avatar ([Permisos](permissions.md) explica el motivo), y el almacenamiento de archivos usa código más reciente que el del juego ([Almacenamiento de archivos](file-storage.md#differences-in-the-current-game-build)).

## Depuración durante la ejecución en el juego [#runtime-debugging-in-the-game]

Una vez cargado el contenido en el juego, todos los mensajes del juego y del script van al registro del reproductor de Unity. [Registros del juego](/logs/) describe el registro en general. Aquí se recogen los mensajes que generan los scripts de WASM.

### Ubicación del registro [#where-the-log-is]

La versión actual del juego escribe `Player.log` en la ruta de datos persistentes de Unity, que en ChilloutVR corresponde a la carpeta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`. Los mensajes de error del propio juego indican la ruta `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dentro de la biblioteca de Steam donde está instalado el juego |

Cada vez que se inicia el juego, Unity crea un nuevo `Player.log` y renombra el anterior como `Player-prev.log`. Conviene guardar el registro antes de reiniciar. Si ya se ha reiniciado una vez, la sesión en la que ocurrió el problema está en `Player-prev.log`. Después de un segundo reinicio, se pierde.

### Acceso a la carpeta de registros [#opening-the-logs-folder]

El menú principal ofrece un botón para abrirla. En Settings, se selecciona la categoría Support y se pulsa «Open Logs Folder». En Windows se abre el Explorador de archivos con `Player.log` seleccionado. Con Proton, el botón ejecuta el explorador de Wine, que puede no abrir el gestor de archivos del escritorio. Por eso es más fácil acceder directamente a la carpeta indicada arriba.

### Formato del registro [#what-the-log-looks-like]

Las líneas del sistema de registro del juego incluyen una marca de tiempo y el método que emitió el mensaje, por ejemplo, `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Las líneas de la clase `Debug` de Unity no tienen marca de tiempo y a menudo van seguidas de unas líneas de la traza de pila.

`Debug.Log`, `Debug.LogWarning` y `Debug.LogError` están disponibles en todos los tipos de contenido y pasan el texto sin modificar a `Debug.Log`, `LogWarning` y `LogError` de Unity. Como la línea no identifica el script que la escribió, conviene comenzar cada mensaje con una etiqueta fácil de buscar, como `[Door]`. También resulta útil registrar los valores de los que depende el script (contexto de propietario, ID de jugadores, resultado de `WorldPermissions.CurrentPermissions`) en lugar de un simple mensaje como «se llegó hasta aquí».

Si el juego rechaza una llamada o esta falla, el registro incluye una línea `threw ... dispatching to the wasm module to handle.` y el juego pasa la excepción al script. [Excepciones en los scripts](#exceptions-in-your-script) muestra cómo se presenta y cómo capturarla.

### Excepciones en los scripts [#exceptions-in-your-script]

Cuando el juego rechaza una llamada a Unity o CVR, o esta falla, escribe en el registro una línea con el nombre de la llamada y el tipo de excepción, seguida de la propia excepción. El nombre es el que utiliza el juego internamente para la llamada realizada: `FileStorage_fn_FileExists_1` corresponde a `FileStorage.FileExists` y `Transform_set_position_1` al método de escritura de `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

La llamada lanza entonces una excepción en el script. Lo que recibe el bloque `catch` depende de cómo haya compilado el módulo el CCK.

| Compilación | Qué recibe el bloque `catch` |
| --- | --- |
| Release: Build & Test y subidas, salvo que Enable Debugging esté activo | Cualquier excepción lanzada por el juego se recibe como una `WasmScripting.WasmRemoteException` con el mensaje del juego, independientemente del tipo que indique el registro. Las excepciones que lanza el propio código del script conservan su tipo. |
| Debug: modo de prueba del CCK en Unity o Enable Debugging en el `CCKWasmProjectDescriptor` | Una clase envolvente para cada excepción que se lanza dentro del código del script, con la excepción real en `InnerException`. El `Message` de la clase envolvente no aporta información útil y un `catch` para un tipo específico nunca coincide. |

Por eso se captura `Exception` y se consulta `e.GetBaseException()`, que devuelve la excepción real en ambos tipos de compilación.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

No se deben especificar `WasmRemoteException` ni `WasmAccessDeniedException` en un `catch`. Unity también compila los scripts con la copia de la API que incluye el CCK. Esta copia carece de `WasmRemoteException`, por lo que falla la compilación de Unity. En la compilación de WASM, `WasmAccessDeniedException` no existe en el espacio de nombres `WasmScripting`, de modo que en ese caso la compilación con el CCK falla con `CS0246`.

Una compilación Debug también facilita el diagnóstico de una excepción sin capturar. El error que registra identifica la excepción original y enumera las instrucciones del script por las que ha pasado, con el archivo y la línea de cada una. Conviene activar Enable Debugging mientras se investiga el fallo y desactivarlo antes de subir el contenido, ya que una compilación Debug carece de optimizaciones y requiere trabajo adicional en torno a cada instrucción.

Si el código no captura una excepción, el entorno de ejecución del script la captura al terminar el evento, la registra como error y el contenido sigue funcionando. En los eventos de cada fotograma, esto puede afectar a las llamadas de varios comportamientos. Todos los comportamientos habilitados reciben `Update` (al igual que `LateUpdate`, `FixedUpdate` y los eventos de fin de fase) en una misma pasada, uno tras otro en un orden que no se puede controlar (véase [Orden de ejecución](events.md#execution-order)). Si uno lanza una excepción, la pasada termina y los comportamientos que aún no habían recibido la llamada se quedan sin ella durante ese fotograma. Conviene capturar las excepciones en el código que efectúa llamadas al juego en cada fotograma. Hay dos casos distintos. Si una excepción sale de `OnWorldPermissionsChanged`, el entorno de ejecución no la captura automáticamente, por lo que el evento se detiene en el script que la lanzó y el registro muestra una `TrapException` en lugar de esa excepción (véase [Permisos del mundo](world-permissions.md#when-your-script-learns-the-answer)). Una excepción en `OnAfterDeserialize`, en un constructor o en un inicializador de campo detiene todo el módulo (véase [Funcionamiento de los scripts](architecture.md#when-your-script-throws)).

### Mensajes del registro para el diagnóstico [#log-lines-to-search-for]

| Texto de búsqueda | Significado | Medida |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Se registra al cargar cualquier mundo, antes de iniciar sus scripts. | Si en su lugar aparece `World processing was done late`, véase la fila correspondiente. |
| `Registering wasm for` | Se está preparando un prop o un avatar con scripts. | Si no aparece, el prop o el avatar se subió sin scripts. |
| `No WasmModuleAsset found on` | El contenido se compiló con scripts pero sin módulo compilado, por lo que ninguno de sus scripts se ejecuta. | Se vuelve a compilar con el CCK actual y se resuelven todos los errores que indique, como se explica arriba. |
| `World processing was done late, WASM will not be available for this world.` | El juego omitió la preparación de los scripts de todo el mundo. | La causa es ajena al script. Hace falta volver a entrar en el mundo. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: el script intentó modificar un objeto fuera del mundo, prop o avatar al que pertenece. | Solo se deben modificar objetos del contenido propio. Véase [Permisos](permissions.md). |
| `requires Self owner context, this script runs as Other` | La llamada solo funciona en el cliente del propietario, por ejemplo, en el de quien generó el prop. | Se comprueba primero `WasmUtils.GetOwnerContext()` o se envía un mensaje de red al propietario. |
| `this script runs as None` | Un script de avatar encontró una comprobación de acceso. En la versión actual del juego, todas ellas fallan. | La lógica del avatar se limita a llamadas sin comprobaciones de acceso o se traslada a un prop o un mundo. |
| `File Storage API is currently not permitted.` | Un mundo llamó a `FileStorage` antes de que el usuario concediera el permiso. | Se solicita con `WorldPermissions.Request` y se espera a `OnWorldPermissionsChanged`. Véase [Permisos del mundo](world-permissions.md). |
| `only https protocol is allowed in http api` | Una solicitud de permisos del mundo incluía una dirección que no usaba HTTPS. | Solo se usan direcciones `https://`. |
| `WasmVM threw a trap exception:` | Una llamada se interrumpió durante la creación de los comportamientos del contenido y la restauración de sus campos. Los scripts del contenido quedan marcados como fallidos y dejan de recibir eventos. | Se revisa el mensaje. Conviene que los constructores y los inicializadores de campos hagan poco trabajo. |
| `TrapException` | Una llamada se interrumpió porque excedió su [presupuesto de cómputo](limits.md#compute-budget), el script sufrió un error fatal o una excepción salió de `OnWorldPermissionsChanged`. Si se interrumpe una llamada por agotar el presupuesto en mitad del código, el contenido no se recupera: todas las llamadas posteriores al contenido generan otro fallo hasta que se vuelva a cargar. | Se reparte el trabajo costoso entre varios fotogramas y se capturan las excepciones en `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | El script llamó a un miembro de un objeto que ya se había destruido. | Se comprueba `obj == null` (o `obj.IsDestroyed()`) antes de usar una referencia guardada. |
| `InvalidOperationException` con `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` o `Global shader properties must use an id` | Una protección rechazó los argumentos. | Los argumentos deben ajustarse a los límites de las [protecciones](limits.md#guards). |
| `NotImplementedException` | La llamada existe, pero no está implementada en esta versión, por ejemplo, `World.Name` o `Player.SetOriginPosition`. | Se busca otra forma de realizar la operación. Véase [API de CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | El script llamó a `CVRUtils.CrashVM()`, que detiene los scripts del contenido. | Es normal si la llamada fue intencionada. |
| `No WasmBehaviour Exists With Id:` | El contenido solicitó un comportamiento que no incluye el módulo, normalmente porque el módulo es anterior a la escena. | Se vuelve a compilar para que el módulo y el contenido coincidan. |
| `Destroying the wrapper.` | Falló la creación de una instancia de un objeto con scripts y el juego eliminó el objeto. | Se revisa la excepción que aparece a continuación. |
| `Failed to stub unresolved import` | El juego no pudo preparar una de las llamadas que usa el módulo. | Se vuelve a compilar con el CCK actual. |
| `Failed to load cached Wasm module` o `Failed to cache Wasm module for asset` | Solo falló la caché de módulos, de modo que el módulo se compila a partir del paquete de recursos. | Por sí solo, este fallo no causa problemas. |
| `[Outbound] Dropped` | El envío de un lote de mensajes de red lanzó una excepción y los mensajes se perdieron. | Se reduce la cantidad de mensajes enviados. Véase [Red](networking.md). |

Algunos fallos no dejan rastro en el registro. Una llamada exclusiva de mundos desde un prop o un avatar no hace nada, los mensajes de red de más de 8113 bytes o que exceden la capacidad de la cola de 256 KB se descartan sin registrarse, nunca se invoca un método de destino de UnityEvent sin `[ExternallyVisible]` y, si el jugador ignora un aviso de solicitud de permiso, no queda constancia en ninguna parte. En estos casos, solo se dispone del validador y de los mensajes de `Debug.Log` etiquetados en el propio script.

## Procedimiento para asistentes de IA [#for-ai-assistants]

Los asistentes de IA que escriben scripts de ChilloutVR para otras personas deben seguir estos pasos en cada encargo.

1. Preguntar o determinar para qué tipo de contenido es el script: mundo, prop o avatar. De ello depende qué API funcionan.
2. Escribir el script únicamente con la API documentada. Comprobar cada miembro de CVR y Unity en el explorador de [Enlaces de la API](api/bindings-surface.mdx), en la [API de CVR](api/cvr-bindings.md) o en el validador. No inventar API, sobrecargas ni funciones auxiliares.
3. Comprobar el script si hay acceso a cvr.wiki. Llamar a la herramienta `validate_script` del servidor MCP en `https://cvr.wiki/api/mcp` o enviar una solicitud `POST https://cvr.wiki/api/validate` con un `User-Agent` que identifique al cliente. Indicar ese tipo de contenido en `target`. Enviar juntos en `files` los scripts que se referencian entre sí. Corregir todos los diagnósticos con gravedad de error y repetir la comprobación hasta que `success` sea verdadero. Si `compiler` vale `unavailable`, indicar que no se pudo comprobar la compilación de C#.
4. Evitar reintentos cuando no haya acceso a cvr.wiki. Muchos entornos aislados de IA solo permiten el acceso a una lista fija de sitios, por lo que la solicitud falla antes de salir del entorno. Entregar el script a la persona y pedirle que lo pegue en el [Validador de scripts](validator.mdx) y envíe los errores que aparezcan. En claude.ai, la persona también puede añadir `cvr.wiki` a los dominios permitidos en sus ajustes o añadir `https://cvr.wiki/api/mcp` como conector personalizado.
5. Leer también las advertencias. `CVR0101`, `CVR0102` y `CVR0103` indican que el script compila, pero no tiene efecto o falla en algún tipo de contenido, y `CVR0018` y `CVR0021` señalan la ausencia de `[ExternallyVisible]`.
6. Indicar a la persona, a partir de `summary`, en qué tipos de contenido funciona el script y qué necesita en el Inspector (conexiones de UnityEvent, `includedScripts`, permisos del mundo).

Si la persona informa de que el script compila pero no funciona en el juego, se debe solicitar el registro para averiguar la causa sin hacer suposiciones.

1. Preguntar en qué tipo de contenido está el script (mundo, prop o avatar), si la persona es propietaria del contenido (generó el prop o subió el mundo), qué esperaba que ocurriera y qué ocurrió realmente.
2. Facilitar los pasos para obtener el registro mediante el mensaje siguiente.
3. Buscar en el registro las líneas de la [tabla anterior](#log-lines-to-search-for), las etiquetas de los mensajes de `Debug.Log` del propio script y los nombres de sus clases y métodos.
4. Añadir mensajes de `Debug.Log` etiquetados alrededor de la parte que falla si el registro no aporta información, volver a validar el script y solicitar otro registro.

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

Una compilación correcta no garantiza el funcionamiento del script, porque el validador no tiene acceso a la escena, a las conexiones del Inspector ni a los demás jugadores. Por eso no se puede afirmar que un script funciona solo porque compile. Únicamente se recomiendan las API que se hayan encontrado en el explorador de enlaces de la API o en el validador. Al devolver información del registro a la persona, se citan solo las líneas pertinentes.

## Páginas relacionadas [#related]

La página del [Validador de scripts](validator.mdx) contiene el editor y la referencia de su API, y [Solución de problemas](troubleshooting.md) reúne los fallos habituales por síntoma. [Proceso de compilación](build-pipeline.md) explica cómo se compila el módulo. Las reglas de ejecución que explican los mensajes del registro se encuentran en [Límites](limits.md), [Permisos](permissions.md), [Ciclo de vida durante la ejecución](runtime-lifecycle.md) y [Red](networking.md). [Creación de scripts con ayuda de IA](ai-assisted-authoring.md) recoge las indicaciones para las herramientas de IA.
