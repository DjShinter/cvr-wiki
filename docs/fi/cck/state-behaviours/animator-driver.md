---
title: "Animator Driver (tilatoiminto)"
description: "Tilatoiminto, joka asettaa, kopioi, arpoo tai laskee Animator-parametrien arvoja tilaan siirryttäessä tai siitä poistuttaessa."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Animator Driver -tilatoiminto suorittaa luettelollisen parametritehtäviä Animatorin tilaan siirryttäessä ja toisen luettelon tilasta poistuttaessa. Kukin tehtävä kirjoittaa yhteen parametriin vakioarvon, toisen parametrin arvon, satunnaisluvun tai pienen laskutoimituksen tuloksen. Käytä tilatoimintoa laskureihin, satunnaisiin odotusanimaatioihin, valikkologiikkaan ja muihin toimintoihin, joiden kuuluu tapahtua kerran tilan vaihtuessa.

Tilatoiminto eroaa [CVR Animator Driver](/cck/components/cvr-animator-driver) -komponentista. Komponentti liitetään GameObjectiin, ja se kopioi animoitavia liukulukuarvoja muihin Animator-komponentteihin joka ruudulla. Tilatoiminto puolestaan liitetään Animatorin tilaan.

## Kentät [#fields]

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | tyhjä | Tehtävät suoritetaan luettelon järjestyksessä tilaan siirryttäessä. Näkyy nimellä On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | tyhjä | Tehtävät suoritetaan luettelon järjestyksessä tilasta poistuttaessa. Näkyy nimellä On Exit Tasks. |
| `localOnly` | `bool` | `false` | Tehtävät ohitetaan toisten pelaajien avatarien paikallisissa kopioissa ja propeissa, jotka toinen pelaaja on tuonut maailmaan. Katso [Synkronointisäännöt](#sync-rules). |

Inspector näyttää jokaisen tehtävän kaavana, esimerkiksi `Counter = Counter + 1`. Valikossa on toimintoja, joilla yksittäinen tehtävä tai kaikki tehtävät voi siirtää saapumis- ja poistumisluettelon välillä. Tilatoimintoa ei voi muokata Play Modessa.

## Tehtävän kentät [#task-fields]

Kummankin luettelon jokaisessa tehtävässä on seuraavat kentät.

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Kirjoitettavan parametrin tyyppi: `None`, `Float`, `Int`, `Bool` tai `Trigger`. Editori hakee tyypin Animator-ohjaimesta parametrin valinnan yhteydessä. |
| `targetName` | `string` | tyhjä | Kirjoitettavan parametrin nimi. |
| `op` | `Operator` | `Set` | Operaatio. Katso alla oleva taulukko. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Kunkin operandin lähde: `Static`, `Parameter` tai `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Vakio lähteelle `Static` tai pienin arvo lähteelle `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Suurin arvo lähteelle `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Lähdeparametrin tyyppi lähteelle `Parameter`. |
| `aName`, `bName`, `cName` | `string` | tyhjä | Lähdeparametrin nimi lähteelle `Parameter`. |

`Random`-operandi arpoo liukuluvun kutsulla `Random.Range(min, max)`. `Parameter`-operandi lukee Bool-parametrin arvona `1` tai `0`, Int-parametrin metodilla `GetInteger` ja Float-parametrin metodilla `GetFloat`. Trigger tai `None` lähteenä antaa arvon `0`.

## Operaattorit [#operators]

Operandi A luetaan aina. B luetaan kaikilla operaattoreilla paitsi `Set`, `IPart` ja `FPart`. C luetaan vain operaattorilla `Conditional`. Kaikki tulokset ovat liukulukuja kirjoittamiseen asti.

| Operaattori | Tulos |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (C#:n liukulukujen jakojäännös, jonka etumerkki on sama kuin A:n) |
| `Power` | A potenssiin B |
| `Log` | A:n logaritmi kantaluvulla B |
| `Equal`, `NotEqual` | `1` tai `0`, vertailu metodilla `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` tai `0` |
| `IPart` | A pyöristettynä alaspäin kokonaisluvuksi |
| `FPart` | A, josta on vähennetty A alaspäin kokonaisluvuksi pyöristettynä |
| `LogicalAnd`, `LogicalOr` | `1` tai `0`, vähintään `0.5`:n arvo tulkitaan todeksi |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A ja B muunnetaan katkaisemalla tyyppiin `int`, minkä jälkeen niille tehdään bittikohtainen operaatio |
| `LeftShift`, `RightShift` | A muunnetaan katkaisemalla tyyppiin `int`, minkä jälkeen sen bittejä siirretään B:n verran |
| `RotateLeft`, `RotateRight` | A muunnetaan katkaisemalla tyyppiin `int`, minkä jälkeen sen bittejä kierretään B:n ja 32:n jakojäännöksen verran |
| `Conditional` | B, jos A on vähintään `0.5`, muuten C |

Peliversiossa kahden operaattorin kirjoitusasu on `LessThen` ja `MoreThen`. Operaattorit tallennetaan numeroina, joten ero ei vaikuta Animator-ohjaimeen.

Tulosta kirjoitettaessa Bool-kohteen arvoksi tulee tosi, jos tulos on vähintään `0.5`. Int-kohteen arvo pyöristetään lähimpään kokonaislukuun (tasan kahden kokonaisluvun puolivälissä oleva luku, kuten `2.5`, pyöristetään parilliseen lukuun). Trigger-kohde laukeaa, kun tulos on vähintään `0.5`. Pienemmällä tuloksella ei ole vaikutusta propien tai maailmojen Animator-komponenteissa eikä avatarien muissa Animator-komponenteissa. Avatarin pääasiallisessa Animatorissa (omassa avatarissa tai toisen pelaajan avatarin paikallisessa kopiossa) pienempi tulos kuitenkin nollaa laukaisimen, jolloin asetettu laukaisin nollautuu, jos tilasiirtymä ei ole vielä käyttänyt sitä.

## Tilaan siirtyminen ja siitä poistuminen [#enter-and-exit]

Kaikki saapumistehtävät suoritetaan järjestyksessä tilaan siirryttäessä. Tämän jälkeen tilatoiminto ei tee mitään ennen tilasta poistumista, jolloin kaikki poistumistehtävät suoritetaan järjestyksessä. Tehtävät lukevat parametrit suoritushetkellään, joten saman luettelon myöhempi tehtävä lukee aiemman tehtävän kirjoittaman arvon, jos kirjoitus tehtiin suoraan Animatoriin. CCK:ssa Unityn Play Modessa tilatoiminto kirjoittaa suoraan Animatoriin ilman synkronointisääntöjä.

## Synkronointisäännöt [#sync-rules]

Ensimmäisellä suorituskerralla tilatoiminto tunnistaa, minkälaisessa Animatorissa se toimii (katso [Tilatoiminnot](/cck/state-behaviours/)). Animatorin tyyppi määrää sekä tehtävien suorittamisen että tuloksen kirjoitustavan.

| Animator | Suoritusehto | Kirjoitustapa |
| --- | --- | --- |
| Oman avatarin pääasiallinen Animator | Aina | Samalla tavalla kuin Advanced Settings -valikosta. Synkronoitavat parametrit välitetään muille pelaajille tavalliseen tapaan ja vain luettavat parametrit ohitetaan (katso [Parametrien asettaminen](/avatars/parameter-setters)). |
| Toisen pelaajan avatarin pääasiallinen Animator | Vain, kun Local Only on poissa käytöstä | Vain kyseisen avatarin paikalliseen kopioon. Kirjoitus jää paikalliselle peliasiakkaalle. |
| Propin Animator sen maailmaan tuoneen pelaajan peliasiakkaalla | Aina | Jos [CVR Spawnable](/cck/components/cvr-spawnable) -komponentin synkronointiarvolla on kyseisen parametrin nimi, synkronointiarvo asetetaan ja välitetään muille. Muuten kirjoitetaan suoraan Animatoriin. |
| Propin Animator muiden pelaajien peliasiakkailla | Vain, kun Local Only on poissa käytöstä | Suoraan Animatoriin. Kirjoitus jää kyseiselle peliasiakkaalle. |
| Maailmojen Animator-komponentit ja avatarien muut Animator-komponentit | Aina, Local Only ohitetaan | Suoraan Animatoriin jokaisella peliasiakkaalla. |

Ota Local Only käyttöön, kun tilatoiminto kirjoittaa synkronoitavaan parametriin. Omistaja laskee arvon kerran ja muut saavat sen synkronoinnin kautta, joten eri peliasiakkaat eivät kirjoita ristiriitaisia arvoja. Jätä asetus pois käytöstä, kun jokaisen peliasiakkaan kuuluu laskea arvo itse, esimerkiksi avatarin paikallisen `#`-parametrin tapauksessa. Satunnaisoperandit arvotaan erikseen kullakin tehtävän suorittavalla peliasiakkaalla, joten satunnaisarvo on sama kaikilla pelaajilla vain, jos omistaja arpoo sen synkronoitavaan parametriin.

Avatarin muut Animator-komponentit kuuluvat ryhmään "muut". Niissä tilatoiminto suoritetaan kaikilla peliasiakkailla Local Only -asetuksesta riippumatta, eikä kirjoitus koskaan kulje avatarin parametrien synkronoinnin kautta.

## Avatarit, propit ja maailmat [#avatars-props-and-worlds]

| Sisältö | Huomioita |
| --- | --- |
| Avatarit | Toimii pääasiallisessa Animatorissa avatarin käyttäjällä täydellä synkronoinnilla. Katso [Parametrien asettaminen](/avatars/parameter-setters), jossa kuvataan kirjoitetun arvon välittyminen muille pelaajille. |
| Propit | Propin maailmaan tuonut pelaaja ohjaa synkronointiarvoja parametrin nimen perusteella. Muilla pelaajilla tilatoiminto suoritetaan vain, kun Local Only on poissa käytöstä, ja kirjoitukset jäävät paikallisiksi. |
| Maailmat | Suoritetaan kaikilla peliasiakkailla. Tilatoiminto ei itse synkronoi mitään, joten määritä sen lähteiksi arvot, jotka ovat jo samat kaikilla peliasiakkailla. |

## Aiheesta lisää [#related]

Sama tyyppi on käytettävissä myös Luassa. Katso [CCK-sidonnat](/lua/api/bindings-cck).
