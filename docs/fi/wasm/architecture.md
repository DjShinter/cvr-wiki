---
title: Skriptien suoritus
description: "ChilloutVR:n WASM-skriptien ajoympäristö, skriptien jaetut tiedot, syy objektiviitteiden kahvojen käyttöön, kutsukohtainen aikabudjetti ja poikkeukset."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Maailman, propin tai avatarin koonnissa CCK kääntää kaikki sen skriptit yhdeksi WebAssembly-moduuliksi, jota peli suorittaa hiekkalaatikossa sisällön rinnalla. Sivulla kuvataan, mitä skriptit jakavat keskenään, mihin ne pääsevät käsiksi, miksi objektiviitteet toimivat hieman eri tavalla kuin tavallisessa Unity-koodissa, kuinka kauan yksittäinen kutsu saa kestää ja miten peli käsittelee koodin aiheuttamat poikkeukset.

## Sisältökohtainen moduuli [#one-module-per-content]

Jokainen ladattu kopio maailmasta, propista tai avatarista saa oman ajossa olevan kopion moduulistaan.

| Sisältö | Ajossa olevat kopiot |
| --- | --- |
| Maailma | Yksi jokaisessa peliasiakkaassa niin kauan kuin maailma on ladattuna. |
| Prop | Yksi kutakin maailmaan tuotua propia kohden jokaisessa peliasiakkaassa, joka lataa sen ja sallii sen skriptien suorituksen. Saman propin kaksi kopiota eivät jaa mitään keskenään. |
| Avatar | Yksi kutakin avataria käyttävää pelaajaa kohden jokaisessa peliasiakkaassa, joka lataa kyseisen pelaajan avatarin ja sallii sen skriptien suorituksen. |

Saman sisällön kaikki skriptit jakavat moduulinsa. Skriptit voivat säilyttää viitteitä toisiinsa kentissä, etsiä toisensa metodilla `GetComponent<T>()`, kutsua toistensa julkisia metodeja ja jakaa `static`-kenttiä. Nämä kutsut pysyvät moduulin sisällä, joten ne eivät vie enempää suoritusaikaa kuin muut C#-kutsut. Eri sisältöjen skriptit eivät näe toisiaan. Propin skripti ei voi kutsua maailmaskriptiä, ja skriptityypille tehty `GetComponent<T>()`-kutsu löytää vain oman sisällön skriptit.

Pelaajan Scripts-sisältösuodatin määrää, suoritetaanko avatarin tai propin skriptejä hänen peliasiakkaassaan. Oletuksena peliasiakas suorittaa vain pelaajan oman ja hänen ystäviensä avatarien ja propien skriptejä (katso [Skriptien suorittajat](runtime-lifecycle.md#who-runs-your-code)). Maailmaskriptit suoritetaan aina.

Koska jokainen peliasiakas suorittaa omaa kopiotaan, `Start` suoritetaan kerran kussakin peliasiakkaassa, satunnaisluvut poikkeavat peliasiakkaiden välillä ja kentän arvo muuttuu vain koodin suorittaneessa peliasiakkaassa. Määritä, mikä peliasiakas vastaa toiminnasta (katso [Skriptin elinkaari](runtime-lifecycle.md#who-runs-your-code)), ja välitä tiedot muille [verkkorajapinnan](networking.md) kautta.

## Skriptin pääsy objekteihin ja rajapintoihin [#what-a-script-can-reach]

Kutsun toimivuuteen vaikuttaa kolme sääntöä.

Sisältötyyppi määrää käytettävissä olevan rajapinnan. Maailmaskripteillä on käytössään koko rajapinta. Propin ja avatarin skripteiltä puuttuvat jäljempänä luetellut objektien luontiin, globaaleihin asetuksiin, syötteisiin ja maailman palveluihin liittyvät toiminnot. Tällainen kutsu kääntyy ja skripti latautuu myös propissa tai avatarissa, mutta kutsulla ei ole vaikutusta.

Omistajuussääntö määrää, mitä objekteja skripti voi muuttaa. Useimmat lukumetodit toimivat kaikilla objekteilla, joihin skripti saa viitteen, mutta kirjoitusmetodit ja muut tilaa muuttavat metodit toimivat vain oman sisällön objekteilla. Sivulla [Skriptin pääsy objekteihin](permissions.md) kuvataan sääntö ja poikkeus, jonka sen rikkominen aiheuttaa.

Avatarin skriptit ovat pelin nykyisessä buildissa poikkeustapaus. Kaikki omistajuuden tarkistavat jäsenet aiheuttavat niissä poikkeuksen, mikä kattaa lähes kaikki Unityn jäsenet. Katso [Avatarin skriptit](permissions.md#avatar-scripts).

### Vain maailmaskripteissä käytettävät kutsut [#what-only-world-scripts-can-call]

| Ryhmä | Jäsenet |
| --- | --- |
| Syötteet ja GPU-laskenta | `Input`, `Graphics` (propeissa toimii myös 12 argumentin `Graphics.DrawMeshInstanced`-ylikuormitus, jonka viimeiset argumentit ovat `Camera`, `LightProbeUsage` ja `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Objektien luominen | `Object.Instantiate`, Unity-komponenttien `GameObject.AddComponent` sekä konstruktorit, kuten `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, useimmat `new Texture2D`-ylikuormitukset, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globaalit asetukset | Tyypin `RenderSettings` kirjoitusmetodit, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, tyypin `QualitySettings` varjoasetukset, `Random.InitState`, NavMesh-tiedot ja -linkit, `NavMeshSurface.BuildNavMesh`. |
| Renderöinti pyynnöstä | `Camera.Render` ja sen muunnelmat, kameran komentopuskurit, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` ja `GetData`. |
| CVR-palvelut | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Oman skriptin lisääminen metodilla `gameObject.AddComponent<MyScript>()` aiheuttaa propin ja maailman skripteissä poikkeuksen pelin nykyisessä buildissa, ja lokissa näkyy `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Lisää skripti objektiin Unityssa, tarvittaessa pois käytöstä kytkettynä, ja ota se käyttöön koodista. Tyyppikohtaiset tiedot ovat sivulla [Rajapinnan sidonnat](api/bindings-surface.mdx).

Vain maailmoissa käytettävä kutsu palauttaa propissa tai avatarissa oletusarvon, esimerkiksi `0`, `false`, nollavektorin tai `null`. Jos kutsu palauttaa objektin, tuloksena on objektiviite, joka ei ole `null` mutta ei viittaa käyttökelpoiseen objektiin. Ensimmäinen siihen kohdistuva kutsu epäonnistuu tai vaikuttaa väärään objektiin. Rajaa tällaiset kutsut pois propien ja avatarien buildeista määrittelyllä `#if CVR_SCRIPTING_CONTEXT_WORLD` (katso [WASM-skriptin kirjoittaminen](authoring.md#compile-defines)) paluuarvon tarkistamisen sijaan.

## Objektiviitteet kahvoina [#object-references-are-handles]

Skriptin `GameObject`, `Transform`, `Player` tai muu pelin objekti on pieni kahva, jonka perusteella peli etsii objektin jokaisella kutsulla. Tällä on kolme seurausta.

`obj == null` ja `if (obj)` tarkistavat peliltä, onko objekti edelleen olemassa. Kun objekti on tuhottu, `obj == null` on tosi ja `if (obj)` epätosi, kuten Unityssa. `obj is null`, `obj?.Member` ja `obj ?? other` tarkistavat vain C#-viitteen, joten ne eivät tunnista tuhottua objektia. Jokainen peliobjektille tehtävä `== null`-vertailu on kutsu peliin, joten vältä sen tekemistä tuhansia kertoja ruudussa.

Kahden samaan objektiin osoittavan viitteen vertailu operaattorilla `==` antaa tulokseksi toden, vaikka viitteet olisivat peräisin eri kutsuista. `ReferenceEquals` ei sovellu tähän vertailuun.

Kahva on käyttökelpoinen vain siinä ajossa olevassa moduulissa, joka sai sen. Älä tallenna kahvaa tyypillä `FileStorage` äläkä lähetä sen arvoa verkkoviestissä, sillä toisessa peliasiakkaassa tai uudelleenlatauksen jälkeen samassa peliasiakkaassa kahvat ovat eri arvoja. Lähetä sen sijaan pysyvämpi tunniste, kuten `player.GetNetworkId()`, lapsiobjektin indeksi tai taulukkokentän alkion indeksi.

Tämä propin tai maailman skripti säilyttää `Player`-viitteen suorituksen ajan ja lähettää vain pelaajan verkkotunnisteen.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Yksi säie ja yksi kutsu kerrallaan [#one-thread-one-call-at-a-time]

Peli kutsuu moduulia Unityn pääsäikeestä yksi kutsu kerrallaan, eikä moduulilla ole omia säikeitä. Lukkoja ei tarvita, mutta kutsun sisällä ei myöskään voi jäädä odottamaan. `StartCoroutine`, `Invoke` ja `InvokeRepeating` puuttuvat, joten niitä käyttävä koodi ei käänny. Jos `async`-metodi joutuu odottamaan kohdassa `await`, mikään ei jatka sen suoritusta myöhemmin, sillä peli suorittaa moduulia vain lähettäessään sille tapahtumia. Jaa työ useaan ruutuun käyttämällä metodissa `Update` omia ajastimia.

Jokainen sidottu kutsu tarkistaa, että se suoritetaan pääsäikeessä, ja aiheuttaa muussa tapauksessa `InvalidOperationException`-poikkeuksen viestillä `<member> must be called from the main thread.` Tavallisessa tapahtumakoodissa tätä virhettä ei esiinny.

## Aikabudjetti [#the-time-budget]

Jokaisella moduuliin kohdistuvalla kutsulla, esimerkiksi kaikkien skriptien yhteisellä `Update`-kutsulla tai yksittäisellä laukaisutapahtumalla, on aikaraja. Raja määräytyy ajan myötä täydentyvän budjetin perusteella.

| | Maailma | Prop tai avatar |
| --- | --- | --- |
| Yksittäisen kutsun enimmäiskesto | 200 ms | 50 ms |
| Lyhin aikaraja budjetin loputtua | 10 ms | 2 ms |
| Budjetin täydentyminen | 200 ms sekunnissa | 50 ms sekunnissa |
| Budjetin koko | 10 s | 0,5 s |

Maailmaskripti voi siis käyttää keskimäärin 20 % todellisesta ajasta ja propin tai avatarin skripti 5 %. Ennen sisällön ensimmäisen ruudun suorittamista kutsu voi käyttää koko budjetin, joten lataukseen ja ensimmäisiin `Start`-kutsuihin on enemmän aikaa. Ajan mittaus alkaa, kun peli kutsuu moduulia, ja päättyy vasta, kun suoritus palaa pelille. Myös pelikutsuihin kuluva aika lasketaan mukaan. Tarkemmat tiedot ovat sivulla [Rajoitukset](limits.md#compute-budget).

Kun kutsu ylittää aikarajan, peli keskeyttää sen heti. Keskeytyskohdan jälkeistä koodia, edes lohkoja `catch` ja `finally`, ei suoriteta, ja ne skriptit, joiden vuoro ei vielä ollut, jäävät ilman kyseistä kutsua. Peli kirjaa `TrapException`-poikkeuksen lokiin ja jatkaa tapahtumien lähettämistä, mutta kesken koodin pysäytetty moduuli ei toivu. Jokainen myöhempi kutsu samaan sisältöön epäonnistuu heti uudella `TrapException`-poikkeuksella, joten yksikään sen skripti ei enää toimi ennen sisällön uudelleenlatausta. Pidä aikarajaa ehdottomana enimmäisrajana, sillä sen ylittäminen ei ole vain yhden ruudun ohittaminen. Jos raja ylittyy, kun peli luo skriptit ja asettaa niiden Inspector-arvot, peli lopettaa myös tapahtumien lähettämisen (katso seuraava osio).

## Skriptin aiheuttamat poikkeukset [#when-your-script-throws]

Sieppaamattoman poikkeuksen vaikutus riippuu siitä, missä se syntyy.

| Poikkeuksen syntypaikka | Seuraus |
| --- | --- |
| Yksittäinen tapahtuma, kuten `Start`, `OnTriggerEnter` tai painikkeen kutsuma metodi | Kutsu päättyy, moduuli kirjaa poikkeuksen virheenä lokiin ja skriptin suoritus jatkuu myöhemmin. |
| Ruutukohtainen tapahtuma, kuten `Update`, `LateUpdate`, `FixedUpdate` tai `Post`-tapahtuma, tai kaikille skripteille kerralla lähetettävä tapahtuma, kuten `OnPlayerJoined`, `OnPropSpawned` tai `OnInputReady` | Kutsu päättyy samalla kertaa kaikissa skripteissä. Skriptit, joiden vuoro ei vielä ollut, jäävät tuossa ruudussa ilman kyseistä tapahtumaa (katso [Suoritusjärjestys](events.md#execution-order)). Seuraavalla kerralla kaikki suoritetaan jälleen. |
| Konstruktori, kentän alustus tai `OnAfterDeserialize` | Koko moduuli pysähtyy. Lokissa näkyy `WasmVM threw a trap exception:`, eikä yksikään sisällön skripti enää saa tapahtumia ennen sisällön uudelleenlatausta. |

Komponentit pysyvät kaikissa tapauksissa käytössä, eikä pelaajille näytetä mitään. Ympäröi virheille altis koodi `try`- ja `catch`-lohkoilla ja pidä konstruktorit sekä kenttien alustukset yksinkertaisina. Tee varsinaiset valmistelut metodissa `Awake` tai `Start`.

Jos kutsu peliin epäonnistuu, esimerkiksi kun skripti yrittää kirjoittaa muun kuin oman sisällön objektiin, peli kirjaa lokiin viestin `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` ja välittää poikkeuksen skriptille. Pelin nykyisessä buildissa skripti saa aina `WasmScripting.WasmRemoteException`-poikkeuksen pelissä syntyneen poikkeuksen tyypistä riippumatta. Siksi `catch (WasmAccessDeniedException)` ei koskaan vastaisi poikkeuksen tyyppiä eikä edes käänny, sillä WASM-buildissa kyseinen luokka ei ole nimiavaruudessa `WasmScripting`, joten CCK:n koonti epäonnistuu virheeseen `CS0246`. `WasmRemoteException` on olemassa vain moduulissa, joten Unityn oma käännös epäonnistuu, jos se mainitaan koodissa. Sieppaa `Exception` ja lue sen viesti, joka on sama kuin pelin viesti, esimerkiksi `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Debug-buildissa jokainen `try`-lohkon sisällä syntynyt poikkeus saapuu `catch`-lohkoon toisen poikkeuksen sisällä (katso [Koontiprosessi](build-pipeline.md#debug-and-release-builds)). Hae siksi alkuperäinen poikkeus metodilla `e.GetBaseException()`, jolloin tulos on sama kummassakin buildissa.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Jos moduuli on tarkoitus pysäyttää tahallaan, kutsu metodia `CVR.CVRUtils.CrashVM()`. Peli kirjaa lokiin viestin `Purposely crashing the WasmVM.` eikä enää lähetä tapahtumia kyseiselle sisällölle. Luokka on olemassa vain moduulissa, joten sijoita kutsu määrittelyn `#if CVR_SCRIPTING_ENVIRONMENT` sisään Unity-editoria varten.

## Reflektio pois käytöstä [#reflection-is-off]

CCK poistaa moduulin koonnissa reflektiometatiedot, jotta moduuli pysyy pienenä. Ajonaikaisesti tyyppejä tai jäseniä nimen perusteella etsivä koodi, kuten `Type.GetType`, `GetMethod` tai `Activator.CreateInstance`, ei toimi. Käytä sen sijaan `switch`-lausetta tai delegaattien taulukkoa tai ota projektikuvaajasta käyttöön Enable Reflection ja hyväksy huomattavasti suurempi moduulikoko (katso [Koontiprosessi](build-pipeline.md#project-descriptor)).

## Aiheesta lisää [#related]

Sivulla [Skriptin elinkaari](runtime-lifecycle.md) käsitellään skriptin eri osien suoritusajankohtia, sivulla [Skriptin pääsy objekteihin](permissions.md) omistajuussääntöä, sivulla [Tapahtumat](events.md) kaikkia vastaanotettavia tapahtumia ja sivulla [Rajoitukset](limits.md) ajan, tallennuksen ja verkkoliikenteen raja-arvoja.
