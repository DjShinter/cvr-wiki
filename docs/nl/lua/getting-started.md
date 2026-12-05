---
title: "Aan de slag met Lua"
description: "Stel een CCK-project in om Lua-scripts voor ChilloutVR te bewerken met VSCode en de LuaLS-extensie."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-scripts voor ChilloutVR zijn gewone tekstbestanden. De CCK ondersteunt VSCode met de extensie `sumneko.lua` (LuaLS). Installeer beide en kies daarna in Unity *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*. Doe dit één keer per project.

## Installeer de tools

1. Zorg voor een werkend CCK-project in Unity.
2. Installeer [Visual Studio Code](https://code.visualstudio.com/) met de extensie [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Stel het project in

Dit hoef je maar één keer per project te doen.

1. Sluit alle VSCode-vensters. Als VSCode het instellingenbestand nog open heeft, kan het wijzigingen aan dat bestand overschrijven.
2. Kies in de Unity-editor *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Het menu-item voegt de CCK-map `LuaStubs/Common` toe aan `Lua.workspace.library` in het projectbestand `.vscode/settings.json`. Kies je het menu-item opnieuw, dan verdwijnt die waarde weer. Zolang de instelling actief is, staat er een vinkje bij het menu-item. Na het instellen biedt de CCK aan om de pagina van de extensie en de Lua-documentatie te openen.

:::note
In CCK 4.0.2 Preview.3 bevat de map `LuaStubs/Common` alleen het bestand `config.json` en een lege map `library`. LuaLS vindt de map dus wel, maar krijgt weinig of geen API-definities. Raadpleeg de [API-naslag](/lua/api/) en het [Bindingsoverzicht](/lua/api/bindings/) om te zien welke API's beschikbaar zijn.
:::

## Open de projectmap

Open in VSCode de projectmap (de map boven `Assets`). Losse `*.lua`-bestanden openen is niet genoeg. LuaLS leest de werkruimte-instellingen uit de projectmap en heeft die nodig voor automatische aanvulling en codecontrole.

## Maak een script

Klik met de rechtermuisknop op een map in het venster Project en kies *Create* > *CVR Lua Script*. De CCK maakt een bestand op basis van een sjabloon met lege functies `Start()` en `Update()`. Ga daarna verder met [Je eerste Lua-script](/lua/hello-world/).
