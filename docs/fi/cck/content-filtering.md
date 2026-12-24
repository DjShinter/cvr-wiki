---
title: "Sisällön suodatus"
description: "Avatarin, propin ja maailman käsittely latauksessa. Pelaajan suodattimet, estetty sisältö, vara-avatar, varjostinsuodatus, SPI-yhteensopivuus, vanhan sisällön korjaukset ja materiaalien kopiointi."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Peli suodattaa jokaisen avatarin, propin ja maailman ennen sen lisäämistä näkymään. Suodatin poistaa kielletyt ja katsojan estämät komponentit, korvaa varjostimet tarvittaessa ja kopioi materiaaleja ladatuille kopioille. Suodatus selittää, miksi editorissa toimiva sisältö voi näkyä pelissä eri tavalla tai miksi osa siitä voi puuttua.

## Latausvaiheet [#the-load-pipeline]

1. Ennen avatarin lataamista peli tarkistaa käyttäjän estoperusteet (pelaajakohtaisen moderoinnin, sisältötunnisteet ja näkyvyyden) sekä pelaajan enimmäislatauskoon. Jos kukaan instanssissa ei näyttäisi avataria, peli jättää sen lataamatta ja käyttäjä saa vara-avatarin.
2. Sisältöpaketti otetaan käyttöön. Peli lukee sisällön yhteensopivuusversion rajapinnasta ja tarkistaa paketin otsaketiedoista, onko se koottu Unity 2019:llä. Molemmat vaikuttavat siihen, mitkä jäljempänä kuvatut vanhan sisällön korjaukset tehdään.
3. **Lähdesuodatus** suoritetaan prefabille kerran pakettia kohden. Se poistaa komponenttityypit, joilla ei ole sääntöä kyseiselle sisältötyypille (katso [Sallitut komponentit](/cck/allowed-components)), poistaa kielletyt UnityEvent-kutsut käytöstä, palauttaa GameObjectien tunnisteeksi `Untagged`, korjaa tasot ja valmistelee luettavat törmäytinmeshit.
4. Kukin kopio luodaan passiivisena ja käsitellään **kopiokohtaisessa suodatuksessa**. Tässä vaiheessa sovelletaan katsojan suodattimia ja kopiokohtaisia lukumäärärajoja, siirretään avatarit pelaajatasoille ja kopioidaan materiaalit. Työ jaetaan usealle ruudulle, ja kaikki lataukset jakavat 3 ms:n ruutukohtaisen budjetin.
5. Jos kopiokohtainen suodatus aiheuttaa poikkeuksen, avatarin tilalla näytetään vara-avatar, jossa lukee `Error`. Jos yksittäinen komponentti aiheuttaa poikkeuksen suodatuksessa, se tuhotaan ja muiden käsittely jatkuu.

Maailmoissa molemmat vaiheet suoritetaan samalla kertaa näkymälle ja myöhemmin uudelleen kullekin luotavalle prefabille. Katsojan suodatusasetukset eivät koske maailmoja, joten alla olevat asetukset eivät poista maailmasta mitään.

## Suodatusasetukset [#filter-settings]

Pelaaja määrittää suodattimet erikseen avatareille ja propeille. Kullakin suodattimella on kolme kokonaislukuna tallennettavaa arvoa.

| Arvo | Merkitys |
|-------|---------|
| `0` | Poistetaan kaikilta. |
| `1` | Poistetaan, ellei avatar ole kaverin käytössä tai propi kaverin maailmaan tuoma. Oma avatar ja omat propit käsitellään kuten kavereiden sisältö. |
| `2` | Ei poisteta. |

Taulukossa näkyvät suodattimen poistamat osat, komponenttisäännön `Removable`-lippu ja oletusarvot. Avatarien asetusavaimet ovat muotoa `ContentFilter<Name>` ja propien muotoa `ContentFilterProps<Name>`, ellei taulukossa mainita muuta.

| Suodatin (`Name`) | `Removable`-lippu | Poistettavat osat tai toiminnot | Avatarin oletus | Propin oletus |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), myös `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) ja kaikki äänisuodattimet | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unityn chorus-, särö-, kaiku-, yli- ja alipäästö- sekä jälkikaikusuodattimet ja `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Kaikki `AudioSource`-komponentit, joiden Spatial Blend on alle `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, sen renderöijä ja voimakentät | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`. Lisäksi hiukkasjärjestelmien Lights-moduuli poistetaan käytöstä. | 2 | 2 |
| `Collider` | `Colliders` (64) | Box Collider, Capsule Collider, Sphere Collider ja Mesh Collider sekä avatareilla Wheel Collider | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Avatareilta kaikki törmäyttimet paitsi oman avatarin laukaisutörmäyttimet. Propeilta kiinteät törmäyttimet. Niiden laukaisutörmäyttimet ja Wheel Collider -komponentit säilyvät, mutta eivät törmää paikalliseen pelaajaan. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Oman avatarin kiinteät törmäyttimet | vain oma avatar | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Hiukkasten törmäykset paikallisen pelaajan tason kanssa | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone sekä Magica Clothin Bone Cloth ja Bone Spring | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Magica Clothin Mesh Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Dynamic Bonen ja Magica Clothin törmäyttimet | 2 | 2 |
| `InteractionMovementParentEnabled` (yhteinen) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | vain propit | 1 |
| `WindZones` | `WindZone` (32768) | Unityn ja Magican tuulialueet | vain propit | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | vain propit | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | vain propit | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Varjostimet korvataan poistamatta mitään. Katso jäljempänä. | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Lua-skriptejä ei käynnistetä. | 1 | 1 |

Kun pelaaja valitsee avatarille moderointitoiminnon **Show**, kamerat, valot, dynaamiset luut, dynaaminen mesh, dynamiikan törmäyttimet ja skriptit säilyvät suodatinasetuksista riippumatta. Äänen, hiukkasten, törmäyttimien ja varjostimien suodatus on edelleen käytössä.

Skriptien suodatus vaikuttaa vain skriptaushaaroissa. Oletushaaran `public` sallittujen komponenttien luettelossa ei ole sääntöä Lua- eikä WASM-komponenteille, joten ne poistetaan kaikista avatareista, propeista ja maailmoista.

Avatarin säilyviin törmäyttimiin lisätään painovoimaton kinemaattinen `Rigidbody`, jos sellaista ei vielä ole. Oman avatarin lonkkaluun alta poistetaan aina kiinteät törmäyttimet, jotta ne eivät työnnä paikallista pelaajaa. Avatarien ja propien hiukkaset eivät törmää tasoon 2 (`Ignore Raycast`), ja törmäyttimen voima rajataan enintään arvoon `1000000`.

## Suodatuksessa sovellettavat rajat [#limits-applied-while-filtering]

Peli laskee tiettyjen komponenttien määrän kussakin ladatussa kopiossa ja poistaa rajan ylittävät komponentit. Avatarilla ja propilla voi olla enintään 100 äänilähdettä ja 100 äänisuodatinta, ja propilla voi olla yksi videosoitin. Muut luvut ja pelaajan valittavissa olevat kokeelliset Advanced Safety -rajat ovat sivulla [Sisällön rajat](/cck/content-limits).

## Estetty sisältö ja vara-avatar [#blocked-content-and-the-fallback-avatar]

Kun avataria ei voida tai saada ladata, peli näyttää sen käyttäjälle vara-avatarin, jossa lukee eston syy. Syyt tulevat lippuluettelotyypistä `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Syy | Arvo | Vara-avatarin teksti | Selitys |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Pelaajan avatar kirjautumishuoneessa. |
| `AvatarRemoved` | 2 | Avatar Removed | Avatar ei ole enää saatavilla. |
| `LoadFailed` | 4 | Failed to load Avatar | Luonti sisältöpaketista epäonnistui. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Sisältöpakettia ei voitu ladata. |
| `AsyncError` | 16 | Async Error | Alustustehtävä epäonnistui suodatuksen jälkeen. |
| `FilterError` | 32 | Error | Sisältösuodatin aiheutti poikkeuksen. |
| `Incompatible` | 64 | Content Incompatible | Rajapinta merkitsee avatarin yhteensopimattomaksi (väärä alusta, versiotuen tai kelvollisen avaimen puuttuminen). |
| `MaxSize` | 128 | Blocked by Max Size | Tiedosto ylittää pelaajan `ContentFilterMaxDLSize`-rajan megatavuina. Arvo `0` tarkoittaa, ettei rajaa ole. |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Pelaaja on estänyt avatarin tai sen käyttäjän. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Pelaaja on erikseen piilottanut avatarin. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Sisällöllä on tunniste `Explicit` tai `Gore`, eikä pelaaja ole sallinut aikuisille tarkoitettua sisältöä. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | Pelaajan `ContentFilterVisibility` piilottaa muiden kuin kavereiden avatarit tai kaikkien avatarit. |
| `Explicit` ... `Jumpscare` | 8192 ... 1048576 | Avatar Blocked by (tunnisteiden nimet) | Avatarilla on pelaajan suodattama tunniste. Katso jäljempänä. |

Vara-avatar käyttää samoja pelaajatasoja kuin tavallinen avatar ja käy läpi saman kopiokohtaisen suodatuksen. Propeilla ei ole varamallia. Estettyä propia ei luoda, ja syy (”Prop Blocked by Self Moderation”, ”Blocked by Max Size” tai tunnisteiden nimet) näytetään HUD-ilmoituksena. Propien koon tarkistuksessa käytetään asetusta `ContentFilterPropsMaxDLSize`. Omat propit ohittavat näkyvyyssuodattimen, eikä järjestelmän luomaa propia estetä.

## Aikuisille tarkoitettu sisältö ja sisältötunnisteet [#mature-content-and-content-tags]

Tunnisteet tulevat julkaisussa asetetuista metatiedoista. Tunnisteet ovat `Gore`, `Horror`, `Jumpscare`, `Explicit` (alastomuus), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` ja `LongRangeAudio`. Peli tarkistaa ne seuraavassa järjestyksessä.

1. Erikseen piilotettu avatar tai propi estetään syyllä `Hidden`.
2. Tunnisteella `Explicit` tai `Gore` merkitty sisältö on tarkoitettu aikuisille. Jos sitä ei ole sallittu, sisältö estetään syyllä `MatureContent`. Tilillä on oltava avattu käyttöoikeus, ja asetus on otettava käyttöön. Moderoinnin kautta pakotettu näyttäminen ei ohita tätä tarkistusta.
3. Erikseen näkyviin pakotettu sisältö näytetään tästä kohdasta eteenpäin.
4. Kukin tunnisteista `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` ja `Jumpscare` estää sisällön, jos vastaava suodatin poistaa sen kyseiseltä avatarin käyttäjältä tai propin tuojalta. Tunnisteiden `Explicit` ja `Gore` oletus on `0`, muiden `2`.
5. Näkyvyyssuodatinta sovelletaan viimeisenä.

`LoudAudio`- ja `LongRangeAudio`-tunnisteet eivät estä kokonaista avataria tai propia. Taulukon äänisuodattimet vaikuttavat komponentteihin tunnisteista riippumatta.

Avatarin [tarkennetuilla sisältötunnisteilla](/cck/components/cvr-avatar) voi merkitä yksittäisiä GameObjecteja. Kopiokohtaisessa suodatuksessa tuhotaan merkinnät, joiden tunnisteet katsoja suodattaa, ja niiden `fallbackGameObject` otetaan käyttöön. `Explicit`- tai `Gore`-merkinnät poistetaan myös, jos katsoja ei ole sallinut aikuisille tarkoitettua sisältöä. Jos tilillä ei ole avattua käyttöoikeutta, ne poistetaan jo lähdesuodatuksessa.

## Mukautettujen varjostimien suodatus [#custom-shader-filtering]

Kun avatarin tai propin `CustomShaders`-suodatus on käytössä, kaikki kopion materiaalit saavat oman instanssin, jonka varjostin haetaan nimellä uudelleen metodilla `Shader.Find`. Jos samanniminen varjostin löytyy, materiaali käyttää sitä. Muuten käytetään Unityn `Standard`-varjostinta. Myös yksinomaan animaation materiaalivaihdoissa käytetyt materiaalit käsitellään, joten animaatio ei voi palauttaa alkuperäistä varjostinta. Valikon avatarin esikatselu käyttää vain hiukkasten ja mukautettujen varjostimien suodattimia.

`Standard` säilyttää samannimiset ominaisuudet, joten materiaali näyttää korvauksen jälkeen suunnilleen samalta, jos sen päätekstuuri on kentässä `_MainTex` ja väri kentässä `_Color`.

## Varjostimet ilman single pass instanced -tukea [#shaders-without-single-pass-instanced-support]

ChilloutVR käyttää VR:ssä single pass instanced (SPI) -stereorenderöintiä. Vanhaa rinnakkaisiin kuvapuoliskoihin perustuvaa stereorenderöintiä varten kirjoitettu varjostin voi näkyä vain toisessa silmässä. Rajapinta antaa jokaiselle avatarille, propille ja maailmalle yhteensopivuusversion, ja `NotSpi`-merkitty sisältö saa `ShaderReplacement`-korjauksen. `ABI_RC.Core.LegacyMitigation.NonSpiHelper` valitsee toimintatavan nykyisen maailman mukaan.

| Nykyinen maailma | Pelitila | Toimintatapa | Vaikutus |
|---------------|-----------|----------|--------|
| Ilman SPI-tukea | VR tai työpöytä | Pelin oma monivaiherenderöinti | VR:ssä kumpikin silmä piirretään omalla kamerallaan ja globaali varjostimen avainsana `CVR_NON_SPI_HACK` on käytössä. Ilman SPI-tukea olevien avatarien ja propien varjostimet säilyvät. Maailman omia varjostimia ei korvata. |
| SPI | VR | Varjostimien korvaaminen | Ilman SPI-tukea olevien avatarien ja propien varjostimet haetaan nimellä samoin kuin mukautettujen varjostimien suodatuksessa. |
| SPI | Työpöytä | Ei toimenpiteitä | Mikään ei muutu. |

Työpöytätilan ja VR:n välillä siirtyminen valitsee toimintatavan uudelleen ja korvaa vielä käsittelemättömät varjostimet. Rajapinta voi myös merkitä paketin ohittamaan vanhan sisällön korjaukset, vaikka siltä puuttuu SPI-tuki, esimerkiksi palvelinkäsittelyn jälkeen. Peli käsittelee pakettia silloin uutena sisältönä. Työpöytätilassa näitä toimia ei tarvita, joten testaa ilman SPI-tukea oleva sisältö aina VR:ssä uudemmassa maailmassa.

## Vanhan sisällön korjaukset [#legacy-content-fixes]

Kullekin sisältöpaketille määritetään käyttöönotossa joukko `ContentFixes`-korjauksia.

| Korjaus | Arvo | Kohde | Vaikutus |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Kaikki sisältöpaketit | `MeshCollider` saa luettavan kopion meshistä, jota ei voi lukea. Korjaus ohitetaan, jos käytössä ovat oletusarvoiset valmisteluasetukset ja skaala on sama kaikilla akseleilla. |
| `ShaderReplacement` | 2 | Yhteensopivuusversio `NotSpi` | Mahdollistaa edellä kuvatun varjostimien korvaamisen. |
| `TerrainFoliage` | 4 | Unity 2019:llä kootut paketit | Terrainin sisältävissä maailmoissa varjostimella `Legacy Shaders/Diffuse` ladatun ruohon varjostimeksi palautetaan paketin `Hidden/TerrainEngine/Details/WavingDoublePass`. |

Myös ennen Unity 6:ta koottujen maailmojen TextMeshPro-materiaaleille haetaan varjostin uudelleen nimen perusteella.

## Materiaalien kopiointi [#material-instancing]

Kokeellinen asetus `ExperimentalContentFilterMinimalInstancing` on oletusarvoisesti käytössä. Tällöin avatarin tai propin kopio saa oman instanssin vain sellaisesta materiaalista, joka käyttää renderöintitekstuuria. Kaikki materiaalit kopioidaan, jos sisällössä on Lua- tai WASM-skripti, varjostimia korvataan mukautettujen varjostimien suodatuksen tai puuttuvan SPI-tuen takia tai pelaaja poistaa asetuksen käytöstä. Muuten kaikki saman avatarin tai propin ladatut kopiot käyttävät sisältöpaketin jaettua materiaalia.

Kopioitujen materiaalien renderöintitekstuurit, kameroiden kohdetekstuurit ja videosoittimien tulostekstuurit kopioidaan myös. Reaaliaikaiset Custom Render Texture -tekstuurit päivittää peli Unityn sijaan. Jos yksikin materiaali kopioidaan, myös Animator Controller kopioidaan, jotta animaation materiaalivaihdot viittaavat kopioihin. Maailmoille ei tehdä kopiokohtaisia materiaaleja.

Jaettuun materiaaliin kirjoittaminen muuttaa instanssin kaikkia kopioita. [CVR Material Driver](/cck/components/cvr-material-driver) kirjoittaa jaettuun materiaaliin, joten animoi yksittäisen avatarin ulkoasua varten materiaalin ominaisuuksia renderöijässä. Unity soveltaa ne tällöin renderöijäkohtaisesti muuttamatta materiaaliresurssia.

## Muut suodatuksessa tehtävät muutokset [#other-things-the-filter-always-does]

| Sisältö | Muutos |
|----|--------|
| Kaikki sisältö | Jokaisen GameObjectin tunnisteeksi tulee `Untagged`. Peli poistaa käytöstä UnityEvent-kutsut, joilla ei ole kohdetta, joiden kohdetyyppiä tai metodia ei sallita kyseiselle sisältötyypille tai joiden kohde on sisällön ulkopuolella. |
| Avatarit ja propit | Renderöijät siirretään piirtojärjestystasolle `0`, ja järjestysluku on enintään `1`. `Camera` ilman kohdetekstuuria poistetaan, ja kameran syvyys rajataan välille `1` ja `99`. Äänilähteet, joiden Spatial Blend on `1`, tilallistetaan. |
| Maailmat | `Camera` ilman kohdetekstuuria poistetaan käytöstä. Varatuilla tasoilla olevat objektit siirretään tasolle `Default` (katso [Tasot](/cck/layers)). Jos näkymässä ei ole `CVRWorld`-komponenttia, sen kaikki UnityEvent-kutsut poistetaan käytöstä. |
| Propit | Propeilta kielletyillä tasoilla olevat objektit siirretään tasolle `Default` (katso [Tasot](/cck/layers)). |
| Avatarit | Kaikki objektit siirretään paikallisen tai muun pelaajan tasolle. |

## Sisällön toimivuus suodatuksen jälkeen [#making-your-content-survive-the-filter]

| Sisällön ominaisuus | Toimenpide |
|------------|---------|
| Ääni | Aseta Spatial Blend arvoon `1`, ellei äänen tarvitse kuulua kaikkialla. Käytä alle 100 äänilähdettä. Varaudu siihen, että useimmat pelaajat sallivat äänisuodattimet vain kavereille. |
| Kamerat ja projektorit | Määritä jokaiselle kameralle kohderenderöintitekstuuri ja varmista, että sisältö näyttää oikealta myös ilman kameroita. |
| Mukautetut varjostimet | Täytä `_MainTex` ja `_Color`, jotta `Standard`-varjostinta käyttävä varaversio näyttää oikealta, ja käytä SPI-tuettuja varjostimia. |
| Vanhat julkaisut | Julkaise sisältö uudelleen nykyisellä CCK-versiolla. Ilman SPI-tukea merkitty ja Unity 2019:llä koottu sisältö käsitellään edellä kuvatuilla tavoilla. |
| Tunnisteilla merkityt osat | Merkitse avatarin sisältö asianmukaisesti ja lisää Advanced Tagging -merkintöihin `fallbackGameObject`, jotta suodatetut osat korvataan. |
| Törmäyttimet, kangassimulaatio, valot | Suunnittele nämä valinnaisiksi. Katsoja voi poistaa kunkin käytöstä. |
| Skriptit | Varmista, että sisältöä voi käyttää ilman skriptejä. Oletusarvoisesti skriptit sallitaan vain kavereille, ja vakaa haara poistaa ne. |
| Tiedostokoko | Pidä sisältöpaketti pienenä, sillä pelaajat voivat asettaa enimmäislatauskoon. |
| GameObjectien tunnisteet | Vältä riippuvuutta tunnisteista. Kaikkien arvoksi palautetaan `Untagged`. |
| UnityEvents | Kutsu vain sallittuja kohteita saman sisällön sisällä. |
| Jaetut materiaalit | Varaudu siihen, että materiaalin muutos näkyy kaikissa kopioissa, ellei kullakin kopiolla ole omaa materiaali-instanssia. |

## Tekstuuriin renderöivät kamerat [#cameras-that-render-to-a-texture]

Kun kamera renderöi ensimmäisen kerran tekstuuriin `targetTexture`, peli lisää sen GameObjectiin komponentin `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (kokoonpanossa `Assembly-CSharp.dll`). Kun GameObject poistetaan käytöstä, suojakomponentti poistaa käytössä olleen kameran käytöstä. Kun GameObject aktivoidaan jälleen, suojakomponentti ottaa kameran käyttöön, vaikka skripti tai animaatio olisi poistanut sen sillä välin käytöstä. Jos poistat kamerakomponentin käytöstä sen GameObjectin ollessa passiivinen, varaudu siihen, että kamera otetaan taas käyttöön objektia aktivoitaessa.

## Aiheesta lisää [#related]

[Sallitut komponentit](/cck/allowed-components) luettelee kussakin sisältötyypissä säilyvät komponentit, [Sisällön rajat](/cck/content-limits) kuvaa sisältökohtaiset rajat ja [Tasot](/cck/layers) tasojen säännöt. Yksittäisten komponenttien suodatinluokat näkyvät [CCK-komponenttien](/cck/components/) sivuilla.

## Lähde [#source]

Toteutukseen liittyvät tyypit `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` ja `ABI_RC.Core.LegacyMitigation.NonSpiHelper` ovat kokoonpanossa `Assembly-CSharp.dll`.
