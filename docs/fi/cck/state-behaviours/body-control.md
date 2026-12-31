---
title: "BodyControl"
description: "Tilatoiminto, joka ottaa paikallisen pelaajan pään, lantion, käsivarsien, jalkojen ja liikkumisen IK:n käyttöön tai pois käytöstä Animatorin tilaan siirryttäessä tai siitä poistuttaessa."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

BodyControl siirtää kehonosan ohjauksen seurantalaitteilta avatarin animaatiolle. Tilaan siirryttäessä tai siitä poistuttaessa tilatoiminto asettaa paikallisen pelaajan kehonosan IK-painon. Näin eleanimaatio voi liikuttaa käsivarsia, istuma-asento pitää jalat paikoillaan ja tanssianimaatio estää automaattisen askelluksen. Palauta paino myöhemmässä tilassa tai poistumistehtävissä, jotta kehonosa seuraa jälleen seurantatietoja.

## Kentät [#fields]

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | tyhjä | Tilaan siirryttäessä suoritettavat tehtävät. |
| `ExitTasks` | `List<BodyControlTask>` | tyhjä | Tilasta poistuttaessa suoritettavat tehtävät. |

Sama kehonosa voi esiintyä kummassakin luettelossa enintään kerran. Editori tarjoaa vain luettelosta vielä puuttuvat kehonosat ja poistaa päällekkäiset merkinnät.

## Tehtävän kentät [#task-fields]

Kummankin luettelon jokaisessa tehtävässä on seuraavat kentät.

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kehonosa: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` tai `Locomotion`. |
| `targetWeight` | `float` (0:sta 1:een) | `1` | Asetettava IK-paino. Inspectorissa kenttä näkyy avattavana luettelona, jossa Enabled kirjoittaa arvon `1` ja Disabled arvon `0`. |
| `transitionDuration` | `float` | `0` | Kenttä ei ole käytössä nykyisessä peliversiossa. |
| `isBlend` | `bool` | `false` | Varattu editorissa piilotetulle sekoitustilalle. Nykyisessä peliversiossa tehtävällä ei ole vaikutusta, jos `isBlend` on käytössä. |

## Kehonosakohtaiset vaikutukset [#what-each-part-controls]

Painot tallennetaan paikalliselle pelaajalle, ja IK-järjestelmä lukee ne joka ruudulla. Kehonosa seuraa seurantalaitettaan vain, kun kyseisen kehonosan seuranta on käytössä ja sen paino on nollaa suurempi. Painolla `0` kehonosaa ohjaa animaatio.

| Kohde | Vaikutus painolla `0` |
| --- | --- |
| `Head` | Pää ei enää seuraa VR-laseja IK:n avulla. |
| `Pelvis` | Lantio ei enää seuraa seurantalaitettaan. |
| `LeftArm`, `RightArm` | Käsivarsi ei enää kurota ohjainta kohti. |
| `LeftLeg`, `RightLeg` | Jalka ei enää seuraa jalkaterän seurantalaitetta. |
| `Locomotion` | Automaattinen askellus poistuu käytöstä, joten jalkaterät pysyvät animaation määräämissä paikoissa. |

## Tilaan saapuminen ja siitä poistuminen [#enter-and-exit]

Tehtävät suoritetaan luettelon järjestyksessä tilaan siirryttäessä tai siitä poistuttaessa, ja paino muuttuu heti. Tilan päättyminen ei itsessään palauta painoja. Käytöstä poistettu kehonosan seuranta pysyy siis pois käytöstä, kunnes toinen tehtävä tai skripti ottaa sen uudelleen käyttöön. Peli palauttaa kaikille painoille arvon `1`, kun avatar poistetaan käytöstä esimerkiksi avatarin vaihdon yhteydessä. Edellisen avatarin painot eivät siten jää voimaan seuraavassa avatarissa.

Lua-skriptit voivat asettaa samat painot [Player API:n](/lua/api/player-api) metodeilla `SetBodyControl...Weight`. Viimeksi kirjoitettu arvo jää voimaan.

## Synkronointisäännöt [#sync-rules]

BodyControl toimii vain, kun sen Animator on paikallisen pelaajan alla objektihierarkiassa eli pelaajan omassa avatarissa tämän omalla peliasiakkaalla. Muiden pelaajien peliasiakkailla tilatoiminto tarkistaa ehdon ensimmäisellä suorituskerralla eikä sen jälkeen tee mitään. Muut pelaajat näkevät silti vaikutuksen, sillä toiminto muuttaa avatarin asentoa paikallisella peliasiakkaalla ja juuri tämä asento välittyy muille. Tilatoiminto on aina paikallinen, joten sillä ei ole Local Only -asetusta.

## Avatarit, propit ja maailmat [#avatars-props-and-worlds]

| Sisältö | Toimiiko |
| --- | --- |
| Avatarit | Kyllä, avatarin käyttäjällä avatarin pääasiallisessa tai missä tahansa muussa Animator-komponentissa. |
| Propit | Ei. Propin Animator ei sijaitse paikallisen pelaajan alla objektihierarkiassa. |
| Maailmat | Ei. Muuta painoja maailmasta Luan [Player API:n](/lua/api/player-api) kautta. |
