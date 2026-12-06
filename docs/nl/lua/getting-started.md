---
title: "Projectconfiguratie voor Lua"
description: "Configuratie van een CCK-project voor het bewerken van Lua-scripts voor ChilloutVR met VSCode en de LuaLS-extensie."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR gebruikt gewone tekstbestanden voor Lua-scripts. De CCK ondersteunt het bewerken van die bestanden in VSCode met de extensie `sumneko.lua` (LuaLS). Installeer VSCode en de extensie en kies vervolgens één keer per project in Unity *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Installatie van de hulpmiddelen [#install-the-tools]

1. Begin met een werkend CCK-project in Unity.
2. Installeer [Visual Studio Code](https://code.visualstudio.com/) met de extensie [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Projectinstellingen [#configure-the-project]

Deze configuratie is eenmalig per project.

1. Sluit alle VSCode-vensters, omdat VSCode het instellingenbestand kan overschrijven zolang het bestand daar openstaat.
2. Kies in de Unity-editor *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Het menu-item voegt de CCK-map `LuaStubs/Common` toe aan `Lua.workspace.library` in het bestand `.vscode/settings.json` van het project. Het werkt als een schakelaar, waarbij het vinkje aangeeft dat het project is ingesteld. Kies hetzelfde menu-item opnieuw om de vermelding weer te verwijderen. Na het instellen biedt de CCK aan de pagina van de extensie en de Lua-documentatie te openen.

:::note
In CCK 4.0.2 Preview.3 bevat de meegeleverde map `LuaStubs/Common` alleen het bestand `config.json` en een lege map `library`, waardoor LuaLS in die map weinig of geen API-definities aantreft. Raadpleeg voor de beschikbare API de [API-naslag](/lua/api/) en het [Bindingsoverzicht](/lua/api/bindings/).
:::

## Projectmap in VSCode [#open-the-project-not-the-file]

Open in VSCode de projectmap, één niveau boven `Assets`. Bij het openen van losse `*.lua`-bestanden leest LuaLS de werkruimte-instellingen uit die map niet in, waardoor automatische aanvulling en codecontrole niet beschikbaar zijn.

## Nieuw Lua-script [#create-a-script]

Klik in het venster Project met de rechtermuisknop op een map en kies *Create* > *CVR Lua Script*. Het nieuwe bestand gebruikt het CCK-sjabloon, waarin de functies `Start()` en `Update()` nog leeg zijn. Ga vervolgens verder met [Eerste Lua-script](/lua/hello-world/).
