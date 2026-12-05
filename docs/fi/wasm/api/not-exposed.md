---
title: Puuttuvat rajapinnat
description: Mitkä rajapinnat ovat CVR:n WASM-skriptin ulottumattomissa CCK:n versiossa 4.0.3-Preview.2-WASM, mitä niiden kutsumisesta seuraa ja mitä voit käyttää tilalla.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM-skripti voi käyttää vain Unityn tyyppejä, joilla on sidontaluokka, `CVR`-isäntäfunktioita ja muutamia WASI-tynkiä. Muut kutsut joko aiheuttavat käännösvirheen vierasmoduulin ajoympäristöä vasten käännettäessä tai linkittyvät tyhjiin tynkiin, jotka palauttavat nollia. Sivulla kerrotaan yleisimmistä puuttuvista toiminnoista ja siitä, mitä voit käyttää niiden tilalla.

## Mitä tapahtuu, jos rajapinta puuttuu

Kutsu toimii vain, jos tuonti on määritelty sisältösi käyttämässä linkittäjässä. Määrittelyt löytyvät luoduista Unityn sidontaluokista nimiavaruudessa `WasmScripting.Bindings.*` (katso [Rajapinnan sidonnat](bindings-surface.mdx)), `CVR`-isäntäfunktioista (katso [CVR:n isäntäfunktiot](cvr-bindings.md)) sekä luokan `WasmStubs` WASI- ja ajoympäristötyngistä.

Ennen moduulin instanssin luontia `WasmVM.FillNonLinkedWithEmptyStubs` korvaa tyhjällä tyngällä jokaisen tuonnin, jonka moduuli tarvitsee ja joka puuttuu linkittäjästä. Tynkä nollaa paluuarvot, joten kutsu palauttaa arvon `0`, arvon `false`, nollatun tietuerakenteen tai tyhjän merkkijonon eikä koskaan heitä poikkeusta. Jos kutsun pitäisi palauttaa objekti, tynkä palauttaa kahvan `0`, josta moduuli muodostaa objektin, koska vain `-1` merkitsee null-arvoa. Null-tarkistus ei siis paljasta ongelmaa. Sama tapahtuu, kun avatarin tai esineen skripti kutsuu vain maailmoissa käytettävää funktiota, koska esineiden linkittäjästä puuttuu sen määrittely. Katso UnityEngine-rajapinnan kohta [Kaksi linkittäjää](unity-surface.md#two-linkers).

## UnityEngine.Application

Tyypillä ei ole sidontaa.

| Jäsen | Mitä voit käyttää tilalla |
| --- | --- |
| `Application.platform`, `version`, `productName` | Ei käytettävissä. Valitse käännettävä koodi symbolien `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` ja `_WORLD` perusteella. |
| `Application.Quit`, `OpenURL` | Ei käytettävissä. CVR hallitsee prosessia. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Ei käytettävissä. Käytä [tiedostotallennustilaa](../file-storage.md). |

## UnityEngine.Input avatareissa ja esineissä

`Input` on sidottu vain maailmoille. Maailman skriptit voivat kutsua jäseniä `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey` ja `inputString` sekä niihin liittyviä jäseniä. Kun CVR estää syötteet esimerkiksi kun kohdistus on valikossa, ne kaikki palauttavat arvon `0`, arvon `false` tai tyhjän merkkijonon.

Avatarien ja esineiden skripteillä ei ole `Input`-sidontaa. Käytä CVR:n syöterajapintaa (katso [CVR:n syötteet](cvr-input.md)) tai vuorovaikutuskomponentteja, joissa on pysyviä Unity-tapahtumia (katso [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md)). `Input` ei välitä VR-ohjainten painikkeiden tilaa käyttökelpoisessa muodossa, joten CVR:n syöterajapinta sopii tähän paremmin myös maailmoissa.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Näillä tyypeillä ei ole sidontoja.

| Tyyppi | Huomioita |
| --- | --- |
| `Screen` | CVR hallitsee ikkunaa. |
| `PlayerPrefs` | Käytä maailmoissa [tiedostotallennustilaa](../file-storage.md). Avatarit ja esineet eivät voi tallentaa tietoja pysyvästi. |
| `Resources.Load`, `AssetBundle` | Sisältö voi ladata vain resursseja, jotka lähetettiin sen mukana. Viittaa resursseihin serialisoiduissa kentissä. |

## UnityEngine.SceneManagement

Sidonta puuttuu koko nimiavaruudelta, myös aiemmissa koontiversioissa käytettävissä olleelta `Scene`-tietuerakenteelta. CVR lataa maailmojen skenet itse.

## Äänimikserit ja AudioListener

`AudioMixer`, `AudioMixerSnapshot` ja `AudioListener` eivät enää ole sidottuja. `AudioMixerGroup` on käytettävissä vain ominaisuuden `AudioSource.outputAudioMixerGroup` arvona. Voit asettaa arvon, jos sekä äänilähde että mikseriryhmä kuuluvat omaan sisältöösi. Kun lisäät `AudioSource`-komponentin ajon aikana tai toistat ääntä metodilla `AudioSource.PlayClipAtPoint`, ääni ohjataan automaattisesti maailman mikseriryhmään.

## Korutiinit ja odotustyypit

Tyypillä `Coroutine`, metodilla `MonoBehaviour.StartCoroutine` ja `WaitFor*`-tyypeillä ei ole sidontaluokkia. Jos haluat ajoittaa toimintoja, käytä `Update`-tapahtumassa omia ajastimia tai päivitä pientä tilakonetta itse.

## Suurin osa UnityEngine.Rendering-nimiavaruudesta

Rendering-nimiavaruudesta on sidottu vain 9 tyyppiä. Ne ovat `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` ja `SphericalHarmonicsL2`. Aiemmissa koontiversioissa mukana olleista tyypeistä esimerkiksi `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` ja `UnityEngine.Experimental.Rendering`-nimiavaruuden säteenseurantatyypit puuttuvat. Voit liittää komentopuskurin kameraan vain maailman skriptissä.

## Vain maailmoissa käytettävät rajapinnat

Nämä toiminnot on määritelty vain maailmojen linkittäjässä. Avatarin tai esineen skriptissä kutsut linkittyvät tyhjiin tynkiin.

| Ryhmä | Rajapinnat |
| --- | --- |
| Objektien luonti | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, tekstuurien ja renderöintitekstuurien konstruktorit, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Globaalin tilan kirjoitusmetodit | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`-tyypin varjoasetukset, NavMesh-data ja -linkit |
| GPU ja suora renderöinti | `Graphics.Blit` ja kaikki metodin `Graphics.DrawMeshInstanced` ylikuormitukset, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`-konstruktorit, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Syöte ja avatarit | `Input`, `AvatarBuilder` |
| CVR:n maailmarajapinnat | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Kaikki jäsenet on lueteltu UnityEngine-rajapinnan kohdassa [Vain maailmoissa käytettävät jäsenet](unity-surface.md#world-only-members).

## Moduulissa määritellyt jäsenet, joiden kutsut eivät toimi

Joidenkin nimien käyttö kääntyy, mutta kutsut eivät toimi missään sisältötyypissä, koska CCK:n WASM-moduulin ja pelin koontiversion määrittelyt eroavat toisistaan.

| Rajapinta | Toiminta nykyisessä koontiversiossa |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` ja muut jäsenet) | Moduuli määrittelee tyypin, mutta kummassakaan linkittäjässä ei ole yhtään `CVRClone_*`-tuontia. Kaikki kutsut ovat tynkiä maailmoissa, esineissä ja avatareissa. `Create` palauttaa klooniobjektin, jonka kahva on `0`, eikä mitään kloonata. |
| `UnityEngine.PhysicsMaterial` ja `PhysicMaterial` | Peli sitoo tyypin `PhysicsMaterial`, mutta moduulissa on vain Unity 2022:n nimi `PhysicMaterial`. Siksi koodi, jossa käytetään nimeä `PhysicsMaterial`, ei käänny. Nykyinen pelin koontiversio ei enää sido tyyppiä `PhysicMaterial`, joten kaikki `PhysicMaterial`-kutsut ovat tynkiä. Aseta fysiikkamateriaalit törmäyttimille editorissa, sillä skriptit eivät voi luoda tai muuttaa niitä. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Sidottu, mutta heittävät aina poikkeuksen `NotImplementedException`. Käytä metodeja `LocalPlayer.CharacterController.SetPosition` ja `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Sidottu maailmoille, mutta heittävät aina poikkeuksen `NotImplementedException`. Esineissä ja avatareissa ne ovat tynkiä. |

## Unity 2022:n nimet, joita peli ei enää sido

CCK:n WASM-moduuli luotiin pelin vanhojen Unity 2022 -sidontojen pohjalta ja sisältää niiden nimet edelleen. Nykyisessä pelin koontiversiossa nämä sidonnat on poistettu, joten 125 isäntäfunktiota puuttuu kummastakin linkittäjästä. Niitä käyttävä skripti kääntyy ja latautuu edelleen. Kutsu linkittyy tyhjään tynkään niin maailmoissa, esineissä kuin avatareissa. Se ei tee mitään ja palauttaa ilman virhettä arvon `0`, arvon `false`, nollavektorin tai objektin, jonka kahva on `0`. Unity 6:ssa useiden nimien tilalle tulleille nimille (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) ei myöskään ole sidontoja. [Tyyppiviite](/wasm/api/types/) kertoo kunkin jäsenen sivulla, että kutsu ei tee mitään. Myös [skriptitarkistin](../validator.mdx) huomauttaa siitä.

| Poistettu | Mitä voit käyttää tilalla |
| --- | --- |
| `Rigidbody.velocity` | Lue arvo kutsulla `rb.GetPointVelocity(rb.worldCenterOfMass)`. Muuta sitä kutsulla `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` toimii edelleen. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Aseta vaimennus ja massa Inspectorissa tai käytä ominaisuutta `mass`, jolla on edelleen sidonta. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Käytä jäseniä `AddForce` ja `bodyType`. Aseta vaimennus Inspectorissa. |
| `ArticulationBody.velocity` | Sidottua korvaajaa ei ole. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Vertaa objekteja suoraan, käytä metodia `GetHashCode()` tai lue ominaisuus `RaycastHit.collider`. |
| `PhysicMaterial` (kaikki jäsenet) | Aseta materiaali törmäyttimelle editorissa. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Sidottua korvaajaa ei ole. |
| Tyypin `Physics2D` metodit `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` sekä osa metodien `RaycastNonAlloc` ja `GetRayIntersectionNonAlloc` ylikuormituksista | Käytä muistia varaavia törmäystestejä, kuten `Physics2D.Raycast` ja `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter` sekä tyyppien `AreaEffector2D` ja `PointEffector2D` ominaisuudet `drag` ja `angularDrag` | Sidottua korvaajaa ei ole. |
| `Light.shape`, `Light.cookieSize` | Aseta arvot Inspectorissa. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Sidottua korvaajaa ei ole. |
| `OffMeshLink` (kaikki jäsenet), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Käytä tyyppiä `NavMeshLink` nimiavaruudesta `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Aseta rivitys ja merkkiparien välistys Inspectorissa. `SetText(string)` ja `text` toimivat edelleen. |
| Tyypin `TMP_Asset` jäsenet `hashCode`, `instanceID` ja `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, tyypin `TMP_CharacterInfo` jäsenet `spriteAsset` ja `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Sidottua korvaajaa ei ole. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` parametrilla `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Käytä saman jäsenen muita ylikuormituksia. |

## Käyttöalueen rajoittamat toiminnot

Näillä jäsenillä on sidonnat. Käyttöaluetarkistus rajoittaa niiden käyttöä.

`GameObject.Find` on sidottu kaikille sisältötyypeille ja voi palauttaa objekteja muusta sisällöstä. Niiden käyttöalue on `ExternalContent`, joten voit lukea niiden tietoja. Muutokset on estetty. `Object.Destroy` ja `DestroyImmediate` edellyttävät, että kohde kuuluu omaan sisältöösi.

Prefab-resurssien käyttöalue on `None`. Kaikki kutsut prefab-resurssin kahvalla estetään, myös lukeminen. Voit käyttää prefab-resurssia vain kutsumalla metodia `Instantiate` maailman skriptissä.

## ScriptableObject

Tyyppiä ei tueta. `ScriptableObject` esiintyy vain kantaluokkaviitteenä, eikä sillä ole sidontaluokkaa. Kenttää, jonka arvona on `ScriptableObject`, ei siirretä moduuliin. Tallenna jaetut tiedot attribuutilla `[WasmSerialized]` merkittyihin luokkiin, joita käytät `WasmBehaviour`-komponentissa, tai erillisen asetuksille tarkoitetun käyttäytymiskomponentin tavallisiin kenttiin. Katso [Serialisointi](../serialization.md).

## System.IO

Skriptillä ei ole tiedostojärjestelmää. WASI-tuonnit ovat luokan `WasmStubs` tynkiä, jotka toimivat seuraavasti.

| Tuonti | Toiminta |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Palauttavat arvon `8` (`EBADF`). |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Palauttavat arvon `0` tuottamatta tietoja. |
| `environ_get`, `environ_sizes_get` | Palauttavat arvon `0` ja tyhjän tulosteen. |
| `clock_time_get` | Käyttää oikeita kelloja. |
| `random_get`, `mono_wasm_browser_entropy` | Täyttävät puskurin tyypin `System.Random` tuottamilla arvoilla. |
| `sched_yield`, `poll_oneoff` | Palauttavat arvon `0`. |

Käytä maailmoissa [tiedostotallennustilaa](../file-storage.md) pysyvään tallennukseen. Koska `random_get` käyttää tyyppiä `System.Random`, sen tuottama satunnaisuus ei ole kryptografisesti turvallista.

## System.Net ja vastakkeet

Skriptillä ei ole suoraa pääsyä TCP:hen, UDP:hen tai HTTP:hen. Jos haluat viestiä instanssin muiden pelaajien kanssa, käytä [verkkorajapintaa](../networking.md). Maailman käyttöoikeudet `HttpApiAllowed` ja `HttpAllowedDomains` ovat olemassa, mutta tässä koontiversiossa niille ei ole HTTP-isäntäfunktiota. Katso [Maailman käyttöoikeudet](../world-permissions.md).

## Prosessit, P/Invoke ja Reflection.Emit

| Rajapinta | Tila |
| --- | --- |
| `System.Diagnostics.Process` | Aliprosesseja ei voi käynnistää. |
| `[DllImport]` | Moduuli voi tuoda vain CVR:n linkittäjän määrittelemiä funktioita. Muut tuonnit linkittyvät tyhjiin tynkiin. |
| `System.Reflection.Emit` | Ei ole yhteensopiva NativeAOT-työkaluketjun kanssa. Luotu projekti asettaa myös määrityksen `IlcDisableReflection`, ellet ota reflektiota käyttöön kohdassa `CCKWasmProjectDescriptor`. Reflektion käyttöönotto kasvattaa moduulia huomattavasti. |

## Säikeet ja asynkronisuus

WASM-säikeet ovat poissa käytöstä Wasmtimen asetuksissa, eikä `System.Threading.Thread` voi käynnistää oikeaa säiettä. `Task` ja `async` kääntyvät, mutta kaikki työ suoritetaan virtuaalikoneen ainoassa säikeessä sen tapahtumakutsun aikana, joka käynnisti työn. Jokainen Unityn ja CVR:n sidonta heittää myös poikkeuksen `InvalidOperationException`, jos kutsu tulee muusta kuin pääsäikeestä.

## Tapahtumat, joita isäntä ei välitä

Isäntä ei koskaan välitä skripteille tapahtumia `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` tai `OnConnectedToServer`. Katso [Tapahtumat](../events.md).

## Yhteenveto

| Kun haluat | Käytä |
| --- | --- |
| Lukea tai kirjoittaa tiedoston | [Tiedostotallennustila](../file-storage.md) (maailmoissa, vaatii käyttöoikeuden) |
| Lähettää tietoja muille pelaajille | [Verkkorajapinta](../networking.md) |
| Lukea näppäimistön tai hiiren syötteitä | Maailmoissa `Input`. Kaikissa sisältötyypeissä voit käyttää [CVR:n syötteitä](cvr-input.md). |
| Luoda objekteja ajon aikana | Maailmoissa `Instantiate`. Luonti ei onnistu avatarien tai esineiden skripteissä. |
| Lukea käyttäjän tunnisteen | `Player.GetUserId()` ja maailman käyttöoikeus `AccessUserIdentity` |
| Ladata resurssin ajon aikana | Lisää viittaus resurssiin jo koontivaiheessa. |
| Suorittaa koodia toisessa säikeessä | Ei mahdollista. |

## Katso myös

[Rajapinnan sidonnat](bindings-surface.mdx) luettelee kaikki sidotut jäsenet. [UnityEngine-rajapinta](unity-surface.md) käsittelee vain maailmoissa käytettäviä jäseniä ja kutsujen tarkistuksia. [Käyttöoikeudet](../permissions.md) kertoo, miksi sidottukin kutsu voi heittää poikkeuksen.
