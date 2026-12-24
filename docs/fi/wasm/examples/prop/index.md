---
title: Propien WASM-esimerkit
description: "Propin WASM-skriptin toiminnot ja rajoitukset sekä propeille sopivat toteutustavat."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Propin skripti suoritetaan jokaisella peliasiakkaalla, joka lataa propin. Käyttöaluetarkistus rajaa muutokset propin omaan hierarkiaan, joten skripti ei voi muuttaa maailmaa, avatareja eikä muita propeja. Vain propin maailmaan tuoneen pelaajan peliasiakas suorittaa skriptin omistajakontekstissa `Self` ja voi siten poistaa propin. Kun prop poistuu maailmasta, skriptin koko tila nollautuu.

## Propin skriptin käytettävissä olevat toiminnot [#what-prop-scripts-can-do]

Skripti voi lukea propin omassa hierarkiassa olevia objekteja ja muuttaa niitä. Skriptille välitetään Unityn elinkaari- ja fysiikkatapahtumat sekä pelitapahtumia, kuten `OnPlayerJoined`, `OnPropSpawned` ja `OnPropDespawned`. Propin omista törmäyttimistä skriptille välittyvät `OnPlayerTriggerEnter(Player)` ja muut pelaajien laukaisu- ja törmäystapahtumat.

Hae propin maailmaan tuonut pelaaja kutsulla `Prop.GetCurrentProp().GetSpawner()` tai tarkista lausekkeella `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, onko paikallinen pelaaja tuonut propin maailmaan. Propin skripti voi poistaa oman propinsa kutsulla `Prop.Destroy()` sillä peliasiakkaalla, jolla prop tuotiin maailmaan.

Koska `LocalPlayer` ja `LocalPlayer.CharacterController` kuuluvat propien ja maailmojen yhteisiin sidontoihin, prop voi esimerkiksi toimia hyppyalustana, joka sinkoaa paikallisen pelaajan ilmaan. Skripti voi myös lähettää ja vastaanottaa verkkoviestejä rajapinnan `WasmScripting.Networking` kautta sekä lukea rajapinnasta `CVR.CVRInput` paikallisen käyttäjän syötettä kuvaavat arvot. [Propien skriptausopas](../../prop-scripting.md) käy käytettävissä olevat sidonnat läpi jäsenittäin ja näyttää, miten tähtäys, napsautusten lukeminen ja sädetestit toteutetaan.

## Propin skriptin rajoitukset [#what-prop-scripts-cannot-do]

Rajapinnat `FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` on sidottu vain maailmoille. Propin moduulissa niitä vastaavat tyngät, joiden kutsuminen ei tee mitään. Myös Unity-tyypit `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder` ja `Input` on rajattu maailmoihin. Propeissa toimivat kuitenkin yksi `Graphics.DrawMeshInstanced`-ylikuormitus ja ominaisuus `RenderParams.lightProbeProxyVolume`. Myös objektien luonti on pääosin rajattu maailmoihin. Kutsut `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` ja tekstuurikonstruktorit ovat propeissa tynkiä. Poikkeuksia ovat `new PhysicMaterial(...)` ja kahdeksan argumentin `new Texture2D(...)`-ylikuormitus, jotka pelin Unity 2022 -yhteensopivuustuonnit sitovat myös propeille.

Sidonta `Prop.Destroy()` edellyttää omistajakontekstia `Self`, joten kutsun voi tehdä vain propin maailmaan tuoneen pelaajan virtuaalikoneesta tai maailmaskriptistä. Muiden pelaajien peliasiakkailla kutsu on estetty. Propin skripti voi muuttaa vain oman juuriobjektinsa hierarkiaan kuuluvia Transform-komponentteja, ja kutsut `CVRInput.Set*` muuttavat syötearvoja vain maailman virtuaalikoneessa.

## Suositellut toteutustavat [#patterns-that-work]

Metodi `WasmUtils.GetOwnerContext()` palauttaa propin maailmaan tuoneen pelaajan peliasiakkaalla arvon `Self` ja muilla peliasiakkailla arvon `Other`. Merkitse propin tilakentät attribuutilla `[WasmSerialized]`, jotta Inspectorissa asetetut arvot siirtyvät ajoympäristöön. Koska `prop.GetRootTransform()` ja `prop.GetRootObject()` ovat isäntäkutsuja, ota niiden tulokset talteen metodissa `Start` myöhempää käyttöä varten.

Anna verkossa jaetun tilan ohjausvastuu propin maailmaan tuoneelle pelaajalle ja tarkista muilla peliasiakkailla viestin lähettäjä ennen kuin päivität tilan viestin perusteella. Koska prop voi latautua muille pelaajille vasta paljon myöhemmin, pyydä senhetkinen tila ohjaavalta pelaajalta metodissa `Start`.

## Tavalliset virheet [#common-mistakes]

Kun prop poistuu maailmasta, sen tila häviää. Maailmaan uudelleen tuotu prop saa uuden virtuaalikoneen, eikä propeilla ole käytössään tallennusrajapintaa.

Tapahtuma `OnPropSpawned` laukeaa jokaiselle kyseisellä peliasiakkaalla maailmaan tuodulle propille. Käytä oman propin käynnistymisen käsittelyyn metodia `Start`.

Vain maailmoille sidotut kutsut palauttavat propissa oletusarvon aiheuttamatta poikkeusta, joten virhe voi jäädä piiloon. Tarkista [maailmojen WASM-esimerkkien](../world/index.md) luettelo ennen maailmaskriptin sovittamista propiin. Koska `[DefaultExecutionOrder]` määrittää vain samassa virtuaalikoneessa toimivien WASM-käyttäytymiskomponenttien keskinäisen suoritusjärjestyksen, attribuutti ei vaikuta siihen, milloin skripti suoritetaan suhteessa Unityn toimintoihin.

## Esimerkki [#included-in-this-book]

[Nopanheitin](/wasm/examples/prop/dice-roller/) näyttää kaikille saman silmäluvun, kun propin maailmaan tuonut pelaaja heittää noppaa. Myöhemmin liittyneiden pelaajien peliasiakkaat pyytävät senhetkisen silmäluvun erikseen.

## Aiheesta lisää [#related]

Käyttöoikeusmalli kuvataan sivulla [Käyttöoikeudet](/wasm/permissions/) ja propien tapahtumien allekirjoitukset sivulla [Tapahtumat](/wasm/events/#prop-events). Omistajan ohjaamia toteutustapoja käsitellään sivulla [Verkkoliikenne](/wasm/networking/). Sidontojen tarkat nimet löytyvät sivulta [CVR:n isäntäfunktiot](/wasm/api/cvr-bindings/#prop).
