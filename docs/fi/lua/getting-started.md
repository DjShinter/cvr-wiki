---
title: "Lua-skriptauksen käyttöönotto"
description: "VSCoden ja LuaLS-laajennuksen asetukset ChilloutVR:n Lua-skriptien muokkaamiseen CCK-projektissa."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR:n Lua-skriptit ovat tavallisia tekstitiedostoja, ja CCK tukee niiden muokkaamista VSCodessa `sumneko.lua`-laajennuksen (LuaLS) avulla. Asenna VSCode ja laajennus ja valitse Unityssa kerran projektia kohden *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Edellytykset [#install-the-tools]

1. Toimiva CCK-projekti Unityssa.
2. [Visual Studio Code](https://code.visualstudio.com/) ja siihen asennettu [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua)-laajennus.

## Projektin asetukset [#configure-the-project]

Ota asetukset käyttöön kerran kussakin projektissa.

1. Sulje kaikki VSCoden ikkunat, jotta VSCode ei kirjoita avoinna olevan asetustiedoston päälle.
2. Valitse Unityssa *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Valikkokohta lisää CCK:n `LuaStubs/Common`-kansion `Lua.workspace.library`-asetukseen projektin `.vscode/settings.json`-tiedostossa. Valikossa näkyy valintamerkki, kun asetus on käytössä. Kun sama valikkokohta valitaan uudelleen, kansio poistuu asetuksesta. Käyttöönoton jälkeen CCK tarjoaa mahdollisuuden avata laajennuksen sivun ja Lua-ohjeet.

:::note
CCK:n versiossa 4.0.2 Preview.3 `LuaStubs/Common`-kansiossa on vain `config.json`-tiedosto ja tyhjä `library`-kansio. LuaLS saa siis kansion käyttöönsä, mutta rajapintamäärityksiä on vähän tai ei lainkaan. Tarkista käytettävissä olevat rajapinnat [Lua-rajapintaviitteestä](/lua/api/) ja [sidontaluettelosta](/lua/api/bindings/).
:::

## Projektikansion avaaminen [#open-the-project-not-the-file]

Avaa VSCodessa koko projektikansio eli kansio, joka sisältää `Assets`-kansion. LuaLS lukee työtilan asetukset projektikansiosta, joten jos avoinna on pelkkä `*.lua`-tiedosto, automaattinen täydennys ja koodin staattinen tarkistus eivät toimi.

## Lua-skriptin luominen [#create-a-script]

Napsauta kansiota Project-ikkunassa hiiren kakkospainikkeella ja valitse *Create* > *CVR Lua Script*. CCK luo tiedoston mallipohjasta, jonka `Start()`- ja `Update()`-funktiot ovat tyhjiä. Jatka ohjeesta [Ensimmäinen Lua-skripti](/lua/hello-world/).
