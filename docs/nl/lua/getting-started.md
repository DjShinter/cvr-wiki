---
title: "Projectconfiguratie voor Lua"
description: "Een CCK-project configureren voor het bewerken van ChilloutVR-scripts met VSCode en de LuaLS-extensie en een eerste Lua-scriptasset aanmaken."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Lua-scripts voor ChilloutVR zijn gewone tekstbestanden die buiten Unity worden bewerkt. De CCK ondersteunt VSCode met de extensie `sumneko.lua` (LuaLS) als editor. Installeer beide en kies vervolgens eenmaal per project in Unity *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Installatie van de hulpmiddelen [#install-the-tools]

Voor het schrijven van scripts is een werkend CCK-project in Unity nodig, naast [Visual Studio Code](https://code.visualstudio.com/) met de extensie [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

Voor het testen van scripts in het spel is ook de Steam-branch public-scripting of public-nightly nodig, aangezien de standaardbranch geen scripts uitvoert.

## Projectinstellingen [#configure-the-project]

De configuratie hoeft slechts eenmaal per project te worden uitgevoerd.

1. Sluit alle VSCode-vensters. VSCode kan het instellingenbestand overschrijven zolang het bestand daar openstaat.
2. Kies in de Unity-editor *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Het menu-item voegt de CCK-map `LuaStubs/Common` toe aan `Lua.workspace.library` in het projectbestand `.vscode/settings.json`. Het menu-item werkt als schakelaar. Bij een geconfigureerd project staat er een vinkje bij het menu-item. Door het opnieuw te kiezen verdwijnt de vermelding uit het instellingenbestand. Na de configuratie biedt de CCK aan de pagina van de extensie en de Lua-documentatie te openen.

:::note
In CCK 4.0.3 Preview.2 bevat de meegeleverde map `LuaStubs/Common` alleen het bestand `config.json` en een lege map `library`. LuaLS krijgt de map dus wel door, maar vindt geen API-definities. De automatische aanvulling kent daardoor de API van het spel niet. Raadpleeg voor de daadwerkelijke API de [API-naslag](/lua/api/) en het [Bindingsoverzicht](/lua/api/bindings/).
:::

## Projectmap in VSCode [#open-the-project-not-the-file]

Open in VSCode de projectmap (één niveau boven `Assets`) in plaats van afzonderlijke `*.lua`-bestanden. LuaLS leest de werkruimte-instellingen uit die map. Zonder die instellingen werken automatische aanvulling en codecontrole niet.

## Nieuw Lua-script [#create-a-script]

Klik in het venster Project met de rechtermuisknop op een map en kies *Create* > *CVR Lua Script*. Het nieuwe bestand heet `NewLuaScript.lua` tot het een andere naam krijgt en gebruikt het CCK-sjabloon met lege functies `Start()` en `Update()`. Sleep het naar het veld Script Asset van een `CVR Lua ClientBehaviour`. Dit veld accepteert alleen `.lua`-bestanden.

Unity slaat bij het importeren de scripttekst op in de asset. Die opgeslagen tekst wordt meegeleverd bij de upload. Schakel na het bewerken van het script in VSCode terug naar Unity, zodat Unity de wijziging verwerkt voordat de build begint. De Inspector van de component toont de tekst die op dat moment is opgeslagen, wat een snelle controle mogelijk maakt.

Ga daarna verder met [Eerste Lua-script](/lua/hello-world/).
