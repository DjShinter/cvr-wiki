---
title: Propien WASM-esimerkit
description: "Propin WASM-skriptin mahdollisuudet ja rajoitukset sekä propeille sopivat toteutustavat."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Propin skripti toimii kaikilla peliasiakkailla, joilla prop on ladattu ja sen skriptien suoritus sallittu (oletusarvoisesti propin maailmaan tuoneella pelaajalla ja hänen ystävillään). Skripti voi muuttaa objekteja vain oman propinsa sisällä ja tunnistaa, suoritetaanko sitä propin maailmaan tuoneen pelaajan peliasiakkaalla. Kun prop poistetaan, skriptin koko tila häviää.

## Propin skriptin käytettävissä olevat toiminnot [#what-prop-scripts-can-do]

Propin skripti voi lukea ja muuttaa oman propinsa juuriobjektin hierarkiaan kuuluvia objekteja. Skripti vastaanottaa Unityn elinkaari- ja fysiikkatapahtumat, pelitapahtumat kuten `OnPlayerJoined`, `OnPropSpawned` ja `OnPropDespawned` sekä propin omien törmäyttimien tapahtuman `OnPlayerTriggerEnter(Player)` ja muut pelaajien laukaisu- ja törmäystapahtumat.

Hae propin maailmaan tuonut pelaaja kutsulla `Prop.GetCurrentProp().GetSpawner()`. Tarkista lausekkeella `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, suoritetaanko kyseistä kopiota propin maailmaan tuoneen pelaajan peliasiakkaalla. Omistajakonteksti on siellä `Self` ja kaikilla muilla peliasiakkailla `Other`. Propin maailmaan tuoneen pelaajan skriptikopio voi poistaa oman propinsa kutsulla `Prop.Destroy()`.

`LocalPlayer` ja `LocalPlayer.CharacterController` ovat myös propien käytettävissä, joten esimerkiksi hyppyalustana toimiva prop voi singota paikallisen pelaajan ilmaan. Prop voi lähettää ja vastaanottaa verkkoviestejä rajapinnalla `Networking`, ja kaikki saman maailmaan tuodun propin kopiot saavat toistensa lähettämät viestit. Prop voi lukea rajapintaa `CVR.CVRInput`, jonka arvot kuvaavat aina kyseisen peliasiakkaan pelaajan syötettä. [Propien skriptausopas](../../prop-scripting.md) käy läpi kunkin toiminnon ja näyttää, miten tähtäys, napsautusten lukeminen ja sädetestit toteutetaan.

## Propin skriptin rajoitukset [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` toimivat vain maailmoissa. Propeissa kutsut kääntyvät, mutta niillä ei ole vaikutusta, ja ne palauttavat virheettä oletusarvoja. Myös objektien luonti on rajattu maailmoihin. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` ja useimmat `Texture2D`-konstruktorit eivät tee propissa mitään. Jos kutsun pitäisi palauttaa objekti, tuloksena on arvo, joka ei ole `null`, mutta saatu objekti ei ole pyydetty objekti. Sisällytä propiin Unityssa kaikki sen tarvitsemat osat ja vaihda niiden aktiivisuutta metodilla `SetActive`. Myös `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` ja `Graphics`-kutsut toimivat vain maailmoissa, joten lue pelaajan ohjaussyöte rajapinnalla `CVRInput` rajapinnan `Input` sijaan. Propeissa toimivia poikkeuksia ovat `new PhysicMaterial(...)`, kahdeksan argumentin `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` sekä kahdentoista argumentin `Graphics.DrawMeshInstanced`, jonka viimeinen argumentti on `LightProbeProxyVolume`. Kullakin [tyyppiviitesivulla](/wasm/api/types/) on merkitty, mitkä jäsenet toimivat propeissa.

`Prop.Destroy()` toimii vain propin maailmaan tuoneen pelaajan peliasiakkaalla. Kaikilla muilla peliasiakkailla kutsu aiheuttaa poikkeuksen, jonka virheilmoituksen mukaan se edellyttää omistajakontekstia `Self`. Propin skripti ei myöskään voi muuttaa oman propin ulkopuolisia objekteja, kuten maailmaa, avatareja tai muita propeja. `CVRInput.Set*` ei vaikuta propissa, sillä vain maailmaskriptit voivat muuttaa pelaajan syötettä.

## Suositellut toteutustavat [#patterns-that-work]

Lue `WasmUtils.GetOwnerContext()` kerran metodissa `Start`, jotta selviää, toimiiko skripti propin maailmaan tuoneen pelaajan peliasiakkaalla. Merkitse attribuutilla `[SerializeField]` ne yksityiset kentät, jotka on tarkoitus määrittää Inspectorissa. Pelkällä `[WasmSerialized]`-attribuutilla kenttä säilyttää koodissa annetun arvon, koska Unity ei näytä eikä tallenna kenttää. Ota kutsujen `prop.GetRootTransform()` ja `prop.GetRootObject()` tulokset talteen metodissa `Start` sen sijaan, että hakisit ne joka ruudulla.

Anna kaikille näkyvän tilan ohjausvastuu propin maailmaan tuoneelle pelaajalle. Muut skriptikopiot päivittävät tilan saapuneen viestin perusteella vasta lähettäjän tarkistamisen jälkeen. Katsojan prop saattaa latautua paljon myöhemmin, joten pyydä senhetkistä tilaa propin maailmaan tuoneelta pelaajalta katsojan skriptikopion omassa `Start`-metodissa.

## Tavalliset virheet [#common-mistakes]

Propin tila häviää, kun prop poistetaan. Kun prop tuodaan maailmaan uudelleen, se aloittaa alusta. Propeilla ei ole tallennusrajapintaa.

`OnPropSpawned` suoritetaan jokaisesta propista, joka tuodaan maailmaan skriptin toiminnan aikana. Käytä oman propin käynnistymiseen metodia `Start`.

Vain maailmoissa toimivat kutsut palauttavat propeissa oletusarvoja aiheuttamatta poikkeusta. Tämä voi peittää virheen, joten tarkista [maailmojen WASM-esimerkkien](../world/index.md) luettelo ennen maailmaskriptin sovittamista propiin. Myös attribuutti `[DefaultExecutionOrder]` kääntyy, mutta sillä ei ole vaikutusta nykyisessä CCK:ssa. Kutsu siis yhtä skriptiä toisesta, kun suoritusjärjestyksellä on väliä.

## Testaus [#test-it]

Build & Test ei tuo propeja maailmaan nykyisessä pelin buildissa. ChilloutVR näyttää tekstin "Loading local test prop", mutta prop ei ilmesty. Lähetä prop ja tuo se maailmaan. Pelkkä oma peliasiakas riittää sellaisten toimintojen testaamiseen, jotka näkyvät vain propin maailmaan tuoneelle pelaajalle. Synkronoinnin testaamiseen tarvitaan toinen peliasiakas. Liity samaan instanssiin toisella peliasiakkaalla, tuo prop maailmaan yhdellä peliasiakkaalla ja tarkista, mitä toisella näkyy, myös sen jälkeen kun toisella liitytään instanssiin uudelleen. Käytä ystävälistalla olevaa pelaajatiliä tai aseta toisen peliasiakkaan propien Scripts-suodattimen arvoksi Show. Muuten toinen peliasiakas ei suorita propin skriptiä lainkaan.

## Osion esimerkit [#examples-in-this-section]

[Nopanheittimessä](/wasm/examples/prop/dice-roller/) propin maailmaan tuonut pelaaja heittää noppaa, kaikki näkevät saman tuloksen ja myöhemmin liittyvät katsojat pyytävät senhetkistä silmälukua.

## Aiheesta lisää [#related]

[Käyttöoikeudet](/wasm/permissions/) kuvaa pääsynhallinnan mallin, [Tapahtumat](/wasm/events/#prop-events) propien tapahtumien allekirjoitukset ja [Verkkoliikenne](/wasm/networking/) toteutustavat, joissa ohjausvastuu on propin maailmaan tuoneella pelaajalla. `Prop`-tyypin jäsenet löytyvät sivulta [CVR API](/wasm/api/cvr-bindings/#prop).
