---
title: PlayerPicker-sovitus
description: Reimajon VRChat Udonille tekemän PickingAvatarsUpin CVR WASM -sovituksessa nostettava pelaaja seuraa nostajaa verkkoviestien perusteella.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Alkuperäinen skripti nostaa toisen pelaajan mittaamalla käden etäisyyden tämän avatarin luihin ja teleporttaamalla pelaajan origon joka ruudulla. CVR WASMissa kukin peliasiakas voi liikuttaa vain omaa paikallista pelaajaansa, joten sovitus jakaa tehtävän toisin. Nostaja lähettää kaikille viestin otteesta. Nostettavan pelaajan oma skripti liikuttaa häntä kohti nostajaa hänen peliasiakkaallaan. Pelaaja näyttää nousevan otteeseen, ja liike pysyy sallituissa rajoissa.

## Sovituksen kattavuus

| Ominaisuus | Toimivuus sovituksessa |
| --- | --- |
| Lähimmän pelaajan haku säteen sisältä | Kyllä, `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Nostettavan pelaajan liikuttaminen | Kyllä, viestin välityksellä. Kohde liikuttaa itseään metodilla `LocalPlayer.CharacterController.SetPosition()`. |
| Sallittujen luettelo | Kyllä, pilkuilla eroteltu käyttäjätunnisteluettelo |
| Käden ja luun etäisyyden tarkistus | Ei. Muiden avatarien luut ovat skriptin ulottumattomissa, joten arvio perustuu katselupisteeseen. |
| Vanha keinotekoisen maan tuki | Ei, CVR ei tarvitse sitä. |
| Runsas lokitus ja tapahtumaliikenne | Jätetty pois. |

## Sovituksen toteutus

Sovitus käyttää kahta verkkoviestiä.

| Viestitunniste | Viestin sisältö | Suunta | Vaikutus vastaanottajalla |
| --- | --- | --- | --- |
| `MSG_HOLD` | Kohteen verkkotunniste | Nostajalta kohteelle | Kohde asettaa `beingHeld = true` ja alkaa liikkua kohti nostajaa. |
| `MSG_RELEASE` | Kohteen verkkotunniste | Nostajalta kohteelle | Kohde asettaa `beingHeld = false` ja lakkaa seuraamasta nostajaa. |

Kohteen peliasiakkaalla `LateUpdate` siirtää paikallisen pelaajan joka ruudulla nostajan Transform-komponentin kohdalle. Se nollaa ensin nopeuden ja kutsuu sitten metodeja `SetPosition` ja `SignalDiscontinuity`. Liike tapahtuu kokonaan kohteen omalla peliasiakkaalla.

## Miksi kohde liikuttaa itseään

Alkuperäisessä toteutuksessa nostajan skripti liikuttaa nostettavaa pelaajaa. CVR:ssä `LocalPlayer.CharacterController` liikuttaa vain kutsun suorittavan peliasiakkaan omaa pelaajaa. Käytä samaa viestimallia aina, kun yhden pelaajan toiminnan pitää liikuttaa toista. [Verkkoliikenne](../../networking.md) kuvaa viestimallin tarkemmin.

## Kytkentä

1. Lisää `PlayerPicker` tarttumiseen käytettävään laukaisualueeseen tai kädessä pidettävän esineen juuriobjektiin.
2. Kytke CCK-painike tai laukaisualue metodeihin `OnGrabClicked()` ja `OnReleaseClicked()`.
3. Vastaanottaja ei tarvitse erillistä kytkentää. Maailman skripti toimii jokaisella peliasiakkaalla, joten kohteen oma `PlayerPicker` vastaanottaa viestin ja liikuttaa paikallista pelaajaa.
4. Salli kaikki jättämällä `whitelist` tyhjäksi tai anna käyttäjätunnisteet pilkuilla eroteltuina. Luettelon tarkistus kutsuu metodia `GetUserId()`. Se palauttaa pelkistä nollista koostuvan GUID-tunnisteen, jos käyttäjä ei ole myöntänyt maailmalle käyttöoikeutta `AccessUserIdentity`. Pyydä oikeus kerran käynnistyksessä (katso [Maailman käyttöoikeudet](../../world-permissions.md)) tai jätä luettelo tyhjäksi.

## Lähdekoodi

Koko skripti on tiedostossa [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
