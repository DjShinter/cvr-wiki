---
title: "Projektopsætning til Lua"
description: "Opsætning af et CCK-projekt, så Lua-scripts til ChilloutVR kan redigeres i VSCode med LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-scripts til ChilloutVR er almindelige tekstfiler, og CCK understøtter redigering i VSCode med udvidelsen `sumneko.lua` (LuaLS). Installér VSCode og udvidelsen, og vælg derefter *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity én gang for hvert projekt.

## Installation af værktøjerne [#install-the-tools]

1. Kontrollér, at CCK-projektet fungerer i Unity.
2. Installér [Visual Studio Code](https://code.visualstudio.com/) og udvidelsen [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Projektopsætning [#configure-the-project]

Denne opsætning er kun nødvendig én gang for det enkelte projekt.

1. Luk alle vinduer i VSCode, da programmet ellers kan overskrive indstillingsfilen, mens det har filen åben.
2. Vælg *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity-editoren.

CCK føjer sin mappe `LuaStubs/Common` til `Lua.workspace.library` i projektets `.vscode/settings.json` og viser et flueben ud for menupunktet. Hvis du vælger menupunktet igen, fjerner CCK posten, så fluebenet kun vises, mens opsætningen er aktiv. Efter opsætningen tilbyder CCK at åbne udvidelsens side og Lua-dokumentationen.

:::note
I CCK 4.0.2 Preview.3 indeholder `LuaStubs/Common` kun filen `config.json` og en tom mappe med navnet `library`. LuaLS har derfor adgang til mappen, men finder få eller ingen API-definitioner i den. [API-referencen](/lua/api/) og [bindingskataloget](/lua/api/bindings/) viser, hvad API'et stiller til rådighed.
:::

## Projektmappen i VSCode [#open-the-project-not-the-file]

Åbn projektmappen, altså den mappe, der indeholder `Assets`, i VSCode. LuaLS læser arbejdsområdets indstillinger fra projektmappen, så autofuldførelse og automatisk kodekontrol ikke virker, hvis du kun åbner enkelte `*.lua`-filer.

## Oprettelse af et script [#create-a-script]

Højreklik på en mappe i Project-vinduet, og vælg *Create* > *CVR Lua Script*. CCK bruger sin skabelon til at oprette filen med de to tomme funktioner `Start()` og `Update()`. Fortsæt derefter med [Det første Lua-script](/lua/hello-world/).
