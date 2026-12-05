---
title: Rajoitukset
description: Kuinka paljon laskenta-aikaa, muistia, tallennustilaa ja verkkokaistaa CVR:n WASM-skripti saa, mitä Unity-kutsuja rajoitetaan ja mitkä WASM-ominaisuudet ovat pois käytöstä.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Jokainen skriptikutsu saa virtuaalikoneensa aikavarannosta millisekunteina mitattavan laskentabudjetin. Maailman aikavaranto on 10 sekuntia, ja siitä saa kutakin kutsua kohti vähintään 10 ms ja enintään 200 ms. Esineen ja avatarin aikavaranto on 0,5 sekuntia, ja kutsun ala- ja ylärajat ovat 2 ms ja 50 ms. Budjetin ylitys aiheuttaa WASM-suoritusvirheen. Suojaluokat rajoittavat myös riskialttiimpia Unity-kutsuja. Tallennuskiintiö on oletuksena 4 Mt maailmaa kohti ja verkkoliikenteen raja on 8 kt/s virtuaalikonetta kohti.

## Laskentabudjetti

Lähde on `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). CCK:n versio luokasta käyttää alla nimettyjä paikallisia muuttujia.

Jokaisella `WasmVM`-virtuaalikoneella on oma millisekunteina mitattava täydentyvä aikavarantonsa. Ennen kutsua varanto täydentyy sen mukaan, kuinka paljon todellista aikaa edellisestä kutsusta on kulunut, enintään täyteen kapasiteettiinsa. Kutsu saa budjetikseen varannossa jäljellä olevan ajan, kuitenkin vähintään alarajan ja enintään ylärajan verran. Kun kutsu palaa, sen todellinen kesto vähennetään varannosta.

| Asetus | Maailman virtuaalikone | Esineen tai avatarin virtuaalikone |
| --- | --- | --- |
| `maxBucketCapacity` | 10 000 ms | 500 ms |
| `bucketFillRate` | 200 ms sekunnissa | 50 ms sekunnissa |
| `minEpochTime` (kutsukohtainen alaraja) | 10 ms | 2 ms |
| `maxEpochTime` (kutsukohtainen yläraja) | 200 ms | 50 ms |

Käytännössä maailman skripti voi käyttää laskentaan keskimäärin 200 ms sekunnissa (20 %) ja esineen tai avatarin skripti 50 ms sekunnissa (5 %). Jos käytät aikaa tätä enemmän, varanto tyhjenee ja myöhemmät kutsut saavat vain alarajan verran aikaa. Ensimmäisen ruudun jälkeen yksittäisen kutsun budjetti pysyy aina ala- ja ylärajan välillä, vaikka varanto olisi tyhjä.

Ensimmäinen ruutu on poikkeus. Kutsun budjetti on koko jäljellä oleva varanto ilman ala- tai ylärajaa, kunnes ensimmäinen `PostFixedUpdate`-tapahtuma on käsitelty. Uusi virtuaalikone aloittaa täydellä varannolla, joten alustus (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) ja ensimmäisen ruudun tapahtumat voivat käyttää maailmassa enintään 10 s ja esineessä tai avatarissa 0,5 s. Budjetti mitataan todellisena kuluneena aikana vierasmoduuliin siirtymisestä sieltä palaamiseen, joten myös isäntäsidonnoissa kulunut aika lasketaan mukaan.

Budjettia valvoo säie `WasmEpochTimer` luokassa `WasmManager`. Se odottaa budjetin verran ja kutsuu sitten metodia `Engine.IncrementEpoch()`. Wasmtimen Store-instanssin aikaraja on yksi epookki, joten vierasmoduulin suoritus päättyy WASM-suoritusvirheeseen seuraavassa epookkitarkistuksessa.

### Mitä WASM-suoritusvirheestä seuraa

Seuraukset riippuvat siitä, missä vaiheessa virhe tapahtuu. Alustuksen aikana (`CreateInstance` tai `DeserializeInstance`) virtuaalikone ottaa `TrapException`-poikkeuksen kiinni, kirjaa sen lokiin ja asettaa tilan `IsCrashed = true`. Kaatunut virtuaalikone ei enää saa tapahtumia.

Tapahtumia välitettäessä (`Update`, fysiikka-, peli- ja skriptitapahtumat) `WasmVM` ei ota poikkeusta kiinni tässä peliversiossa. Poikkeus näkyy Unityn lokissa ja virtuaalikone saa edelleen uusia tapahtumia. Jos skripti ylittää budjettinsa joka ruudussa, se aiheuttaa myös WASM-suoritusvirheen joka ruudussa.

Jos haluat pysäyttää virtuaalikoneen tarkoituksella, `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) merkitsee sen kaatuneeksi.

### Vaihteleva FixedUpdate-taajuus

CVR:ssä `Time.fixedDeltaTime` seuraa käyttäjän näytön virkistystaajuutta, joten arvo vaihtelee peliasiakkaasta toiseen. Lue `Time.fixedDeltaTime` suoraan, sillä Unityn oletusarvoon `0.02` ei voi luottaa.

## WASM-ominaisuusliput

Asetukset määritellään metodissa `WasmManager.Awake()`.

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

## Muisti

Muistirajaa tai Store-instanssin resurssirajoitinta ei ole määritetty, joten Wasmtime käyttää oletusasetuksiaan. Jos `memory.grow` kasvattaa muistia hallitsemattomasti, sitä rajoittavat vain Wasmtimen omat rajat ja isäntäprosessi.

## Suojaukset

Luodut sidonnat ohjaavat useita Unityn jäseniä `WasmScripting`-nimiavaruuden suojaluokkien kautta. CCK sisältää niistä kopiot. Rajoituksen rikkominen aiheuttaa `InvalidOperationException`-poikkeuksen, jonka skriptisi saa tavallisena poikkeuksena.

| Suojaluokka | Mitä se valvoo |
| --- | --- |
| `WasmTextureGuards` | Tekstuurin enimmäiskoko on 16 384 kullakin akselilla ja enintään 1 GiB tekstuuria tai renderöintitekstuuria kohti. Alustamattoman tekstuurin luominen (`createUninitialized: true`) estetään. `RenderTexture.GetTemporary`-kutsujen tuloksia seurataan ja ne vapautetaan, kun maailman lataus puretaan. |
| `WasmShaderGuards` | `Shader.SetGlobal*` hyväksyy vain metodilta `Shader.PropertyToID` saadut ominaisuustunnisteet, joiden nimet alkavat merkkijonolla `_CCK`, `_AudioTexture` tai `_Udon`. Muutetut globaalit arvot nollataan, kun maailman lataus puretaan. |
| `WasmGlobalStateGuards` | Vektorien `Physics.gravity` ja `Physics2D.gravity` pituus on enintään 1 000. Varjoetäisyyden ala- ja ylärajat ovat 0 ja 10 000, ja varjokaskadien jakokohtien rajat ovat 0 ja 1. Arvojen on oltava äärellisiä. Skriptien luomia NavMesh-tietoja, linkkejä ja agenttiasetuksia seurataan. |
| `WasmEngineGuards` | `Light.cullingMask` poistaa maskista aina tasot 13, 14 ja 15 (maski `57344`). `AudioClip.Create` vaatii vähintään yhden ja enintään kahdeksan kanavaa. Näytteenottotaajuuden pitää olla vähintään 1 000 Hz ja enintään 192 000 Hz. Näytteiden ja kanavien määrän tulo saa olla enintään 48 000 000. `AddComponent<AudioSource>` ohjaa äänilähteen maailman äänitehosteiden mikseriryhmään. `Destroy` poistaa objektin sisällön siivousluettelosta. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` ja muut vastaavat metodit palauttavat oletusarvot, kun `WasmInputGate.BlockInput` on asetettu. |

Kun maailman lataus puretaan, `WorldManager` kutsuu metodia `WasmGlobalStateGuards.RestoreAll()`. Se asettaa ominaisuuden `Time.timeScale` takaisin arvoon 1 ja painovoiman arvoon `(0, -9.81, 0)`. Se palauttaa myös 2D-tasojen törmäysmaskit ja varjoasetukset sekä poistaa skriptin luomat NavMesh-tiedot, linkit ja agenttiasetukset.

Useimmat suojatut jäsenet ovat käytettävissä vain maailmoissa. Ne luetellaan sivulla [Arkkitehtuuri](architecture.md#what-only-the-world-linker-has).

## Tiedostotallennustila

Koko rajapinta on kuvattu sivulla [Tiedostotallennustila](file-storage.md). Tallennusta koskevat seuraavat rajat.

| Rajoitus | Arvo |
| --- | --- |
| Oletuskiintiö | `4194304` tavua (4 Mt) maailmaa kohti (`WorldPermissions.FileStorageStorageLimit`). Käyttäjä voi muuttaa tallennuskiintiötä maailman käyttöoikeussivulla. |
| Käyttöoikeus | Edellyttää maailman käyttöoikeutta `FileStorageApiAllowed`. Rajapinta on käytettävissä vain maailman linkittäjässä. Nykyisessä peliversiossa tiedoston luominen edellyttää myös käyttöoikeutta `FileStorageReadRawFiles`. |
| Tiedostonimet ja tiedostojen määrä | `MaxFileNameCharacterLimit` rajaa nimen 100 merkkiin ja `MaxFileLimit` määrän 1 000 tiedostoon (`FileStorageManager`). Metodin `Path.GetInvalidFileNameChars()` palauttamat merkit poistetaan ennen pituuden tarkistusta. |

## Verkkoliikenne

Nämä vakiot määritellään luokassa `WasmNetworkManager`. [Verkkoliikenne](networking.md) kertoo, miten viestijono ja erälähetys käyttävät niitä.

| Vakio | Arvo | Merkitys |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Jatkuva lähetysnopeus virtuaalikonetta kohti. Lähetettyjen tavujen laskuri pienenee tällä nopeudella. |
| `MaxBytesSendSpike` | 32768 | Lähetyserä jää odottamaan, jos sen lähettäminen nostaisi laskurin tämän rajan yli. |
| `MaxBytesQueued` | 262144 | Viestit pudotetaan, jos virtuaalikoneen jono muuten ylittäisi tämän rajan. |
| `MaxBatchBytes` | 8128 | Suurin lähetyserä. Yhden viestin otsakkeineen pitää mahtua erään, ja otsakkeet vievät 15 tavua. Siksi viestit, joiden sisältö ylittää 8 113 tavua, pudotetaan. |

## Ensimmäisen käynnistyksen kustannus

Ensimmäinen CCK-koonti koneella lataa .NET SDK:n, WASI SDK:n ja CCK:n WASM-moduulin CVR:n koontityökalujen kansioon. Myöhemmät koonnit käyttävät samoja tiedostoja. Peliasiakas toimii samalla periaatteella. Ensimmäisellä latauskerralla se kääntää moduulin ja kirjoittaa serialisoidun kopion välimuistiin. Seuraavilla kerroilla se lukee moduulin tästä kopiosta, mikä on paljon nopeampaa.

## Vältettävät käytännöt

| Vältä | Syy ja vaihtoehto |
| --- | --- |
| Pitkät silmukat yhdessä tapahtumassa | Esineissä ja avatareissa ehdoton yläraja on 50 ms kutsua kohti. Tyhjästä aikavarannosta saat vain 2 ms. |
| Suurten taulukoiden varaaminen joka ruudussa | Vierasmoduulin muistinkäyttö kasvaa eikä pienene. |
| Useat isäntäkutsut jokaista käyttäytymiskomponenttia kohti joka ruudussa | Jokainen kutsu siirtää suorituksen isännälle. Pidä arvot välimuistissa ja tee työ erissä. |
| Jokaisen pelaajan tietojen kysely joka ruudussa | Ylläpidä omaa luetteloa tapahtumien `OnPlayerJoined` ja `OnPlayerLeft` perusteella. |

## Lähde

| Tyyppi | Mitä se kattaa |
| --- | --- |
| `WasmVM` | Täydentyvä aikavaranto ja WASM-suoritusvirheiden käsittely. |
| `WasmManager` | Ominaisuusliput ja epookkiajastimen säie. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Suojaukset. |
| `WasmNetworkManager` | Verkkoliikenteen vakiot. |
| `FileStorageManager` | Tiedostojen määrän ja nimen pituuden rajat. |

## Katso myös

[Arkkitehtuuri](architecture.md) näyttää, missä ajastin ja linkittäjät ovat. [Ajonaikainen elinkaari](runtime-lifecycle.md) kertoo, mitkä kutsut kuluttavat aikavarantoa. [Suorituskyky](performance.md) auttaa pysymään budjetissa.
