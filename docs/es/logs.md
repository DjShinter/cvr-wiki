---
title: "Registros del juego"
description: "Dónde escribe ChilloutVR el registro, cómo abrirlo desde el juego, qué información contiene y dónde consultar el registro del editor de Unity al compilar con el CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "cd1138ff0de6"
---

Cuando un avatar aparece bloqueado, un mundo no termina de cargar o un script falla, el registro del juego suele dar la explicación. ChilloutVR recoge todos los mensajes en `Player.log`, el registro estándar de Unity para el juego. Es el primer archivo que suele solicitarse al prestar asistencia.

## Ubicación del registro [#where-the-log-is]

El juego escribe `Player.log` en la ruta de datos persistentes de Unity. En ChilloutVR corresponde a la carpeta `ChilloutVR\ChilloutVR` situada dentro de `AppData\LocalLow`.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dentro de la biblioteca de Steam en la que está instalado el juego |

En Windows basta con pegar `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` en la barra de direcciones del Explorador de archivos o en el cuadro Ejecutar (Win+R).

En cada inicio se crea un nuevo `Player.log` y el anterior pasa a llamarse `Player-prev.log`. Es importante guardar el registro antes de reiniciar el juego. Si ya se ha reiniciado una vez, el registro de la sesión que interesa está en `Player-prev.log`. Un segundo reinicio lo elimina.

## Acceso al registro desde el juego [#opening-it-from-the-game]

Desde el menú principal, se entra en Settings, se selecciona la categoría Support y se pulsa «Open Logs Folder». En Windows se abre el Explorador de archivos con `Player.log` seleccionado (o solo la carpeta si todavía no existe el archivo). Con Proton, el botón abre el explorador de Wine en lugar del gestor de archivos del escritorio, así que resulta más rápido acceder a la carpeta indicada en la tabla anterior.

## Contenido del registro [#what-is-in-it]

Al comienzo del archivo figuran la versión del juego, la rama y el ID de compilación de Steam en uso, y las rutas de datos con las que se inició el juego. Es importante incluir esta información al notificar un problema, pues el comportamiento suele variar entre la rama pública y las ramas de acceso voluntario, como public-nightly.

Los mensajes del sistema de registro del juego incluyen una marca de tiempo y el método que los escribió, por ejemplo `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Los que proceden directamente de Unity no llevan marca de tiempo y suelen ir acompañados de varias líneas de la traza de pila. Lo primero que conviene revisar son los errores y las excepciones, que se localizan rápidamente al buscar `Exception` o `Error` en el archivo.

Hay varios prefijos que facilitan la búsqueda de información concreta:

| Término de búsqueda | Significado |
| --- | --- |
| `[AssetFilter]` | Comprobación del contenido durante la carga. Indica cuándo comienza el filtrado de un avatar, prop o mundo (`AF0000`), cuánto tardó (`AF0002`) y qué componentes no se pudieron eliminar (`AF0004`). |
| `[Lua]` | Salida y errores de los scripts de Lua, seguidos de la ruta del objeto que contiene el script y del nombre del script. |
| `threw` | Una función del anfitrión de WASM lanzó una excepción en un script. La página [Errores de compilación y depuración](/wasm/errors-and-debugging/) explica estos mensajes. |

El archivo recibe tanto los mensajes de `Debug.Log`, `Debug.LogWarning` y `Debug.LogError` de los scripts de WASM como los de `print` de los scripts de Lua. Como los de WASM no llevan una etiqueta propia, conviene comenzar cada mensaje con un prefijo fácil de buscar, como `[Door]`.

## Envío del registro [#sharing-a-log]

El registro es un archivo de texto plano que se puede abrir con cualquier editor y adjuntar directamente a un informe de error o a una consulta de soporte. Puede incluir el nombre de usuario, los ID de mundos y contenidos que se han cargado y las rutas de la carpeta de usuario de Windows. Conviene echarle un vistazo antes de publicarlo.

## Registro del editor de Unity (compilaciones con el CCK) [#the-unity-editor-log-cck-builds]

Los problemas que surgen al compilar o subir contenido con el CCK no aparecen en `Player.log`. Unity los muestra en la ventana Console y también los escribe en el registro del editor:

| Sistema | Registro del editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Al igual que en el registro del juego, Unity guarda el registro de la sesión anterior en la misma carpeta con el nombre `Editor-prev.log`. El registro del editor contiene además los detalles de los cierres inesperados del editor que la ventana Console no llega a mostrar.

## Páginas relacionadas [#related]

Para Linux, la página [ChilloutVR en Linux](/linux/) ofrece soluciones a los problemas habituales de Proton. La página [Errores de compilación y depuración](/wasm/errors-and-debugging/) explica los errores de WASM desde la compilación hasta la ejecución en el juego, y la [sección de Lua](/lua/) trata la programación con scripts de Lua.
