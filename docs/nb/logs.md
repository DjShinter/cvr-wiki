---
title: "Spillogger"
description: "Hvor spilloggen i ChilloutVR ligger, hvordan du åpner den fra spillet, hva den inneholder, og hvor du finner Unitys editorlogg for bygging med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Hvis spillet viser en avatar som blokkert, ikke får lastet inn en verden eller har problemer med et skript, står forklaringen som regel i spilloggen. ChilloutVR skriver alt til Unitys vanlige spillerlogg, `Player.log`, som er den første filen andre vil be om når du trenger hjelp.

## Loggplassering [#where-the-log-is]

Spillet lagrer `Player.log` i Unitys mappe for varige data. For ChilloutVR vil det si `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` under Steam-biblioteket der ChilloutVR er installert |

Åpne mappen i Windows ved å lime inn `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` i adressefeltet i Filutforsker eller i dialogboksen Kjør (Win+R).

Ved hver oppstart oppretter spillet en ny `Player.log` og gir den forrige loggfilen navnet `Player-prev.log`, så ta en kopi av loggen før du starter spillet på nytt. Har du allerede startet spillet på nytt én gang, finner du loggen fra økten i `Player-prev.log` frem til neste omstart, da spillet erstatter den.

## Tilgang til loggen fra spillet [#opening-it-from-the-game]

Gå til Settings i hovedmenyen, velg kategorien Support og trykk på «Open Logs Folder». I Windows åpner knappen Filutforsker med `Player.log` markert hvis filen finnes, og viser bare mappen hvis den ennå ikke er opprettet. Under Proton åpner knappen filbehandleren i Wine, så der går det raskere å åpne mappen direkte fra stien i tabellen.

## Innhold i loggen [#what-is-in-it]

De første linjene oppgir versjon, Steam-gren og build-ID for spillet som kjører, og viser hvilke datastier spillet brukte ved oppstart. Ta med disse opplysningene når du melder fra om en feil, siden spillet ofte oppfører seg forskjellig på den offentlige grenen og på grener du selv må velge, som public-nightly.

Spillets egne logglinjer har tidsstempel og navn på metoden som skrev meldingen, som i `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Meldinger direkte fra Unity mangler tidsstempel og følges ofte av et kort stakkspor. Søk først etter `Exception` eller `Error` for raskt å finne feil og unntak.

Bruk prefiksene i tabellen for å finne bestemte typer meldinger.

| Søketekst | Meldinger i loggen |
| --- | --- |
| `[AssetFilter]` | Meldinger om filtrering av avatarer, propper og verdener ved innlasting. De viser når filtreringen startet (`AF0000`), hvor lang tid den tok (`AF0002`), hvilke komponenter spillet ikke kunne fjerne (`AF0004`), og om spillet forsøkte å gjenopprette shadere i eldre innhold (`AF0010`). |
| `[Lua]` | Utskrifter og feilmeldinger fra Lua-skript. Etter hver melding står stien til objektet som skriptet er knyttet til, og navnet på skriptet. |
| `threw` | Unntak som en WASM-vertsfunksjon har kastet i et skript. Linjene er forklart i [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/). |

Meldinger fra `Debug.Log`, `Debug.LogWarning` og `Debug.LogError` i WASM-skript havner i samme fil som utskrifter fra `print` i Lua-skript. WASM-meldingene har ikke noe eget merke, så innled dem med noe du kan søke etter, for eksempel `[Door]`.

## Deling av loggen [#sharing-a-log]

Loggen er en vanlig tekstfil som du kan åpne i et hvilket som helst tekstredigeringsprogram og legge ved som den er når du melder fra om en feil eller ber om hjelp i et innlegg. Les gjennom loggen før du deler den offentlig, siden den kan inneholde brukernavnet ditt, ID-er for verdener og annet innhold du har lastet inn, samt stier til brukermappen din i Windows.

## Unitys editorlogg ved bygging med CCK [#the-unity-editor-log-cck-builds]

Når det oppstår feil under bygging eller opplasting med CCK, viser Unity dem i Console og skriver dem til editorloggen. Disse feilene havner ikke i `Player.log`.

| System | Editorlogg |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

På samme måte som for spilloggen beholder Unity loggen fra forrige økt ved siden av den gjeldende, under navnet `Editor-prev.log`. Hvis Unity-editoren krasjer, inneholder editorloggen også detaljene om krasjet som Console ikke rekker å vise.

## Se også [#related]

På [ChilloutVR på Linux](/linux/) finner du løsninger på vanlige problemer med Proton. [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/) dekker WASM-feil fra bygging til kjøring i spillet, mens [Lua-delen](/lua/) tar for seg skripting i Lua.
