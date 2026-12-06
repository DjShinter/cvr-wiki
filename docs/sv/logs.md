---
title: "Spelloggar"
description: "Spelloggens sökväg och innehåll, åtkomst från spelet och Unity-redigerarens logg när innehåll byggs med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

När en avatar visas som blockerad, en värld inte går att läsa in eller ett skript beter sig oväntat finns förklaringen oftast i spelloggen. ChilloutVR skriver allt till Unitys standardlogg för spelet, `Player.log`, och den som hjälper till med felsökningen brukar be om den filen först.

## Loggfilens sökväg [#where-the-log-is]

Spelet sparar `Player.log` i Unitys mapp för beständiga data, som för ChilloutVR är mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mapp |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` under Steam-biblioteket där spelet är installerat |

I Windows går det att klistra in `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direkt i Utforskarens adressfält eller i dialogrutan Kör (Win+R).

Vid varje start skapar spelet en ny `Player.log` och byter namn på den tidigare filen till `Player-prev.log`. Spara därför loggen före en omstart. Efter en omstart finns den föregående sessionens logg i `Player-prev.log`, men vid nästa omstart försvinner den.

## Loggmappen via spelmenyn [#opening-it-from-the-game]

Öppna huvudmenyn, välj kategorin Support under Settings och tryck på ”Open Logs Folder”. I Windows öppnas mappen i Utforskaren, med `Player.log` markerad om filen redan finns. Med Proton startar knappen Wines egen Utforskare, så det går snabbare att öppna sökvägen i tabellen ovan direkt i skrivbordets filhanterare.

## Loggens innehåll [#what-is-in-it]

De första raderna anger spelversion, Steam-gren och build-ID samt vilka sökvägar till data spelet använde vid start. Ta med uppgifterna i felrapporten, eftersom spelet ofta beter sig olika på den publika grenen och på grenar som kräver ett aktivt val, till exempel public-nightly.

Varje rad som spelet självt loggar innehåller en tidsstämpel och namnet på metoden som skrev raden, som i exemplet `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Rader som kommer direkt från Unity saknar tidsstämpel och åtföljs ofta av några rader med en stackspårning. Börja felsökningen med fel och undantag, som snabbt går att hitta genom att söka efter `Exception` eller `Error`.

Följande prefix gör det lättare att hitta rätt typ av loggrader.

| Sökterm | Betydelse |
| --- | --- |
| `[AssetFilter]` | Kontroller när innehåll läses in. Raderna visar när filtreringen av en avatar, prop eller värld börjar (`AF0000`), hur lång tid den tog (`AF0002`), vilka komponenter spelet inte kunde ta bort (`AF0004`) och när spelet försöker återställa shaders i äldre innehåll så långt det går (`AF0010`). |
| `[Lua]` | Utskrifter och fel från Lua-skript. Efter meddelandet står sökvägen till det objekt som skriptet är kopplat till, följd av skriptets namn. |
| `threw` | En värdfunktion i WASM kastade ett undantag under skriptets körning. Loggraderna förklaras i [Kompileringsfel och felsökning](/wasm/errors-and-debugging/). |

Meddelanden som skrivs med `Debug.Log`, `Debug.LogWarning` och `Debug.LogError` i WASM-skript eller med `print` i Lua-skript hamnar i samma fil. Eftersom WASM-meddelanden saknar en egen tagg bör de inledas med ett sökbart prefix som `[Door]`.

## Delning av loggar [#sharing-a-log]

Eftersom loggen är en vanlig textfil går den att öppna i valfri textredigerare och bifoga direkt till en felrapport eller en supporttråd. Läs snabbt igenom filen innan den delas offentligt, eftersom den kan innehålla spelarens användarnamn, ID:n för världar och annat innehåll som har lästs in samt sökvägar till användarmappen i Windows.

## Unity-redigerarens logg vid arbete med CCK [#the-unity-editor-log-cck-builds]

Fel som uppstår när innehåll byggs eller laddas upp med CCK visas i Unitys Console och skrivs till Unity-redigerarens logg. De hamnar aldrig i `Player.log`.

| System | Loggfilens sökväg |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Precis som med spelloggen sparas den föregående sessionens logg bredvid den nya, under namnet `Editor-prev.log`. Om Unity-redigeraren kraschar innehåller loggen även uppgifter som Console aldrig hinner visa.

## Vidare läsning [#related]

[ChilloutVR på Linux](/linux/) beskriver lösningar på vanliga problem med Proton. [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) går igenom WASM-fel både under byggprocessen och vid körning i spelet, medan [Lua-avsnittet](/lua/) behandlar skriptning i Lua.
