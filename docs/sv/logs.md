---
title: "Spelloggar"
description: "Var ChilloutVR skriver sin logg, hur du öppnar den från spelet, vad den innehåller och var Unity skriver redigerarens logg för byggen med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Om en avatar visas som blockerad, en värld inte laddas eller ett skript krånglar finns svaret ofta i spelloggen. ChilloutVR skriver allt till Unitys vanliga spellogg, `Player.log`. Den brukar vara det första du blir ombedd att skicka när du ber om hjälp.

## Var loggen finns

Spelet skriver `Player.log` till Unitys mapp för beständiga data. För ChilloutVR är det mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mapp |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket där spelet är installerat |

I Windows kan du klistra in `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkt i adressfältet i Utforskaren eller i dialogrutan Kör (Win+R).

Varje gång spelet startar skapar det en ny `Player.log` och byter namn på den förra till `Player-prev.log`. Spara loggen innan du startar om spelet. Om du redan har startat om en gång finns sessionen du söker i `Player-prev.log`. Efter en andra omstart är den borta.

## Öppna loggen från spelet

Öppna huvudmenyn, gå till Settings, välj kategorin Support och tryck på ”Open Logs Folder”. I Windows öppnas Utforskaren med `Player.log` markerad. Om filen ännu inte finns öppnas bara mappen. Under Proton öppnar knappen Wines egen Utforskare i stället för skrivbordets filhanterare. Då går det fortare att öppna mappen från tabellen ovan.

## Vad loggen innehåller

De första raderna visar spelversionen, Steam-grenen och bygg-ID:t för det bygge som körs, samt vilka sökvägar till data spelet startade med. Ta med uppgifterna när du rapporterar ett problem. Spelet beter sig ofta olika på den publika grenen och grenar du själv väljer att gå med i, som public-nightly.

Rader från spelets egen loggning visar när de skrevs och vilken metod som skrev dem, till exempel `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Rader som kommer direkt från Unity saknar tidsstämpel och följs ofta av några rader med ett stackspår. Börja med att leta efter fel och undantag. Du hittar dem snabbt genom att söka efter `Exception` eller `Error`.

Sök efter följande prefix när du letar efter något särskilt.

| Sök efter | Vad det visar |
| --- | --- |
| `[AssetFilter]` | Kontroll av innehåll som läses in. Här ser du när filtreringen av en avatar, prop eller värld börjar (`AF0000`), hur lång tid den tog (`AF0002`), vilka komponenter spelet inte kunde ta bort (`AF0004`) och när spelet försöker återställa shaders i äldre innehåll (`AF0010`). |
| `[Lua]` | Utskrifter och fel från Lua-skript, följt av sökvägen till objektet som skriptet sitter på och skriptets namn. |
| `threw` | En WASM-värdfunktion kastade ett undantag i ett skript. [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) förklarar de här raderna. |

`Debug.Log`, `Debug.LogWarning` och `Debug.LogError` från WASM-skript och `print` från Lua-skript skriver alla till samma fil. Meddelanden från WASM har ingen egen tagg. Börja därför med något du kan söka efter, som `[Door]`.

## Dela en logg

Loggen är en vanlig textfil. Du kan öppna den i vilken textredigerare som helst och bifoga den direkt till en felrapport eller en supporttråd. Läs igenom den innan du publicerar den. Den kan innehålla ditt användarnamn, ID:n för världar och annat innehåll som du har läst in samt sökvägar till din användarmapp i Windows.

## Unity-redigerarens logg (byggen med CCK) [#the-unity-editor-log-cck-builds]

Problem som uppstår när du bygger eller laddar upp med CCK visas i Unitys Console. Unity skriver dem också till redigerarens logg. De hamnar aldrig i `Player.log`.

| System | Redigerarens logg |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Unity sparar förra sessionens logg bredvid den nya som `Editor-prev.log`, precis som med spelloggen. I redigerarens logg finns också uppgifter om krascher i redigeraren som Console aldrig hinner visa.

## Relaterat

I [ChilloutVR på Linux](/linux/) hittar du lösningar på vanliga problem med Proton. [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) går igenom WASM-fel från bygge till körning i spelet. I [Lua-avsnittet](/lua/) kan du läsa om skriptning i Lua.
