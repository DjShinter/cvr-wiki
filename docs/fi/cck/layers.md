---
title: "Tasot"
description: "ChilloutVR:n varaamat Unity-tasot, propeille sallitut tasot, varattujen tasojen käsittely maailman latauksessa, maailman törmäysmatriisi ja vain kameralle näkyvä taso."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR antaa useimmille Unityn 32 tasosta kiinteän käyttötarkoituksen ja siirtää objektit pois tasoilta, joita niiden sisältötyyppi ei saa käyttää. Tasot vaikuttavat maailman törmäyksiin, vain pelaajia pysäyttäviin esteisiin, propien erikoistasoihin ja objekteihin, joiden kuuluu näkyä vain kannettavassa kamerassa.

## Tasotaulukko [#the-layer-table]

CCK kirjoittaa tasojen nimet projektin Tag Manageriin. Tasot 6:sta 15:een nimetään aina takaisin CCK:n nimien mukaisiksi, kun taas tasot 16:sta 31:een säilyttävät niille annetut nimet. Pelin `ABI_RC.Core.CVRLayers`-vakioiden nimet poikkeavat hieman CCK:n nimistä tasoilla 13:sta 15:een, joten taulukossa on molemmat.

| Indeksi | Nimi CCK-projektissa | Pelin vakio | Käyttötarkoitus | Sallittu propeissa |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Tavallinen geometria. Objekti siirretään tälle tasolle, jos sen taso ei ole sallittu. | kyllä |
| 1 | `TransparentFX` | `TransparentFX` | Unityn sisäänrakennettu taso. | kyllä |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Sädetestit eivät osu tasoon. [Gravity Zone](/cck/components/gravity-zone) -laukaisimet ovat tällä tasolla. Avatarien ja propien hiukkaset eivät törmää siihen. | kyllä |
| 3 | (tyhjä) | `Layer3` | Pelissä vailla käyttöä. | ei |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume) -laukaisimien taso. | kyllä |
| 5 | `UI` | `UI` | Maailmojen ja propien käyttöliittymät. Kannettavassa kamerassa tasolle on oma valinta. | kyllä |
| 6 | `PassPlayer` | `PassPlayer` | Pysäyttää `Default`-tason objektit ja päästää pelaajat läpi. | kyllä |
| 7 | `BlockPlayer` | `BlockPlayer` | Pysäyttää pelaajat ja päästää `Default`-tason objektit läpi. | kyllä |
| 8 | `PlayerLocal` | `PlayerLocal` | Oma avatar ja paikallisen pelaajan törmäykset. | ei |
| 9 | `PlayerClone` | `PlayerClone` | Pelin varaama. | ei |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Muiden pelaajien avatarit. | ei |
| 11 | `MirrorReflection` | `MirrorReflection` | Kuuluu peilin **Reflect Players** -esiasetukseen. Myös pelaajan kamera renderöi tason. | kyllä |
| 12 | `Camera Only` | `CameraOnly` | Näkyy kannettavassa kamerassa, mutta ei pelaajan silmin. Katso jäljempänä. | kyllä |
| 13 | `CVRReserved1` | `CVRReserved2` | Pelin oma jälkikäsittelyalue. | ei |
| 14 | `CVRReserved2` | `CVRReserved3` | Maailman peilit, jotta ne eivät heijasta toisiaan. | ei |
| 15 | `CVRReserved3` | `UIInternal` | Pelin valikot ja muu sisäinen käyttöliittymä. | ei |
| 16 ... 31 | `CVRContent1` ... `CVRContent16` | `CVRContent1` ... `CVRContent16` | Maailmojen vapaasti käytettävissä. Mukautettu törmäysmatriisi kattaa nämä tasot. | ei |

Tasojen `PassPlayer` ja `BlockPlayer` toiminta määräytyy pelin fysiikka-asetuksista. Koska asetukset eivät sisälly pelikoodiin, tiedot perustuvat julkaisutietoihin. Versiosta 2024r174 lähtien `PassPlayer` törmää myös tasoon `Ignore Raycast`, eivätkä pelin valikot törmää kumpaankaan esteiden tasoon. Näillä tasoilla olevat esteet eivät siis tuki valikoita. Kolmannen persoonan kamera läpäisee tason `PassPlayer` sekä tasot 2 ja 4 sekä tasot 8:sta 14:ään.

## Avatarit [#avatars]

Avatareille ei voi valita tasoja. Suodatuksessa oman avatarin kopion kaikki GameObjectit siirretään tasolle `PlayerLocal` (8) ja muiden pelaajien avatarien objektit tasolle `PlayerNetwork` (10). Estetyn avatarin tilalla näytettävä vara-avatar siirretään samalle tasolle. Valikoissa näytettävä avatarin esikatselu asetetaan tasolle `Camera Only` (12), ja esikatselukamera renderöi vain tämän tason.

## Propit [#props]

Propit voivat käyttää vain tasoja 0, 1, 2, 4, 5, 6, 7, 11 ja 12 (maski `6391` luokassa `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Kun propin sisältöpaketti suodatetaan, muilla tasoilla olevat objektit siirretään tasolle `Default`. Suodatus tehdään prefabille kerran, joten se kattaa kaiken, mistä propi koostuu.

`MirrorReflection` kuuluu nykyisessä peliversiossa sallittuihin tasoihin, vaikka se puuttui aiemmista julkaisutiedoista.

## Maailmat [#worlds]

Maailmat voivat käyttää kaikkia tasoja lukuun ottamatta pelin neljää sisäistä tasoa 9 (`PlayerClone`), 13, 14 ja 15. `CVRLayers.IsInternalLayer` palauttaa arvon `true` juuri näille tasoille. Maailman latauksessa niillä olevat objektit siirretään tasolle `Default` niin näkymässä, maailman myöhemmin luomissa prefabeissa kuin Terrainin puuprototyypeissä. Maailman peilit siirtää tasolle 14 niiden oma komponentti (katso [CVR Mirror](/cck/components/cvr-mirror)).

Luassa pätee ajon aikana sama sääntö. Sisäisen tason asettaminen kenttään `GameObject.layer` aiheuttaa poikkeuksen `InternalLayerUsedException`. Luasta voi asettaa minkä tahansa muun tason myös propeille ja avatareille, sillä niiden tarkistukset tehdään vain sisältöä ladattaessa.

## Törmäysmatriisi [#the-collision-matrix]

Peli muuttaa törmäyksiä vain, jos vähintään toinen osapuoli on jollakin sisältötasoista 16 ... 31. Tasojen 0:sta 15:een keskinäiset törmäykset määräytyvät aina pelin omista fysiikka-asetuksista, eikä niitä voi muuttaa.

Ilman mukautettua matriisia kaikki tasot törmäävät tasoihin 16 ... 31 lukuun ottamatta tasoja `UI` (5) ja `UIInternal` (15). Kun [CVR World](/cck/components/cvr-world) -komponentin asetukset **Use Advanced Settings** ja **Use Custom Collision Matrix** ovat käytössä, peli käyttää näille pareille kentän `collisionMatrix` arvoja. CCK kopioi sen projektin Physics-asetuksista toiminnolla Capture Collision Matrix. Määritä matriisi ensin Unityn Project Settings -ikkunassa ja kopioi se ennen julkaisua.

| Matriisin rivi | Vaikutus pelissä |
|------------|----------------|
| Mikä tahansa taso suhteessa tasoihin 16 ... 31 | `Physics.IgnoreLayerCollision` asetetaan matriisin perusteella. |
| `PlayerLocal` (8) suhteessa tasoihin 16 ... 31 | Määrää myös, törmäävätkö paikallisen pelaajan ohjain ja kolmannen persoonan kamera kyseiseen sisältötasoon. |
| Tasojen 0 ... 15 keskinäiset parit | Ohitetaan. Pelin asetukset jäävät voimaan. |

Peli asettaa matriisin maailman latauksessa. Kun seuraavassa maailmassa ei ole lisäasetuksia, peli palauttaa oletusmatriisin.

## Kamerat ja Camera Only -taso [#cameras-and-the-camera-only-layer]

Peli ohittaa maailman vertailukameran näkyvyysmaskin. Pelaajan kamera renderöi kaikki tasot lukuun ottamatta tasoja 12 (`Camera Only`), 13 ja 15. Ilman vertailukameraa käytetään oletusmaskia, josta samat kolme tasoa puuttuvat. Pelaajan kameran jälkikäsittelyyn kuuluu aina pelin alue tasolla 13, eikä kamera lue tason 12 alueita.

Kannettava kamera ottaa pohjaksi pelaajan kameran maskin, lisää siihen tason 12 ja poistaa tason 15. Sillä on omat valinnat tasoille `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) ja `PlayerNetwork` (10). Se lukee myös tason 12 jälkikäsittelyalueet. Polkuja seuraava kamera lisää samoin tason 12 ja poistaa tasot 5 ja 15.

Tasolla `Camera Only` olevat objektit näkyvät vain kannettavassa kamerassa ja sen polkutilassa. Tasolle sopivat esimerkiksi piilotetut apuobjektit, kuvien taustat ja vain kuviin vaikuttavat jälkikäsittelyalueet. Peili heijastaa tason vain, jos se sisältyy heijastusmaskiin. CCK varoittaa, jos peilin maskissa on tämä taso.

## Aiheesta lisää [#related]

[Sisällön suodatus](/cck/content-filtering) kuvaa latausvaiheet, joissa objekteja siirretään tasolta toiselle. [CVR Mirror](/cck/components/cvr-mirror) kuvaa peilien tasojen käsittelyn.

## Lähde [#source]

Toteutukseen liittyvät tyypit `ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` ja `ABI_RC.Systems.Camera.PortableCamera` ovat kokoonpanossa `Assembly-CSharp.dll`.
