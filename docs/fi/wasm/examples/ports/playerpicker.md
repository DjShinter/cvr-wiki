---
title: PlayerPickerin WASM-sovitus
description: CVR WASM -sovitus Reimajon PickingAvatarsUp-skriptistä (VRChat Udon), jossa nostettava pelaaja seuraa nostajaa verkkoviestien perusteella oman skriptinsä liikuttamana.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "ab777a346efd"
---

Alkuperäinen toteutus nostaa toisen pelaajan ilmaan tarkistamalla käden etäisyyden tämän avatarin luihin ja teleportoimalla pelaajan origon joka ruudulla. CVR WASMissa kukin peliasiakas voi liikuttaa vain omaa paikallista pelaajaansa, joten sovituksessa vastuu siirrosta annetaan nostettavan pelaajan skriptille. Nostaja lähettää kaikille verkkoviestin siitä, että pelaaja on otteessa. Nostettavan pelaajan oma skripti siirtää paikallista pelaajaa kohti nostajaa. Näin toteutus noudattaa turvallisuusrajoja ja näyttää edelleen siltä, että nostaja kantaa toista pelaajaa.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| Ominaisuus | Toimivuus sovituksessa |
| --- | --- |
| Lähimmän pelaajan haku määritetyltä säteeltä | Kyllä, `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Nostettavan pelaajan liikuttaminen | Kyllä, viestin avulla. Kohde liikkuu itse metodilla `LocalPlayer.CharacterController.SetPosition()`. |
| Sallittujen pelaajien luettelo | Kyllä, pilkuilla erotetut käyttäjätunnisteet |
| Käden ja luun välisen etäisyyden tarkistus | Ei, muiden pelaajien luita ei voi käsitellä. Etäisyys arvioidaan katselupisteen avulla. |
| Aiemman keinotekoisen alustan tuki | Ei, CVR ei tarvitse sitä. |
| Runsas lokitus ja tapahtumaliikenne | Ei, jätetty pois sovituksesta. |

## Sovituksen toteutus [#port-strategy]

Sovitus käyttää kahta verkkoviestiä.

| Viestitunniste | Viestin sisältö | Suunta | Vaikutus vastaanottajalla |
| --- | --- | --- | --- |
| `MSG_HOLD` | Kohteen verkkotunniste | Nostajalta kohteelle | Kohde asettaa `beingHeld = true` ja alkaa liikuttaa itseään. |
| `MSG_RELEASE` | Kohteen verkkotunniste | Nostajalta kohteelle | Kohde asettaa `beingHeld = false` ja lopettaa itsensä liikuttamisen. |

Nostettavan pelaajan peliasiakkaalla `LateUpdate` siirtää paikallisen pelaajan joka ruudulla `PlayerPicker`-objektin sijaintiin (ensin nopeus nollataan ja sitten kutsutaan metodeja `SetPosition` ja `SignalDiscontinuity`). Siirto tapahtuu vain tällä peliasiakkaalla, joten siihen ei tarvita ohjausvastuuta toisen peliasiakkaan pelaajasta.

## Pelaajan siirtovastuu [#why-the-inversion-matters]

Alkuperäisessä toteutuksessa siirron tekee nostajan skripti. CVR:ssä `LocalPlayer.CharacterController` kuitenkin liikuttaa vain metodikutsun suorittavan peliasiakkaan pelaajaa. Toteuta samalla periaatteella kaikki toiminnot, joissa yksi pelaaja liikuttaa toista. Viestien toimintamallia kuvataan tarkemmin sivulla [Verkkoliikenne](../../networking.md).

## Käyttöönotto [#wiring]

1. Lisää `PlayerPicker` maailmassa olevaan objektiin, jota nostaja kantaa. Esimerkiksi `CVR Pickup Object` ja `CVR Object Sync` sopivat tähän. Nostettavan pelaajan oma peliasiakas siirtää pelaajan joka ruudulla objektin sijaintiin. Objektin on siis liikuttava kaikilla peliasiakkailla, mistä Object Sync huolehtii kantamisen aikana.
2. Lisää samaan objektiin `CVR Interactable` (tai käytä käyttöliittymän `Button`-komponenttia) ja kytke yhden toiminnon Method Call kutsumaan metodia `PlayerPicker.OnGrabClicked` ja toisen metodia `OnReleaseClicked`, esimerkiksi On Pickup Use Down- ja On Pickup Use Up -laukaisimilla. Jätä Broadcast Type -asetuksen arvoksi Local Not Networked, jotta kutsut suoritetaan vain nostajan peliasiakkaalla.
3. Vastaanottajalle ei tarvita lisäkytkentöjä. Maailmaskripti toimii kaikilla peliasiakkailla, joten kohteen oma `PlayerPicker` vastaanottaa viestin ja liikuttaa paikallista pelaajaa.
4. Salli kaikki pelaajat jättämällä `whitelist` tyhjäksi tai täytä kenttään sallitut käyttäjätunnisteet pilkuilla erotettuina. Luettelon tarkistus käyttää metodia `GetUserId()`, joka palauttaa pelkistä nollista koostuvan GUID-tunnisteen, ellei käyttäjä ole myöntänyt maailmalle käyttöoikeutta `AccessUserIdentity`. Pyydä oikeus kerran käynnistyksen yhteydessä (katso [Maailman käyttöoikeudet](../../world-permissions.md)) tai jätä luettelo tyhjäksi.

## Testaus [#test-it]

Nostamiseen käytetään maailmaskriptiä ja tarvitaan kaksi pelaajaa. Lähetä maailma ja liity siihen kahdella peliasiakkaalla. Pidä `PlayerPicker`-objektia toisen pelaajan pään lähellä, enintään `Grab Radius` -asetuksen määrittämällä etäisyydellä (oletus 1 m), ja paina tarttumispainiketta. Etäisyys mitataan objektista. Toinen peliasiakas siirtää oman pelaajansa objektin kohdalle joka ruudulla, joten pelaaja seuraa mukana, kun objektia kannetaan. Paina irrotuspainiketta, jolloin seuraaminen loppuu. Jos `whitelist` on täytetty, tarkista, ettei luettelon ulkopuolinen pelaaja voi nostaa ketään.

## Lähdekoodi [#source]

Skriptin koko lähdekoodi löytyy tiedostosta [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
