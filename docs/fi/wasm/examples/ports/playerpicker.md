---
title: PlayerPickerin WASM-sovitus
description: PlayerPicker on CVR WASM -sovitus Reimajon VRChat Udonille tekemästä PickingAvatarsUpista. Nostettavan pelaajan oma skripti siirtää pelaajaa nostajan perässä verkkoviestien perusteella.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Alkuperäinen skripti tarkistaa, kuinka lähellä käsi on toisen pelaajan avatarin luita, ja nostaa pelaajan teleporttaamalla tämän origon joka ruudulla. CVR WASMissa kukin peliasiakas saa liikuttaa vain omaa paikallista pelaajaansa. Siksi sovituksessa nostajan skripti ilmoittaa otteesta kaikille verkkoviestillä. Kun viesti saapuu nostettavan pelaajan peliasiakkaalle, siellä toimiva skripti siirtää paikallista pelaajaa kohti nostajaa. Ulospäin liike näyttää nostolta, ja kumpikin peliasiakas toimii omien oikeuksiensa rajoissa.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| Ominaisuus | Toimivuus sovituksessa |
| --- | --- |
| Lähimmän pelaajan haku säteen sisältä | Kyllä, `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Nostettavan pelaajan liikuttaminen | Kyllä, viestin välityksellä. Kohde liikuttaa itseään metodilla `LocalPlayer.CharacterController.SetPosition()`. |
| Sallittujen luettelo | Kyllä, pilkuilla eroteltu käyttäjätunnisteluettelo |
| Käden ja luun etäisyyden tarkistus | Ei. Muiden avatarien luut ovat skriptin ulottumattomissa, joten arvio perustuu katselupisteeseen. |
| Vanha keinotekoisen maan tuki | Ei, CVR ei tarvitse sitä. |
| Runsas lokitus ja tapahtumaliikenne | Jätetty pois. |

## Sovituksen toteutus [#port-strategy]

Otteen alkamisesta ja päättymisestä ilmoitetaan eri verkkoviesteillä.

| Viestitunniste | Viestin sisältö | Suunta | Vaikutus vastaanottajalla |
| --- | --- | --- | --- |
| `MSG_HOLD` | Kohteen verkkotunniste | Nostajalta kohteelle | Kohde asettaa `beingHeld = true` ja alkaa liikkua kohti nostajaa. |
| `MSG_RELEASE` | Kohteen verkkotunniste | Nostajalta kohteelle | Kohde asettaa `beingHeld = false` ja lakkaa seuraamasta nostajaa. |

Nostettavan pelaajan peliasiakkaalla `LateUpdate` siirtää paikallisen pelaajan joka ruudulla nostajan Transform-komponentin osoittamaan paikkaan. Metodi nollaa ensin pelaajan nopeuden ja kutsuu sitten metodeja `SetPosition` ja `SignalDiscontinuity`. Koska siirron tekee vain nostettavan pelaajan oma peliasiakas, siirto ei edellytä oikeutta liikuttaa toisen peliasiakkaan pelaajaa.

## Peliasiakkaan oikeus liikuttaa pelaajaa [#why-the-inversion-matters]

Alkuperäisessä toteutuksessa nostajan skripti tekee siirron, mutta CVR:ssä `LocalPlayer.CharacterController` liikuttaa vain kutsun suorittavan peliasiakkaan paikallista pelaajaa. Käytä samaa viestimallia aina, kun yhden pelaajan toiminnan on tarkoitus liikuttaa toista. Viestimallia käsitellään tarkemmin sivulla [Verkkoliikenne](../../networking.md).

## Käyttöönotto [#wiring]

1. Lisää `PlayerPicker` tarttumiseen käytettävälle laukaisualueelle tai kädessä pidettävän propin juuriobjektiin.
2. Kytke CCK:n painike tai laukaisualue kutsumaan metodeja `OnGrabClicked()` ja `OnReleaseClicked()`.
3. Vastaanottavalle puolelle ei tarvita erillistä kytkentää, sillä maailmaskripti suoritetaan jokaisella peliasiakkaalla. Nostettavan pelaajan oma `PlayerPicker` ottaa viestin vastaan ja liikuttaa paikallista pelaajaa.
4. Jätä `whitelist` tyhjäksi, jos kaikki pelaajat saavat osallistua, tai anna sallittujen pelaajien käyttäjätunnisteet pilkuilla erotettuina. Luettelon tarkistus käyttää metodia `GetUserId()`, joka palauttaa pelkistä nollista koostuvan GUID-tunnisteen, ellei käyttäjä ole myöntänyt maailmalle käyttöoikeutta `AccessUserIdentity`. Pyydä oikeus kerran käynnistyksen yhteydessä (katso [Maailman käyttöoikeudet](../../world-permissions.md)) tai jätä luettelo tyhjäksi.

## Lähdekoodi [#source]

Skriptin koko lähdekoodi on tiedostossa [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
