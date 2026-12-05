---
title: "Logbestanden van het spel"
description: "Waar ChilloutVR het logbestand opslaat, hoe je het vanuit het spel opent, wat erin staat en waar het logbestand van de Unity-editor staat voor builds met de CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Als een avatar geblokkeerd wordt weergegeven, een wereld niet laadt of een script vreemd doet, vind je de oorzaak meestal in het logbestand van het spel. ChilloutVR schrijft alles naar het standaardlogbestand van Unity voor het spel, `Player.log`. Wie je helpt, zal daar meestal als eerste om vragen.

## Waar het logbestand staat

Het spel schrijft `Player.log` naar de map waarin Unity permanente gegevens opslaat. Voor ChilloutVR is dat de map `ChilloutVR\ChilloutVR` onder `AppData\LocalLow`.

| Systeem | Map |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in de Steam-bibliotheek waarin het spel staat |

Op Windows kun je `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` rechtstreeks in de adresbalk van Verkenner of in het venster Uitvoeren (Win+R) plakken.

Bij elke start maakt het spel een nieuw `Player.log` aan en hernoemt het het vorige naar `Player-prev.log`. Pak het logbestand voordat je het spel opnieuw start. Heb je het al één keer opnieuw gestart, dan staat de sessie die je zoekt in `Player-prev.log`. Na een tweede herstart is die weg.

## Openen vanuit het spel

Open het hoofdmenu, ga naar Settings, kies de categorie Support en druk op "Open Logs Folder". Op Windows opent Verkenner met `Player.log` al geselecteerd. Als het bestand nog niet bestaat, opent alleen de map. Onder Proton start de knop de Verkenner van Wine. Je bent sneller als je de map uit de tabel hierboven zelf opent in je bestandsbeheerder.

## Wat erin staat

Op de eerste regels staan de spelversie, de Steam-branch en het build-ID van de actieve build, en de paden naar de gegevensmappen waarmee het spel is gestart. Geef die mee als je een probleem meldt, want het gedrag verschilt vaak tussen de publieke branch en branches die je zelf moet inschakelen, zoals public-nightly.

Logregels van het spel zelf bevatten een tijdstempel en de naam van de methode die ze heeft geschreven, bijvoorbeeld `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Regels die rechtstreeks uit Unity komen hebben geen tijdstempel en worden vaak gevolgd door een paar regels stacktrace. Kijk eerst naar fouten en uitzonderingen. Zoek op `Exception` of `Error` om ze snel te vinden.

Aan deze voorvoegsels herken je regels over specifieke onderdelen.

| Zoek op | Wat je ziet |
| --- | --- |
| `[AssetFilter]` | Controles op content tijdens het laden. Je ziet wanneer het filteren van een avatar, prop of wereld begint (`AF0000`), hoelang het duurde (`AF0002`), welke componenten het filter niet kon verwijderen (`AF0004`) en wanneer het spel shaders van verouderde content zo goed mogelijk probeert te herstellen (`AF0010`). |
| `[Lua]` | Uitvoer en fouten van Lua-scripts, gevolgd door het pad van het object waarop het script staat en de naam van het script. |
| `threw` | Een WASM-hostfunctie heeft een uitzondering veroorzaakt in een script. [Compileerfouten en debuggen](/wasm/errors-and-debugging/) legt uit hoe je deze regels leest. |

`Debug.Log`, `Debug.LogWarning` en `Debug.LogError` uit WASM-scripts en `print` uit Lua-scripts schrijven allemaal naar hetzelfde bestand. WASM-berichten hebben geen eigen label. Begin je berichten daarom met iets waar je op kunt zoeken, zoals `[Door]`.

## Een logbestand delen

Een logbestand bestaat uit platte tekst. Je kunt het in elke teksteditor openen en rechtstreeks als bijlage toevoegen aan een bugmelding of een hulpvraag. Het kan je gebruikersnaam bevatten, de ID’s van werelden en andere content die je hebt geladen, en paden naar je Windows-gebruikersmap. Loop het daarom even na voordat je het openbaar deelt.

## Het logbestand van de Unity-editor (builds met de CCK) [#the-unity-editor-log-cck-builds]

Problemen bij het bouwen of uploaden met de CCK verschijnen in de Console van Unity en in het logbestand van de Unity-editor. Je vindt ze dus niet in `Player.log`.

| Systeem | Logbestand van de editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Net als bij het logbestand van het spel bewaart Unity de vorige sessie in dezelfde map, als `Editor-prev.log`. In het logbestand van de editor staan ook details van een crash van de editor, die de Console niet meer kan weergeven.

## Zie ook

In [ChilloutVR op Linux](/linux/) vind je oplossingen voor veelvoorkomende problemen onder Proton. Bij problemen met scripts kun je terecht bij [Compileerfouten en debuggen](/wasm/errors-and-debugging/) voor WASM-fouten tijdens het bouwen en spelen, en bij [Lua-scripts](/lua/) voor Lua.
