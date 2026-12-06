---
title: "Primeros pasos con Lua"
description: "Configuración de un proyecto del CCK para editar scripts de Lua de ChilloutVR con VSCode y la extensión LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Los scripts de Lua para ChilloutVR son archivos de texto plano que se pueden editar con VSCode y la extensión `sumneko.lua` (LuaLS), la combinación que admite el CCK. Tras instalar ambos, se configura cada proyecto en Unity mediante *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*, una sola vez por proyecto.

## Requisitos [#install-the-tools]

1. Un proyecto del CCK que funcione en Unity.
2. [Visual Studio Code](https://code.visualstudio.com/) con la extensión [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Configuración del proyecto [#configure-the-project]

El procedimiento se realiza una sola vez por proyecto.

1. Cerrar todas las ventanas de VSCode, ya que el editor podría sobrescribir el archivo de ajustes si lo mantiene abierto.
2. Seleccionar *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* en el editor de Unity.

Esta opción del menú añade la carpeta `LuaStubs/Common` del CCK a `Lua.workspace.library` en el archivo `.vscode/settings.json` del proyecto. Mientras el proyecto está configurado, el menú muestra una marca junto a la opción. Si se vuelve a seleccionar, el CCK elimina la entrada. Al terminar la configuración, el CCK ofrece abrir la página de la extensión y la documentación de Lua.

:::note
En CCK 4.0.2 Preview.3, la carpeta `LuaStubs/Common` contiene únicamente el archivo `config.json` y una carpeta `library` vacía. Por tanto, aunque LuaLS recibe la ruta de la carpeta, dispone de pocas definiciones de la API o de ninguna. La [referencia de la API de Lua](/lua/api/) y el [catálogo de enlaces de la API](/lua/api/bindings/) describen la API disponible en el juego.
:::

## Apertura de la carpeta del proyecto [#open-the-project-not-the-file]

En VSCode se abre la carpeta del proyecto, es decir, la que contiene `Assets`. Abrir archivos `*.lua` sueltos deja a LuaLS sin los ajustes del espacio de trabajo que lee en esa carpeta y que necesita para ofrecer autocompletado y análisis estático del código.

## Creación de un script [#create-a-script]

Para crear un script, se hace clic con el botón derecho en una carpeta de la ventana Project y se selecciona *Create* > *CVR Lua Script*. El CCK crea un archivo a partir de su plantilla, con las funciones `Start()` y `Update()` vacías. El tutorial [Primer script de Lua](/lua/hello-world/) parte de esa plantilla.
