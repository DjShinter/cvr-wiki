---
title: "Grunnoppsett for Lua"
description: "Oppsett av et CCK-prosjekt for redigering av Lua-skript til ChilloutVR i VSCode med LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-skript for ChilloutVR er vanlige tekstfiler, og CCK støtter redigering i VSCode med utvidelsen `sumneko.lua` (LuaLS). Installer VSCode og utvidelsen, og velg deretter *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity én gang per prosjekt.

## Installasjon av verktøy [#install-the-tools]

1. Klargjør et fungerende CCK-prosjekt i Unity.
2. Installer [Visual Studio Code](https://code.visualstudio.com/) og utvidelsen [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Prosjektoppsett [#configure-the-project]

Oppsettet gjøres én gang per prosjekt.

1. Lukk alle VSCode-vinduer, slik at VSCode ikke kan overskrive innstillingsfilen mens den er åpen.
2. Velg *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity-editoren.

Menyvalget legger CCK-mappen `LuaStubs/Common` til i `Lua.workspace.library` i prosjektets `.vscode/settings.json`. Så lenge oppføringen finnes, viser menyen en hake ved valget. Velger du det på nytt, fjerner CCK oppføringen. Etter oppsettet tilbyr CCK å åpne både siden for utvidelsen og Lua-dokumentasjonen.

:::note
I CCK 4.0.2 Preview.3 leveres `LuaStubs/Common` med bare `config.json` og en tom `library`-mappe. LuaLS får dermed tilgang til mappen, men finner få eller ingen API-definisjoner der. Bruk [API-referansen](/lua/api/) og [bindingsoversikten](/lua/api/bindings/) for å slå opp hva API-et faktisk tilbyr.
:::

## Prosjektmappen i VSCode [#open-the-project-not-the-file]

Åpne prosjektmappen, altså mappen som inneholder `Assets`, i VSCode fremfor å åpne enkeltstående `*.lua`-filer. LuaLS leser innstillingene for arbeidsområdet fra prosjektmappen, og uten disse innstillingene virker verken autofullføring eller kodekontroll.

## Oppretting av skript [#create-a-script]

Høyreklikk på en mappe i Project-vinduet og velg *Create* > *CVR Lua Script*. Unity oppretter filen fra CCK-malen, som inneholder de tomme funksjonene `Start()` og `Update()`. Fortsett deretter med [Første Lua-skript](/lua/hello-world/).
