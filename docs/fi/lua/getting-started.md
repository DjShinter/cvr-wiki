---
title: "Lua-skriptauksen käyttöönotto"
description: "VSCoden ja LuaLS-laajennuksen asetukset ChilloutVR:n Lua-skriptien muokkaamiseen CCK-projektissa sekä ensimmäisen skriptiresurssin luominen."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

ChilloutVR:n Lua-skriptit ovat tavallisia tekstitiedostoja, joita muokataan Unityn ulkopuolella. CCK tukee editorina VSCodea, jossa on `sumneko.lua`-laajennus (LuaLS). Asenna molemmat ja valitse Unityssa kerran projektia kohden *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Tarvittavat työkalut [#install-the-tools]

Käyttöönotto edellyttää toimivaa CCK-projektia Unityssa sekä [Visual Studio Codea](https://code.visualstudio.com/), johon on asennettu [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua)-laajennus.

Skriptien testaaminen pelissä edellyttää lisäksi Steamin public-scripting- tai public-nightly-haaraa, koska oletushaara ei suorita skriptejä.

## Projektin asetukset [#configure-the-project]

Asetukset tarvitsee määrittää vain kerran kussakin projektissa.

1. Sulje kaikki VSCoden ikkunat, sillä muuten VSCode saattaa kirjoittaa avoinna olevan asetustiedoston päälle.
2. Valitse Unity-editorissa *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Valikkokohta lisää CCK:n `LuaStubs/Common`-kansion asetukseen `Lua.workspace.library` projektin tiedostossa `.vscode/settings.json`. Kun sama valikkokohta valitaan uudelleen, merkintä poistuu asetuksesta. Valikossa näkyy valintamerkki, kun projektin asetukset ovat käytössä. Käyttöönoton jälkeen CCK tarjoaa mahdollisuuden avata laajennuksen sivun ja Lua-ohjeet.

:::note
CCK:n versiossa 4.0.3 Preview.2 kansio `LuaStubs/Common` sisältää vain tiedoston `config.json` ja tyhjän `library`-kansion. LuaLS saa siis kansion käyttöönsä, mutta ei rajapintamäärityksiä, joten automaattinen täydennys ei tunne pelin rajapintaa. Tarkista käytettävissä olevat rajapinnat [Lua-rajapintaviitteestä](/lua/api/) ja [sidontaluettelosta](/lua/api/bindings/).
:::

## Projektikansion avaaminen [#open-the-project-not-the-file]

Avaa VSCodessa koko projektikansio (kansio, joka sisältää `Assets`-kansion) yksittäisten `*.lua`-tiedostojen sijaan. LuaLS lukee työtilan asetukset projektikansiosta. Ilman asetuksia automaattinen täydennys ja koodin staattinen tarkistus eivät toimi.

## Lua-skriptin luominen [#create-a-script]

Napsauta kansiota Project-ikkunassa hiiren kakkospainikkeella ja valitse *Create* > *CVR Lua Script*. Tiedoston nimi on `NewLuaScript.lua`, kunnes se nimetään uudelleen. CCK luo tiedoston mallipohjasta, jonka `Start()`- ja `Update()`-funktiot ovat tyhjiä. Vedä tiedosto `CVR Lua ClientBehaviour` -komponentin Script Asset -kenttään, joka hyväksyy vain `.lua`-tiedostoja.

Unity tallentaa skriptin tekstin resurssiin tiedoston tuonnin yhteydessä, ja tämä tallennettu teksti sisällytetään lähetettävään sisältöön. Palaa skriptin muokkaamisen jälkeen VSCodesta Unityyn, jotta se havaitsee muutokset ennen koontia. Komponentin Inspectorissa näkyy nykyinen skriptin teksti, josta sen päivittymisen voi tarkistaa nopeasti.

Jatka ohjeesta [Ensimmäinen Lua-skripti](/lua/hello-world/).
