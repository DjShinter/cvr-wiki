---
title: "Spelloggar"
description: "Sökväg och innehåll för ChilloutVR:s loggfil (Player.log), åtkomst från spelet och Unity-redigerarens logg vid byggen med CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

När en avatar visas som blockerad, en värld inte går att läsa in eller ett skript beter sig oväntat finns förklaringen ofta i spelloggen. ChilloutVR skriver allt till Unitys standardlogg för spelet, `Player.log`, och den som hjälper till med felsökningen brukar be om den filen först.

## Loggfilens sökväg [#where-the-log-is]

Spelet sparar `Player.log` i Unitys mapp för beständiga data, som för ChilloutVR är mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`.

| System | Mapp |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket där spelet är installerat |

I Windows kan sökvägen `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` klistras in direkt i Utforskarens adressfält eller i dialogrutan Kör (Win+R).

Vid varje start skapas en ny `Player.log` och den tidigare filen byter namn till `Player-prev.log`. Spara loggen före en omstart. Efter en omstart finns den föregående sessionens logg i `Player-prev.log`, men efter ytterligare en omstart är den borta.

## Loggmappen via spelmenyn [#opening-it-from-the-game]

Öppna huvudmenyn, gå till Settings, välj kategorin Support och tryck på ”Open Logs Folder”. I Windows öppnas Utforskaren med `Player.log` markerad, eller bara mappen om filen ännu inte finns. Med Proton startar knappen Wines egen Utforskare, så det går snabbare att öppna mappen via sökvägen i tabellen ovan.

## Loggens innehåll [#what-is-in-it]

De första raderna anger spelversionen, Steam-grenen och build-ID:t för den build som körs samt sökvägarna till data vid start. Ta med uppgifterna vid felrapportering, eftersom spelet ofta beter sig olika på den publika grenen och på grenar som kräver ett aktivt val, exempelvis public-nightly.

I spelets egen loggning har varje rad en tidsstämpel och namnet på metoden som skrev den, till exempel `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Rader direkt från Unity saknar tidsstämpel och följs ofta av några rader med en stackspårning. Leta först efter fel och undantag genom att söka i filen efter `Exception` eller `Error`.

Några söktermer gör det enklare att hitta specifika uppgifter i loggen.

| Sökterm | Betydelse |
| --- | --- |
| `[AssetFilter]` | Kontroller av innehåll vid inläsning, bland annat när filtreringen av en avatar, prop eller värld börjar (`AF0000`), hur lång tid den tog (`AF0002`) och vilka komponenter spelet inte kunde ta bort (`AF0004`). |
| `[Lua]` | Utskrifter och fel från Lua-skript, följda av sökvägen till objektet som skriptet sitter på och skriptets namn. |
| `threw` | En värdfunktion i WASM kastade ett undantag under körningen av ett skript. [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) förklarar dessa rader. |

Meddelanden från WASM-skript via `Debug.Log`, `Debug.LogWarning` och `Debug.LogError` och från Lua-skript via `print` skrivs till samma fil. WASM-meddelandena saknar egen tagg, så inled dem med ett sökbart prefix som `[Door]`.

## Delning av loggar [#sharing-a-log]

Loggen är en vanlig textfil som kan öppnas i valfri textredigerare och bifogas direkt till en felrapport eller ett supportinlägg. Läs igenom loggen före offentlig delning, eftersom den kan innehålla spelarens användarnamn, ID:n för inlästa världar och annat innehåll samt sökvägar till användarmappen i Windows.

## Unity-redigerarens logg vid arbete med CCK [#the-unity-editor-log-cck-builds]

Problem som uppstår när innehåll byggs eller laddas upp med CCK syns i Unitys Console och skrivs även till Unity-redigerarens logg. De hamnar inte i `Player.log`.

| System | Unity-redigerarens logg |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Precis som för spelloggen sparar Unity den föregående sessionens logg bredvid den nya som `Editor-prev.log`. Unity-redigerarens logg innehåller även uppgifter om krascher i redigeraren som Console aldrig hinner visa.

## Vidare läsning [#related]

[ChilloutVR på Linux](/linux/) beskriver lösningar på vanliga Proton-problem. Vid skriptproblem går [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) igenom WASM-fel från byggprocessen till körningen i spelet, medan [Lua-avsnittet](/lua/) behandlar skriptning i Lua.
