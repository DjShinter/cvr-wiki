---
title: Esineen kontekstiesimerkit
description: "Esineen WASM-skriptin mahdollisuudet, rajoitukset ja toimivat käytännöt."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Esineen skripti toimii jokaisella peliasiakkaalla, joka lataa esineen. Käyttöaluetarkistus sallii muutokset esineen omassa hierarkiassa ja estää muutokset maailmaan, avatareihin ja muihin esineisiin. Esineen maailmaan tuoneen pelaajan peliasiakas käyttää omistajakontekstia `Self`, joten se voi poistaa esineen. Skriptin koko tila nollautuu, kun esine poistuu maailmasta.

## Mitä esineen skripti voi tehdä

Esineskripti voi lukea ja muuttaa omaa hierarkiaansa. Se vastaanottaa Unityn elinkaari- ja fysiikkatapahtumat sekä pelitapahtumia, kuten `OnPlayerJoined`, `OnPropSpawned` ja `OnPropDespawned`. Omista törmäyttimistään se vastaanottaa tapahtuman `OnPlayerTriggerEnter(Player)` sekä muut pelaajiin liittyvät laukaisu- ja törmäystapahtumat.

Hae esineen maailmaan tuonut pelaaja kutsulla `Prop.GetCurrentProp().GetSpawner()`. Voit tarkistaa, onko kyseessä nykyinen peliasiakas, lausekkeella `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Esineen tuoneen pelaajan peliasiakkaalla skripti voi poistaa oman esineensä kutsumalla metodia `Prop.Destroy()`.

`LocalPlayer` ja `LocalPlayer.CharacterController` kuuluvat esineiden ja maailmojen yhteisiin sidontoihin, joten esimerkiksi hyppyalusta voi singota paikallisen pelaajan ilmaan. Esine voi myös lähettää ja vastaanottaa verkkoviestejä rajapinnalla `WasmScripting.Networking` ja lukea tämän peliasiakkaan käyttäjän syötettä rajapinnasta `CVR.CVRInput`. [Esineiden skriptausopas](../../prop-scripting.md) käy läpi rajapinnan jäsenet ja näyttää, miten tähtäät, luet napsautukset ja teet sädetestejä.

## Esineen skriptin rajoitukset

`FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` on sidottu vain maailmoille. Esinemoduulissa niiden kutsut ovat tyhjiä tynkiä. Myös vain maailmoissa käytettävät Unity-tyypit (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) jäävät pois. Esine ei voi luoda objekteja. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` ja kaikki tekstuurikonstruktorit ovat esineessä tynkiä.

Katsojan peliasiakas ei voi kutsua metodia `Prop.Destroy()`, sillä sidonta vaatii omistajakontekstin `Self`. Kutsu on sallittu vain esineen maailmaan tuoneen pelaajan virtuaalikoneessa ja maailman skripteissä. Esineskripti voi muuttaa Transform-komponentteja vain oman juuriobjektinsa hierarkiassa. Syötteen kirjoittaminen metodilla `CVRInput.Set*` vaikuttaa vain maailman virtuaalikoneessa.

## Toimivat käytännöt

`WasmUtils.GetOwnerContext()` kertoo, onko kyseessä esineen maailmaan tuoneen pelaajan peliasiakas. Tulos on siellä `Self` ja kaikkialla muualla `Other`. Merkitse esinekohtainen tila attribuutilla `[WasmSerialized]`, jos haluat siirtää sen Inspectorista ajoympäristöön. `prop.GetRootTransform()` ja `prop.GetRootObject()` ovat isäntäkutsuja, joten tallenna niiden tulokset metodissa `Start` uudelleenkäyttöä varten.

Anna verkossa jaetun tilan ohjausvastuu esineen maailmaan tuoneelle pelaajalle. Muiden peliasiakkaiden tulee tarkistaa lähettäjä ennen kuin ne käyttävät saapuvaa viestiä. Katsojan kopio esineestä voi latautua paljon myöhemmin kuin sen tuoneen pelaajan kopio, joten pyydä nykyinen tila tältä pelaajalta metodissa `Start`.

## Tavalliset virheet

Esineen tila katoaa, kun esine poistuu maailmasta. Uudelleen tuotu esine saa uuden virtuaalikoneen, eikä esineillä ole tallennusrajapintaa.

`OnPropSpawned` laukeaa jokaiselle tällä peliasiakkaalla maailmaan tuodulle esineelle. Käytä metodia `Start`, kun haluat reagoida oman esineesi käynnistymiseen.

Vain maailmoissa käytettävät kutsut palauttavat esineessä oletusarvot ilman poikkeusta, joten virhe voi jäädä huomaamatta. Tarkista [maailman kontekstiesimerkkien](../world/index.md) luettelo ennen kuin sovitat maailman koodia esineeseen. `[DefaultExecutionOrder]` määrittää vain saman virtuaalikoneen WASM-käyttäytymiskomponenttien keskinäisen järjestyksen. Sillä ei voi ajoittaa skriptiä suhteessa Unityyn.

## Tämän oppaan esimerkit

[Nopanheittimessä](/wasm/examples/prop/dice-roller/) esineen maailmaan tuonut pelaaja heittää noppaa, kaikki näkevät saman tuloksen ja myöhemmin saapuvat katsojat pyytävät nykyisen silmäluvun.

## Katso myös

[Käyttöoikeudet](/wasm/permissions/) kuvaa käyttöoikeusmallin, [Tapahtumat](/wasm/events/#prop-events) esineiden tapahtumien allekirjoitukset ja [Verkkoliikenne](/wasm/networking/) omistajan ohjaamat toteutustavat. Sidontojen tarkat nimet löydät [CVR:n isäntäfunktioista](/wasm/api/cvr-bindings/#prop).
