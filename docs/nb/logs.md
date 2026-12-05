---
title: "Spillogger"
description: "Hvor ChilloutVR skriver loggen, hvordan du åpner den fra spillet, hva den inneholder, og hvor du finner Unitys editorlogg for CCK-bygg."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Når en avatar blir blokkert, en verden ikke lastes inn eller et skript ikke virker som det skal, finner du som regel svaret i spilloggen. ChilloutVR skriver alt i Unitys vanlige spillerlogg, `Player.log`. Det er som regel den første filen du blir bedt om hvis du trenger hjelp.

## Hvor loggen ligger

Spillet skriver `Player.log` i Unitys mappe for varige data. For ChilloutVR er det mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket der spillet er installert |

På Windows kan du lime inn `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` rett i adressefeltet i Filutforsker eller i dialogboksen Kjør (Win+R).

Hver gang du starter spillet, oppretter det en ny `Player.log` og gir den forrige filen navnet `Player-prev.log`. Ta en kopi av loggen før du starter spillet på nytt. Hvis du allerede har startet det på nytt én gang, ligger økten du leter etter i `Player-prev.log`. Etter neste omstart er den borte.

## Åpne loggen fra spillet

Åpne hovedmenyen, gå til Settings, velg kategorien Support og trykk på «Open Logs Folder». I Windows åpnes Filutforsker med `Player.log` markert, eller bare mappen hvis filen ennå ikke finnes. Under Proton åpner knappen Wines egen Filutforsker. Da går det raskere å åpne mappen fra tabellen over.

## Hva loggen inneholder

De første linjene viser spillversjonen, Steam-grenen og bygg-ID-en for spillet som kjører, samt datamappene spillet brukte ved oppstart. Ta med disse opplysningene når du melder fra om en feil. Spillet oppfører seg ofte annerledes på den offentlige grenen enn på grener du må velge selv, som public-nightly.

Linjene fra spillets egen loggfunksjon viser et tidsstempel og metoden som skrev dem, for eksempel `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Linjene som kommer rett fra Unity, har ikke tidsstempel og etterfølges ofte av et kort stakkspor. Se først etter feil og unntak. Søk etter `Exception` eller `Error` for å finne dem raskt.

Du kan bruke noen faste prefikser for å finne bestemte meldinger.

| Søk etter | Hva du finner |
| --- | --- |
| `[AssetFilter]` | Kontroll av innhold under innlasting. Du ser når filtreringen av en avatar, rekvisitt eller verden startet (`AF0000`), hvor lang tid den tok (`AF0002`), hvilke komponenter spillet ikke kunne fjerne (`AF0004`), og forsøk på å gjenopprette shadere i eldre innhold (`AF0010`). |
| `[Lua]` | Utskrift og feil fra Lua-skript, etterfulgt av stien til objektet med skriptet og navnet på skriptet. |
| `threw` | En WASM-vertsfunksjon kastet et unntak i et skript. [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/) forklarer disse linjene. |

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` fra WASM-skript og `print` fra Lua-skript skriver alle til samme fil. WASM-meldingene har ingen egen merkelapp, så start dem med noe du kan søke etter, for eksempel `[Door]`.

## Dele en logg

Loggen er en ren tekstfil. Du kan åpne den i et tekstredigeringsprogram og legge den ved en feilrapport eller et innlegg der du ber om hjelp. Brukernavnet ditt, ID-er for verdener og innhold du har lastet inn, og stier til brukermappen din i Windows kan stå i loggen. Se gjennom den før du deler den offentlig.

## Unitys editorlogg (CCK-bygg) [#the-unity-editor-log-cck-builds]

Hvis du får problemer mens du bygger eller laster opp med CCK, er `Player.log` feil sted å lete. Feilene vises i Console i Unity, og Unity skriver dem også til editorloggen.

| System | Editorlogg |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Som for spillerloggen lagrer Unity loggen fra forrige økt i samme mappe, med navnet `Editor-prev.log`. Hvis editoren krasjer, finner du også opplysningene om krasjet som Console ikke rakk å vise, i editorloggen.

## Se også

Hvis du bruker Linux, finner du løsninger på vanlige Proton-problemer på [ChilloutVR på Linux](/linux/). Ved skriptfeil tar [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/) for seg WASM-feil fra bygging til kjøring i spillet, og [Lua-delen](/lua/) dekker skripting i Lua.
