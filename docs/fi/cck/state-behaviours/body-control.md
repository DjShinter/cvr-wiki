---
title: "BodyControl"
description: "Tilatoiminto, joka ottaa paikallisen pelaajan pään, lantion, käsivarsien, jalkojen ja liikkumisen IK:n käyttöön tai pois käytöstä Animatorin tilaan siirryttäessä tai siitä poistuttaessa."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl antaa avatarin animaatiolle mahdollisuuden ohjata ruumiinosaa seurannan sijaan. Tilaan siirryttäessä tai siitä poistuttaessa se asettaa paikallisen pelaajan ruumiinosan IK-painon. Näin eleanimaatio voi liikuttaa käsivarsia, istuma-asento pitää jalat paikoillaan tai tanssi estää automaattisen askelluksen. Palauta paino myöhemmässä tilassa tai poistumistehtävissä, jotta ruumiinosa seuraa taas seurantatietoa.

## Kentät [#fields]

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | tyhjä | Tehtävät suoritetaan metodissa `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | tyhjä | Tehtävät suoritetaan metodissa `OnStateExit`. |

Kukin ruumiinosa voi esiintyä luettelossa enintään kerran. Editori tarjoaa vain vielä puuttuvat vaihtoehdot, ja `OnValidate` poistaa kaksoiskappaleet.

## Tehtävän kentät [#task-fields]

Kukin merkintä on tyyppiä `ABI.CCK.Components.BodyControlTask`.

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kohde on `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` tai `Locomotion`. |
| `targetWeight` | `float` (0:sta 1:een) | `1` | Asetettava IK-paino. Inspector näyttää pudotusvalikon, jossa Enabled kirjoittaa arvon `1` ja Disabled arvon `0`. |
| `transitionDuration` | `float` | `0` | Nykyinen peliversio ei käytä kenttää. |
| `isBlend` | `bool` | `false` | Varattu editorissa piilotetulle sekoitustilalle. Nykyisessä peliversiossa tehtävällä ei ole vaikutusta, jos `isBlend` on käytössä. |

## Kohdekohtaiset vaikutukset [#what-each-part-controls]

Painot tallennetaan paikalliselle pelaajalle, ja IK-järjestelmä lukee ne joka ruudulla. Ruumiinosa seuraa seurantalaitetta vain, kun sen seuranta on käytössä ja paino on nollaa suurempi. Painolla `0` ruumiinosaa ohjaa animaatio.

| Kohde | Vaikutus painolla `0` |
| --- | --- |
| `Head` | Pää ei enää seuraa VR-laseja IK:n kautta. |
| `Pelvis` | Lantio ei enää seuraa seurantalaitettaan. |
| `LeftArm`, `RightArm` | Käsivarsi ei enää kurota kohti ohjaintaan. |
| `LeftLeg`, `RightLeg` | Jalka ei enää seuraa jalkaterän seurantalaitetta. |
| `Locomotion` | Automaattinen askellus poistuu käytöstä, joten jalkaterät jäävät animaation määräämiin paikkoihin. |

## Tilaan saapuminen ja siitä poistuminen [#enter-and-exit]

Tehtävät suoritetaan luettelon järjestyksessä, kun tilaan siirrytään tai siitä poistutaan, ja paino vaihtuu heti. Tilan päättyminen ei palauta painoja automaattisesti, joten käytöstä poistettu seuranta pysyy pois päältä, kunnes tehtävä tai skripti ottaa sen takaisin käyttöön. Peli palauttaa kaikiksi painoiksi arvon `1`, kun avatar poistetaan käytöstä esimerkiksi avatarin vaihdon yhteydessä. Näin voimaan jäänyt paino ei siirry seuraavaan avatariin.

Lua-skriptit voivat kirjoittaa samat painot [Player API:n](/lua/api/player-api) metodeilla `SetBodyControl...Weight`. Viimeksi kirjoitettu arvo jää voimaan.

## Synkronointisäännöt [#sync-rules]

BodyControl toimii vain, kun sen Animator on hierarkiassa paikallisen pelaajan alla, eli pelaajan omalla avatarilla tämän omassa peliasiakkaassa. Muiden peliasiakkaiden kopioissa tilatoiminto tarkistaa ehdon ensimmäisellä suorituskerralla eikä sen jälkeen tee mitään. Muut pelaajat näkevät vaikutuksen, sillä toiminto muuttaa paikallista asentoa, joka välitetään heille. Toiminto on aina paikallinen, joten sillä ei ole Local Only -asetusta.

## Avatarit, propit ja maailmat [#avatars-props-and-worlds]

| Sisältö | Toimiiko |
| --- | --- |
| Avatarit | Kyllä, avatarin käyttäjällä pääasiallisessa Animatorissa tai missä tahansa avatarin Animator-komponentissa. |
| Propit | Ei. Propin Animator ei ole hierarkiassa paikallisen pelaajan alla. |
| Maailmat | Ei. Muuta painoja maailmasta Luan [Player API:n](/lua/api/player-api) kautta. |
