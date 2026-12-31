---
title: "Primeros pasos con Lua"
description: "Configuración de un proyecto del CCK para editar scripts de Lua de ChilloutVR con VSCode y la extensión LuaLS, y creación del primer recurso de script."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Los scripts de Lua para ChilloutVR son archivos de texto plano que se editan fuera de Unity. El editor compatible con el CCK es VSCode con la extensión `sumneko.lua` (LuaLS). Tras instalar ambos, se selecciona *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* en Unity una sola vez por proyecto.

## Instalación de las herramientas [#install-the-tools]

Se necesita un proyecto funcional del CCK en Unity y [Visual Studio Code](https://code.visualstudio.com/) con la extensión [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

Para probar los scripts en el juego también es necesario usar una de las ramas public-scripting o public-nightly de Steam, ya que la rama predeterminada no ejecuta scripts.

## Configuración del proyecto [#configure-the-project]

El procedimiento solo es necesario una vez por proyecto.

1. Cerrar todas las ventanas de VSCode, ya que el editor podría sobrescribir el archivo de ajustes mientras lo tenga abierto.
2. Seleccionar *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* en el editor de Unity.

La opción añade la carpeta `LuaStubs/Common` del CCK a `Lua.workspace.library` en el archivo `.vscode/settings.json` del proyecto. Funciona como un interruptor. Al volver a seleccionarla, se elimina la entrada, y el menú muestra una marca de verificación mientras el proyecto está configurado. Al finalizar la configuración, el CCK ofrece abrir la página de la extensión y la documentación de Lua.

:::note
En CCK 4.0.3 Preview.2, la carpeta `LuaStubs/Common` contiene únicamente su archivo `config.json` y una carpeta `library` vacía. Por tanto, LuaLS recibe la carpeta pero no las definiciones de la API, y el autocompletado no reconoce la API del juego. La API disponible se puede consultar en la [referencia de la API de Lua](/lua/api/) y el [catálogo de enlaces de la API](/lua/api/bindings/).
:::

## Apertura de la carpeta del proyecto [#open-the-project-not-the-file]

En VSCode se debe abrir la carpeta del proyecto (la que contiene `Assets`) en lugar de los archivos `*.lua` por separado. LuaLS lee en esa carpeta los ajustes del espacio de trabajo, sin los cuales no funcionan el autocompletado ni el análisis estático del código.

## Creación de un script [#create-a-script]

Se hace clic con el botón derecho en una carpeta de la ventana Project y se selecciona *Create* > *CVR Lua Script*. El nuevo archivo, llamado `NewLuaScript.lua` hasta que se le cambie el nombre, se genera a partir de la plantilla del CCK con las funciones `Start()` y `Update()` vacías. Se arrastra al campo Script Asset de un componente `CVR Lua ClientBehaviour`. Este campo solo acepta archivos `.lua`.

Al importar el archivo, Unity almacena el texto del script en el recurso, y es ese texto guardado el que se sube al juego. Después de editar un script en VSCode, hay que volver a Unity para que detecte el cambio antes de compilar. El panel Inspector del componente muestra el texto del que dispone en ese momento, lo que permite comprobarlo rápidamente.

El siguiente paso se describe en [Primer script de Lua](/lua/hello-world/).
