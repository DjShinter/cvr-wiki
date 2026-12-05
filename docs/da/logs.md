---
title: "Spillets log"
description: "Hvor ChilloutVR gemmer sin log, hvordan du åbner den fra spillet, hvad der står i den, og hvor du finder Unitys editorlog til builds med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Hvis en avatar vises som blokeret, en verden ikke vil indlæses, eller et script opfører sig uventet, står forklaringen som regel i spillets log. ChilloutVR skriver det hele til Unitys standardlog for spillet, `Player.log`. Det er typisk den første fil, du bliver bedt om, når du søger hjælp.

## Hvor finder du loggen?

Spillet gemmer `Player.log` på den sti, hvor Unity gemmer data mellem kørsler. For ChilloutVR er det mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i det Steam-bibliotek, hvor spillet er installeret |

På Windows kan du indsætte `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkte i adresselinjen i Stifinder eller i dialogboksen Kør (Win+R).

Hver gang du starter spillet, opretter det en ny `Player.log` og omdøber den forrige til `Player-prev.log`. Tag en kopi af loggen, før du genstarter spillet. Hvis du allerede har genstartet én gang, ligger den relevante session i `Player-prev.log`. Efter endnu en genstart er den væk.

## Åbn loggen fra spillet

Åbn hovedmenuen, gå til Settings, vælg kategorien Support, og tryk på "Open Logs Folder". På Windows åbner Stifinder med `Player.log` markeret. Hvis filen endnu ikke findes, åbnes kun mappen. Under Proton åbner knappen Wines egen Stifinder, så det går hurtigere at åbne mappen fra tabellen ovenfor i din egen filhåndtering.

## Hvad står der i loggen?

På de første linjer står spilversionen, den Steam-gren og det build-id, spillet kører med, og de datastier, det startede med. Tag dem med, når du indberetter et problem. Spillet opfører sig ofte forskelligt på den offentlige gren og på grene, du selv skal vælge, som public-nightly.

Linjerne fra spillets egen logfunktion viser et tidsstempel og den metode, der skrev dem, f.eks. `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Linjer direkte fra Unity har intet tidsstempel og efterfølges ofte af et stakspor på et par linjer. Start med at kigge efter fejl og undtagelser. Søg efter `Exception` eller `Error` for at finde dem hurtigt.

Hvis du leder efter noget bestemt, kan du bruge disse søgeord.

| Søg efter | Det viser loggen |
| --- | --- |
| `[AssetFilter]` | Kontrol af indhold under indlæsning. Du kan se, hvornår filtreringen af en avatar, en prop eller en verden starter (`AF0000`), hvor længe den tog (`AF0002`), hvilke komponenter filteret ikke kunne fjerne (`AF0004`), og forsøg på at gendanne shadere i ældre indhold (`AF0010`). |
| `[Lua]` | Output og fejl fra Lua-scripts efterfulgt af stien til objektet, hvor scriptet sidder, og scriptets navn. |
| `threw` | En WASM-værtsfunktion kastede en undtagelse i et script. [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) forklarer de linjer. |

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` fra WASM-scripts og `print` fra Lua-scripts havner alle i samme fil. Beskeder fra WASM har ingen særskilt markør, så begynd dem med noget, du kan søge efter, f.eks. `[Door]`.

## Del loggen

Loggen er ren tekst, så du kan åbne den i enhver teksteditor og vedhæfte den direkte til en fejlrapport eller en henvendelse om hjælp. Den kan indeholde dit brugernavn, id'er for de verdener og det indhold, du har indlæst, og stier til din Windows-brugermappe. Kig den derfor igennem, før du deler den offentligt.

## Unitys editorlog (builds med CCK) [#the-unity-editor-log-cck-builds]

Når du bygger eller uploader med CCK, viser Unitys Console eventuelle fejl, mens `Player.log` dækker selve spillet. Unity skriver også fejl fra builds og uploads til sin editorlog.

| System | Editorlog |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Som med spillets log gemmer Unity loggen fra den forrige session i samme mappe som `Editor-prev.log`. Hvis editoren går ned, kan du også finde de detaljer i editorloggen, som Console ikke når at vise.

## Se også

Bruger du Linux, finder du løsninger på almindelige problemer med Proton i [ChilloutVR på Linux](/linux/). [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) gennemgår WASM-fejl fra build til kørsel i spillet, og [Lua-afsnittet](/lua/) dækker Lua-scripting.
