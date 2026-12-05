---
title: "Pelin lokit"
description: "Mihin ChilloutVR kirjoittaa lokinsa, miten avaat sen pelistä ja mitä se sisältää. Mukana on myös Unity-editorin loki CCK-koonteja varten."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Jos pelissä menee jokin pieleen, syy selviää usein lokista. Tarkista se, jos avatar näkyy estettynä, maailma ei lataudu tai skripti toimii oudosti. ChilloutVR kirjoittaa kaiken Unityn tavalliseen pelilokiin `Player.log`, jota sinulta pyydetään ensimmäiseksi, kun haet apua.

## Lokin sijainti

Peli kirjoittaa `Player.log`-tiedoston Unityn pysyvien tietojen kansioon. ChilloutVR:ssä tämä on `ChilloutVR\ChilloutVR`-kansio, jonka löydät kansion `AppData\LocalLow` alta.

| Järjestelmä | Kansio |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux ja Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` pelin sisältävässä Steam-kirjastossa |

Windowsissa voit liittää polun `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` suoraan Resurssienhallinnan osoiteriville tai Suorita-ikkunaan (Win+R).

Peli luo joka käynnistyksellä uuden `Player.log`-tiedoston ja nimeää edellisen lokin uudelleen nimellä `Player-prev.log`. Ota loki talteen ennen kuin käynnistät pelin uudelleen. Jos käynnistit pelin jo kerran uudelleen, etsimäsi istunto on tiedostossa `Player-prev.log`. Toisen uudelleenkäynnistyksen jälkeen se on kadonnut.

## Lokin avaaminen pelistä

Avaa päävalikosta Settings, siirry kohtaan Support ja paina ”Open Logs Folder”. Windowsissa Resurssienhallinta avautuu niin, että `Player.log` on valittuna. Jos tiedostoa ei vielä ole, vain kansio avautuu. Protonilla painike avaa Winen oman Resurssienhallinnan. Saat kansion nopeammin auki työpöytäsi tiedostonhallinnassa yllä olevan taulukon polulla.

## Mitä lokissa on

Ensimmäiset rivit kertovat pelin version, käytössä olevan Steam-haaran ja koontitunnuksen sekä pelin käynnistyessä käyttämät tietopolut. Liitä nämä tiedot mukaan, kun ilmoitat ongelmasta. Pelin toiminta vaihtelee usein julkisen haaran ja erikseen valittavien haarojen, kuten public-nightly, välillä.

Pelin oman lokitoiminnon kirjoittamilla riveillä näkyvät aikaleima ja rivin kirjoittanut metodi, esimerkiksi `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Suoraan Unitystä tulevilla riveillä ei ole aikaleimaa, ja niitä seuraa usein muutama rivi pinonjälkeä. Etsi ensin virheitä ja poikkeuksia. Löydät ne nopeasti hakemalla tiedostosta sanoja `Exception` tai `Error`.

Näillä hakusanoilla löydät tietynlaiset merkinnät nopeasti.

| Hakusana | Mitä löydät |
| --- | --- |
| `[AssetFilter]` | Sisällön tarkistus latauksen aikana. Merkinnöistä näet, milloin avatarin, esineen tai maailman suodatus alkoi (`AF0000`), kuinka kauan se kesti (`AF0002`), mitä komponentteja peli ei pystynyt poistamaan (`AF0004`) ja milloin peli yritti palauttaa vanhan sisällön varjostimia (`AF0010`). |
| `[Lua]` | Lua-skriptien tulosteet ja virheet, joiden perässä näkyvät skriptin sisältävän objektin polku ja skriptin nimi. |
| `threw` | WASM-isäntäfunktio aiheutti poikkeuksen skriptissä. [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) selittää, mitä merkinnät tarkoittavat. |

WASM-skriptien `Debug.Log`, `Debug.LogWarning` ja `Debug.LogError` sekä Lua-skriptien `print` kirjoittavat kaikki samaan tiedostoon. WASM-viesteillä ei ole omaa tunnistetta, joten aloita viestisi helposti haettavalla merkinnällä, kuten `[Door]`.

## Lokin jakaminen

Loki on pelkkää tekstiä. Voit avata sen missä tahansa tekstieditorissa ja liittää sen sellaisenaan virheraporttiin tai tukipyyntöön. Lokissa voi näkyä käyttäjätunnuksesi, lataamiesi maailmojen ja sisältöjen tunnisteita sekä Windows-käyttäjäkansiosi polkuja. Silmäile tiedosto ennen kuin julkaiset sen.

## Unity-editorin loki (CCK-koonnot) [#the-unity-editor-log-cck-builds]

CCK:ssa koonnin tai lähetyksen aikana ilmenevät ongelmat eivät näy `Player.log`-tiedostossa. Ne näkyvät Unityn Console-ikkunassa, ja Unity kirjoittaa ne myös editorin lokiin.

| Järjestelmä | Editorin loki |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Kuten pelilokin kohdalla, Unity säilyttää edellisen istunnon lokin samassa kansiossa nimellä `Editor-prev.log`. Jos editori kaatuu, editorin lokista löydät myös tiedot, joita Console ei ehtinyt näyttää.

## Aiheesta lisää

[ChilloutVR Linuxissa](/linux/) neuvoo yleisimpien Proton-ongelmien ratkaisemisessa. [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) käsittelee WASM-virheitä koonnista pelissä ilmeneviin ongelmiin, ja [Lua-osio](/lua/) käsittelee Lua-skriptausta.
