---
title: "Projektopsætning til Lua"
description: "Opsæt et CCK-projekt til redigering af Lua-scripts til ChilloutVR med VSCode og LuaLS, og opret dit første scriptasset."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Lua-scripts til ChilloutVR er almindelige tekstfiler, der redigeres uden for Unity. CCK understøtter VSCode med udvidelsen `sumneko.lua` (LuaLS). Installér begge, og vælg derefter *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity én gang pr. projekt.

## Installation af værktøjerne [#install-the-tools]

Du skal have et fungerende CCK-projekt i Unity samt [Visual Studio Code](https://code.visualstudio.com/) med udvidelsen [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

For at teste scripts i spillet skal du desuden bruge Steam-grenen public-scripting eller public-nightly, da standardgrenen ikke kører scripts.

## Projektopsætning [#configure-the-project]

Opsætningen skal kun udføres én gang pr. projekt.

1. Luk alle vinduer i VSCode, da programmet ellers kan overskrive indstillingsfilen, mens filen er åben.
2. Vælg *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity-editoren.

Menupunktet føjer CCK's mappe `LuaStubs/Common` til `Lua.workspace.library` i projektets `.vscode/settings.json`. Hvis du vælger menupunktet igen, fjernes posten. Der vises et flueben ved menupunktet, mens projektet er konfigureret. Efter opsætningen tilbyder CCK at åbne udvidelsens side og Lua-dokumentationen.

:::note
I CCK 4.0.3 Preview.2 indeholder mappen `LuaStubs/Common` kun filen `config.json` og en tom mappe med navnet `library`. LuaLS får dermed adgang til mappen, men ingen API-definitioner, og autofuldførelsen har ingen oplysninger om spillets API. Se [API-referencen](/lua/api/) og [bindingskataloget](/lua/api/bindings/) for det faktiske API.
:::

## Projektmappen i VSCode [#open-the-project-not-the-file]

Åbn projektmappen (den mappe, der indeholder `Assets`) i VSCode. LuaLS læser arbejdsområdets indstillinger fra mappen, og uden dem virker autofuldførelse og automatisk kodekontrol ikke, hvis du kun åbner enkelte `*.lua`-filer.

## Oprettelse af et script [#create-a-script]

Højreklik på en mappe i Project-vinduet, og vælg *Create* > *CVR Lua Script*. Den nye fil hedder `NewLuaScript.lua`, indtil du omdøber den, og er oprettet ud fra CCK's skabelon med de to tomme funktioner `Start()` og `Update()`. Træk filen ind i feltet Script Asset på komponenten `CVR Lua ClientBehaviour`. Feltet accepterer kun `.lua`-filer.

Når Unity importerer filen, gemmer editoren scriptets tekst i assetet. Det er denne gemte tekst, der kommer med i din upload. Skift tilbage til Unity, når du har redigeret scriptet i VSCode, så editoren registrerer ændringen, inden du bygger. I komponentens Inspector kan du hurtigt kontrollere, hvilken tekst den aktuelt indeholder.

Fortsæt med [Det første Lua-script](/lua/hello-world/).
