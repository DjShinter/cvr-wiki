---
title: "Toissijainen liike: Dynamic Bones, Magica Cloth ja tuuli"
description: "Avatarien ja propien toissijainen liike nykyisessä pelin buildissa. Dynamic Bones, Magica Cloth 1 ja 2, sisältöjen väliset törmäykset, tuulialueet, verkossa välitetty painovoima, nollaus teleporttauksen yhteydessä ja sisältösuodattimet."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Toissijaista liikettä on esimerkiksi hiusten, häntien, korvien, hameiden ja muiden kankaiden vapaa heiluminen, joustaminen ja liehuminen. ChilloutVR käyttää sen simulointiin kolmea järjestelmää: Dynamic Bonesia, Magica Cloth 1:tä ja Magica Cloth 2:ta. Tällä sivulla käsitellään, miten peli muuttaa niiden näkyvyysrajausasetuksia avatarin tai propin latautuessa, miten muiden pelaajien kädet voivat koskettaa niitä, miten tuuli ja painovoima vaikuttavat niihin ja mitä katsojan sisältösuodatin poistaa.

## Tuetut järjestelmät [#supported-systems]

Mikään kolmesta järjestelmästä ei kuulu CCK:hon. Tuo paketti Unity Asset Storesta projektiin ja käytä sen komponentteja tavalliseen tapaan. CCK:ssä ei ole niitä varten lisämoduulia. Pelissä on kustakin järjestelmästä oma versio, jolla se suorittaa sisältöön tallennetut komponentit.

| Järjestelmä | Sallittu | Huomioita |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarit, propit, maailmat | Pelissä on oma toteutus, joten jotkin yksityiskohdat poikkeavat Asset Store -versiosta. Esimerkiksi usean juuren komponentit soveltavat jakautumiskäyriä kaikkiin juuriin. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarit, propit, maailmat | Mesh Cloth, Bone Cloth ja Bone Spring toimivat kaikki. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` ja sen törmäyttimet) | avatarit, propit, maailmat | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` ja Magica Cloth 1:n tuulikomponentit ovat sallittuja vain maailmoissa. |
| Unityn `Cloth` | vain maailmat | Poistetaan avatareista ja propeista. |

Magica Cloth 2 on maksullinen, erikseen ostettava resurssi. Peli viittaa siihen sen tavallisella kokoonpanonimellä `MagicaClothV2`, joten tuo paketti sellaisenaan äläkä muuta sen kokoonpanomäärityksen nimeä. Tarkista julkaisutiedoista, mikä Magica Cloth 2:n versio sisältyy peliin, ennen kuin päivität projektin paketin.

## Pelin määräämä näkyvyysrajaus [#culling-settings-the-game-enforces]

Avatarin tai propin latautuessa peli muuttaa Magica-komponenttien kameraperusteisen näkyvyysrajauksen asetuksia. Pelissä käytettävät asetukset voivat siis poiketa Inspectorissa määritetyistä.

| Komponentti | Oma avatar | Kaikki muut kopiot (muiden pelaajien avatarit ja kaikki propit) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Kameraperusteinen rajaus `Off` | Kameraperusteinen rajaus `Keep` (simulaatio keskeytyy piilossa), menetelmä `ManualRenderer`. Rajaukseen käytetään kankaan omia lähderenderöijiä. |
| Magica Cloth 2, Bone Cloth ja Bone Spring | Kameraperusteinen rajaus `Off` | Määritetyt asetukset säilyvät. |
| Magica Cloth 1, kaikki kangassimulaatiot | Rajaustila korvataan. | Mesh Clothin rajaustila korvataan. Muiden asetukset säilyvät. |

Oman avatarin kangassimulaatio ei keskeydy koskaan, joten se jatkuu myös pelaajan katsoessa muualle tai käyttäessä peiliä. Jos Magica Cloth 2:n Bone Cloth käyttää oletusrajaustilaa `AnimatorLinkage`, se noudattaa avatarin `Animator`-komponentin asetusta. Peli asettaa kaikkien avatarien `Animator`-komponentit Always Animate -tilaan, myös muiden pelaajien kopioissa. Magica tulkitsee sen rajaustilaksi `Off`, joten muiden pelaajien avatarien Bone Cloth -simulaatio jatkuu silloinkin, kun yksikään sen renderöijistä ei näy. Etäisyyteen, näkymään ja arvoluokkaan perustuva rajaus poistaa silti käytöstä koko avatarin kangassimulaatioineen (katso [Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

Peli poistaa avatareilta myös Magican oman teleporttauksen käsittelyn käytöstä (Magica Cloth 2:n `teleportMode` asetetaan pois käytöstä ja Magica Cloth 1:n `ResetAfterTeleport` tyhjennetään), koska peli nollaa kangassimulaation itse. Katso jäljempänä oleva kohta [Teleporttaus](#teleports).

## Sisältöjen väliset törmäykset [#intercollision]

Sisältöjen välisten törmäysten ansiosta yhden pelaajan törmäyttimet voivat työntää toisen pelaajan Dynamic Bones- ja Magica Cloth 2 -simulaatioiden osia. Toimintaa ohjaavat kokonaan kunkin katsojan asetukset kohdassa Settings > Interactions > Dynamic Bone Interaction, joten sitä ei voi pakottaa avatarista käyttöön tai pois käytöstä. Magica Cloth 1 ei osallistu sisältöjen välisiin törmäyksiin.

| Asetus (avain) | Arvot | Oletus | Vaikutus |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | päällä, pois | päällä | Pääkytkin. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Keiden dynamiikkaan omat törmäyttimet voivat vaikuttaa. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Keiden törmäyttimet voivat vaikuttaa oman avatarin dynamiikkaan. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Kahden muun osapuolen väliset törmäykset. Friends-valinnalla molempien on oltava paikallisen pelaajan kavereita. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Mitkä törmäyttimet jaetaan sen perusteella, minkä humanoidiluun alla ne ovat. |

Törmäyttimen sijainti määräytyy lähimmän humanoidiluun mukaan. Peli etsii sitä törmäyttimen yläpuolelta objektihierarkiassa enintään 20 tasoa ylöspäin. Hands jakaa vasemman tai oikean käden luun alla olevat törmäyttimet, HandAndFingers lisää mukaan sormiluiden alla olevat törmäyttimet ja Everything jakaa kaikki, myös ne, jotka eivät ole minkään humanoidiluun alla.

Peli tulkitsee vain pelaajan avatarin omaksi tai kaverin avatariksi. Propin kohdalla ratkaisee sen maailmaan tuoneen pelaajan kaverisuhde. Itse maailmaan tuotua propia ei kuitenkaan lasketa omaksi eikä kaverin avatariksi. Oletusvalinnalla Friends omat kädet eivät siis vaikuta omien propien kangassimulaatioihin. Siihen tarvitaan Everyone-valinta.

### Käsien oletustörmäyttimet [#default-hand-colliders]

Jotta kädet toimivat kaikilla humanoidiavatareilla, peli lisää kummankin käden luuhun Dynamic Bone -törmäyttimen ja Magica Cloth 2:n kapselitörmäyttimen, jos käden alta ei löydy kyseisen tyypin törmäytintä. Niiden koko määräytyy käden luiden mitattujen pituuksien mukaan. Jos käden alla on ennestään samantyyppinen törmäytin, peli merkitsee sen käden törmäyttimeksi ja käyttää sitä uuden lisäämisen sijaan. Lisää omat käsien törmäyttimet, jos käsien vaikutusalueen kokoa on tarpeen säätää muiden pelaajien dynamiikkaa varten.

### Jaettavat törmäyttimet [#which-colliders-are-shared]

Kaikkia törmäyttimiä ei jaeta. Dynamic Bones -törmäytin ohitetaan, jos sen `Bound` on `Inside`, jos kyseessä on tasotörmäytin tai jos sen koko ylittää arvon `0.5`. Koko saadaan kertomalla maailmakoordinaatiston suurin skaala-akselin arvo suurimmalla säteen, toisen säteen ja korkeuden arvoista. Magica Cloth 2:n tasotörmäyttimiä ei jaeta koskaan.

Jos Dynamic Bone -törmäyttimen on tarkoitus vaikuttaa vain omiin luihin, lisää sen GameObjectin nimeen hakasulkeisiin `NIC`, esimerkiksi `HandCollider [NIC]`. Törmäyttimen käynnistyessä peli etsii kuviota `\[.*NIC.*\]` kirjainkoko huomioiden ja poistaa sisältöjen väliset törmäykset siltä käytöstä. Törmäytin vaikuttaa edelleen omiin luihin, mutta ei muiden luihin. Magica Cloth 2:n törmäyttimille ei ole vastaavaa nimitunnistetta.

### Magica Cloth 2:n yleiset törmäykset [#global-collisions-for-magica-cloth-2]

Versiosta 2026.4.0 lähtien Magica Cloth 2 käyttää sisältöjen välisiin törmäyksiin yhteistä törmäytinvarantoa. Aiemmin jokainen sallittu törmäytin lisättiin jokaiseen kangassimulaatioon. Kukin kangassimulaatio saa vain niiden avatarien ja propien törmäyttimet, joiden viitepiste on enintään kolmen metrin päässä sen omasta viitepisteestä. Peli päivittää varannon noin kerran sekunnissa. Tämä ehkäisee nykimistä ruuhkaisissa instansseissa, joissa Global Interaction on käytössä. Dynamic Bone -törmäyksissä ei ole vastaavaa etäisyysrajaa.

## Tuuli [#wind]

Lisää propiin tai maailmaan yksi tuulilähde, Unityn `WindZone` tai Magica Cloth 2:n `MagicaWindZone` (Magica Cloth 1:n tuulikomponentit toimivat vain maailmoissa). Sama tuuli vaikuttaa kaikkiin järjestelmiin: Unityn omaan tuuleen (Terrainin puihin ja muihin Unityn Wind Zone -alueita käyttäviin kohteisiin), Magica Cloth 1:een, Magica Cloth 2:een ja Dynamic Bonesiin. Kun sisältö latautuu, peli lisää objektille muiden järjestelmien vastaavat tuulikomponentit alla olevan taulukon asetuksilla, joten kutakin tyyppiä ei tarvitse lisätä erikseen. Magican tuulilähde saa myös Unityn tuulen suunnan kiertymään objektin mukana.

Tuulilähteet ovat sallittuja vain propeissa ja maailmoissa. Unityn Wind Zone -alueita ja `MagicaWindZone`-komponentteja ei sallita avatareissa, joten avatar ei voi puhaltaa omiin hiuksiinsa. Dynamic Bonesin aiempi tuuliasetus on poistettu. Tuuli vaikuttaa aina Dynamic Bonesiin, ja katsoja voi poistaa propien tuulialueet Wind Zones -sisältösuodattimella.

| Lisätty komponentti | Muunnettu tila | Komponentista kopioitavat arvot | Kopioimatta jäävät arvot |
|-----------|---------|----------------------------|------------|
| Unityn `WindZone`, Directional | Globaali suuntaava | Main, Turbulence, Pulse Magnitude, Pulse Frequency. Suunta on objektin etusuunta. | |
| Unityn `WindZone`, Spherical | Pallomainen säteittäinen | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. Alueen säteeksi tulee aina `10`, ja peli asettaa myös Unityn alueen oman Radius-arvon arvoon `10`. |
| `MagicaWindZone` | Sama tila: globaali, pallomainen, laatikkomainen tai pallomainen säteittäinen | Main, turbulenssi, suuntakulmat, vaimennus, yhteenlaskuasetus sekä säde tai laatikon koko | Pulssin voimakkuus ja taajuus |
| Magica Cloth 1:n suuntaava tuuli | Globaali suuntaava | Main, turbulenssi, taajuus, suunta | Pulssin voimakkuus |
| Magica Cloth 1:n aluetuuli | Laatikkomainen tai pallomainen suuntaava | Main, turbulenssi, taajuus, suunta, alueen säde ja koko | Vaimennus |

Kopioimatta jääville arvoille käytetään pelin oletuksia: voimakkuus `5` (vaihteluväli `0` ... `30`), turbulenssi `1`, säde `10`, laatikon koko `10` jokaisella akselilla, suuntakulmat `0`, pulssin voimakkuus `0.5`, pulssin taajuus `0.5`, vaimennuskäyrä, joka laskee loivasti keskikohdan arvosta `1` reunan arvoon `0`, ja yhteenlasku pois käytöstä. Dynamic Bones määrittää pallomaisen alueen koon kertomalla säteen objektin X-akselin skaalalla ja laatikkoalueen koon objektin paikallisessa koordinaatistossa. Objektin skaalaaminen siis muuttaa alueen kokoa.

| Tila | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Globaali suuntaava | Directional | Global | Suuntaava tuuli |
| Pallomainen suuntaava | Directional | Sphere | Aluetuuli määritetyllä säteellä |
| Laatikkomainen suuntaava | Directional | Box | Aluetuuli määritetyllä laatikon koolla |
| Pallomainen säteittäinen | Spherical | Sphere radial | Aluetuuli määritetyllä säteellä |

### Dynamic Bonesin tuulialueiden yhdistäminen [#how-dynamic-bones-combine-zones]

Dynamic Bones yhdistää eri tuulialueiden vaikutukset samalla periaatteella kuin Magica Cloth 2. Peli määrittää tuulen joka ruudulla yhdessä pisteessä kutakin Dynamic Bones -joukkoa kohti (avatarin tai propin luiden keskikohdassa), joten yksittäisille luille ei lasketa tuulta erikseen.

1. Peli ottaa huomioon kaikki alueet, joista pisteeseen kohdistuu havaittava voima. Globaali alue katsotaan äärettömän suureksi.
2. Perusvoimaksi valitaan tilavuudeltaan pienimmän alueen voima niistä alueista, joiden voimaa ei ole määritetty yhteenlaskettavaksi. Pieni puuska-alue voi näin korvata koko maailman laajuisen tuulen.
3. Enintään kolmen yhteenlaskettavan alueen voimat lisätään perusvoimaan alueiden aktivointijärjestyksessä. Muut yhteenlaskettavat alueet ohitetaan.

## Painovoima [#gravity]

Painovoima-alueet ja maailman painovoiman muutokset vaikuttavat myös dynamiikkaan. Painovoiman suunta välitetään verkossa: paikallinen peliasiakas sisällyttää pelaajaan kohdistuvan painovoiman liiketietoihin, ja kukin muu peliasiakas käyttää samaa suuntaa avatarin kopion Dynamic Bones-, Magica Cloth 1- ja Magica Cloth 2 -simulaatioissa. Hiukset laskeutuvat näin kaikkien näkymissä samaan suuntaan. Katso painovoima-alueiden ohje [Gravity Zone](/cck/components/gravity-zone).

## Teleporttaus [#teleports]

Kun pelaaja teleportataan ilman interpolointia (esimerkiksi palatessa aloituspisteeseen), paikallinen ja kaikki muut peliasiakkaat nollaavat avatarin Dynamic Bones-, Magica Cloth 1- ja Magica Cloth 2 -simulaatiot nykyisen asennon säilyttäen. Hiukset ja kankaat siirtyvät suoraan uuteen sijaintiin venymättä maailman yli tai värisemättä. Siksi peli poistaa Magican oman teleporttauksen tunnistuksen käytöstä avatareilla.

## Dynamic Bonesin poistaminen käytöstä [#disabling-dynamic-bones]

Kun pelin jo simuloima `DynamicBone` poistetaan käytöstä esimerkiksi animaatiolla, joka kytkee komponentin tai sen GameObjectin pois päältä, peli palauttaa luut komponentin alustuksen aikaisiin paikallisiin sijainteihin ja kiertoihin. Juuriluun sijainti säilyy, ja sen kierto palautetaan vain, jos sillä ei ole useita haarautuvia lapsiluita. Ennen buildia 27541677 (2026-12-20) luut jäivät viimeiseen simuloituun asentoonsa.

## Sisältösuodattimet [#content-filters]

Katsojan sisältösuodatin voi poistaa dynamiikan avatarista tai propista ennen sen näyttämistä. Settings > Content Filters -valikon Removables-osiossa kullekin kohdalle voi valita Hide, Friends tai Show. Oletusasetukset luetellaan sivulla [Sisällön suodatus](/cck/content-filtering). Taulukossa näkyy, mitä kukin suodatin poistaa dynamiikkajärjestelmistä.

| Suodatin | Poistettavat osat |
|--------|---------|
| Bone Dynamics | `DynamicBone`, Magica Cloth 2:n Bone Cloth ja Bone Spring, Magica Cloth 1:n `MagicaBoneCloth` ja `MagicaBoneSpring` |
| Cloth Dynamics | Magica Cloth 2:n Mesh Cloth, Magica Cloth 1:n `MagicaMeshCloth` |
| Bone Dynamics ja Cloth Dynamics yhdessä | Magica Cloth 1:n `MagicaMeshSpring`, `MagicaRenderDeformer` ja `MagicaVirtualDeformer` |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` ja kaikki Magica Cloth 1:n ja 2:n törmäyttimet |
| Wind Zones (vain propit) | Unityn `WindZone` ja `MagicaWindZone` sekä pelin niitä varten lisäämät tuulikomponentit |

Ennen versiota 2026.4.0 Cloth Dynamics -suodatin poisti Magica Cloth 2:n Mesh Clothin vain, jos myös Bone Dynamics suodatettiin pois. Nyt kumpikin suodatin poistaa oman kangastyyppinsä itsenäisesti.

Rakenna avatar niin, että se näyttää oikealta myös dynamiikan poistamisen jälkeen. Jos hame näyttää hameelta vain kangassimulaation aikana, se näyttää rikkinäiseltä niille katsojille, jotka suodattavat simulaation pois. Tarkista lopputulos valitsemalla Bone Dynamics- ja Cloth Dynamics -suodattimille Hide. Pidä Filter Own Avatar käytössä (se kohdistaa suodattimet omaan avatariin ja on oletuksena käytössä), lataa avatar uudelleen ja tarkastele sitä peilistä.

## Aiheesta lisää [#related]

[Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling) käsittelee dynamiikan toimintaa muiden pelaajien avatareilla, kun näkyvyysrajaus piilottaa avatarin. [CVR Avatar](/cck/components/cvr-avatar) on avatarin juurikomponentti, ja [CVR Pointer](/cck/components/cvr-pointer) kertoo, miksi osoittimia ei pidä sijoittaa Magica Clothin alle.
