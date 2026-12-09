---
title: "Toissijainen liike: Dynamic Bones, Magica Cloth ja tuuli"
description: "Avatarien ja propien toissijainen liike nykyisessä peliversiossa. Dynamic Bones, Magica Cloth 1 ja 2, sisältöjen väliset törmäykset, CVRWindZone-tuuli, verkossa välitetty painovoima, nollaus teleportoinnissa ja sisältösuodattimet."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Toissijaista liikettä ovat esimerkiksi hiusten, hännän, korvien, hameen ja muun kankaan heiluminen, joustaminen ja liehuminen. ChilloutVR simuloi sitä Dynamic Bones-, Magica Cloth 1- ja Magica Cloth 2 -järjestelmillä. Avatarin tai propin latauduttua peli voi muuttaa niiden näkyvyysrajausta, välittää niihin muiden pelaajien käsien törmäykset sekä tuulen ja painovoiman tai poistaa niitä katsojan sisältösuodattimen perusteella.

## Tuetut järjestelmät [#supported-systems]

Mikään kolmesta järjestelmästä ei sisälly CCK:hon, eikä niille ole CCK-lisämoduulia. Tuo paketti projektiin Unity Asset Storesta ja käytä sen komponentteja tavalliseen tapaan. Pelissä on oma kopio kustakin järjestelmästä, ja se suorittaa sisällön serialisoidut komponentit sillä.

| Järjestelmä | Sallittu | Huomioita |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarit, propit, maailmat | Peli käyttää omaa tehtäväpohjaista toteutustaan (`Zettai.DbJobsAvatarManager`). Monijuurinen komponentti soveltaa jakautumiskäyriään kaikkiin juuriin. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarit, propit, maailmat | Toimii ilman CCK-moduulia. Mesh Cloth, Bone Cloth ja Bone Spring ovat kaikki tuettuja. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` ja paketin törmäyttimet) | avatarit, propit, maailmat | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` ja Magica Cloth 1:n tuulikomponentit sallitaan vain maailmoissa. |
| Unityn `Cloth` | vain maailmat | Poistetaan avatareista ja propeista. |

Magica Cloth 2 on erikseen ostettava maksullinen paketti. Peli viittaa siihen sen tavallisella kokoonpanonimellä `MagicaClothV2`. Tuo paketti sellaisenaan ja jätä sen kokoonpanomäärityksen nimi ennalleen. Nykyinen peliversio ei ilmoita mukana toimitettavaa Magica Cloth 2 -versiota, joten tarkista versio julkaisutiedoista ennen projektin kopion päivittämistä.

## Pelin määräämä näkyvyysrajaus [#culling-settings-the-game-enforces]

Kun avatar tai propi latautuu, peli muuttaa Magica-komponenttien kameraperusteista näkyvyysrajausta. Pelissä käytettävät asetukset voivat siksi poiketa Inspectorissa asetetuista.

| Komponentti | Oma avatar | Muut kopiot (muiden pelaajien avatarit ja kaikki propit) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Kameraperusteinen rajaus `Off` | Kameraperusteinen rajaus `Keep` (simulaatio keskeytyy piilossa), menetelmä `ManualRenderer`. Rajaukseen käytetään kankaan omia lähderenderöijiä. |
| Magica Cloth 2, Bone Cloth ja Bone Spring | Kameraperusteinen rajaus `Off` | Asetukset säilyvät. |
| Magica Cloth 1, kaikki kangassimulaatiot | Rajaustila korvataan. | Mesh Clothin rajaustila korvataan. Muiden asetukset säilyvät. |

Oman avatarin kangassimulaatio jatkuu myös, kun pelaaja katsoo muualle tai käyttää peiliä. Jos Magica Cloth 2:n Bone Cloth käyttää oletusrajaustilaa `AnimatorLinkage`, se seuraa avatarin `Animator`-komponenttia. Peli asettaa muiden pelaajien avatarien Animator-tilaksi Cull Update Transforms, joka vastaa Bone Clothin tilaa `Reset`. Simulaatio nollautuu, kun mikään sen renderöijistä ei ole näkyvissä.

Peli myös poistaa Magican oman teleportointikäsittelyn käytöstä avatareilla, koska se nollaa kangassimulaation itse. Magica Cloth 2:n `teleportMode` asetetaan pois käytöstä ja Magica Cloth 1:n `ResetAfterTeleport` tyhjennetään. Katso [Teleportointi](#teleports).

## Sisältöjen väliset törmäykset [#intercollision]

Sisältöjen välisissä törmäyksissä yhden pelaajan törmäyttimet voivat työntää toisen pelaajan Dynamic Bones- ja Magica Cloth 2 -simulaatioita. Niitä käsittelee `CVRDynamicsManager` täysin katsojan asetusten perusteella, joten avatar ei voi pakottaa niitä käyttöön tai pois käytöstä. Magica Cloth 1 ei osallistu näihin törmäyksiin.

| Asetusavain | Arvot | Arvo asetusten siirron jälkeen | Vaikutus |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | päällä, pois | päällä | Pääkytkin. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Keiden simulaatioihin paikallisen pelaajan törmäyttimet voivat osua. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Keiden törmäyttimet voivat osua paikallisen pelaajan simulaatioihin. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Kahden muun osapuolen väliset törmäykset. Arvolla `Friends` kummankin pitää olla paikallisen pelaajan kaveri. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Jaettavat törmäyttimet sen mukaan, minkä humanoidiluun alla ne ovat. |

Törmäyttimen sijainti määräytyy lähimmän humanoidiluun perusteella. Peli hakee sen nousemalla hierarkiassa enintään 20 tasoa ylöspäin. `Hands` jakaa vasemman ja oikean käden luiden alla olevat törmäyttimet. `HandAndFingers` lisää sormiluiden törmäyttimet ja `Everything` jakaa kaikki, myös ne, jotka eivät ole minkään humanoidiluun alla.

Peli käsittelee vain pelaajan avataria itse pelaajana tai kaverina. Propin asema määräytyy sen maailmaan tuoneen pelaajan kaverisuhteen mukaan, mutta itse tuotua propia ei kohdella omana eikä kaverin avatarina. Kun oletusvalintana on `Friends`, omat kädet eivät siksi vaikuta omien propien kangassimulaatioon. Se edellyttää valintaa `Everyone`.

### Käsien oletustörmäyttimet [#default-hand-colliders]

Peli huolehtii käsien toiminnasta kaikilla humanoidiavatareilla lisäämällä kummankin käden luulle Dynamic Bone -törmäyttimen ja Magica Cloth 2:n kapselitörmäyttimen, jos kyseistä tyyppiä ei löydy käden alta. Koko perustuu käden luiden mitattuihin pituuksiin. Jos käden alla on jo samantyyppinen törmäytin, peli merkitsee sen käden törmäyttimeksi ja käyttää sitä. Lisää omat käsien törmäyttimet, jos niiden kokoa on tarpeen säätää muiden pelaajien simulaatioita varten.

### Jaettavat törmäyttimet [#which-colliders-are-shared]

Dynamic Bones -törmäytin ohitetaan, jos sen `Bound` on `Inside`, kyseessä on tasotörmäytin tai sen koko ylittää arvon `0.5`. Koko lasketaan kertomalla maailmanskaalan suurin akseli suurimmalla arvolla säteestä, toisesta säteestä ja korkeudesta. Magica Cloth 2:n tasotörmäyttimiä ei jaeta.

Jos Dynamic Bone -törmäyttimen kuuluu vaikuttaa vain omiin luihin, lisää sen GameObjectin nimeen hakasulkeisiin `NIC`, esimerkiksi `HandCollider [NIC]`. Kun törmäytin käynnistyy, peli etsii kuviota `\[.*NIC.*\]` kirjainkoon huomioiden ja estää törmäyttimen käytön sisältöjen välisissä törmäyksissä. Magica Cloth 2:n törmäyttimille ei ole vastaavaa nimitunnistetta.

### Magica Cloth 2:n yleiset törmäykset [#global-collisions-for-magica-cloth-2]

Versiosta 2026.4.0 lähtien Magica Cloth 2:n sisältöjen väliset törmäykset ovat käyttäneet yhteistä törmäytinvarantoa sen sijaan, että kaikki sallitut törmäyttimet lisättäisiin jokaiseen kangassimulaatioon. Kukin simulaatio saa törmäyttimet vain niiltä avatareilta ja propeilta, joiden viitepiste on enintään kolmen metrin päässä simulaation omasta viitepisteestä. Peli päivittää varannon noin kerran sekunnissa. Tämä ehkäisee nykimistä täysissä instansseissa, kun muiden osapuolten väliset törmäykset ovat käytössä. Dynamic Bone -törmäyksillä ei ole vastaavaa etäisyysrajaa.

## Tuuli [#wind]

Pelin kaikki tuuli kulkee komponentin `ABI.CCK.Components.CVRWindZone` kautta kokoonpanossa `Assembly-CSharp.dll`. Komponentti ei kuulu CCK:hon. Maailman tai propin latauksessa peli lisää `CVRWindZone`-komponentin jokaisen löytämänsä Unityn `WindZone`-komponentin, Magica Cloth 2:n `MagicaWindZone`-komponentin ja Magica Cloth 1:n tuulikomponentin rinnalle. Se kopioi lähdekomponentin asetukset ja luo samalle objektille puuttuvat vastineet. Sama alue ohjaa sitten Unityn omaa tuulta (Terrainin puita ja muita Unityn Wind Zone -alueita lukevia kohteita), Magica Cloth 1:tä, Magica Cloth 2:ta ja Dynamic Bonesia.

Tuulilähteet sallitaan vain propeissa ja maailmoissa. Unityn Wind Zone, `MagicaWindZone` ja `CVRWindZone` eivät ole sallittuja avatareissa, joten avatar ei voi tuottaa tuulta omiin hiuksiinsa. Dynamic Bone -tuuliasetus on poistettu, joten tuuli vaikuttaa aina Dynamic Bonesiin. Katsoja voi suodattaa tuulialueet pois propeista tuulialueiden sisältösuodattimella.

| `CVRWindZone`-kenttä | Oletus | Arvoväli | Merkitys |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Arvot alla. |
| `windMain` | `5` | `0` ... `30` | Voimakkuus. |
| `windTurbulence` | `1` | `0` ... `1` | |
| `radius` | `10` | | Pallotilat. |
| `boxSize` | `(10, 10, 10)` | | Laatikkotila. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` ... `180` | Suunta suuntaavissa tiloissa suhteessa objektiin. |
| `windPulseMagnitude` | `0.5` | `0` ... `1` | Välitetään Unityn tuulelle. |
| `windPulseFrequency` | `0.5` | `0` ... `10` | Välitetään Unityn tuulelle ja Magica Cloth 1:lle. |
| `attenuation` | pehmeä siirtymä arvosta `1` arvoon `0` | | Vaimennus alueen keskeltä reunalle. |
| `isAddition` | `false` | | Voimat yhteen laskeva alue. Katso jäljempänä. |

| Tila | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind`, asetus `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind`, asetus `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind`, asetus `radius` |

Kun peli muuntaa komponentteja, Unityn Wind Zone -tilasta Directional tulee `GlobalDirectional` ja tilasta Spherical tulee `SphereRadial`. Voimakkuus, turbulenssi ja molemmat pulssiarvot säilyvät. `MagicaWindZone` säilyttää tilan, voimakkuuden, turbulenssin, suunnan, vaimennuksen, koon ja yhteenlaskuasetuksen. Magica Cloth 1:n suuntaavasta tuulesta tulee `GlobalDirectional` ja aluetuulesta `BoxDirectional` tai `SphereDirectional`. Lähteestä puuttuvat arvot jäävät taulukossa kuvattuihin oletusarvoihin.

### Dynamic Bonesin tuulialueiden yhdistäminen [#how-dynamic-bones-combine-zones]

Dynamic Bones laskee tuulen yhteen samalla tavalla kuin Magica Cloth 2. Peli laskee tuulen joka ruudulla yhdessä pisteessä kutakin Dynamic Bones -joukkoa kohden eli kyseisen avatarin tai propin luiden keskikohdassa. Yksittäisille luille ei lasketa omaa arvoa.

1. Peli huomioi kaikki alueet, jotka tuottavat pisteeseen havaittavan voiman. Globaali alue lasketaan äärettömän suureksi.
2. Perusvoima otetaan tilavuudeltaan pienimmältä alueelta, jonka voimaa ei ole määritetty lisättäväksi. Esimerkiksi pieni puuska-alue korvaa maailmanlaajuisen tuulen omalla alueellaan.
3. Enintään kolmen yhteenlaskettavan alueen voimat lisätään perusvoimaan alueiden käyttöönottojärjestyksessä. Loput ohitetaan.

## Painovoima [#gravity]

Painovoima-alueet ja maailman muuttunut painovoima vaikuttavat myös toissijaiseen liikkeeseen. Paikallinen peliasiakas välittää pelaajaan kohdistuvan painovoiman liikepaketissa. Muut peliasiakkaat käyttävät tätä suuntaa avatarin kopion Dynamic Bones-, Magica Cloth 1- ja Magica Cloth 2 -simulaatioissa. Kunkin peliasiakkaan ei tarvitse laskea painovoimaa erikseen kaikille instanssin avatareille, ja hiukset laskeutuvat samaan suuntaan kaikkien näkymissä. Painovoima-alueita käsittelee [Gravity Zone](/cck/components/gravity-zone).

## Teleportointi [#teleports]

Kun pelaaja teleportataan ilman interpolointia, esimerkiksi palautettaessa aloituspisteeseen, paikallinen peliasiakas kasvattaa liikepaketissa välitettävää jatkuvuuslaskuria. Sekä paikallinen että muut peliasiakkaat nollaavat avatarin Dynamic Bones-, Magica Cloth 1- ja Magica Cloth 2 -simulaatiot nykyisen asennon säilyttäen. Hiukset ja kangas siirtyvät näin suoraan uuteen sijaintiin venymättä maailman yli tai värisemättä. Siksi peli poistaa Magican oman teleportoinnin tunnistuksen käytöstä avatareilla.

## Sisältösuodattimet [#content-filters]

Katsojan sisältösuodatin voi poistaa dynamiikan avatarista tai propista ennen sen näyttämistä. Suodattimet ja niiden oletusarvot luetellaan sivulla [Sisällön suodatus](/cck/content-filtering). Alla näkyvät dynamiikkajärjestelmistä poistettavat osat.

| `Removable`-lippu | Poistettavat osat |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, Magica Cloth 2:n Bone Cloth ja Bone Spring sekä Magica Cloth 1:n `MagicaBoneCloth` ja `MagicaBoneSpring` |
| `DynamicMesh` | Magica Cloth 2:n Mesh Cloth ja Magica Cloth 1:n `MagicaMeshCloth` |
| `DynamicBones` ja `DynamicMesh` yhdessä | Magica Cloth 1:n `MagicaMeshSpring`, `MagicaRenderDeformer` ja `MagicaVirtualDeformer` |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` ja kaikki Magica Cloth 1:n ja 2:n törmäyttimet |
| `WindZone` | Propien Unity `WindZone`, `MagicaWindZone` ja `CVRWindZone` |

Ennen versiota 2026.4.0 Dynamic Mesh -suodatin poisti Magica Cloth 2:n Mesh Clothin vain, jos myös Dynamic Bones suodatettiin. Nyt kukin suodatin poistaa oman kangastyyppinsä itsenäisesti.

Rakenna avatar niin, että se näyttää oikealta myös ilman dynamiikkaa. Esimerkiksi hameen on säilytettävä tunnistettava muotonsa myös katsojille, jotka suodattavat kangassimulaation pois.

## Aiheesta lisää [#related]

[Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling) kuvaa muiden pelaajien avatarien dynamiikan näkyvyysrajauksen aikana. [CVR Avatar](/cck/components/cvr-avatar) on avatarin juurikomponentti, ja [CVR Pointer](/cck/components/cvr-pointer) kertoo, miksi osoittimia ei pidä sijoittaa Magica Clothin alle.
