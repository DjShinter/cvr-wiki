---
title: "Grunnoppsett for Lua"
description: "Klargjør et CCK-prosjekt for redigering av ChilloutVRs Lua-skript i VSCode med LuaLS, og opprett din første skriptressurs."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

ChilloutVRs Lua-skript er vanlige tekstfiler som redigeres utenfor Unity. CCK støtter VSCode som editor med utvidelsen `sumneko.lua` (LuaLS). Installer begge, og velg deretter *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity én gang per prosjekt.

## Installasjon av verktøy [#install-the-tools]

Du trenger et fungerende CCK-prosjekt i Unity og [Visual Studio Code](https://code.visualstudio.com/) med utvidelsen [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

For å teste skript i spillet må du også bruke Steam-grenen public-scripting eller public-nightly, siden standardgrenen ikke kjører skript.

## Prosjektoppsett [#configure-the-project]

Oppsettet gjøres én gang per prosjekt.

1. Lukk alle VSCode-vinduer. Ellers kan VSCode overskrive innstillingsfilen mens den er åpen.
2. Velg *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity-editoren.

Menyvalget legger CCK-mappen `LuaStubs/Common` til i `Lua.workspace.library` i prosjektets `.vscode/settings.json`. Valget fungerer som en av/på-bryter. Velger du det igjen, fjernes oppføringen, og så lenge prosjektet er konfigurert, viser menyen en hake ved valget. Etter oppsettet tilbyr CCK å åpne siden for utvidelsen og Lua-dokumentasjonen.

:::note
I CCK 4.0.3 Preview.2 inneholder `LuaStubs/Common` bare filen `config.json` og en tom `library`-mappe. LuaLS får dermed tilgang til mappen uten å få noen API-definisjoner, og autofullføringen kjenner ikke til spillets API. Bruk [API-referansen](/lua/api/) og [bindingsoversikten](/lua/api/bindings/) for å slå opp det faktiske API-et.
:::

## Prosjektmappen i VSCode [#open-the-project-not-the-file]

Åpne hele prosjektmappen (mappen over `Assets`) i VSCode fremfor enkeltstående `*.lua`-filer. LuaLS leser arbeidsområdets innstillinger fra prosjektmappen. Uten disse innstillingene virker verken autofullføring eller kodekontroll.

## Oppretting av skript [#create-a-script]

Høyreklikk på en mappe i Project-vinduet og velg *Create* > *CVR Lua Script*. Den nye filen heter `NewLuaScript.lua` frem til du endrer navnet, og opprettes fra CCK-malen med tomme `Start()`- og `Update()`-funksjoner. Dra filen til feltet Script Asset på en `CVR Lua ClientBehaviour`-komponent. Feltet godtar bare `.lua`-filer.

Unity lagrer skriptets tekst i ressursen når filen importeres, og det er den lagrede teksten som blir med i opplastingen. Når du har redigert skriptet i VSCode, bytt tilbake til Unity slik at endringene registreres før du bygger innholdet. I Inspector for komponenten kan du raskt sjekke hvilken tekst den har lagret.

Fortsett med [Første Lua-skript](/lua/hello-world/).
