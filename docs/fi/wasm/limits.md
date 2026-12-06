---
title: Rajoitukset
description: CVR:n WASM-skriptien laskenta-ajan, muistin, tallennuksen ja verkkoliikenteen rajat sekä rajoitetut Unity-kutsut ja käytöstä poistetut WASM-ominaisuudet.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Jokaisella skriptiin tulevalla kutsulla on millisekunteina mitattava laskentabudjetti, joka otetaan virtuaalikoneen täydentyvästä aikavarannosta. Maailman 10 sekunnin varannosta kutsulle annetaan vähintään 10 ja enintään 200 ms, kun taas propeilla ja avatareilla varanto on 0,5 sekuntia ja kutsukohtaiset rajat ovat 2 ja 50 ms. Budjetin ylitys keskeyttää kutsun WASM-suoritusvirheeseen. Suojaluokat rajoittavat lisäksi riskialttiimpia Unity-kutsuja. Tallennuskiintiö on oletuksena 4 Mt maailmaa kohti, ja verkkoliikenteen enimmäisnopeus on 8 kt/s virtuaalikonetta kohti.

## Laskentabudjetti [#compute-budget]

Laskentabudjetin toteutus on luokassa `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). Taulukossa käytetään luokan CCK-versiossa määriteltyjen paikallisten muuttujien nimiä.

Kullakin `WasmVM`-virtuaalikoneella on oma millisekunteina mitattava aikavarantonsa. Ennen kutsua varanto täydentyy kapasiteettiinsa asti sen mukaan, paljonko edellisestä kutsusta on kulunut aikaa. Kutsun budjetti määräytyy varannon senhetkisen määrän mukaan ala- ja ylärajan puitteissa. Kun kutsu palaa, varannosta vähennetään kutsuun kulunut aika.

| Asetus | Maailman virtuaalikone | Esineen tai avatarin virtuaalikone |
| --- | --- | --- |
| `maxBucketCapacity` | 10 000 ms | 500 ms |
| `bucketFillRate` | 200 ms sekunnissa | 50 ms sekunnissa |
| `minEpochTime` (kutsukohtainen alaraja) | 10 ms | 2 ms |
| `maxEpochTime` (kutsukohtainen yläraja) | 200 ms | 50 ms |

Maailmaskripti voi käytännössä käyttää laskentaan keskimäärin 200 ms sekunnissa (20 %), kun taas propin tai avatarin skripti voi käyttää keskimäärin 50 ms sekunnissa (5 %). Jos skripti kuluttaa aikaa tätä nopeammin, varanto ehtyy ja seuraaville kutsuille jää vain alarajan verran aikaa. Ensimmäisen ruudun jälkeen yksittäisen kutsun budjetti noudattaa aina ala- ja ylärajaa, vaikka varanto olisi tyhjä.

Ensimmäisessä ruudussa kutsukohtaiset rajat eivät vielä päde: koko aikavaranto on käytettävissä, kunnes ensimmäinen `PostFixedUpdate`-tapahtuma on käsitelty. Koska uuden virtuaalikoneen varanto on aluksi täynnä, alustus (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) ja ensimmäisen ruudun tapahtumat voivat viedä maailmassa enintään 10 s ja propissa tai avatarissa 0,5 s. Budjetti kuluu vierasmoduuliin siirtymisestä kutsun paluuseen asti, joten myös isäntäsidonnoissa kulunut aika lasketaan mukaan.

Budjettia valvoo `WasmEpochTimer`-säie luokassa `WasmManager`. Säie odottaa, kunnes budjettiin varattu aika on kulunut, ja kutsuu sitten `Engine.IncrementEpoch()`-metodia. Store-instanssin aikaraja on yksi epookki, joten vierasmoduulin suoritus keskeytyy WASM-suoritusvirheeseen seuraavassa epookkitarkistuksessa.

### WASM-suoritusvirheen seuraukset [#what-a-trap-does]

WASM-suoritusvirheen seuraukset riippuvat siitä, missä vaiheessa virhe syntyy. Jos virhe tapahtuu alustuksen aikana (`CreateInstance` tai `DeserializeInstance`), virtuaalikone käsittelee `TrapException`-poikkeuksen, kirjaa sen lokiin ja asettaa tilan `IsCrashed = true`, minkä jälkeen se ei enää saa tapahtumia.

Kun tapahtumia välitetään (`Update`, fysiikka-, peli- ja skriptitapahtumat), `WasmVM` jättää poikkeuksen käsittelemättä nykyisessä peliversiossa. Unity kirjaa poikkeuksen lokiin, mutta virtuaalikone saa edelleen tapahtumia, joten budjettinsa joka ruudussa ylittävä skripti aiheuttaa WASM-suoritusvirheen joka ruudussa.

Pysäytä virtuaalikone tarvittaessa kutsumalla `WasmUtils.CrashVM()`-metodia (`WasmUtils_fn_CrashVM_1`), joka merkitsee virtuaalikoneen kaatuneeksi.

### FixedUpdate-taajuuden vaihtelu [#variable-fixedupdate-rate]

ChilloutVR sovittaa `Time.fixedDeltaTime`-arvon käyttäjän näytön virkistystaajuuteen, joten arvo voi vaihdella peliasiakkaasta toiseen. Lue siksi `Time.fixedDeltaTime` suoraan, sillä Unityn oletusarvo `0.02` ei päde kaikilla peliasiakkailla.

## WASM-ominaisuusliput [#wasm-feature-flags]

`WasmManager.Awake()` määrittää, mitkä ominaisuusliput ovat käytössä.

| Ominaisuus | Asetus |
| --- | --- |
| Epookkikeskeytys | Käytössä |
| Viitetyypit | Käytössä |
| Usean arvon palautus | Käytössä |
| Muistin lohko-operaatiot | Käytössä |
| Virheenkorjaustiedot | Käytössä |
| SIMD | Käytössä |
| WASM-poikkeukset | Käytössä (`WithWasmExceptions(true)` kirjaston `CVR.Wasmtime` asetuksissa) |
| Säikeet | Pois käytöstä |

## Muisti [#memory]

Koska muistille ei ole asetettu rajaa eikä Store-instanssille resurssirajoitinta, käytössä ovat Wasmtimen oletusasetukset. Jos `memory.grow` kasvattaa muistia hallitsemattomasti, kasvua rajoittavat vain Wasmtimen omat rajat ja isäntäprosessi.

## Unity-kutsujen suojaukset [#guards]

Generoidut sidonnat ohjaavat useiden Unityn jäsenten kutsut `WasmScripting`-nimiavaruuden suojaluokkien kautta. CCK:n mukana toimitetaan kopiot näistä luokista. Jos kutsu rikkoo rajoitusta, suojaluokka aiheuttaa `InvalidOperationException`-poikkeuksen, joka näkyy skriptille tavallisena poikkeuksena.

| Suojaluokka | Mitä se valvoo |
| --- | --- |
| `WasmTextureGuards` | Tekstuurin enimmäiskoko on 16 384 kullakin akselilla ja enintään 1 GiB tekstuuria tai renderöintitekstuuria kohti. Alustamattoman tekstuurin luominen (`createUninitialized: true`) estetään. `RenderTexture.GetTemporary`-kutsujen tuloksia seurataan ja ne vapautetaan, kun maailman lataus puretaan. |
| `WasmShaderGuards` | `Shader.SetGlobal*` hyväksyy vain metodilta `Shader.PropertyToID` saadut ominaisuustunnisteet, joiden nimet alkavat merkkijonolla `_CCK`, `_AudioTexture` tai `_Udon`. Muutetut globaalit arvot nollataan, kun maailman lataus puretaan. |
| `WasmGlobalStateGuards` | Vektorien `Physics.gravity` ja `Physics2D.gravity` pituus on enintään 1 000. Varjoetäisyyden ala- ja ylärajat ovat 0 ja 10 000, ja varjokaskadien jakokohtien rajat ovat 0 ja 1. Arvojen on oltava äärellisiä. Skriptien luomia NavMesh-tietoja, linkkejä ja agenttiasetuksia seurataan. |
| `WasmEngineGuards` | `Light.cullingMask` poistaa maskista aina tasot 13, 14 ja 15 (maski `57344`). `AudioClip.Create` vaatii vähintään yhden ja enintään kahdeksan kanavaa. Näytteenottotaajuuden pitää olla vähintään 1 000 Hz ja enintään 192 000 Hz. Näytteiden ja kanavien määrän tulo saa olla enintään 48 000 000. `AddComponent<AudioSource>` ohjaa äänilähteen maailman äänitehosteiden mikseriryhmään. `Destroy` poistaa objektin sisällön siivousluettelosta. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` ja muut vastaavat metodit palauttavat oletusarvot, kun `WasmInputGate.BlockInput` on asetettu. |

Kun peli purkaa maailman, `WorldManager` kutsuu metodia `WasmGlobalStateGuards.RestoreAll()`, joka palauttaa `Time.timeScale`-arvoksi 1 ja painovoimaksi `(0, -9.81, 0)`. Metodi palauttaa myös 2D-tasojen törmäysmaskit ja varjoasetukset sekä poistaa skriptin luomat NavMesh-tiedot, linkit ja agenttiasetukset.

Valtaosa suojatuista jäsenistä on käytettävissä vain maailmoissa, kuten sivun [Arkkitehtuuri](architecture.md#what-only-the-world-linker-has) luettelosta käy ilmi.

## Tiedostotallennus [#file-storage]

Tallennuksen rajat on koottu alla olevaan taulukkoon. Koko rajapinta kuvataan sivulla [Tiedostotallennus](file-storage.md).

| Rajoitus | Arvo |
| --- | --- |
| Oletuskiintiö | `4194304` tavua (4 Mt) maailmaa kohti (`WorldPermissions.FileStorageStorageLimit`). Käyttäjä voi muuttaa tallennuskiintiötä maailman käyttöoikeussivulla. |
| Käyttöoikeus | Edellyttää maailman käyttöoikeutta `FileStorageApiAllowed`. Rajapinta on käytettävissä vain maailman linkittäjässä. Nykyisessä peliversiossa tiedoston luominen edellyttää myös käyttöoikeutta `FileStorageReadRawFiles`. |
| Tiedostonimet ja tiedostojen määrä | `MaxFileNameCharacterLimit` rajaa nimen 100 merkkiin ja `MaxFileLimit` määrän 1 000 tiedostoon (`FileStorageManager`). Metodin `Path.GetInvalidFileNameChars()` palauttamat merkit poistetaan ennen pituuden tarkistusta. |

## Verkkoliikenne [#networking]

Verkkoliikenteen rajat määritellään `WasmNetworkManager`-luokan vakioissa. Sivulla [Verkkoliikenne](networking.md) kuvataan, miten ne ohjaavat viestijonoa ja erälähetystä.

| Vakio | Arvo | Merkitys |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Jatkuva lähetysnopeus virtuaalikonetta kohti. Lähetettyjen tavujen laskuri pienenee tällä nopeudella. |
| `MaxBytesSendSpike` | 32768 | Lähetyserä jää odottamaan, jos sen lähettäminen nostaisi laskurin tämän rajan yli. |
| `MaxBytesQueued` | 262144 | Viestit pudotetaan, jos virtuaalikoneen jono muuten ylittäisi tämän rajan. |
| `MaxBatchBytes` | 8128 | Suurin lähetyserä. Yhden viestin otsakkeineen pitää mahtua erään, ja otsakkeet vievät 15 tavua. Siksi viestit, joiden sisältö ylittää 8 113 tavua, pudotetaan. |

## Ensimmäinen koonti ja lataus [#startup-cost]

Kun CCK tekee koneella ensimmäisen koonnin, se lataa .NET SDK:n, WASI SDK:n ja CCK:n WASM-moduulin CVR:n koontityökalujen kansioon, josta samat tiedostot ovat käytettävissä myöhemmissä koonneissa. Vastaavasti peliasiakas kääntää moduulin ensimmäisellä latauskerralla ja tallentaa välimuistiin serialisoidun kopion. Seuraavilla latauskerroilla peliasiakas deserialisoi kopion, jolloin moduuli latautuu huomattavasti nopeammin.

## Vältettävät käytännöt [#things-to-avoid]

| Vältä | Syy ja vaihtoehto |
| --- | --- |
| Pitkät silmukat yhdessä tapahtumassa | Esineissä ja avatareissa ehdoton yläraja on 50 ms kutsua kohti. Tyhjästä aikavarannosta saat vain 2 ms. |
| Suurten taulukoiden varaaminen joka ruudussa | Vierasmoduulin muistinkäyttö kasvaa eikä pienene. |
| Useat isäntäkutsut jokaista käyttäytymiskomponenttia kohti joka ruudussa | Jokainen kutsu siirtää suorituksen isännälle. Pidä arvot välimuistissa ja tee työ erissä. |
| Jokaisen pelaajan tietojen kysely joka ruudussa | Ylläpidä omaa luetteloa tapahtumien `OnPlayerJoined` ja `OnPlayerLeft` perusteella. |

## Lähdeviitteet [#source]

| Tyyppi | Mitä se kattaa |
| --- | --- |
| `WasmVM` | Täydentyvä aikavaranto ja WASM-suoritusvirheiden käsittely. |
| `WasmManager` | Ominaisuusliput ja epookkiajastimen säie. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Suojaukset. |
| `WasmNetworkManager` | Verkkoliikenteen vakiot. |
| `FileStorageManager` | Tiedostojen määrän ja nimen pituuden rajat. |

## Aiheesta lisää [#related]

Sivulla [Arkkitehtuuri](architecture.md) kuvataan ajastimen ja linkittäjien paikka ajoympäristössä, ja [Ajonaikainen elinkaari](runtime-lifecycle.md) kertoo, mitkä kutsut kuluttavat aikavarantoa. Sivulla [Suorituskyky](performance.md) käsitellään keinoja pysyä laskentabudjetissa.
