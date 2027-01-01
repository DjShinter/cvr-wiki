---
title: "Pelin lokit"
description: "ChilloutVR:n lokitiedoston (Player.log) sijainti, avaaminen pelistä ja sisältö sekä Unity-editorin loki CCK-koontien aikana."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Jos avatar näkyy estettynä, maailma ei lataudu tai skripti ei toimi odotetusti, syy löytyy yleensä pelin lokista. ChilloutVR kirjaa kaiken Unityn vakiomuotoiseen pelilokiin `Player.log`. Ongelmaa selvittävät auttajat pyytävät yleensä ensimmäisenä tätä tiedostoa.

## Lokin sijainti [#where-the-log-is]

Peli tallentaa tiedoston `Player.log` Unityn pysyvien tietojen kansioon. ChilloutVR:ssä se on `ChilloutVR\ChilloutVR`-kansio hakemistossa `AppData\LocalLow`.

| Järjestelmä | Kansio |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux ja Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` pelin sisältävässä Steam-kirjastossa |

Liitä Windowsissa `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` suoraan Resurssienhallinnan osoiteriville tai Suorita-ikkunaan (Win+R).

Jokaisen käynnistyksen yhteydessä peli aloittaa uuden lokin `Player.log` ja nimeää edellisen tiedostoksi `Player-prev.log`. Kopioi loki talteen ennen pelin uudelleenkäynnistystä. Ensimmäisen uudelleenkäynnistyksen jälkeen aiemman istunnon loki löytyy tiedostosta `Player-prev.log`, mutta toisen käynnistyksen jälkeen se on menetetty.

## Lokin avaaminen pelistä [#opening-it-from-the-game]

Avaa päävalikko, siirry kohtaan Settings, valitse Support ja paina Open Logs Folder. Windowsissa Resurssienhallinta avautuu siten, että `Player.log` on valittuna, tai pelkkä kansio avautuu, jos lokitiedostoa ei vielä ole. Protonilla painike avaa Winen oman tiedostonhallinnan työpöydän tiedostonhallinnan sijaan. Silloin on nopeampaa avata taulukossa mainittu kansio suoraan.

## Lokin sisältö [#what-is-in-it]

Lokin ensimmäisiltä riveiltä käyvät ilmi peliversio, käytössä oleva Steam-haara ja koontitunnus sekä käynnistyksessä käytetyt tietokansioiden polut. Liitä nämä tiedot ongelmailmoitukseen, koska pelin toiminta poikkeaa usein julkisessa haarassa ja erikseen valittavissa haaroissa, kuten public-nightly-haarassa.

Pelin omassa lokitulosteessa näkyvät aikaleima ja merkinnän kirjoittaneen metodin nimi, esimerkiksi `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Suoraan Unitysta tulevilla riveillä ei ole aikaleimaa, ja niiden perässä näkyy usein muutama rivi kutsupinon tulostetta. Aloita etsimällä virheitä ja poikkeuksia hakemalla tiedostosta sanoja `Exception` tai `Error`.

Tietynlaisia merkintöjä löytyy nopeasti seuraavilla hakusanoilla.

| Hakusana | Lokimerkinnän sisältö |
| --- | --- |
| `[AssetFilter]` | Sisällön tarkistus latauksen aikana. Lokista selviävät avatarin, propin tai maailman suodatuksen aloitus (`AF0000`), suodatukseen kulunut aika (`AF0002`) ja komponentit, joita peli ei pystynyt poistamaan (`AF0004`). |
| `[Lua]` | Lua-skriptien tulosteet ja virheet, joiden jälkeen näkyvät skriptin sisältävän objektin polku ja skriptin nimi. |
| `threw` | WASM-isäntäfunktio aiheutti poikkeuksen skriptissä. Sivulla [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) kerrotaan, mitä nämä rivit tarkoittavat. |

WASM-skriptien kutsujen `Debug.Log`, `Debug.LogWarning` ja `Debug.LogError` sekä Lua-skriptien `print`-kutsujen tulosteet päätyvät samaan tiedostoon. Koska WASM-tulosteilla ei ole omaa tunnistetta, lisää viestien alkuun helposti haettava tunniste, kuten `[Door]`.

## Lokin jakaminen [#sharing-a-log]

Loki on tekstitiedosto, jonka voi avata millä tahansa tekstieditorilla ja liittää sellaisenaan virheraporttiin tai tukipyyntöön. Lokissa voi olla käyttäjänimi, ladattujen maailmojen ja muun sisällön tunnisteita sekä Windowsin käyttäjäkansion polkuja. Käy siksi loki läpi ennen sen julkaisemista.

## Unity-editorin loki CCK-koonneissa [#the-unity-editor-log-cck-builds]

CCK:n koonnin tai sisällön lähetyksen aikana ilmeneviä ongelmia ei kirjata tiedostoon `Player.log`. Unity näyttää ne Console-ikkunassa ja kirjoittaa ne myös editorin lokiin.

| Järjestelmä | Editorin loki |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Pelilokin tapaan Unity säilyttää edellisen istunnon lokin nykyisen rinnalla nimellä `Editor-prev.log`. Editorin lokiin kirjautuvat myös kaatumisen tiedot, joita Console-ikkuna ei ehdi näyttää.

## Aiheesta lisää [#related]

Sivulla [ChilloutVR Linuxissa](/linux/) on ratkaisuja yleisiin Proton-ongelmiin. [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) käsittelee WASM-virheitä koontivaiheesta pelissä ilmeneviin virheisiin, ja [Lua-osio](/lua/) käsittelee Lua-skriptausta.
