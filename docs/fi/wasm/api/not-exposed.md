---
title: Puuttuvat rajapinnat
description: "ChilloutVR:n WASM-skripteiltä puuttuvat toiminnot, niiden käytön seuraukset (koontivirhe, vaikutukseton kutsu tai poikkeus) ja korvaavat ratkaisut."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

WASM-skriptin käytettävissä ovat ainoastaan sidotut Unityn tyypit, ChilloutVR:n rajapinta ja tavallinen C#. Sivulla esitellään tavallisimmat puuttuvat toiminnot, niiden kutsumisen seuraukset ja korvaavat ratkaisut.

## Puuttuvien rajapintojen kutsut [#how-a-missing-api-behaves]

Unity kääntää skriptin koko Unityn rajapintaa vasten, joten editori hyväksyy myös sellaisia toimintoja, joita pelissä ei ole. Kutsun seuraukset riippuvat siitä, millä tavalla toiminto puuttuu.

| Puuttuva toiminto | Seuraus |
| --- | --- |
| Tyyppiä tai jäsentä ei ole buildin rajapinnassa (`Application`, `StartCoroutine`, `FindObjectOfType` ja muut tällä sivulla mainitut) | Koonti epäonnistuu virheeseen CS0103, CS0117, CS0246 tai CS1061, vaikka Unity käänsi skriptin |
| Jäsen on olemassa, mutta toimii vain maailmoissa, ja skripti on propissa tai avatarissa | Kutsu kääntyy, mutta ei tee mitään. Paluuarvo on 0, `false`, nollattu tietuerakenne, `null` (myös Unityn jäsenten palauttamille merkkijonoille ja taulukoille) tai objekti, joka ei vastaa todellista objektia |
| Jäsen on olemassa, mutta peli ei tue sitä | Kutsu aiheuttaa poikkeuksen tai ei tee mitään missään sisältötyypissä, katso [Moduulissa olevat toimimattomat jäsenet](#in-the-module-but-not-callable) |

[Rajapintaviite](index.md#when-a-call-does-not-work-where-you-are) selittää kunkin seurauksen ja virheilmoitukset.

## Application, Screen, PlayerPrefs ja lataaminen [#application-screen-playerprefs-and-loading]

Millään näistä ei ole sidontaa, joten niihin viittaavan koodin koonti epäonnistuu.

| Rajapinta | Vaihtoehto |
| --- | --- |
| `Application.platform`, `version`, `productName` | Valitse koodi koontivaiheessa ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` tai `_AVATAR` tai kutsu metodia `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Ei mahdollista. Peli hallitsee prosessia |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Tiedostotallennus](../file-storage.md) maailmoissa. Propeilla ja avatareilla ei ole tallennustilaa |
| `Screen`, `Cursor` | Ei käytettävissä. Peli hallitsee ikkunaa |
| `Resources.Load`, `AssetBundle` | Viittaa resursseihin skriptin kentissä. Sisältö voi ladata vain resursseja, jotka lähetettiin sen mukana |
| `SceneManager`, `Scene` | Ei käytettävissä. Peli lataa maailmojen skenet itse |

## Objektien etsiminen [#finding-objects]

`GameObject.Find(string)` toimii maailmoissa ja propeissa ja etsii aktiivisista objekteista kaikissa ladatuissa skeneissä. Se voi siis palauttaa myös muuhun sisältöön kuuluvia objekteja, joita skripti saa lukea mutta ei muuttaa. Jäsenet `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` ja `DontDestroyOnLoad` puuttuvat buildista. Viittaa tarvittaviin objekteihin kentissä tai etsi niitä skriptin oman sisällön juuriobjektin alta metodeilla `Transform.Find` ja `GetComponentsInChildren<T>()`.

## Syötteet propeissa ja avatareissa [#input-in-props-and-avatars]

`UnityEngine.Input` toimii vain maailmoissa. Propeissa ja avatareissa kaikki lukukutsut kääntyvät ja palauttavat arvon `0`, `false` tai arvon `null`, kun luetaan ominaisuutta `Input.inputString`. Lue pelaajan syötteet kaikissa sisältötyypeissä toimivasta [CVR:n syöterajapinnasta](cvr-input.md) tai käytä Unity-tapahtumia sisältäviä vuorovaikutuskomponentteja (katso [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md)).

## Äänimikserit ja AudioListener [#audio-mixers-and-audiolistener]

Tyypeille `AudioMixer`, `AudioMixerSnapshot` ja `AudioListener` ei ole sidontaa. `AudioMixerGroup` on käytettävissä vain ominaisuuden `AudioSource.outputAudioMixerGroup` arvona, ja sen asettaminen edellyttää, että sekä äänilähde että mikseriryhmä kuuluvat skriptin omaan sisältöön. Peli ohjaa maailmaskriptin ajon aikana lisäämän `AudioSource`-komponentin äänen sekä metodilla `AudioSource.PlayClipAtPoint` toistettavan äänen maailman äänitehostelähtöön.

## Korutiinit ja Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` ja `WaitFor*`-tyypit puuttuvat buildista. Ajoita toiminnot omalla ajastimella tapahtumassa `Update` tai päivitä samassa tapahtumassa pientä tilakonetta.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## UnityEngine.Rendering-nimiavaruuden rajallinen tuki [#most-of-unityenginerendering]

Nimiavaruudesta `UnityEngine.Rendering` on sidottu yhdeksän tyyppiä: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` ja `SphericalHarmonicsL2`. Tyypeille `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` ja säteenseurantatyypeille ei ole sidontaa. Komentopuskurin voi liittää kameraan vain maailmaskriptissä.

## Vain maailmoissa käytettävät rajapinnat [#world-only-apis]

Nämä toiminnot ovat olemassa, mutta käytettävissä vain maailmaskripteissä. Avatareissa ja propeissa kutsut kääntyvät, mutta eivät tee mitään.

| Ryhmä | Rajapinnat |
| --- | --- |
| Objektien luonti | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, renderöintitekstuurien konstruktorit ja kaikki tekstuurikonstruktorit paitsi kahdeksan argumentin `Texture2D`-konstruktori, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Jaettu tila | `RenderSettings`-tyypin kirjoitusmetodit, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`-tyypin varjoasetusten kirjoitusmetodit, NavMesh-data ja -linkit |
| GPU ja suora renderöinti | `Graphics` (paitsi yksi metodin `DrawMeshInstanced` ylikuormitus), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`-konstruktorit, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Äänilähteen asetukset | Ominaisuuksien `AudioSource.priority` ja `AudioSource.spatialize` kirjoitusmetodit (lukeminen toimii propeissa) |
| Syötteet ja avatarit | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Täydellinen luettelo on kohdassa [Vain maailmoissa käytettävät jäsenet](unity-surface.md#world-only-members).

## Moduulissa olevat toimimattomat jäsenet [#in-the-module-but-not-callable]

Nämä nimet ovat olemassa joko vain toisessa skriptin kahdesta käännösympäristöstä tai molemmissa siten, että kutsut eivät toimi pelissä.

| Rajapinta | Toiminta nykyisessä pelin buildissa |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` ja muut jäsenet) | Olemassa buildissa, mutta puuttuu Unitysta, joten sitä käyttävä skripti ei käänny Unityssa. Pelissäkään toimintoja ei ole toteutettu. Yksikään kutsu ei tee mitään, ja `Create` palauttaa kloonin, joka ei vastaa todellista objektia |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Olemassa Unityssa, mutta puuttuvat buildista, joten koonti epäonnistuu. Katso [CVR:n kamerat](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` ja muut jäsenet) | Olemassa buildissa, mutta puuttuu Unitysta. Yksikään jäsen ei tee mitään, ja kutsut palauttavat arvon `null` tai `0` |
| `CVR.CVRUtils.CrashVM()` | Olemassa buildissa, mutta puuttuu Unitysta, joten pidä kutsu ehdon `#if CVR_SCRIPTING_ENVIRONMENT` sisällä. Kutsu toimii pelissä. Se pysäyttää maailman kaikki skriptit tai propin tai avatarin kyseisen kopion kaikki skriptit tässä peliasiakkaassa, kunnes sisältö ladataan uudelleen (katso [Rajat](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Luokka on olemassa Unityssa, mutta ei tällä nimellä buildissa, joten koonti epäonnistuu. Sieppaa `Exception` |
| `UnityEngine.PhysicsMaterial` | Koonti epäonnistuu. Käytä Unity 2022:n nimeä `PhysicMaterial`, joka toimii maailmoissa ja propeissa (katso [Unity 2022:n nimet](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Aiheuttavat aina poikkeuksen. Peli kirjaa lokiin poikkeuksen `NotImplementedException`, mutta skripti saa poikkeuksen, jonka ilmoitus on `The method or operation is not implemented.` (avatarissa käyttöoikeusvirhe), joten sieppaa `Exception`. Käytä metodeja `LocalPlayer.CharacterController.SetPosition` ja `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Vain maailmaskripteissä käytettävissä, ja niissäkin aiheuttavat aina saman toteuttamattomasta jäsenestä kertovan virheen. Sieppaa siis `Exception`. Propissa tai avatarissa `GetCurrentWorld` palauttaa objektin, joka ei vastaa todellista objektia, ja `Name` sekä `ContentId` aiheuttavat poikkeuksen `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Palauttaa pelaajaobjektin, joka ei vastaa todellista pelaajaa, katso [Verkkoliikenne](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Ei tee mitään missään sisältötyypissä ja palauttaa arvon `false`. Lukumetodi `GetSpatializerFloat` toimii edelleen. Säädä 3D-ääntä ominaisuuksilla `spatialBlend`, `spread`, `minDistance` ja `maxDistance` |
| `GameObject.AddComponent<T>()`, kun tyyppinä on jokin sisällön omista `WasmBehaviour`-luokista | Aiheuttaa poikkeuksen maailmoissa ja propeissa. Kutsu toimii Unityn Play Mode -tilassa, joten virhe näkyy vasta pelissä testattaessa. Lisää käyttäytymiskomponentti objektiin Unityssa ja ota se tarvittaessa käyttöön ominaisuudella `enabled` |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Katso [Käytettävissä olevat attribuutit](available-attributes.md) |

## Unity 2022:n nimet [#unity-2022-names]

CCK:n WASM-moduuli perustuu Unity 2022:een, joten siinä käytetään vanhoja nimiä (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` ja muut), kun taas peli käyttää Unity 6:ta. Peli välittää vanhoilla nimillä tehdyt kutsut Unity 6:n jäsenille, joten ominaisuudet `velocity`, `drag` ja `angularDrag` ohjaavat ominaisuuksia `linearVelocity`, `linearDamping` ja `angularDamping`. Ne toimivat maailmoissa ja propeissa tavallisten omaa sisältöä koskevien ehtojen mukaisesti. Täydellinen luettelo on UnityEngine-rajapinnan kohdassa [Unity 2022:n nimet](unity-surface.md#unity-2022-names).

| Tilanne | Seuraus |
| --- | --- |
| Koodi käyttää Unity 6:n nimeä, kuten `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` tai `PhysicsMaterial` | Koonti epäonnistuu. Käytä Unity 2022:n nimeä |
| `TMP_TextInfo.Clear` tai `ClearLineInfo` | Kutsu suoritetaan, mutta se ei tyhjennä mitään |
| `Object.GetInstanceID` muuhun sisältöön kuuluvalle objektille | Aiheuttaa poikkeuksen, koska objektilta edellytetään kuulumista skriptin omaan sisältöön. Vertaa objekteja operaattorilla `==` tai käytä metodia `GetHashCode()` |
| Mikä tahansa näistä nimistä avatarin skriptissä | Aiheuttaa poikkeuksen kaikkien muidenkin käyttöoikeustarkistuksen sisältävien jäsenten tavoin |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` tai `PointEffector2D` propissa | Jäsenet ovat olemassa, mutta peli säilyttää nämä komponentit vain maailmoissa, joten propissa ei ole komponentteja, joihin kutsut voisi kohdistaa |

## Sidotut mutta rajoitetut toiminnot [#bound-but-restricted]

Seuraavat toiminnot toimivat tietyin rajoituksin. Metodit `Object.Destroy` ja `DestroyImmediate` edellyttävät, että objekti kuuluu skriptin omaan sisältöön. Muun sisällön objekteihin kohdistuvilla kutsuilla voi lukea objektien tietoja, mutta ei muuttaa niitä. Jos prefab-resurssi ei sijaitse missään skenessä, kaikki siihen kohdistuvat kutsut estetään, myös lukeminen ja `Instantiate`. Luo maailmaan kopioita pitämällä maailman skenessä käytöstä poistettua malliobjektia ja luomalla kopiot siitä.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject ja Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` kääntyy, mutta sillä ei ole sidottuja jäseniä, joten skripti ei voi lukea ScriptableObject-resurssin tietoja. Säilytä jaetut asetukset attribuutilla `[Serializable]` merkityissä `partial`-luokissa tai asetuksille varatussa käyttäytymiskomponentissa (katso [Serialisointi](../serialization.md#your-own-classes-and-structs)). `Gizmos` on olemassa, jotta tapahtuman `OnDrawGizmos` koodi kääntyy, mutta yksikään `Gizmos`-kutsu ei tee pelissä mitään.

## Tiedostot, verkko ja järjestelmän käyttö [#files-network-and-system-access]

Tiedostojärjestelmä ei ole skriptin käytettävissä. `System.IO` kääntyy, mutta kutsut eivät välity levylle saakka. Tallenna maailmojen tiedot [tiedostotallennustilaan](../file-storage.md). Verkon käyttö rajoittuu skriptin kopioiden väliseen [verkkoliikenteeseen](../networking.md), joten vastakkeita tai HTTP:tä ei voi käyttää. Maailman käyttöoikeudet `HttpApiAllowed` ja `HttpAllowedDomains` ovat olemassa, mutta niitä vastaavaa HTTP-rajapintaa ei ole nykyisessä pelin buildissa.

`DateTime.UtcNow` ja `Stopwatch` lukevat todellisia kelloja. Ajoympäristön järjestelmältä pyytämät satunnaisarvot, esimerkiksi kutsujen `Guid.NewGuid()` ja `RandomNumberGenerator` arvot sekä oletussiemenluvut, ovat peräisin generaattorista, joka ei ole kryptografisesti turvallinen. Älä siis käytä niitä salaisuuksiin. Kirjoita tulosteet metodilla `Debug.Log`, joka ohjaa ne pelin lokiin.

| Rajapinta | Tila |
| --- | --- |
| `System.Diagnostics.Process` | Prosesseja ei voi käyttää |
| `[DllImport]` | Kääntyy, mutta metodin kutsu aiheuttaa poikkeuksen `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Kutsuttavaa natiivikoodia ei ole |
| `System.Reflection.Emit` | CCK:n käyttämä kääntäjä ei tue sitä. Tavallinen reflektio on poissa käytöstä, ellei sitä oteta käyttöön kohteessa `CCKWasmProjectDescriptor`, mikä kasvattaa moduulia huomattavasti |
| `System.Threading.Thread`, `Task`, `async` | Kääntyvät, mutta skriptillä on vain yksi säie, joten mitään ei suoriteta rinnakkain. Kaikki Unityn ja CVR:n kutsut on tehtävä pääsäikeestä |

## Tapahtumat, joita ei välitetä [#events-that-never-run]

Peli ei koskaan kutsu tapahtumia `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` tai `OnConnectedToServer` komponentissa `WasmBehaviour`. Käytettävissä olevat tapahtumat on kuvattu sivulla [Tapahtumat](../events.md).

## Vaihtoehdot eri käyttötarkoituksiin [#summary]

| Käyttötarkoitus | Ratkaisu |
| --- | --- |
| Tiedoston lukeminen tai kirjoittaminen | [Tiedostotallennus](../file-storage.md) (maailmoissa, edellyttää pelaajan myöntämää käyttöoikeutta) |
| Tietojen lähettäminen muille pelaajille | [Verkkoliikenne](../networking.md) |
| Näppäimistön, hiiren tai ohjainten syötteiden lukeminen | [CVR:n syötteet](cvr-input.md) kaikissa sisältötyypeissä, `Input` maailmoissa |
| Objektien luominen ajon aikana | Maailmoissa skenen malliobjektin kopiointi metodilla `Instantiate`. Propeissa ja avatareissa luonti ei onnistu |
| Toiminnon viivästyttäminen | Ajastin tapahtumassa `Update` |
| Pelaajan tunnistetietojen lukeminen | `Player.GetUserId()` ja maailman käyttöoikeus `AccessUserIdentity` |
| Resurssin lataaminen ajon aikana | Viittaa resurssiin kentässä ennen koontia |
| Koodin suorittaminen toisessa säikeessä | Ei mahdollista |

## Aiheesta lisää [#related]

[Rajapinnan sidonnat](bindings-surface.mdx) sisältää kaikki sidotut jäsenet. Sivulla [UnityEngine-rajapinta](unity-surface.md) kerrotaan vain maailmoissa käytettävistä jäsenistä ja rajoituksista. [Käyttöoikeudet](../permissions.md) selittää, miksi kutsu voi aiheuttaa poikkeuksen, vaikka jäsenelle on sidonta.
