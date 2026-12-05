---
title: "Kom i gang med Lua"
description: "Sett opp et CCK-prosjekt slik at du kan redigere Lua-skript for ChilloutVR i VSCode med LuaLS-utvidelsen."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-skript for ChilloutVR er vanlige tekstfiler. CCK støtter VSCode med utvidelsen `sumneko.lua` (LuaLS). Installer begge, og velg deretter *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity én gang per prosjekt.

## Installer verktøyene

1. Sørg for at du har et fungerende CCK-prosjekt i Unity.
2. Installer [Visual Studio Code](https://code.visualstudio.com/) med utvidelsen [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Konfigurer prosjektet

Du trenger bare å gjøre dette én gang per prosjekt.

1. Lukk alle VSCode-vinduer. Ellers kan VSCode overskrive innstillingsfila mens den er åpen.
2. Velg *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity Editor.

Menyvalget legger CCK-mappa `LuaStubs/Common` til i `Lua.workspace.library` i prosjektets `.vscode/settings.json`. Velger du det på nytt, fjernes oppføringen. Menyvalget har en hake når prosjektet er konfigurert. Etter oppsettet tilbyr CCK å åpne siden for utvidelsen og Lua-dokumentasjonen.

:::note
I CCK 4.0.2 Preview.3 inneholder `LuaStubs/Common` bare `config.json` og en tom `library`-mappe. LuaLS får dermed tilgang til mappa, men finner få eller ingen API-definisjoner der. Du finner det tilgjengelige API-et i [API-referansen](/lua/api/) og [bindingsoversikten](/lua/api/bindings/).
:::

## Åpne hele prosjektet i VSCode

Åpne prosjektmappa (mappa som inneholder `Assets`) i VSCode, slik at du kan åpne `*.lua`-filene derfra. LuaLS leser arbeidsområdeinnstillingene fra prosjektmappa og trenger dem for at autofullføring og kodekontroll skal virke.

## Opprett et skript

Høyreklikk på en mappe i Project-vinduet, og velg *Create* > *CVR Lua Script*. Den nye fila lages fra CCK-malen og har tomme `Start()`- og `Update()`-funksjoner. Fortsett med [Ditt første skript](/lua/hello-world/).
