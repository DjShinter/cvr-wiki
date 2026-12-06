---
title: "Registros del juego"
description: "Ubicación y contenido del registro de ChilloutVR, acceso desde el juego y consulta del registro del editor de Unity para las compilaciones con el CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

El registro del juego suele explicar por qué un avatar aparece bloqueado, un mundo no se carga o un script se comporta de forma inesperada. ChilloutVR escribe todos sus mensajes en `Player.log`, el registro estándar de Unity para el juego. Es el primer archivo que se pide al prestar asistencia.

## Ubicación del registro [#where-the-log-is]

El juego guarda `Player.log` en la ruta de datos persistentes de Unity, que en ChilloutVR corresponde a la carpeta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` en la biblioteca de Steam en la que está instalado el juego |

En Windows, la carpeta se puede abrir pegando `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` directamente en la barra de direcciones del Explorador de archivos o en el cuadro «Ejecutar» (Win+R).

Cada vez que se inicia el juego, se crea un nuevo `Player.log` y el anterior pasa a llamarse `Player-prev.log`. Conviene guardar una copia del registro antes de reiniciar. Tras el primer reinicio, el registro de la sesión en cuestión queda en `Player-prev.log`, pero se pierde con el segundo.

## Acceso al registro desde el juego [#opening-it-from-the-game]

Para abrir el registro desde el menú principal, se entra en «Settings», se selecciona la categoría «Support» y se pulsa «Open Logs Folder». En Windows, el botón abre el Explorador de archivos con `Player.log` seleccionado o muestra solo la carpeta si el archivo aún no existe. Con Proton, el botón abre el explorador de Wine, por lo que resulta más rápido abrir la carpeta indicada en la tabla anterior desde el gestor de archivos del escritorio.

## Contenido del registro [#what-is-in-it]

Las primeras líneas indican la versión del juego, la rama y el ID de compilación de Steam en uso, así como las rutas de datos con las que se inició el juego. Conviene incluir esos datos al informar de un problema, ya que el comportamiento suele variar entre la rama pública y las ramas que se activan de forma voluntaria, como public-nightly.

El sistema de registro del juego añade a cada línea una marca de tiempo y el nombre del método que generó el mensaje, como en `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`. Los mensajes que proceden directamente de Unity carecen de marca de tiempo y a menudo van seguidos de varias líneas de la traza de pila. Para localizar enseguida los errores y las excepciones, que son lo primero que conviene revisar, se puede buscar `Exception` o `Error` en el archivo.

Estos prefijos permiten localizar mensajes más específicos.

| Término de búsqueda | Significado |
| --- | --- |
| `[AssetFilter]` | Comprobaciones que se realizan al cargar contenido. Los mensajes indican cuándo comienza el filtrado de un avatar, un prop o un mundo (`AF0000`), cuánto tardó (`AF0002`), qué componentes no se pudieron eliminar (`AF0004`) y cuándo se intenta recuperar, en la medida de lo posible, los shaders de contenido antiguo (`AF0010`). |
| `[Lua]` | Salida y errores de los scripts de Lua. Cada mensaje va seguido de la ruta del objeto y del nombre del script asociado a él. |
| `threw` | Una función del anfitrión de WASM lanzó una excepción dentro de un script. La página [Errores de compilación y depuración](/wasm/errors-and-debugging/) explica cómo interpretar estos mensajes. |

El mismo archivo recoge tanto los mensajes de `Debug.Log`, `Debug.LogWarning` y `Debug.LogError` de los scripts de WASM como la salida de `print` de los scripts de Lua. Los mensajes de WASM carecen de etiqueta propia, por lo que conviene anteponerles un prefijo fácil de buscar, como `[Door]`.

## Envío del registro [#sharing-a-log]

Como es un archivo de texto plano, el registro se puede abrir en cualquier editor y adjuntar tal cual a un informe de error o a una consulta de soporte. Antes de compartirlo en un espacio público, conviene revisarlo, ya que puede contener el nombre de usuario, los ID de los mundos y del contenido que se cargó y las rutas de la carpeta de usuario de Windows.

## Registro del editor de Unity (compilaciones con el CCK) [#the-unity-editor-log-cck-builds]

Cuando surge un problema al compilar o subir contenido con el CCK, Unity lo muestra en la ventana Console y lo anota en el registro del editor. Estos fallos no quedan registrados en `Player.log`.

| Sistema | Registro del editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Como ocurre con el registro del juego, Unity conserva el de la sesión anterior en la misma carpeta con el nombre `Editor-prev.log`. El registro del editor también recoge los detalles de los fallos que hacen que el editor se cierre antes de que la ventana Console pueda mostrarlos.

## Páginas relacionadas [#related]

La página [ChilloutVR en Linux](/linux/) reúne soluciones a los problemas más comunes con Proton. Para problemas con scripts, [Errores de compilación y depuración](/wasm/errors-and-debugging/) explica los fallos de WASM desde la compilación hasta la ejecución en el juego, y la [sección de Lua](/lua/) reúne la documentación sobre los scripts de ese lenguaje.
