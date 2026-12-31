---
title: "Tasot"
description: "ChilloutVR:n varaamat Unityn tasot, propeille sallitut tasot, varattujen tasojen käsittely maailman latauksessa, maailman törmäysmatriisi ja Camera Only -taso."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR varaa useimmat Unityn 32 tasosta tiettyyn tarkoitukseen ja siirtää objektit pois kyseiselle sisältötyypille kielletyiltä tasoilta. Tasot ovat tärkeitä esimerkiksi maailman törmäysten, vain pelaajat pysäyttävien esteiden, tietylle tasolle tarkoitettujen propien ja vain kannettavassa kamerassa näkyvien objektien toteutuksessa.

## Tasotaulukko [#the-layer-table]

CCK kirjoittaa tasojen nimet projektin tunnisteasetuksiin. Tasot 6...15 nimetään aina uudelleen CCK:n nimien mukaisesti, ja tasojen 16...31 nimet säilyvät käyttäjän määrittäminä. Skriptit saavat tasojen numerot tyypistä `CVRLayers` (Luassa `CVR.CVRLayers`, WASMissa `CVRLayers` nimiavaruudessa `CVR`). Tasojen 13...15 nimet poikkeavat CCK:n nimistä, joten taulukossa on kummatkin.

| Numero | Nimi CCK-projektissa | `CVRLayers`-nimi skripteissä | Käyttötarkoitus | Sallittu propeissa |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Tavallinen geometria. Kielletyillä tasoilla olevat objektit siirretään tälle tasolle. | kyllä |
| 1 | `TransparentFX` | `TransparentFX` | Unityn sisäinen taso. | kyllä |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Sädetestit eivät osu tähän tasoon. [Gravity Zone](/cck/components/gravity-zone) -komponenttien laukaisualueet ovat tällä tasolla. Avatarien ja propien hiukkaset eivät koskaan törmää siihen. | kyllä |
| 3 | (tyhjä) | `Layer3` | Ei käytössä pelissä. | ei |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume) -komponenttien laukaisualueet ovat tällä tasolla. | kyllä |
| 5 | `UI` | `UI` | Maailmojen ja propien käyttöliittymät. Kannettavassa kamerassa on tälle tasolle oma näkyvyysvalinta. | kyllä |
| 6 | `PassPlayer` | `PassPlayer` | Estää tason `Default` objektien kulun, mutta päästää pelaajat läpi. | kyllä |
| 7 | `BlockPlayer` | `BlockPlayer` | Pysäyttää pelaajat, mutta päästää tason `Default` objektit läpi. | kyllä |
| 8 | `PlayerLocal` | `PlayerLocal` | Oma avatar ja paikallisen pelaajan törmäykset. | ei |
| 9 | `PlayerClone` | `PlayerClone` | Pelin varaama taso. | ei |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Muiden pelaajien avatarit. | ei |
| 11 | `MirrorReflection` | `MirrorReflection` | Sisältyy peilin Reflect Players -esiasetukseen. Myös pelaajan kamera renderöi sen. | kyllä |
| 12 | `Camera Only` | `CameraOnly` | Näkyy kannettavassa kamerassa, mutta ei pelaajan näkökentässä (katso jäljempää). | kyllä |
| 13 | `CVRReserved1` | `CVRReserved2` | Pelin oma jälkikäsittelyalue. | ei |
| 14 | `CVRReserved2` | `CVRReserved3` | Maailman peilit ovat tällä tasolla, jotta ne eivät heijasta toisiaan. | ei |
| 15 | `CVRReserved3` | `UIInternal` | Pelin valikot ja muu sisäinen käyttöliittymä. | ei |
| 16...31 | `CVRContent1` ... `CVRContent16` | `CVRContent1` ... `CVRContent16` | Maailmojen vapaassa käytössä ja mukautetun törmäysmatriisin piirissä. | ei |

Tasojen `PassPlayer` ja `BlockPlayer` toiminta perustuu pelin fysiikka-asetuksiin. Se ei edellytä erillistä komponenttia. Kolmannen persoonan kamera läpäisee tason `PassPlayer` sekä tasot 2, 4 ja 8...14.

## Avatarit [#avatars]

Avatarien tasoja ei voi valita. Avatarin kopion suodatuksessa jokainen GameObject siirretään omalla avatarilla tasolle `PlayerLocal` (8) ja muiden pelaajien avatareilla tasolle `PlayerNetwork` (10). Avatarin tilalla näytettävä [Lookalike](/avatars/lookalikes) tai varahahmo käyttää samoja tasoja. Oman avatarin latauksen aikana tai omaa Lookalikea esikatseltaessa käytetään tasoa `PlayerLocal` (8) ja muiden pelaajien kohdalla tasoa `PlayerNetwork` (10). Valikoiden avatarin esikatselu sijoitetaan tasolle `Camera Only` (12), ja esikatselukamera renderöi vain tämän tason. Avatarin tietonäkymässä oleva Lookaliken esikatselu toimii samoin.

## Propit [#props]

Propeissa saa käyttää vain tasoja 0, 1, 2, 4, 5, 6, 7, 11 ja 12. Propin latauksessa kaikilla muilla tasoilla olevat objektit siirretään tasolle `Default`. Tarkistus tehdään kootulle propille kerran, joten skriptin myöhemmin asettamaa tasoa ei tarkisteta uudelleen.

`MirrorReflection` on nykyisessä peliversiossa sallittu, vaikka se puuttui aiemmista julkaisutiedoista.

## Maailmat [#worlds]

Maailmoissa saa käyttää kaikkia tasoja paitsi pelin neljää sisäistä tasoa 9 (`PlayerClone`), 13, 14 ja 15. Skripteissä `CVRLayers.IsInternalLayer(layer)` palauttaa arvon `true` juuri näille tasoille. Maailman latauksessa niillä olevat objektit siirretään tasolle `Default` niin skenessä, maailman myöhemmin luomissa prefabeissa kuin maaston puuprototyypeissä. Peilikomponentti siirtää maailman peilit itse tasolle 14 (katso [CVR Mirror](/cck/components/cvr-mirror)).

Luassa pätee ajon aikana sama sääntö. Sisäisen tason asettaminen ominaisuuteen `GameObject.layer` aiheuttaa poikkeuksen `InternalLayerUsedException`. Luasta voi asettaa minkä tahansa muun tason myös propeille ja avatareille, sillä niiden tarkistukset tehdään vain sisällön latauksessa. WASM-skriptin `GameObject.layer`-kirjoitusmetodissa ei ole tällaista tarkistusta. Maailman ja propin skripteissä se toimii skriptin oman sisällön objekteille ja hyväksyy kaikki tasot. Tarkista taso siis metodilla `CVRLayers.IsInternalLayer` ennen sen asettamista. Avatarin skriptissä kirjoitusmetodi aiheuttaa poikkeuksen, kuten kaikki käyttöoikeustarkistuksen sisältävät kutsut (katso [Käyttöoikeudet](/wasm/permissions#avatar-scripts)).

## Törmäysmatriisi [#the-collision-matrix]

Peli muuttaa vain törmäyksiä, joissa vähintään toinen osapuoli on sisältötasolla (16...31). Tasojen 0...15 keskinäiset törmäykset määräytyvät aina pelin omista fysiikka-asetuksista, eikä niitä voi muuttaa.

Ilman mukautettua matriisia kaikki tasot törmäävät tasoihin 16...31 lukuun ottamatta tasoja `UI` (5) ja `UIInternal` (15). Kun [CVR World](/cck/components/cvr-world) -komponentin asetukset Use Advanced Settings ja Use Custom Collision Matrix ovat käytössä, peli käyttää näille pareille määritetyn `collisionMatrix`-kentän arvoja. CCK kopioi matriisin projektin Physics-asetuksista toiminnolla Capture Collision Matrix. Määritä siis matriisi ensin Unityn Project Settings -ikkunassa ja kopioi se ennen sisällön lähettämistä.

| Matriisin rivi | Vaikutus pelissä |
|------------|----------------|
| Mikä tahansa taso suhteessa tasoihin 16...31 | Törmäykset määräytyvät määritetyn matriisin mukaan. |
| `PlayerLocal` (8) suhteessa tasoihin 16...31 | Määrää myös, törmäävätkö paikallisen pelaajan liikeohjain ja kolmannen persoonan kamera kyseiseen sisältötasoon. |
| Tasojen 0...15 keskinäiset parit | Ohitetaan. Pelin asetukset jäävät voimaan. |

Peli asettaa matriisin maailman latauksessa. Kun seuraavassa maailmassa ei ole lisäasetuksia, peli palauttaa oletusmatriisin.

## Kamerat ja Camera Only -taso [#cameras-and-the-camera-only-layer]

Jos maailmassa on vertailukamera, peli ohittaa sen karsintamaskin. Pelaajan kamera renderöi kaikki tasot paitsi tasot 12 (`Camera Only`), 13 ja 15. Ilman vertailukameraa käytetään oletusmaskia, josta samat kolme tasoa puuttuvat. Pelaajan kameran jälkikäsittelyyn sisältyy aina pelin alue tasolla 13, eikä kamera koskaan lue tason 12 alueita.

Kannettava kamera käyttää pohjana pelaajan kameran maskia, lisää siihen tason 12 ja poistaa tason 15. Siinä on omat näkyvyysvalinnat tasoille `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) ja `PlayerNetwork` (10), ja se lukee tason 12 jälkikäsittelyalueet. Polkua seuraava kamera lisää myös tason 12 ja poistaa tasot 5 ja 15.

Tasolla `Camera Only` olevat objektit näkyvät siis vain kannettavassa kamerassa ja sen polkutilassa. Tasolle sopivat esimerkiksi piilotetut apuobjektit, valokuvien taustat tai vain kuviin vaikuttavat jälkikäsittelyalueet. Peili heijastaa tason vain, jos se sisältyy peilin heijastusmaskiin. CCK varoittaa tällaisesta peilistä.

## Aiheesta lisää [#related]

[Sisällön suodatus](/cck/content-filtering) kuvaa latauksen vaiheet, joissa objekteja siirretään tasolta toiselle. [CVR Mirror](/cck/components/cvr-mirror) käsittelee peilien tasojen määritystä.
