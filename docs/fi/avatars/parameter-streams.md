---
title: "Parametrivirrat"
description: "Kaikki CVR Parameter Stream -tyypit, tallennetut numerotunnisteet, luettavat arvot ja vaihteluvälit, käsittelytavat sekä toiminta avatarissa."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

[CVR Parameter Stream](/cck/components/cvr-parameter-stream) välittää pelistä ajantasaisia tietoja, kuten kellonajan, mikrofonin mykistystilan, verkkoviiveen tai Rigidbody-komponentin nopeuden, Animator-parametreihin ilman skriptausta. Tällä sivulla luetellaan kaikki parametrivirran tietolähteet, niiden CCK:n tallentamat numeeriset tunnisteet, luettavat arvot ja niiden vaihteluvälit sekä käsittelytavat. Komponentin omalla sivulla kuvataan kentät, päivityksen ehdot ja kunkin lähderyhmän tarvitsemat muut komponentit.

## Parametrivirrat avatarissa [#streams-on-an-avatar]

Avatarin parametrivirta toimii vain avatarin käyttäjän omassa kopiossa. Peli poistaa sen muiden pelaajien kopioista latauksen yhteydessä. Avatarilla Inspector-ikkunassa on kaksi lähtövaihtoehtoa.

| Output | Kirjoituskohde | Näkyy muille pelaajille |
| --- | --- | --- |
| Avatar Animator | Avatarin oman `Animator`-komponentin parametri, samaa kirjoitustoimintoa käyttäen kuin Advanced Settings -valikko | Kyllä, jos parametrille on varattu paikka synkronointidatassa |
| Sub Animator | Avatarin toisen `Animator`-komponentin parametri, suoraan kirjoitettuna | Ei |

Avatar Animator -lähtö noudattaa [parametrien asettamisen sääntöjä](/avatars/parameter-setters/). Ydinparametrit ohitetaan, arvo muunnetaan parametrin tyyppiin ja se välittyy muille pelaajille vain, jos parametrille on varattu paikka synkronointidatassa ([AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/)). Aloita parametrin nimi merkillä `#`, kun arvon pitää näkyä vain avatarin käyttäjälle, esimerkiksi kun parametri ohjaa käyttäjän omaa mikrofonin mykistyskuvaketta.

Koska avatarin parametrivirta toimii vain käyttäjän peliasiakkaassa, paikallisen pelaajan tietoja lukevat lähteet käyttävät aina avatarin käyttäjän tietoja. Propissa ja maailmassa kukin peliasiakas käyttää omia arvojaan, ellei jokin komponentin päivitysehdoista estä päivitystä. Propin Local Ping näyttää siis kullekin katsojalle tämän oman verkkoviiveen.

Useimmat tietolähteet päivittyvät jokaisella ruudulla. CVR Variable Buffer -komponenttiin kirjoittavat merkinnät päivittyvät vain hitaalla päivitysvälillä, noin kaksi kertaa sekunnissa.

## Aika [#time]

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `0` | Time Seconds | Paikallinen kellonaika sekunteina vuorokauden alusta, millisekunnit murto-osana. |
| `10` | Time Seconds Utc | Sama kellonaika UTC-ajassa. |

## VR-lasit, peli-ikkunan kohdistus ja zoomaus [#headset-focus-and-zoom]

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `20` | Device Mode | VR-tilassa `1`, työpöytätilassa `0`. |
| `30` | Headset On Head | `1`, kun VR-lasien lähestymisanturi havaitsee, että lasit ovat pelaajan päässä. |
| `31` | Game Focused | `1`, kun kohdistus on peli-ikkunassa. |
| `40` | Zoom Factor | Työpöytätilan nykyinen zoomaus. Arvo on `0` ilman zoomausta ja muuttuu pehmeästi arvoon `0.5` oletuszoomauksella. Hiiren rullan käyttö zoomauksen aikana muuttaa arvoa välillä `0` ja `0.9`. |
| `50` | Zoom Factor Curve | Sama arvo kuin Zoom Factor. |
| `130` | Time Since Headset Removed | VR-lasien riisumisesta kuluneet sekunnit, `0`, kun lasit ovat päässä. |
| `131` | Time Since Game Unfocused | Peli-ikkunan kohdistuksen menetyksestä kuluneet sekunnit, `0`, kun kohdistus on peli-ikkunassa. |
| `132` | Time Since AFK | Poissaolotilan alkamisesta kuluneet sekunnit, `0`, kun pelaaja ei ole poissaolotilassa. |

## Silmät ja huulisynkronointi [#eyes-and-lip-sync]

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Avatarin vasemman silmän katselusuunta sisään- ja ulospäin (X) sekä alas ja ylös (Y), välillä `-1` ja `1` silmän liikkeen kulmarajoihin suhteutettuna. |
| `80`, `90` | Eye Movement Right X, Right Y | Samat arvot oikealle silmälle. |
| `100`, `110` | Eye Blinking Left, Right | Kyseisen silmän sulkeutumisaste välillä `0` ja `1`. |
| `120` | Viseme Level | Pelaajan huulisynkronoinnin äänenvoimakkuus, sama arvo kuin ydinparametrissa `VisemeLoudness`. |

## Avatar ja paikallinen pelaaja [#avatar-and-local-player]

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Sekunnit siitä, kun peli viimeksi asetti pelaajalle kehon. Aika alkaa avatarin latauduttua, mutta myös jokaisen avatarin vaihdon alussa käytettävästä varahahmosta ja Lookalikesta, kun se puetaan esikatselua varten. Omalla avatarilla laskenta alkaa kyseisen avatarin latauduttua. Propissa ja maailmassa laskenta alkaa alusta heti avatarin vaihdon alkaessa, joten pieni arvo ei takaa, että uusi avatar on valmis. |
| `150` | Local World Download Percentage | Latauksen eteneminen välillä `0` ja `1`, kun peli lataa maailmaa, johon pelaaja liittyy, muulloin `0`. |
| `160` | Local FPS | Kuvataajuus edellisen ruudun keston perusteella. |
| `170` | Local Ping | Nykyinen verkkoviive instanssin pelipalvelimelle, `0`, kun yhteyttä ei ole. |
| `180` | Local Player Count | Instanssissa olevien pelaajien määrä, paikallinen pelaaja mukaan lukien. |
| `190` | Local Time Since First World Join | Sekunnit siitä, kun pelaaja liittyi istunnon ensimmäiseen maailmaan. |
| `200` | Local Time Since World Join | Sekunnit siitä, kun pelaaja liittyi nykyiseen maailmaan. |
| `210` | Local Player Muted | `1`, kun pelaajan mikrofoni on mykistetty tai tekstistä puheeksi -toiminto valmistelee tai toistaa pelaajan viestiä. |
| `220` | Local Player Hud Enabled | `1`, kun HUD näkyy. |
| `230` | Local Player Nameplates Enabled | `1`, kun muiden pelaajien nimikyltit näkyvät. |
| `240` | Local Player Height | Pelaajan Player Height -asetuksen arvo metreinä jaettuna luvulla `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Kyseisen käden ohjainta vastaava numero. Vaihtoehdot on lueteltu komponentin sivulla. |
| `260` | Local Player Full Body Enabled | `1`, kun koko kehon seuranta on käytössä. |
| `265` | Local Player Eye Tracking | `1`, kun peli saa pelaajan silmänseurantatietoja. |
| `266` | Local Player Mouth Tracking | `1`, kun peli saa pelaajan suunseurantatietoja. |
| `400` | Avatar Height | Avatarin katselupisteen (silmien) korkeus metreinä, skaalaus mukaan lukien. |
| `401` | Avatar Upright | Pelaajan nykyinen katselukorkeus jaettuna seisten mitatulla korkeudella, välillä `0` ja `1`. Arvo pienenee pelaajan kyykistyessä, käydessä makuulle tai kallistuessa. |

## Kädet ja ohjaussyötteet [#hands-and-input]

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Liipaisimen painalluksen voimakkuus välillä `0` ja `1`. Vasemman liipaisimen arvo on työpöytätilassa aina `0`. |
| `290`, `300` | Grip Left Value, Grip Right Value | Tarttumispainikkeen painalluksen voimakkuus välillä `0` ja `1`. Vasemman painikkeen arvo on työpöytätilassa aina `0`. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1`, kun pelaaja pitää kyseisellä kädellä kiinni objektista. Työpöytätilassa oikean käden arvo kertoo, pitääkö pelaaja kiinni objektista, ja vasemman käden arvo pysyy arvossa `0`. |
| `1000` ... `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Pelaajan ajoneuvon ohjaussyötteet. |
| `1100`, `1101` | Input Movement X, Y | Pelaajan liikesyöte sivusuunnassa (X) ja eteenpäin (Y). |
| `1110`, `1111` | Input Look X, Y | Pelaajan katselusuuntaa ohjaavat käsittelemättömät syötteet. |
| `1120` | Input Jump | `1`, kun hyppypainiketta pidetään painettuna. |
| `1150`, `1151` | Input Gesture Left, Right | Kyseisen käden ele, sama arvo kuin parametreissa `GestureLeft` ja `GestureRight` (katso [Käsieleet](/avatars/hand-gestures/)). |

## Transform [#transform]

Arvot luetaan CVR Parameter Stream -komponentin oman GameObjectin Transform-komponentista.

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `500` ... `502` | Transform Global Position X, Y, Z | Sijainti maailmakoordinaatistossa. |
| `510` ... `512` | Transform Global Rotation X, Y, Z | Euler-kulmat maailmakoordinaatistossa välillä `0` ja `360`. |
| `513` ... `515` | Transform Global Scale X, Y, Z | Skaala maailmakoordinaatistossa (likimääräinen). |
| `520` ... `522` | Transform Local Position X, Y, Z | Sijainti paikallisessa koordinaatistossa. |
| `530` ... `532` | Transform Local Rotation X, Y, Z | Euler-kulmat paikallisessa koordinaatistossa välillä `0` ja `360`. |
| `533` ... `535` | Transform Local Scale X, Y, Z | Paikallinen skaala. |

## Nestealueet [#fluid-volumes]

Avatarissa arvot luetaan avatarin käyttäjästä. Propissa ne luetaan parametrivirran GameObjectissa tai ylempänä samassa objektihierarkiassa olevasta [Physics Influencer](/cck/components/physics-influencer) -komponentista.

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1`, kun pelaaja on hartioita myöten nesteessä (avatar) tai kun prop on nesteessä. |
| `601` | Fluid Volume Depth | Pelaajan tai propin syvyys nesteessä. |
| `602` | Fluid Volume Time Since Entered | Nestealueelle saapumisesta kuluneet sekunnit. |
| `603` | Fluid Volume Time Since Exit | Nestealueelta poistumisesta kuluneet sekunnit. |

## Instanssi ja valikot [#instance-and-menus]

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `1400` | Current Instance Type | Instanssin yksityisyystyyppi numerona. Vaihtoehdot on lueteltu komponentin sivulla. |
| `1401` | Is Private Instance | `1` yksityisessä instanssissa. |
| `1402` | Is Public Instance | `1`, kun instanssi ei ole yksityinen. |
| `1403` | Is Group Instance | `1` ryhmäinstanssissa. |
| `3000` | Is Any Menu Open | `1`, kun jokin pelin valikko on auki. |
| `3001` | Is Main Menu Open | `1`, kun Main Menu on auki. |
| `3002` | Is Quick Menu Open | `1`, kun Quick Menu on auki. |
| `10000` | ChatBox Is Typing | `1`, kun pelaajan kirjoittamisen ilmaisin näkyy. |

## Fysiikka, ajoneuvot, taistelu ja navigointi [#physics-vehicles-combat-and-navigation]

Kukin näistä lähteistä lukee tietoja parametrivirran GameObjectissa tai ylempänä samassa objektihierarkiassa olevasta komponentista. Ilman tarvittavaa komponenttia arvo pysyy arvossa `0`.

| Tunniste | Nimi Inspector-ikkunassa | Tietolähde | Arvo |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Nopeus metreinä sekunnissa. |
| `1601` ... `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Nopeusvektori maailmakoordinaatistossa. |
| `1604` ... `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Nopeusvektori Rigidbody-komponentin paikallisessa koordinaatistossa. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Nopeusvektorin muutoksen suuruus sekunnissa. |
| `1611` ... `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Kiihtyvyys maailmakoordinaatistossa. |
| `1614` ... `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Kiihtyvyys paikallisessa koordinaatistossa. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Nopeus eteenpäin. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Nopeuskerroin. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1`, kun vähintään yksi pyörä koskettaa maata. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1`, kun kyseinen pyörä koskettaa maata. |
| `1721` | WheelController/RPM | CVR Wheel Controller | Kyseisen pyörän pyörimisnopeus kierroksina minuutissa. |
| `1800` ... `1802` | Current Health, Current Armor, Current Shield | Avatarilla maailman [Combat System](/cck/components/combat-system), propilla [Object Health](/cck/components/object-health) | Terveyden, panssarin tai suojakilven nykyinen määrä. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Nopeus. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Reitillä jäljellä oleva matka. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1`, kun agentilla on reitti. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1`, kun agentti on Off-Mesh Linkillä. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Nykyisen linkin tyyppi, kun linkki on aktiivinen. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1`, kun kyseinen jalka koskettaa maata. |

## Omistaja, siemenluvut ja pelaajavärit [#owner-seeds-and-player-colours]

Nämä lähteet toimivat avatareissa ja propeissa. Maailmassa arvoksi jää `0`. Omistaja on avatarin käyttäjä tai propin maailmaan tuonut pelaaja.

| Tunniste | Nimi Inspector-ikkunassa | Arvo |
|----|----------------|-------|
| `90000` | Seed Owner | Omistajan käyttäjätunnisteen CRC32, sama luku kaikissa peliasiakkaissa. |
| `90001` | Seed Instance | Propin instanssitunnisteen CRC32. Vain propeissa. |
| `90010` | Is Owner | `1` paikallisen pelaajan maailmaan tuomissa propeissa, `0` muiden pelaajien propeissa. Avatarilla arvo on aina `1`, koska parametrivirta toimii vain avatarin käyttäjän kopiossa. |
| `90100` ... `90102` | Owner Primary Color R, G, B | Omistajan ensisijainen pelaajaväri, kanavakohtainen arvo välillä `0` ja `1`. |
| `90103` ... `90105` | Owner Secondary Color R, G, B | Omistajan toissijainen väri. |
| `90106` ... `90108` | Owner Emission Color R, G, B | Omistajan emissioväri. Ensisijaista väriä käytetään, jos omistaja on valinnut sen emissiovärikseen, muulloin käytetään toissijaista väriä. |

CRC32 on kokonaisluku, jonka arvo on enintään noin 4,3 miljardia. Liukuluku pystyy esittämään kokonaisluvut tarkasti vain noin 16,7 miljoonaan asti, ja puolet CRC32-arvoista ei mahdu lainkaan Int-parametriin. Käytä siksi siemenlukujen kanssa alla kuvattua `Mod`-käsittelytapaa, joka laskee kokonaisluvuilla. Seed Owner yhdessä `Mod`-käsittelytavan ja vakioarvon `4` kanssa antaa kullekin pelaajalle pysyvän arvon väliltä `0` ja `3`. Jos omistaja ei ole instanssissa, lähteet palauttavat ChilloutVR:n oletusvärit.

## Käsittelytavat [#application-modes]

Kukin merkintä yhdistää tietolähteen arvon vakioarvoon (Static Value) tai kohteen nykyiseen arvoon ennen kirjoitusta.

| Tunniste | Käsittelytapa | Tulos |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1`, kun `value` on käsittelytavan mukaan pienempi, enintään yhtä suuri, yhtä suuri, vähintään yhtä suuri tai suurempi kuin `static`, muulloin `0` |
| `141` | Mod | `value % static`, jossa käytetään luvun `static` itseisarvoa, kuitenkin vähintään arvoa `0.0001`. Seed Owner- ja Seed Instance -lähteillä lasketaan kokonaislukujen jakojäännös luvun `static` itseisarvolla, josta on poistettu murto-osa ja jonka arvo on vähintään `1`. |
| `151` | Pow | `value` potenssiin `static` |

CCK näyttää Static Value -kentän vain käsittelytavoilla, joiden tunnisteen viimeinen numero on `1`. Neljä `Current`-käsittelytapaa lukevat kohteen nykyisen arvon jokaisella päivityksellä. Avatar Animator lukee avatarin oman parametrin (totuusarvon numerona `1` tai `0`), `Animator` nimetyn parametrin liukulukuarvon, Variable Buffer puskurin arvon ja mukautettu liukulukukenttä synkronoidun arvon. Ennen buildia 27541677 (2026-12-20) `Animator`-kohteilta luettiin aina `0`, ja SubtractWithCurrent luki arvon `0` kaikilla kohdetyypeillä.
