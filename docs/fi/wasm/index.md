---
title: WASM-skriptaus
description: ChilloutVR:n WASM-skriptaus, maailmojen, propien ja avatarien skriptien mahdollisuudet, vastaukset yleisimpiin väärinkäsityksiin sekä ohjeet, rajapintaviite ja esimerkit.
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbde854219f1"
---

WASM-skriptauksella voi lisätä C#-skriptejä maailmoihin, propeihin ja avatareihin. Kirjoita `WasmBehaviour` pitkälti samaan tapaan kuin Unityn `MonoBehaviour`. CCK kääntää koonnin yhteydessä kaikki sisällön skriptit yhdeksi WebAssembly-moduuliksi, jonka peli suorittaa hiekkalaatikossa jokaisella sisällön lataavalla peliasiakkaalla.

Osio perustuu CCK-versioon 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86) ja pelin public-scripting-haaran buildiin, joka on päivätty 31.12.2026 (koontitunnus 27800895).

> Tilanne: WASM-sisältö toimii jo vakaata julkaisua seuraavassa public-scripting-haarassa ja public-nightly-haarassa, mutta WASM-sisällön koontiin tarvittava CCK-versio on edelleen suljetussa testauksessa. WASM on tarkoitus ottaa käyttöön CVR:n Lua-skriptauksen tilalle, ja sekä rajapinta että työkaluketju muuttuvat yhä CCK-julkaisusta toiseen.

## Maailmojen, propien ja avatarien skriptit [#world-prop-and-avatar-scripts]

| | Maailma | Prop | Avatar |
| --- | --- | --- | --- |
| Yksittäisen kutsun enimmäiskesto | 200 ms | 50 ms | 50 ms |
| Oman sisällön objektien muuttaminen | Kyllä | Kyllä | Ei, aiheuttaa poikkeuksen nykyisessä peliversiossa |
| Muiden objektien, pelaajien ja propien tietojen lukeminen | Kyllä | Kyllä | Vain CVR:n lukumetodeilla, jotka eivät tee käyttöoikeustarkistusta |
| Objektien luominen (`Instantiate`, `new GameObject`, `new Material`, Unityn `AddComponent`) | Kyllä | Ei | Ei |
| Omien skriptiluokkien lisääminen metodilla `AddComponent<T>()` | Ei, aiheuttaa poikkeuksen nykyisessä peliversiossa | Ei, aiheuttaa poikkeuksen | Ei |
| Globaalit asetukset (renderöinti, fysiikka, aika, laatu), `Input`, laskentavarjostimet | Kyllä | Ei | Ei |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Kyllä | Ei | Ei |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Kyllä | Kyllä | Vain useimmat lukumetodit ja `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` jokaisella peliasiakkaalla | `Self` propin maailmaan tuoneen pelaajan peliasiakkaalla, `Other` muualla | `None` |

Kun propin tai avatarin skripti kutsuu vain maailmoissa käytettävää jäsentä, skripti kääntyy ja latautuu, mutta kutsulla ei ole vaikutusta ja se palauttaa oletusarvon. Avatarien skripteillä on vielä tiukemmat rajoitukset. Nykyisessä peliversiossa jokainen käyttöoikeustarkistuksen tekevä jäsen aiheuttaa niissä poikkeuksen. Tämä koskee lähes kaikkia Unityn jäseniä, jopa ominaisuuksia `transform.position` ja `Time.deltaTime`. Säännöt kuvataan sivuilla [Skriptien suoritus](architecture.md) ja [Skriptin käyttöoikeudet](permissions.md).

Lue propin skriptiä varten ensin [propien skriptausopas](/wasm/prop-scripting/). Oppaassa kuvataan, mitä propin skripti voi kutsua, miten pelaajan näkymästä tähdätään ja tehdään sädetesti, miten napsautuksia luetaan ja millä kutsuilla ei ole vaikutusta eikä niistä tule virheilmoitusta.

## Rajapinnan käytettävyys [#before-you-write-code]

Kaikki Unityn jäsenet eivät ole käytettävissä, ja puuttuvat jäsenet ilmenevät kahdella tavalla. Jos jäsentä ei ole CCK:n moduulissa, koonti epäonnistuu yleensä virheellä `CS1061`, `CS0117`, `CS0103` tai `CS0246`. Jos jäsen kääntyy mutta ei toimi kyseisessä sisältötyypissä (esimerkiksi vain maailmoissa käytettävä kutsu propissa), kutsu epäonnistuu ilman virheilmoitusta. Se palauttaa arvon `0`, `false`, nollavektorin, arvon `null` tai objektiviitteen, joka ei ole `null` mutta jonka käyttö epäonnistuu heti ensimmäisellä kerralla. Näistä tilanteista ei tule virhemerkintää lokiin. Tarkista kunkin jäsenen tiedot [tyyppiviitteestä](/wasm/api/types/) tai sivulta [Rajapinnan sidonnat](/wasm/api/bindings-surface/) ennen sen käyttöä. Taulukkoon on koottu asiat, joissa lukijat ja tekoälyavustajat erehtyvät useimmin.

| Kysymys | Vastaus nykyisessä peliversiossa |
| --- | --- |
| Voiko prop lukea hiiren tai näppäimistön syötteitä? | Ei rajapinnan `UnityEngine.Input` kautta, sillä se toimii vain maailmoissa. Lue syötteet rajapinnasta `CVR.CVRInput`. Työpöytätilassa hiiren vasen painike on `InteractRight` ja oikea painike `GripRight`. Katso [CVR:n syötteet](/wasm/api/cvr-input/). |
| Laukeavatko `OnMouseDown` ja muut `OnMouse*`-tapahtumat? | Eivät missään sisältötyypissä. Katso [Tapahtumat](/wasm/events/#mouse-events). |
| Voiko prop tehdä sädetestin? | Kyllä. Kaikki `Physics`-kyselyt on sidottu propeille, mukaan lukien `Ray`-ylikuormitukset ja `QueryTriggerInteraction`. Vain arvon `Physics.gravity` asettaminen on rajattu maailmoihin. |
| Mistä prop tähtää? | Käytä ominaisuutta `Camera.main` (vain luettavissa) tai varalla kutsua `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Kuka suorittaa syötteitä käsittelevän koodin? | Jokainen skriptiä suorittava peliasiakas. Maailmassa kaikki peliasiakkaat, propissa ne, joiden Scripts-sisältösuodatin sallii sen. Käsittele propissa syötteet vain, kun `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` toteutuu. Ehto täyttyy vain propin maailmaan tuoneella pelaajalla. Maailmassa `GetOwnerContext()` palauttaa arvon `Any` jokaisella peliasiakkaalla, joten anna kunkin peliasiakkaan lukea oman pelaajansa syötteet ja lähettää muille peliasiakkaille niiden tarvitsemat tiedot. |
| Voiko prop luoda objekteja tai lisätä komponentteja? | Unityn objekteja ei voi luoda. `Instantiate`, Unity-komponenttien `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` ja tekstuurikonstruktorit eivät tee propissa mitään. Lisää kaikki tarvittava propiin etukäteen ja kytke osat tarpeen mukaan käyttöön tai pois käytöstä. Pienet arvo-objektit, kuten `new MaterialPropertyBlock()` ja `new Keyframe(...)`, toimivat. Myös `new PhysicMaterial()` ja kahdeksan argumentin `new Texture2D(...)`-ylikuormitus toimivat. Oman skriptiluokan lisääminen metodilla `AddComponent<T>()` aiheuttaa nykyisessä peliversiossa myös poikkeuksen (se toimii vain CCK:n testitilassa editorissa). Lisää siis skripti objektiin Unityssa, jätä se tarvittaessa pois käytöstä ja ota se käyttöön ominaisuudella `enabled`. |
| Mitä avatarin skripti voi kutsua? | Vain jäseniä, jotka eivät tee käyttöoikeustarkistusta. Näitä ovat CVR:n lukumetodit (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` ja `CharacterController`-lukumetodit), `Networking`, `WasmUtils.GetOwnerContext` ja `Debug.Log*`. Kaikki muut aiheuttavat poikkeuksen, myös `transform.position`, `SetActive`, `Time.deltaTime` ja `Player.GetUsername()`. Toteuta näkyvä tai verkossa toimiva logiikka avatariin kiinnitetyssä propissa. Katso [Avatarien skriptit](/wasm/permissions/#avatar-scripts) ja [Asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/). |
| Voiko poikkeuksen `WasmAccessDeniedException` siepata? | Ei. Kaikki pelistä tulevat virheet välittyvät skriptille poikkeuksena `WasmScripting.WasmRemoteException`, joka sisältää pelin viestin. Sieppaa `Exception` ja lue viesti. Katso [Skriptin aiheuttamat poikkeukset](/wasm/architecture/#when-your-script-throws). |
| Säilyttääkö `[WasmSerialized]` arvon istuntojen välillä? | Ei. Se vain välittää arvon editorista buildiin. Skriptin ajon aikana tekemät muutokset eivät tallennu. Maailma voi tallentaa tietoja rajapinnalla `FileStorage`. Katso [Serialisointi](/wasm/serialization/). |
| Toimiiko `Rigidbody.velocity`? | Kyllä, maailmoissa ja propeissa Unity 2022:n nimellä. Käytä nimiä `velocity`, `drag` ja `angularDrag`. CCK:n moduulissa ei ole Unity 6:n nimiä `linearVelocity`, `linearDamping` ja `angularDamping`, joten ne aiheuttavat virheen `CS1061`. Peli ohjaa vanhat nimet Unity 6:n jäsenille. Myös `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` ja noin 60 muuta jäsentä toimivat samaan tapaan. Kuten muissakin kirjoitusmetodeissa, arvon kirjoittaminen edellyttää, että kohde kuuluu skriptin omaan sisältöön. Katso [Puuttuvat rajapinnat](/wasm/api/not-exposed/#unity-2022-names). |
| Voiko skripti ohjata CVR Wheel Hub Controller -komponenttia? | Ei suoraan, sillä CCK:n ajoneuvokomponenteilla ei ole WASM-sidontoja. Ohjaa komponenttien syötteitä Animatorin kautta, lue nopeus CVR Parameter Stream -komponentilla tai ohjaa itse `WheelCollider`-komponenttia. Katso [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Voiko prop asettaa `AudioSource`-komponentin ominaisuuden `priority` tai `spatialize` arvon? | Ei. Molemmat kirjoitusmetodit ovat käytettävissä vain maailmoissa, eikä niillä ole vaikutusta propissa, vaikka lukeminen toimii. `SetSpatializerFloat` ei tee mitään missään sisältötyypissä ja palauttaa arvon `false`. Muokkaa propin ääntä ominaisuuksilla `spatialBlend`, `spread`, `minDistance` ja `maxDistance`. Katso [Puuttuvat rajapinnat](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Voiko maailma tallentaa tiedostoja? | Kyllä, rajapinnalla `FileStorage`, kun pelaaja on myöntänyt käyttöoikeuden `FileStorageApiAllowed`. Tiedoston luomiseen tarvitaan nykyisessä peliversiossa myös `FileStorageReadRawFiles`. Editorin testitila käyttää uudempaa tallennustoteutusta, joten ongelma ei näy siellä. Katso [Tiedostotallennus](/wasm/file-storage/#differences-in-the-current-game-build). |
| Saavatko myöhemmin liittyvät pelaajat aiemmat verkkoviestit? | Eivät. Pyydä metodissa `Start` nykyinen tila siitä vastaavalta peliasiakkaalta. Katso [Verkkoliikenne](/wasm/networking/). |

## Sivujen tekstiversiot [#reading-these-pages-as-plain-text]

Jokaisesta sivusta on Markdown-versio osoitteessa, jonka loppuun lisätään `.md`, esimerkiksi https://cvr.wiki/wasm/events.md tai https://cvr.wiki/wasm/prop-scripting.md. Tavallinen sivuosoite palauttaa saman version, kun pyynnössä on otsake `Accept: text/markdown`. Osoitteessa https://cvr.wiki/llms.txt on luettelo kaikista sivuista, ja osoitteissa https://cvr.wiki/wasm/llms-full.txt ja https://cvr.wiki/wasm/api/llms-full.txt on kokonaisia osioita koottuna yhteen tiedostoon. Nämä versiot auttavat, jos työkalu palauttaa sivusta pelkän tiivistelmän tai jättää koodilohkot pois.

## WASM-ohjeiden sisältö [#how-this-section-is-organized]

### Käyttöönotto [#start-here]

[Pikaoppaan](/wasm/quickstart/) avulla "Hello, world!" -skriptin saa toimimaan muutamassa minuutissa. Jos tarkoitus on käyttää tekoälytyökalua apuna, lue [Skriptien kirjoittaminen tekoälyn avulla](/wasm/ai-assisted-authoring/) ja käytä [kehotteen koostajaa](/wasm/prompt-builder/).

### Käsitteet [#concepts]

| Sivu | Sisältö |
| --- | --- |
| [Rajapinnan käytännöt](/wasm/api-conventions/) | Get- ja Set-metodit, tuotavat nimiavaruudet, kopioina palautuvat luettelot ja uudelleen nimetyt jäsenet. |
| [Skriptien suoritus](/wasm/architecture/) | Yksi moduuli sisältöä kohti, objektiviitteet, aikabudjetti ja poikkeukset. |
| [Skriptin elinkaari](/wasm/runtime-lifecycle/) | Latausjärjestys, ruututapahtumat, skriptiä suorittavat peliasiakkaat, poistaminen ja uudelleenlataus. |
| [WASM-skriptin kirjoittaminen](/wasm/authoring/) | Skriptiluokkien säännöt, skriptien yhteistoiminta ja esikääntäjän määrittelyt. |
| [Tapahtumat](/wasm/events/) | Jokaisen tapahtuman allekirjoitus, ajankohta ja peliasiakkaat, joilla se laukeaa. |
| [Skriptin käyttöoikeudet](/wasm/permissions/) | Skriptin oma sisältö, vain omistajalle sallittu kutsu, estetyt kutsut ja avatarien rajoitukset. |
| [Maailman käyttöoikeudet](/wasm/world-permissions/) | Käyttöoikeuspyyntö, jossa pelaajat sallivat käyttäjätunnisteet, tiedostotallennuksen ja verkkopyynnöt. |
| [Serialisointi](/wasm/serialization/) | Mitkä Inspector-arvot välittyvät skriptin kenttiin, tuetut tyypit ja UnityEvent-kentät. |
| [Rajoitukset](/wasm/limits/) | Aikabudjetti, suojaukset ja kiintiöt. |
| [Skriptien kutsuminen Unity-tapahtumista](/wasm/unity-events-rewiring/) | Metodien kutsuminen painikkeista, vaihtovalinnoista, liukusäätimistä ja CVR Interactables -toiminnoista. |

Ongelmatilanteissa tutustu sivuihin [Vianmääritys](/wasm/troubleshooting/) ja [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) tai käytä [tarkistinta](/wasm/validator/). Tutustu VRChatista siirtyessäsi myös [UdonSharp-vastaavuuksiin](/wasm/udonsharp-mapping/).

### Koonti [#build]

[Koonti](/wasm/build-pipeline/) kuvaa, mitä tapahtuu painettaessa Build & Test tai Build & Upload, mitä ensimmäisellä koontikerralla asennetaan, miten koontivirheitä luetaan ja millaisia asetuksia projektikuvaajassa on.

### Verkkoliikenne ja tiedostotallennus [#io]

[Verkkoliikenne](/wasm/networking/) käsittelee tyyppiä `SendType`, erälähetystä, budjetteja ja testikutsuja. [Tiedostotallennus](/wasm/file-storage/) käsittelee maailmakohtaisia tiedostoja ja niiden tallennuskiintiöitä.

### Suorituskyky [#performance]

[Suorituskyky](/wasm/performance/) käsittelee peliin kohdistuvien kutsujen kustannuksia, välimuistin käyttöä, työn jakamista eriin ja muistivarausten vähentämistä.

### Rajapintaviite [#api-reference]

Tutustu ensin [rajapinnan yleiskatsaukseen](/wasm/api/).

| Sivu | Sisältö |
| --- | --- |
| [Rajapinnan sidonnat](/wasm/api/bindings-surface/) | Kaikki sidotut Unityn tyypit. Vain maailmoissa käytettävät tyypit on merkitty. |
| [CVR:n rajapinta](/wasm/api/cvr-bindings/) | Jokainen CVR-rajapinnan kutsu, sen tukemat sisältötyypit ja käyttöoikeussääntö. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Paikallisen pelaajan liike ja fysiikka. |
| [UnityEngine-rajapinta](/wasm/api/unity-surface/) | Mitkä Unityn jäsenet on sidottu ja mitkä ovat käytettävissä vain maailmoissa. |
| [Puuttuvat rajapinnat](/wasm/api/not-exposed/) | Mitä hiekkalaatikosta puuttuu ja mitä sen sijaan voi käyttää. |

### Esimerkit [#examples]

[Esimerkkihakemistoon](/wasm/examples/) on koottu kontekstikohtaisia esimerkkejä [avatareille](/wasm/examples/avatar/), [propeille](/wasm/examples/prop/) ja [maailmoille](/wasm/examples/world/) sekä [UdonSharp-sovituksia](/wasm/examples/ports/). Muiden sisällöntuottajien skriptejä on koottu sivulle [Yhteisön esimerkit](/wasm/community-examples/).
