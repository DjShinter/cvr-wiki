---
title: "Spillets log"
description: "Hvor ChilloutVRs logfil (Player.log) ligger, hvordan den åbnes fra spillet, hvad den indeholder, samt Unitys editorlog til builds med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Når noget går galt i spillet, f.eks. hvis en avatar vises som blokeret, en verden ikke kan indlæses, eller et script ikke virker som forventet, ligger forklaringen som regel i spillets log. ChilloutVR skriver alle beskeder til Unitys standardlog for spillet, `Player.log`. Det er typisk den første fil, andre beder om, når de skal hjælpe med et problem.

## Loggens placering [#where-the-log-is]

Spillet gemmer `Player.log` i Unitys mappe til vedvarende data. For ChilloutVR er det mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i det Steam-bibliotek, hvor spillet er installeret |

På Windows kan du indsætte `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkte i adresselinjen i Stifinder eller i dialogboksen Kør (Win+R).

Spillet opretter en ny `Player.log` ved hver opstart og omdøber den forrige til `Player-prev.log`. Tag en kopi af loggen før genstart. Har du allerede genstartet spillet én gang, ligger loggen fra den relevante session i `Player-prev.log`. Ved anden genstart går den tabt.

## Adgang til loggen fra spillet [#opening-it-from-the-game]

Åbn hovedmenuen, gå til Settings, vælg kategorien Support, og tryk på "Open Logs Folder". På Windows åbnes Stifinder med `Player.log` markeret (eller blot mappen, hvis filen endnu ikke findes). Under Proton starter knappen Wines egen Stifinder, så det er hurtigere at åbne mappen fra tabellen ovenfor i din almindelige filhåndtering.

## Loggens indhold [#what-is-in-it]

De første linjer angiver spillets version, den aktive Steam-gren, build-id'et og de datastier, spillet brugte ved opstart. Medtag disse oplysninger i en fejlrapport, for spillets adfærd varierer ofte mellem den offentlige gren og tilvalgsgrene som public-nightly.

Spillets egen logfunktion skriver et tidsstempel og navnet på den metode, der skrev beskeden, f.eks. `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Linjer direkte fra Unity har intet tidsstempel og efterfølges ofte af et stakspor på et par linjer. Begynd med at finde fejl og undtagelser. En søgning efter `Exception` eller `Error` i filen fører hurtigt frem til dem.

Visse præfikser gør det lettere at finde bestemte typer beskeder.

| Søg efter | Oplysninger i loggen |
| --- | --- |
| `[AssetFilter]` | Kontrol af indhold under indlæsning. Loggen viser, hvornår filtreringen af en avatar, en prop eller en verden begynder (`AF0000`), hvor længe den tog (`AF0002`), og hvilke komponenter filteret ikke kunne fjerne (`AF0004`). |
| `[Lua]` | Beskeder og fejl fra Lua-scripts efterfulgt af stien til det objekt, scriptet sidder på, samt scriptets navn. |
| `threw` | En WASM-værtsfunktion har kastet en undtagelse i et script. [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) forklarer disse linjer. |

Både `Debug.Log`, `Debug.LogWarning` og `Debug.LogError` fra WASM-scripts og `print` fra Lua-scripts skriver til samme fil. Beskeder fra WASM har intet særskilt mærke, så indled gerne dine beskeder med noget, der er let at søge efter, f.eks. `[Door]`.

## Deling af loggen [#sharing-a-log]

Loggen består af almindelig tekst. Den kan åbnes i enhver teksteditor og vedhæftes direkte til en fejlrapport eller et opslag, hvor du beder om hjælp. Den kan indeholde dit brugernavn, id'er for verdener og andet indhold, du har indlæst, samt stier i din Windows-brugermappe. Læs derfor loggen igennem, inden du deler den offentligt.

## Unitys editorlog (builds med CCK) [#the-unity-editor-log-cck-builds]

Problemer under build eller upload med CCK fremgår ikke af `Player.log`. Unity viser dem i Console og skriver dem også til sin editorlog.

| System | Editorlog |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Ligesom med spillets log gemmer Unity loggen fra den forrige session i samme mappe som `Editor-prev.log`. Hvis editoren går ned, indeholder editorloggen også oplysninger om nedbruddet, som Console ikke når at vise.

## Relaterede sider [#related]

På Linux finder du løsninger på almindelige Proton-problemer i [ChilloutVR på Linux](/linux/). Ved scriptproblemer gennemgår [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) WASM-fejl fra build til kørsel i spillet, mens [Lua-afsnittet](/lua/) handler om scriptudvikling i Lua.
