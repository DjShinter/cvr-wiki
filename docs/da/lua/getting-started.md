---
title: "Kom godt i gang med Lua"
description: "Sæt et CCK-projekt op, så du kan redigere Lua-scripts til ChilloutVR i VSCode med LuaLS-udvidelsen."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Lua-scripts til ChilloutVR er almindelige tekstfiler. CCK understøtter VSCode med udvidelsen `sumneko.lua` (LuaLS). Installér begge dele, og vælg derefter *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity én gang pr. projekt.

## Installér værktøjerne

1. Sørg for, at du har et CCK-projekt, der virker i Unity.
2. Installér [Visual Studio Code](https://code.visualstudio.com/) med udvidelsen [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Sæt projektet op

Du behøver kun gøre det én gang pr. projekt.

1. Luk alle VSCode-vinduer, så VSCode ikke overskriver indstillingsfilen, mens den er åben.
2. Vælg *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* i Unity Editor.

Menupunktet føjer CCK-mappen `LuaStubs/Common` til `Lua.workspace.library` i projektets `.vscode/settings.json`. Vælger du menupunktet igen, fjernes posten. Der vises et flueben ud for menupunktet, når projektet er sat op. Efter opsætningen tilbyder CCK at åbne siden for udvidelsen og Lua-dokumentationen.

:::note
I CCK 4.0.2 Preview.3 indeholder `LuaStubs/Common` kun filen `config.json` og en tom `library`-mappe. LuaLS har adgang til mappen, men finder få eller ingen API-definitioner. Brug [API-referencen](/lua/api/) og [bindingskataloget](/lua/api/bindings/) til at se, hvad API'et giver adgang til.
:::

## Åbn projektmappen

Åbn hele projektmappen i VSCode (den, der indeholder `Assets`). LuaLS læser arbejdsområdets indstillinger fra projektmappen og bruger dem til autofuldførelse og automatisk kodekontrol. De funktioner virker kun, når du har åbnet mappen med dine `*.lua`-filer som et projekt.

## Opret et script

Højreklik på en mappe i Project-vinduet, og vælg *Create* > *CVR Lua Script*. CCK opretter filen fra en skabelon med tomme `Start()`- og `Update()`-funktioner. Fortsæt med [Dit første Lua-script](/lua/hello-world/).
