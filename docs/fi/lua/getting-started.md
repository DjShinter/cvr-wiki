---
title: "Lua-skriptauksen aloittaminen"
description: "Ota CCK-projektissa käyttöön VSCode ja LuaLS-laajennus ChilloutVR:n Lua-skriptien muokkausta varten."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR:n Lua-skriptit ovat tavallisia tekstitiedostoja. CCK tukee niiden muokkaamista VSCode-editorissa `sumneko.lua`-laajennuksella (LuaLS). Asenna molemmat ja valitse sitten Unityssa kerran projektia kohden *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Tarvittavat työkalut

1. Varmista, että sinulla on toimiva CCK-projekti Unityssa.
2. Asenna [Visual Studio Code](https://code.visualstudio.com/) ja sen [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua)-laajennus.

## Ota asetukset käyttöön projektissa

Tee tämä kerran projektia kohden.

1. Sulje kaikki VSCoden ikkunat, sillä VSCode voi kirjoittaa asetustiedoston päälle, jos se on auki.
2. Valitse Unity-editorissa *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Valinta lisää CCK:n `LuaStubs/Common`-kansion kohtaan `Lua.workspace.library` projektin `.vscode/settings.json`-tiedostossa. Jos valitset saman kohdan uudelleen, merkintä poistuu. Valikossa näkyy valintamerkki, kun asetus on käytössä. Kun olet ottanut asetuksen käyttöön, CCK tarjoaa linkit laajennuksen sivulle ja Lua-ohjeisiin.

:::note
CCK 4.0.2 Preview.3:ssa `LuaStubs/Common`-kansio sisältää vain `config.json`-tiedoston ja tyhjän `library`-kansion. LuaLS saa siis kansion käyttöönsä, mutta rajapintamäärityksiä on vain vähän tai ei lainkaan. Löydät käytettävissä olevat rajapinnat [Lua-rajapintaviitteestä](/lua/api/) ja [sidontaluettelosta](/lua/api/bindings/).
:::

## Avaa koko projekti

Avaa VSCodessa projektikansio (kansio, jonka alla `Assets`-kansio on) yksittäisten `*.lua`-tiedostojen sijaan. LuaLS lukee työtilan asetukset projektikansiosta. Automaattinen täydennys ja koodin staattinen tarkistus tarvitsevat nämä asetukset.

## Luo skripti

Napsauta Project-ikkunassa kansiota hiiren kakkospainikkeella ja valitse *Create* > *CVR Lua Script*. CCK luo tiedoston mallipohjasta, jossa funktiot `Start()` ja `Update()` ovat tyhjiä. Jatka sitten ohjeeseen [Ensimmäinen Lua-skriptisi](/lua/hello-world/).
