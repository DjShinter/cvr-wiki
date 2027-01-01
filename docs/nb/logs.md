---
title: "Spillogger"
description: "Plassering og innhold i loggfilen (Player.log) til ChilloutVR, tilgang fra spillet og Unitys editorlogg ved bygging med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Hvis en avatar vises som blokkert, en verden ikke lastes inn eller et skript oppfører seg feil, finner du som regel forklaringen i spilloggen. ChilloutVR skriver alt til Unitys vanlige spillerlogg, `Player.log`. Dette er den første filen andre vil be om når de skal hjelpe deg.

## Loggplassering [#where-the-log-is]

Spillet skriver `Player.log` til Unitys mappe for varige data. For ChilloutVR er det mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket der spillet er installert |

I Windows kan du lime inn `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkte i adressefeltet i Filutforsker eller i dialogboksen Kjør (Win+R).

Spillet oppretter en ny `Player.log` ved hver oppstart og gir den forrige loggen navnet `Player-prev.log`. Ta vare på loggen før du starter spillet på nytt. Har du allerede startet spillet på nytt én gang, ligger loggen fra den aktuelle økten i `Player-prev.log`. Etter neste omstart er loggen fra den økten borte.

## Tilgang til loggen fra spillet [#opening-it-from-the-game]

Åpne hovedmenyen, gå til Settings, velg kategorien Support og trykk på «Open Logs Folder». I Windows åpner dette Filutforsker med `Player.log` markert, eller bare mappen hvis filen ennå ikke finnes. Under Proton åpner knappen Wines egen filbehandler i stedet for skrivebordsmiljøets filbehandler. Der går det raskere å åpne mappen direkte fra tabellen ovenfor.

## Innhold i loggen [#what-is-in-it]

De første linjene viser spillversjonen, Steam-grenen og build-ID-en for spillet som kjører, samt datastiene som ble brukt ved oppstart. Ta med disse opplysningene når du rapporterer en feil, siden virkemåten ofte varierer mellom den offentlige grenen og grener du selv må velge, som public-nightly.

Meldinger fra spillets eget loggsystem har tidsstempel og navnet på metoden som skrev dem, for eksempel `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Meldinger som kommer direkte fra Unity, mangler tidsstempel og etterfølges ofte av noen linjer med stakkspor. Begynn med å se etter feil og unntak. Søk etter `Exception` eller `Error` for å finne dem raskt.

Noen prefikser gjør det lettere å finne bestemte meldinger:

| Søketekst | Hva du finner |
| --- | --- |
| `[AssetFilter]` | Kontroll av innhold ved innlasting: når filtreringen av en avatar, prop eller verden starter (`AF0000`), hvor lang tid den tok (`AF0002`), og hvilke komponenter spillet ikke klarte å fjerne (`AF0004`). |
| `[Lua]` | Utskrifter og feil fra Lua-skript, etterfulgt av stien til objektet skriptet sitter på, og skriptnavnet. |
| `threw` | En WASM-vertsfunksjon kastet et unntak i et skript. Se [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/) for en forklaring av disse linjene. |

Meldinger fra `Debug.Log`, `Debug.LogWarning` og `Debug.LogError` i WASM-skript og fra `print` i Lua-skript havner alle i samme fil. WASM-meldingene mangler egne merker, så start meldingene med noe du kan søke etter, for eksempel `[Door]`.

## Deling av loggen [#sharing-a-log]

Loggen består av ren tekst. Du kan åpne den i et hvilket som helst tekstredigeringsprogram og legge den ved en feilrapport eller et innlegg der du ber om hjelp. Les raskt gjennom loggen før du legger den ut offentlig. Den kan inneholde brukernavnet ditt, ID-er for verdener og annet innhold du har lastet inn, samt stier til brukermappen din i Windows.

## Unitys editorlogg ved bygging med CCK [#the-unity-editor-log-cck-builds]

Feil som oppstår under bygging eller opplasting med CCK, havner ikke i `Player.log`. Unity viser dem i vinduet Console og skriver dem også til editorloggen.

| System | Editorlogg |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

I likhet med spillerloggen ligger loggen fra forrige økt i samme mappe, under navnet `Editor-prev.log`. Editorloggen inneholder også detaljer om krasj i Unity-editoren som Console aldri rekker å vise.

## Se også [#related]

Se [ChilloutVR på Linux](/linux/) for løsninger på vanlige Proton-problemer. Ved skriptproblemer beskriver [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/) WASM-feil fra bygging til kjøring i spillet, mens [Lua-delen](/lua/) tar for seg skripting med Lua.
