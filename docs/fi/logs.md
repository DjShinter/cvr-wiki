---
title: "Pelin lokit"
description: "Pelin lokin sijainti, avaaminen pelistä ja lokimerkintöjen tulkinta sekä Unity-editorin loki CCK-koontien vianmäärityksessä."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Pelin loki auttaa yleensä selvittämään, miksi esimerkiksi avatar näkyy estettynä, maailma ei lataudu tai skripti toimii odottamattomasti. ChilloutVR kirjoittaa kaikki merkinnät Unityn tavalliseen pelilokiin `Player.log`, jota pyydetään ensimmäisenä, kun ongelmaan haetaan apua.

## Lokin sijainti [#where-the-log-is]

Peli kirjoittaa `Player.log`-tiedoston Unityn pysyville tiedoille varattuun kansioon. ChilloutVR:ssä se on `ChilloutVR\ChilloutVR`-alikansio hakemistossa `AppData\LocalLow`.

| Järjestelmä | Kansio |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux ja Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` pelin sisältävässä Steam-kirjastossa |

Avaa kansio Windowsissa liittämällä `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` suoraan Resurssienhallinnan osoiteriville tai Suorita-ikkunaan (Win+R).

Peli luo jokaisella käynnistyskerralla uuden `Player.log`-tiedoston ja antaa edelliselle lokille nimeksi `Player-prev.log`. Ota loki talteen ennen pelin uudelleenkäynnistystä. Yhden uudelleenkäynnistyksen jälkeen kyseisen istunnon merkinnät ovat tiedostossa `Player-prev.log`, mutta toisen jälkeen ne eivät enää ole tallessa.

## Lokin avaaminen pelistä [#opening-it-from-the-game]

Avaa päävalikko, siirry kohtaan Settings, valitse Support ja paina Open Logs Folder -painiketta. Windowsissa painike avaa kansion Resurssienhallinnassa ja valitsee `Player.log`-tiedoston, jos se on jo olemassa. Protonilla painike käynnistää Winen oman Resurssienhallinnan, joten kansion saa nopeammin auki avaamalla taulukossa annetun polun työpöydän tiedostonhallinnassa.

## Lokin sisältö [#what-is-in-it]

Lokin alussa näkyvät pelin versio, käytössä oleva Steam-haara ja koontitunnus sekä pelin käynnistyessä käyttämien tietokansioiden polut. Liitä tiedot ongelmailmoitukseen, sillä pelin toiminnassa on usein eroja julkisen haaran ja erikseen valittavien haarojen, kuten public-nightly-haaran, välillä.

Pelin omissa lokimerkinnöissä näkyvät aikaleima ja rivin kirjoittanut metodi, esimerkiksi `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Unityn suoraan kirjoittamilla riveillä ei ole aikaleimaa, ja niitä seuraa usein muutaman rivin mittainen kutsupinon tuloste. Etsi ensin virheitä ja poikkeuksia hakemalla tiedostosta sanoja `Exception` tai `Error`.

Seuraavilla hakusanoilla haun voi rajata tietynlaisiin lokimerkintöihin.

| Hakusana | Mitä löydät |
| --- | --- |
| `[AssetFilter]` | Sisällön tarkistus latauksen aikana. Merkinnöistä näet, milloin avatarin, esineen tai maailman suodatus alkoi (`AF0000`), kuinka kauan se kesti (`AF0002`), mitä komponentteja peli ei pystynyt poistamaan (`AF0004`) ja milloin peli yritti palauttaa vanhan sisällön varjostimia (`AF0010`). |
| `[Lua]` | Lua-skriptien tulosteet ja virheet, joiden perässä näkyvät skriptin sisältävän objektin polku ja skriptin nimi. |
| `threw` | WASM-isäntäfunktio aiheutti poikkeuksen skriptissä. [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) selittää, mitä merkinnät tarkoittavat. |

Samaan tiedostoon päätyvät myös WASM-skriptien kutsujen `Debug.Log`, `Debug.LogWarning` ja `Debug.LogError` sekä Lua-skriptien `print`-kutsun tulosteet. Lisää WASM-viestien alkuun helposti haettava merkintä, kuten `[Door]`, sillä näillä viesteillä ei ole valmista tunnistetta.

## Lokin jakaminen [#sharing-a-log]

Loki on tavallinen tekstitiedosto, joten sen voi avata missä tahansa tekstieditorissa ja liittää sellaisenaan virheraporttiin tai tukipyyntöön. Tarkista loki ennen sen jakamista julkisella kanavalla, sillä siinä voi näkyä käyttäjätunnus, pelissä ladattujen maailmojen ja muun sisällön tunnisteita sekä Windowsin käyttäjäkansion polkuja.

## Unity-editorin loki CCK-koonneissa [#the-unity-editor-log-cck-builds]

Jos CCK-koonnissa tai sisällön lähetyksessä ilmenee ongelmia, niistä ei tule merkintää `Player.log`-tiedostoon. Unity näyttää ilmoitukset Console-ikkunassa ja kirjaa ne myös editorin lokiin.

| Järjestelmä | Editorin loki |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Editorin edellisen istunnon loki säilyy pelilokin tapaan nykyisen lokin rinnalla. Unity antaa sille nimeksi `Editor-prev.log`. Jos editori kaatuu, editorin lokiin tallentuvat tiedot, joita Console-ikkuna ei ehdi näyttää.

## Aiheesta lisää [#related]

Yleisimpiin Proton-ongelmiin löytyy ratkaisuja sivulta [ChilloutVR Linuxissa](/linux/). Ohje [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) käy läpi WASM-virheet koontivaiheesta pelissä ilmeneviin virheisiin, ja [Lua-osiossa](/lua/) käsitellään Lua-skriptausta.
