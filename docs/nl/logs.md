---
title: "Logbestanden van het spel"
description: "De locatie en inhoud van het logbestand van ChilloutVR, toegang vanuit het spel en het logbestand van de Unity-editor voor builds met de CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Bij problemen in het spel geeft het logbestand meestal uitsluitsel, bijvoorbeeld wanneer een avatar als geblokkeerd wordt weergegeven, een wereld niet laadt of een script anders werkt dan verwacht. ChilloutVR schrijft alle logmeldingen naar `Player.log`, het standaardlogbestand van Unity voor het spel. Wie helpt bij het oplossen van een probleem, vraagt daarom als eerste om dat bestand.

## Locatie van het logbestand [#where-the-log-is]

Het spel bewaart `Player.log` in de map die Unity gebruikt voor permanente gegevens. Voor ChilloutVR is dat `ChilloutVR\ChilloutVR` onder `AppData\LocalLow`.

| Systeem | Map |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in de Steam-bibliotheek waar het spel is geïnstalleerd |

Plak op Windows `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` rechtstreeks in de adresbalk van Verkenner of in het venster Uitvoeren (Win+R).

Elke keer dat het spel start, maakt het een nieuw `Player.log` aan en krijgt het vorige logbestand de naam `Player-prev.log`. Bewaar het logbestand voordat het spel opnieuw wordt gestart. Na één herstart staat de gezochte sessie nog in `Player-prev.log`. Bij een tweede herstart gaat die verloren.

## Toegang vanuit het spel [#opening-it-from-the-game]

Open het hoofdmenu, ga naar Settings, selecteer de categorie Support en kies Open Logs Folder. Op Windows opent Verkenner de map, met `Player.log` alvast geselecteerd als het bestand bestaat. Onder Proton start de knop de Verkenner van Wine, waardoor het sneller is om de map uit de tabel rechtstreeks in de bestandsbeheerder van het systeem te openen.

## Inhoud van het logbestand [#what-is-in-it]

De eerste regels vermelden de spelversie, de actieve Steam-branch, het build-ID en de paden naar de gegevensmappen die het spel bij de start gebruikt. Voeg die gegevens toe aan een probleemmelding, omdat het gedrag op de openbare branch vaak verschilt van dat op branches die afzonderlijk moeten worden ingeschakeld, zoals public-nightly.

Het spel zet bij eigen logregels een tijdstempel en de naam van de methode die de regel schreef, zoals in `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Regels die rechtstreeks van Unity komen, hebben geen tijdstempel en worden vaak gevolgd door enkele regels van een stacktrace. Zoek eerst op `Exception` of `Error` om snel bij de fouten en uitzonderingen uit te komen.

Aan een aantal voorvoegsels zijn specifieke meldingen te herkennen.

| Zoekterm | Betekenis |
| --- | --- |
| `[AssetFilter]` | Meldingen van het filter dat content tijdens het laden controleert. Ze geven aan wanneer het filteren van een avatar, prop of wereld begint (`AF0000`), hoelang het heeft geduurd (`AF0002`), welke componenten het filter niet kon verwijderen (`AF0004`) en wanneer het spel shaders van oudere content zo goed mogelijk probeert te herstellen (`AF0010`). |
| `[Lua]` | Uitvoer en foutmeldingen van Lua-scripts. Na de melding volgen het pad naar het object waaraan het script is gekoppeld en de naam van het script. |
| `threw` | Een aanroep van een WASM-hostfunctie heeft in een script tot een uitzondering geleid. De uitleg bij deze logregels staat in [Compileerfouten en foutopsporing](/wasm/errors-and-debugging/). |

De uitvoer van `Debug.Log`, `Debug.LogWarning` en `Debug.LogError` in WASM-scripts komt in hetzelfde logbestand terecht als de uitvoer van `print` in Lua-scripts. Begin WASM-meldingen met een herkenbaar voorvoegsel zoals `[Door]`, zodat ze ook zonder automatisch label snel terug te vinden zijn.

## Het logbestand als bijlage [#sharing-a-log]

Het logbestand bestaat uit platte tekst en kan daardoor in elke teksteditor worden geopend of rechtstreeks als bijlage bij een bugmelding of hulpvraag worden gevoegd. Controleer de inhoud voordat het bestand openbaar wordt gedeeld, want het kan de gebruikersnaam, de ID’s van geladen werelden en andere content en paden naar de Windows-gebruikersmap bevatten.

## Logbestand van de Unity-editor voor CCK-builds [#the-unity-editor-log-cck-builds]

Problemen tijdens het bouwen of uploaden met de CCK ontbreken in `Player.log`. Unity toont ze in de Console en schrijft ze ook naar het logbestand van de Unity-editor.

| Systeem | Pad naar het logbestand |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Net als bij het logbestand van het spel bewaart Unity het logbestand van de vorige sessie in dezelfde map, hier als `Editor-prev.log`. Het logbestand van de Unity-editor bevat ook informatie over crashes van de editor die de Console niet meer kan tonen.

## Verwante onderwerpen [#related]

[ChilloutVR op Linux](/linux/) beschrijft oplossingen voor veelvoorkomende problemen onder Proton. [Compileerfouten en foutopsporing](/wasm/errors-and-debugging/) behandelt WASM-fouten vanaf de build tot aan het uitvoeren in het spel. De rubriek [Lua-scripts](/lua/) behandelt scripting in Lua.
