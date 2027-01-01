---
title: "Logbestanden van het spel"
description: "Locatie en inhoud van het logbestand (Player.log) van ChilloutVR, toegang vanuit het spel en het logbestand van de Unity-editor voor CCK-builds."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Als een avatar als geblokkeerd verschijnt, een wereld niet laadt of een script anders werkt dan verwacht, staat de verklaring meestal in het logbestand van het spel. ChilloutVR schrijft alle meldingen naar het standaardlogbestand van Unity voor het spel, `Player.log`. Bij een hulpvraag is dat doorgaans het eerste bestand waar om wordt gevraagd.

## Locatie van het logbestand [#where-the-log-is]

Het spel schrijft `Player.log` naar de map voor permanente gegevens van Unity. Voor ChilloutVR is dat de map `ChilloutVR\ChilloutVR` onder `AppData\LocalLow`.

| Systeem | Map |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in de Steam-bibliotheek waarin het spel is geïnstalleerd |

Plak op Windows `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direct in de adresbalk van Verkenner of in het venster Uitvoeren (Win+R).

Bij elke start maakt het spel een nieuw `Player.log` aan en hernoemt het het vorige bestand naar `Player-prev.log`. Bewaar het logbestand voordat het spel opnieuw wordt gestart. Na één herstart is de betreffende sessie nog terug te vinden in `Player-prev.log`. Na een tweede herstart is die sessie verloren.

## Toegang vanuit het spel [#opening-it-from-the-game]

Open het hoofdmenu, ga naar Settings, selecteer de categorie Support en druk op "Open Logs Folder". Op Windows opent Verkenner met `Player.log` al geselecteerd, of alleen de map als het bestand nog niet bestaat. Onder Proton start deze knop de eigen Verkenner van Wine. Het is dan sneller om de map uit de bovenstaande tabel rechtstreeks in de bestandsbeheerder te openen.

## Inhoud van het logbestand [#what-is-in-it]

De eerste regels vermelden de versie van het spel, de actieve Steam-branch, het build-ID en de gegevenspaden die bij het opstarten in gebruik zijn. Neem die gegevens op in een probleemmelding, want het gedrag op de openbare branch verschilt vaak van dat op branches die afzonderlijk moeten worden ingeschakeld, zoals public-nightly.

Logregels van het spel zelf bevatten een tijdstempel en de naam van de methode die de melding schreef, zoals `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Meldingen die rechtstreeks uit Unity komen, hebben geen tijdstempel en worden vaak gevolgd door enkele regels van een stacktrace. Begin bij fouten en uitzonderingen door in het bestand te zoeken op `Exception` of `Error`.

Enkele voorvoegsels komen van pas bij gericht zoeken.

| Zoekterm | Betekenis |
| --- | --- |
| `[AssetFilter]` | Controle van content tijdens het laden, met het begin van het filteren van een avatar, prop of wereld (`AF0000`), de verstreken tijd (`AF0002`) en componenten die het filter niet kon verwijderen (`AF0004`). |
| `[Lua]` | Uitvoer en fouten van Lua-scripts, gevolgd door het pad naar het object waarop het script staat en de scriptnaam. |
| `threw` | Een WASM-hostfunctie heeft binnen een script tot een uitzondering geleid. Zie [Compileerfouten en foutopsporing](/wasm/errors-and-debugging/) voor uitleg over deze meldingen. |

De uitvoer van `Debug.Log`, `Debug.LogWarning` en `Debug.LogError` uit WASM-scripts en van `print` uit Lua-scripts komt in hetzelfde bestand terecht. WASM-meldingen hebben geen eigen label. Begin ze daarom met een herkenbare zoekterm, bijvoorbeeld `[Door]`.

## Het logbestand delen [#sharing-a-log]

Het logbestand bestaat uit platte tekst. Het kan in elke teksteditor worden geopend en rechtstreeks als bijlage bij een bugmelding of hulpvraag worden gevoegd. Controleer het bestand voordat het openbaar wordt gedeeld. Het kan de gebruikersnaam, de ID's van geladen werelden en andere content en paden naar de Windows-gebruikersmap bevatten.

## Logbestand van de Unity-editor voor CCK-builds [#the-unity-editor-log-cck-builds]

Problemen tijdens het bouwen of uploaden met de CCK komen niet in `Player.log` terecht. Ze verschijnen in de Unity Console en Unity schrijft ze ook naar het logbestand van de editor.

| Systeem | Logbestand van de editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Net als bij het logbestand van het spel bewaart Unity de vorige sessie in dezelfde map, als `Editor-prev.log`. Het editorlogbestand bevat ook gegevens over een crash van de editor die de Console nooit heeft kunnen weergeven.

## Verwante onderwerpen [#related]

Voor Linux beschrijft [ChilloutVR op Linux](/linux/) oplossingen voor gangbare problemen met Proton. Bij scriptproblemen behandelt [Compileerfouten en foutopsporing](/wasm/errors-and-debugging/) WASM-fouten vanaf de build tot in het spel. De [Lua-rubriek](/lua/) gaat over het schrijven van Lua-scripts.
