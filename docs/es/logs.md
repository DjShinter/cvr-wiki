---
title: "Registros del juego"
description: "Dónde guarda ChilloutVR su registro, cómo abrirlo desde el juego, qué puedes encontrar en él y dónde consultar el registro del editor de Unity al compilar con el CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Si un avatar aparece bloqueado, un mundo no carga o un script se comporta de forma inesperada, la explicación suele estar en el registro del juego. ChilloutVR escribe todo en el registro estándar de Unity para el juego, `Player.log`. Es lo primero que te pedirá quien te ayude a averiguar qué pasó.

## Dónde está el registro

El juego guarda `Player.log` en la ruta de datos persistentes de Unity. En ChilloutVR corresponde a la carpeta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dentro de la biblioteca de Steam donde tienes instalado el juego |

En Windows puedes pegar `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` en la barra de direcciones del Explorador de archivos o en el cuadro Ejecutar (Win+R).

Cada vez que inicias el juego se crea un nuevo `Player.log` y el anterior pasa a llamarse `Player-prev.log`. Guarda una copia del registro antes de reiniciar. Si ya reiniciaste una vez, encontrarás la sesión que buscas en `Player-prev.log`. Al reiniciar por segunda vez, se pierde.

## Cómo abrir el registro desde el juego

Abre el menú principal, ve a Settings, elige la categoría Support y pulsa «Open Logs Folder». En Windows se abre el Explorador de archivos con `Player.log` seleccionado. Si el archivo aún no existe, se abre la carpeta. Con Proton, el botón abre el explorador de Wine en lugar del gestor de archivos de tu escritorio. Es más rápido abrir la carpeta de la tabla anterior.

## Qué contiene el registro

Las primeras líneas indican la versión del juego, la rama y el ID de compilación de Steam, y las rutas de datos que usó al iniciarse. Incluye esos datos cuando informes de un problema, porque el comportamiento suele variar entre la rama pública y las ramas de acceso voluntario, como public-nightly.

Las líneas que escribe el sistema de registro del juego incluyen la fecha y la hora, además del método que las escribió. Por ejemplo, `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Las líneas que vienen directamente de Unity no llevan fecha ni hora y a menudo van seguidas de unas líneas con la traza de pila. Empieza por los errores y las excepciones. Busca `Exception` o `Error` para encontrarlos enseguida.

Puedes buscar estos prefijos para localizar mensajes concretos.

| Busca | Qué indica |
| --- | --- |
| `[AssetFilter]` | Comprobaciones del contenido al cargarlo. Indica cuándo empieza el filtrado de un avatar, un objeto o un mundo (`AF0000`), cuánto tarda (`AF0002`), qué componentes no se pudieron eliminar (`AF0004`) y cuándo el juego intenta recuperar los shaders de contenido antiguo (`AF0010`). |
| `[Lua]` | Salida y errores de los scripts de Lua, seguidos por la ruta del objeto al que está asociado el script y el nombre del script. |
| `threw` | Una función del entorno anfitrión de WASM lanzó una excepción dentro de un script. En [Errores de compilación y depuración](/wasm/errors-and-debugging/) se explican estas líneas. |

Los mensajes de `Debug.Log`, `Debug.LogWarning` y `Debug.LogError` en scripts de WASM y los de `print` en scripts de Lua acaban en el mismo archivo. Los de WASM no llevan una etiqueta propia, así que comienza tus mensajes con algo que puedas buscar, como `[Door]`.

## Cómo compartir un registro

El registro es texto plano. Puedes abrirlo en cualquier editor y adjuntarlo tal cual a un informe de error o a una consulta de soporte. Puede incluir tu nombre de usuario, los ID de los mundos y del contenido que cargaste y las rutas de tu carpeta de usuario de Windows. Échale un vistazo antes de publicarlo.

## El registro del editor de Unity (compilaciones con el CCK) [#the-unity-editor-log-cck-builds]

Los problemas que surgen al compilar o subir contenido con el CCK aparecen en la ventana Console de Unity en vez de en `Player.log`. Unity también los escribe en el registro del editor.

| Sistema | Registro del editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Al igual que con el registro del juego, Unity guarda el de la sesión anterior en la misma carpeta, con el nombre `Editor-prev.log`. Si el editor se cierra por un fallo, el registro también guarda los detalles que Console no llega a mostrar.

## Páginas relacionadas

En [ChilloutVR en Linux](/linux/) encontrarás soluciones a los problemas más comunes con Proton. Si falla un script, [Errores de compilación y depuración](/wasm/errors-and-debugging/) explica los errores de WASM desde la compilación hasta la ejecución en el juego. La [sección de Lua](/lua/) trata sobre los scripts de Lua.
