---
title: "Animator Driver (tilatoiminto)"
description: "Tilatoiminto, joka asettaa, kopioi, arpoo tai laskee Animator-parametreja tilaan siirryttäessä tai siitä poistuttaessa."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Animator Driver suorittaa yhden luettelon parametritehtäviä Animatorin tilaan siirryttäessä ja toisen siitä poistuttaessa. Kukin tehtävä kirjoittaa yhteen parametriin vakion, toisen parametrin arvon, satunnaisluvun tai laskutoimituksen tuloksen. Käytä tilatoimintoa laskureihin, satunnaisiin odotusanimaatioihin, valikkologiikkaan ja muihin toimintoihin, jotka on suoritettava kerran tilan vaihtuessa.

[CVR Animator Driver](/cck/components/cvr-animator-driver) -komponentti liitetään GameObjectiin, ja se kopioi animoituja liukulukuarvoja muihin Animator-komponentteihin joka ruudulla. Tilatoiminto liitetään Animatorin tilaan.

## Kentät [#fields]

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | tyhjä | Tehtävät suoritetaan luettelon järjestyksessä metodissa `OnStateEnter`. Näkyy nimellä On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | tyhjä | Tehtävät suoritetaan luettelon järjestyksessä metodissa `OnStateExit`. Näkyy nimellä On Exit Tasks. |
| `localOnly` | `bool` | `false` | Ohittaa tehtävät muiden pelaajien avatarien kopioissa ja propeissa, jotka joku muu toi maailmaan. Katso [Synkronointisäännöt](#sync-rules). |

Inspector näyttää tehtävät kaavoina, esimerkiksi `Counter = Counter + 1`. Valikosta voi siirtää yksittäisen tehtävän tai kaikki tehtävät saapumisluettelosta poistumisluetteloon tai päinvastoin. Tilatoimintoa ei voi muokata Play Modessa.

## Tehtävän kentät [#task-fields]

Kukin merkintä on tyyppiä `ABI.CCK.Components.AnimatorDriverTask`.

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Kirjoitettavan parametrin tyyppi. Vaihtoehdot ovat `None`, `Float`, `Int`, `Bool` ja `Trigger`. Editori täyttää tyypin ohjaimesta parametrin valinnan yhteydessä. |
| `targetName` | `string` | tyhjä | Kirjoitettavan parametrin nimi. |
| `op` | `Operator` | `Set` | Suoritettava operaatio. Katso alla oleva taulukko. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Kunkin operandin lähde on `Static`, `Parameter` tai `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Vakio lähteelle `Static` tai pienin arvo lähteelle `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Suurin arvo lähteelle `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Lähdeparametrin tyyppi lähteelle `Parameter`. |
| `aName`, `bName`, `cName` | `string` | tyhjä | Lähdeparametrin nimi lähteelle `Parameter`. |

`Random`-operandi arpoo liukuluvun kutsulla `Random.Range(min, max)`. `Parameter`-operandi lukee totuusarvon lukuna `1` tai `0`, kokonaisluvun metodilla `GetInteger` ja liukuluvun metodilla `GetFloat`. Laukaisin ja `None` palauttavat arvon `0`.

## Operaattorit [#operators]

Tehtävä lukee aina operandin A. B luetaan kaikilla operaattoreilla paitsi `Set`, `IPart` ja `FPart`, ja C vain operaattorilla `Conditional`. Tulos säilyy liukulukuna kirjoittamiseen asti.

| Operaattori | Tulos |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (C#:n liukulukujakojäännös, joka säilyttää A:n etumerkin) |
| `Power` | A potenssiin B |
| `Log` | A:n logaritmi kantaluvulla B |
| `Equal`, `NotEqual` | `1` tai `0`, vertailu metodilla `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` tai `0` |
| `IPart` | A pyöristettynä alaspäin kokonaisluvuksi |
| `FPart` | A vähennettynä A:lla alaspäin kokonaisluvuksi pyöristettynä |
| `LogicalAnd`, `LogicalOr` | `1` tai `0`. Arvo tulkitaan todeksi, kun se on vähintään `0.5`. |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A ja B katkaistaan tyyppiin `int`, minkä jälkeen niille tehdään bittikohtainen operaatio. |
| `LeftShift`, `RightShift` | A katkaistaan tyyppiin `int`, minkä jälkeen sen bittejä siirretään B:n verran. |
| `RotateLeft`, `RotateRight` | A katkaistaan tyyppiin `int`, minkä jälkeen sen bittejä kierretään B:n ja 32:n jakojäännöksen verran. |
| `Conditional` | B, jos A on vähintään `0.5`, muuten C. |

Peliversiossa kahden operaattorin nimet ovat `LessThen` ja `MoreThen`. Operaattorit tallennetaan numeroina, joten kirjoitusasu ei vaikuta ohjaimeen.

Kirjoitettaessa totuusarvoksi tulee tosi, kun tulos on vähintään `0.5`. Kokonaislukukohteen tulos pyöristetään metodilla `Mathf.RoundToInt`. Laukaisin aktivoituu, kun tulos on vähintään `0.5`. Pienemmällä tuloksella ei ole vaikutusta laukaisimeen.

## Tilaan saapuminen ja siitä poistuminen [#enter-and-exit]

Saapumistehtävät suoritetaan järjestyksessä tilaan siirryttäessä ja poistumistehtävät vasta tilasta poistuttaessa, samoin luettelon järjestyksessä. Tehtävä lukee parametrit suoritushetkellä, joten saman luettelon myöhempi tehtävä näkee aiemman tehtävän tuloksen, jos kirjoitus tehtiin suoraan Animatoriin. Unityn Play Modessa CCK kirjoittaa tuloksen suoraan Animatoriin ilman synkronointisääntöjä.

## Synkronointisäännöt [#sync-rules]

Ensimmäisellä suorituskerralla tilatoiminto tunnistaa Animatorin luokan (katso [Tilatoiminnot](/cck/state-behaviours/)). Luokka määrää, suoritetaanko tehtävät ja miten tulos kirjoitetaan.

| Animator | Suoritusehto | Kirjoitustapa |
| --- | --- | --- |
| Oman avatarin pääasiallinen Animator | Aina | Sama `PlayerSetup.ChangeAnimatorParam`-metodi kuin valikossa. Synkronoitavat parametrit välittyvät muille pelaajille tavalliseen tapaan, ja vain luettavat parametrit ohitetaan. |
| Toisen pelaajan avatarin pääasiallinen Animator | Vain, kun Local Only on poissa käytöstä | Avatarin kopion Animator-hallinnan kautta. Kirjoitus jää paikalliselle peliasiakkaalle. |
| Propin Animator propin maailmaan tuoneella pelaajalla | Aina | Jos [CVR Spawnable](/cck/components/cvr-spawnable) -komponentilla on samanniminen synkronointiarvo, se asetetaan ja välitetään muille. Muuten kirjoitus tehdään suoraan Animatoriin. |
| Propin Animator muilla pelaajilla | Vain, kun Local Only on poissa käytöstä | Suoraan Animatoriin. Kirjoitus jää kyseiselle peliasiakkaalle. |
| Maailman Animator-komponentit ja avatarien muut Animator-komponentit | Aina. Local Only ohitetaan. | Suoraan Animatoriin jokaisella peliasiakkaalla. |

Ota Local Only käyttöön, kun tilatoiminto kirjoittaa synkronoitavaan parametriin. Omistaja laskee arvon kerran ja muut saavat sen synkronoinnin kautta, joten eri peliasiakkaat eivät kirjoita kilpailevia arvoja. Jätä asetus pois käytöstä, kun jokaisen peliasiakkaan kuuluu laskea arvo itse, esimerkiksi avatarin paikalliselle `#`-parametrille. Satunnaisoperandit arvotaan erikseen kullakin tehtävän suorittavalla peliasiakkaalla, joten tulos on sama kaikille vain, jos omistaja kirjoittaa arvotun arvon synkronoitavaan parametriin.

Avatarin muut Animator-komponentit luokitellaan ryhmään Muu. Niiden tilatoiminnot suoritetaan kaikilla peliasiakkailla Local Only -asetuksesta riippumatta, eikä kirjoitus kulje avatarin parametrien synkronoinnin kautta.

## Avatarit, propit ja maailmat [#avatars-props-and-worlds]

| Sisältö | Huomioita |
| --- | --- |
| Avatarit | Toimii avatarin käyttäjän pääasiallisessa Animatorissa täydellä synkronoinnilla. [Parametrien asettaminen](/avatars/parameter-setters) kuvaa kirjoituksen välittymisen muille pelaajille. |
| Propit | Propin maailmaan tuonut pelaaja kirjoittaa synkronointiarvot parametrin nimen perusteella. Muilla pelaajilla toiminto suoritetaan vain, kun Local Only on poissa käytöstä, ja kirjoitus jää paikalliseksi. |
| Maailmat | Toimii kaikilla peliasiakkailla. Tilatoiminto ei itse synkronoi arvoja, joten käytä lähteitä, joiden arvot ovat jo samat kaikilla peliasiakkailla. |

## Aiheesta lisää [#related]

Sama tyyppi on käytettävissä Luassa. Katso [CCK-sidonnat](/lua/api/bindings-cck).
