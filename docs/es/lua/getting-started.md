---
title: "Primeros pasos con Lua"
description: "Configura un proyecto del CCK para editar scripts de Lua de ChilloutVR con VSCode y la extensión LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Los scripts de Lua para ChilloutVR son archivos de texto plano. El CCK admite VSCode con la extensión `sumneko.lua` (LuaLS). Instala ambos y, en cada proyecto de Unity, selecciona una vez *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Instala las herramientas

1. Ten listo un proyecto del CCK que funcione en Unity.
2. Instala [Visual Studio Code](https://code.visualstudio.com/) y la extensión [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Configura el proyecto

Solo tienes que hacerlo una vez por proyecto.

1. Cierra todas las ventanas de VSCode. Si el editor tiene abierto el archivo de ajustes, podría sobrescribirlo.
2. En el editor de Unity, selecciona *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

La opción del menú añade la carpeta `LuaStubs/Common` del CCK a `Lua.workspace.library` en el archivo `.vscode/settings.json` del proyecto. Si vuelves a seleccionar la opción, se elimina la entrada. El menú muestra una marca de verificación mientras el proyecto esté configurado. Al terminar, el CCK te ofrece abrir la página de la extensión y la documentación de Lua.

:::note
En CCK 4.0.2 Preview.3, la carpeta `LuaStubs/Common` solo trae su archivo `config.json` y una carpeta `library` vacía. LuaLS encuentra la carpeta, pero dispone de pocas definiciones de la API o de ninguna. Para saber qué ofrece la API, consulta la [Referencia de la API de Lua](/lua/api/) y el [Catálogo de enlaces de la API](/lua/api/bindings/).
:::

## Abre la carpeta del proyecto

Abre en VSCode la carpeta del proyecto (la que contiene `Assets`) antes de abrir los archivos `*.lua`. LuaLS lee los ajustes del espacio de trabajo en esa carpeta. Los necesita para ofrecer autocompletado y detectar problemas en el código.

## Crea un script

Haz clic derecho en una carpeta de la ventana Project y selecciona *Create* > *CVR Lua Script*. El archivo se crea a partir de la plantilla del CCK, con las funciones `Start()` y `Update()` vacías. A partir de ahí, sigue con [Tu primer script](/lua/hello-world/).
