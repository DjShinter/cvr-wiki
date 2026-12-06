---
title: "Spillets log"
description: "Placering og indhold af ChilloutVRs log, adgang til loggen fra spillet samt Unitys editorlog til fejlfinding ved builds med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Hvis en avatar vises som blokeret, en verden ikke kan indlæses, eller et script opfører sig uventet, giver spillets log som regel en forklaring. ChilloutVR skriver alle logbeskeder til Unitys standardlog for spillet, `Player.log`, som typisk er den første fil, du bliver bedt om at sende, når du søger hjælp.

## Loggens placering [#where-the-log-is]

ChilloutVR skriver `Player.log` til den mappe, Unity bruger til at gemme data mellem spilsessioner. For ChilloutVR ligger mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` under det Steam-bibliotek, der indeholder spillet |

På Windows åbnes mappen ved at indsætte `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkte i Stifinders adresselinje eller i dialogboksen Kør (Win+R).

Ved hver opstart opretter spillet en ny `Player.log` og omdøber den forrige til `Player-prev.log`. Tag derfor en kopi af loggen, før du genstarter spillet. Efter den første genstart ligger loggen fra den relevante session i `Player-prev.log`, men ved næste genstart går den tabt.

## Adgang til loggen fra spillet [#opening-it-from-the-game]

Åbn hovedmenuen, og vælg Settings. Tryk derefter på Open Logs Folder under kategorien Support. På Windows åbner knappen mappen i Stifinder og markerer `Player.log`, hvis filen findes. Under Proton åbner knappen Wines egen Stifinder, så det går hurtigere at åbne mappen via stien i tabellen med din almindelige filhåndtering.

## Loggens indhold [#what-is-in-it]

Loggens første linjer angiver spillets version, den aktive Steam-gren, build-id'et og de datastier, spillet brugte ved opstart. Medtag oplysningerne, når du indberetter et problem, da spillet ofte opfører sig forskelligt på den offentlige gren og på grene, der kræver et aktivt tilvalg, f.eks. public-nightly.

Spillets egen logfunktion indleder hver linje med et tidsstempel og navnet på den metode, der skrev beskeden (f.eks. `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`). Linjer, som Unity selv skriver, har intet tidsstempel og efterfølges ofte af et stakspor på et par linjer. Find først fejl og undtagelser, f.eks. ved at søge efter `Exception` eller `Error`.

Brug søgeordene i tabellen til at finde bestemte typer beskeder.

| Søgeord | Oplysninger i loggen |
| --- | --- |
| `[AssetFilter]` | Indholdsfilterets kontrol under indlæsning. Loggen viser, hvornår kontrollen af en avatar, en prop eller en verden begynder (`AF0000`), hvor længe den varer (`AF0002`), hvilke komponenter filteret ikke kunne fjerne (`AF0004`), og hvilke forsøg filteret gør på at gendanne shadere i ældre indhold (`AF0010`). |
| `[Lua]` | Beskeder og fejl fra Lua-scripts. Efter hver besked eller fejl står stien til det objekt, scriptet sidder på, og navnet på scriptet. |
| `threw` | En WASM-værtsfunktion har kastet en undtagelse i et script. [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) gennemgår denne type logbesked. |

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` fra WASM-scripts skriver til samme fil som `print` fra Lua-scripts. Da beskeder fra WASM ikke har deres eget præfiks, kan du indlede dine beskeder med en tekst, der er nem at søge efter, f.eks. `[Door]`.

## Deling af loggen [#sharing-a-log]

Loggen er en almindelig tekstfil, som kan åbnes i enhver teksteditor og vedhæftes direkte til en fejlrapport eller et opslag, hvor du beder om hjælp. Gennemgå den, inden du deler den offentligt, da den kan indeholde dit brugernavn, id'er for indlæste verdener og andet indhold samt filstier i din Windows-brugermappe.

## Unitys editorlog (builds med CCK) [#the-unity-editor-log-cck-builds]

Unity viser fejl under build eller upload med CCK i Console og skriver dem til editorloggen på stierne nedenfor. `Player.log` indeholder kun loggen fra selve spillet.

| System | Editorlog |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Ligesom spillet gemmer Unity loggen fra den forrige session i samme mappe, under navnet `Editor-prev.log`. Går editoren ned, indeholder editorloggen også de oplysninger, som Console ikke når at vise.

## Relaterede sider [#related]

[ChilloutVR på Linux](/linux/) samler løsninger på almindelige problemer med Proton. Ved problemer med scripts beskriver [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) WASM-fejl fra build til kørsel i spillet, mens [Lua-afsnittet](/lua/) dækker scriptudvikling i Lua.
