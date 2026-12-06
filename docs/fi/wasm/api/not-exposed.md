---
title: Puuttuvat rajapinnat
description: CVR:n WASM-skripteiltä puuttuvat rajapinnat CCK:n versiossa 4.0.3-Preview.2-WASM, niiden kutsujen toiminta ja korvaavat ratkaisut.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM-skriptin käytettävissä ovat vain ne Unityn tyypit, joille on sidontaluokka, sekä `CVR`-isäntäfunktiot ja muutamat WASI-tyngät. Muut kutsut joko aiheuttavat virheen, kun skripti käännetään vierasmoduulin ajoympäristölle, tai linkittyvät nollia palauttaviin tyhjiin tynkiin. Sivulla kuvataan tavallisimmat puuttuvat toiminnot ja niiden tilalla käytettävät ratkaisut.

## Puuttuvien rajapintojen kutsut [#how-a-missing-api-behaves]

Käytettävissä ovat vain kutsut, joiden tuonti on määritelty kyseisen sisältötyypin linkittäjässä. Määrittelyt ovat peräisin Unitylle luoduista sidontaluokista nimiavaruudessa `WasmScripting.Bindings.*` (katso [Rajapinnan sidonnat](bindings-surface.mdx)), `CVR`-isäntäfunktioista (katso [CVR:n isäntäfunktiot](cvr-bindings.md)) sekä `WasmStubs`-luokan WASI- ja ajoympäristötyngistä.

Ennen moduulin instanssin luontia `WasmVM.FillNonLinkedWithEmptyStubs` määrittelee tyhjän tyngän jokaiselle moduulin tarvitsemalle tuonnille, joka puuttuu linkittäjästä. Koska tynkä nollaa paluuarvot, kutsu palauttaa arvon `0`, arvon `false`, nollatun tietuerakenteen tai tyhjän merkkijonon eikä koskaan heitä poikkeusta. Jos kutsun pitäisi palauttaa objekti, tynkä palauttaa kahvan `0`. Moduuli muodostaa siitä objektin, sillä vain `-1` merkitsee tyhjää kahvaa. Null-arvon tarkistus ei siksi paljasta ongelmaa.

Samoin käy, kun avatarin tai propin skripti kutsuu vain maailmoissa käytettävää funktiota, sillä propin linkittäjässä ei ole sen määrittelyä. Katso UnityEngine-rajapinnan kohta [Kaksi linkittäjää](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

Rajapinta ei sisällä tämän tyypin sidontaa.

| Jäsen | Mitä voit käyttää tilalla |
| --- | --- |
| `Application.platform`, `version`, `productName` | Ei käytettävissä. Valitse käännettävä koodi symbolien `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` ja `_WORLD` perusteella. |
| `Application.Quit`, `OpenURL` | Ei käytettävissä. CVR hallitsee prosessia. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Ei käytettävissä. Käytä [tiedostotallennustilaa](../file-storage.md). |

## UnityEngine.Input avatareissa ja propeissa [#unityengineinput-avatars-and-props]

`Input` on käytettävissä vain maailmaskripteissä, joista voi kutsua jäseniä `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey` ja `inputString` sekä niihin liittyviä jäseniä. Jos CVR estää syötteet esimerkiksi silloin, kun kohdistus on valikossa, kaikki nämä kutsut palauttavat arvon `0`, arvon `false` tai tyhjän merkkijonon.

Avatarien ja propien skripteistä puuttuu `Input`-sidonta, joten käytä CVR:n syöterajapintaa (katso [CVR:n syötteet](cvr-input.md)) tai vuorovaikutuskomponentteja, joissa on pysyviä Unity-tapahtumia (katso [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md)). Koska `Input` ei välitä VR-ohjainten painikkeiden tilaa käyttökelpoisessa muodossa, CVR:n syöterajapinta sopii niiden lukemiseen paremmin myös maailmoissa.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Rajapinta ei sisällä minkään tässä luetellun tyypin sidontoja.

| Tyyppi | Huomioita |
| --- | --- |
| `Screen` | CVR hallitsee ikkunaa. |
| `PlayerPrefs` | Käytä maailmoissa [tiedostotallennustilaa](../file-storage.md). Avatarit ja esineet eivät voi tallentaa tietoja pysyvästi. |
| `Resources.Load`, `AssetBundle` | Sisältö voi ladata vain resursseja, jotka lähetettiin sen mukana. Viittaa resursseihin serialisoiduissa kentissä. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

Nimiavaruudelta puuttuvat kaikki sidonnat, myös aiemmissa buildeissa käytettävissä olleen `Scene`-tietuerakenteen sidonta. Maailmojen skenet lataa CVR itse.

## Äänimikserit ja AudioListener [#audio-mixers-and-audiolistener]

Tyyppien `AudioMixer`, `AudioMixerSnapshot` ja `AudioListener` sidonnat on poistettu. `AudioMixerGroup` on käytettävissä vain ominaisuuden `AudioSource.outputAudioMixerGroup` arvona, ja sen voi asettaa vain, jos sekä äänilähde että mikseriryhmä kuuluvat skriptin omaan sisältöön. Peli ohjaa ajon aikana lisätyn `AudioSource`-komponentin äänen automaattisesti maailman mikseriryhmään. Sama koskee ääntä, joka toistetaan metodilla `AudioSource.PlayClipAtPoint`.

## Korutiinit ja odotustyypit [#coroutines-and-yield-instructions]

Tyypille `Coroutine`, metodille `MonoBehaviour.StartCoroutine` ja `WaitFor*`-tyypeille ei ole sidontaluokkia. Ajoita toiminnot omilla ajastimilla `Update`-tapahtumassa tai käytä pientä tilakonetta, jonka tilaa skripti päivittää itse.

## UnityEngine.Rendering-nimiavaruuden rajallinen tuki [#most-of-unityenginerendering]

Rendering-nimiavaruudesta on sidottu vain yhdeksän tyyppiä, jotka ovat `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` ja `SphericalHarmonicsL2`. Aiempiin buildeihin verrattuna sidonnoista puuttuvat muun muassa `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` ja `UnityEngine.Experimental.Rendering`-nimiavaruuden säteenseurantatyypit. Komentopuskurin voi liittää kameraan vain maailmaskriptissä.

## Vain maailmoissa käytettävät rajapinnat [#world-only-apis]

Toiminnot on määritelty vain maailman linkittäjässä, joten avatarin tai propin skripti saa niiden tilalle tyhjät tyngät.

| Ryhmä | Rajapinnat |
| --- | --- |
| Objektien luonti | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, tekstuurien ja renderöintitekstuurien konstruktorit, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Globaalin tilan kirjoitusmetodit | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings`-tyypin varjoasetukset, NavMesh-data ja -linkit |
| GPU ja suora renderöinti | `Graphics.Blit` ja kaikki metodin `Graphics.DrawMeshInstanced` ylikuormitukset, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`-konstruktorit, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Syöte ja avatarit | `Input`, `AvatarBuilder` |
| CVR:n maailmarajapinnat | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Täydellinen jäsenluettelo on UnityEngine-rajapinnan kohdassa [Vain maailmoissa käytettävät jäsenet](unity-surface.md#world-only-members).

## Miksi joidenkin moduulin jäsenten kutsut eivät toimi? [#in-the-module-but-not-callable]

CCK:n WASM-moduulin ja pelin buildin määrittelyt voivat poiketa toisistaan. Siksi joidenkin jäsenten kutsut kääntyvät mutta eivät toimi missään sisältötyypissä.

| Rajapinta | Toiminta nykyisessä koontiversiossa |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` ja muut jäsenet) | Moduuli määrittelee tyypin, mutta kummassakaan linkittäjässä ei ole yhtään `CVRClone_*`-tuontia. Kaikki kutsut ovat tynkiä maailmoissa, esineissä ja avatareissa. `Create` palauttaa klooniobjektin, jonka kahva on `0`, eikä mitään kloonata. |
| `UnityEngine.PhysicsMaterial` ja `PhysicMaterial` | Peli sitoo tyypin `PhysicsMaterial`, mutta moduulissa on vain Unity 2022:n nimi `PhysicMaterial`. Siksi koodi, jossa käytetään nimeä `PhysicsMaterial`, ei käänny. Nykyinen pelin koontiversio ei enää sido tyyppiä `PhysicMaterial`, joten kaikki `PhysicMaterial`-kutsut ovat tynkiä. Aseta fysiikkamateriaalit törmäyttimille editorissa, sillä skriptit eivät voi luoda tai muuttaa niitä. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Sidottu, mutta heittävät aina poikkeuksen `NotImplementedException`. Käytä metodeja `LocalPlayer.CharacterController.SetPosition` ja `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Sidottu maailmoille, mutta heittävät aina poikkeuksen `NotImplementedException`. Esineissä ja avatareissa ne ovat tynkiä. |

## Pelin rajapinnasta poistetut Unity 2022 -sidonnat [#unity-2022-names-the-game-no-longer-binds]

CCK:n WASM-moduuli perustuu pelin aiempiin Unity 2022 -sidontoihin, joten se sisältää yhä niiden nimet. Nykyisestä pelin buildista sidonnat on poistettu, minkä vuoksi kummastakin linkittäjästä puuttuu 125 isäntäfunktiota. Niitä kutsuva skripti kääntyy ja latautuu yhä, mutta kutsut linkittyvät tyhjiin tynkiin maailmoissa, propeissa ja avatareissa. Tynkä palauttaa ilman virhettä arvon `0`, arvon `false`, nollavektorin tai objektin, jonka kahva on `0`, tekemättä mitään muuta.

Sidontoja ei myöskään ole nimille, jotka Unity 6:ssa korvasivat osan vanhoista nimistä (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`). [Tyyppiviite](/wasm/api/types/) kertoo kunkin jäsenen kohdalla, että kutsu ei tee mitään, ja myös [skriptitarkistin](../validator.mdx) ilmoittaa siitä.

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

## Käyttöalueen rajoittamat toiminnot [#things-that-exist-but-are-restricted]

Näille jäsenille on sidonnat, mutta käyttöaluetarkistus ratkaisee, mitä niillä voi tehdä.

`GameObject.Find` on käytettävissä kaikissa sisältötyypeissä ja voi palauttaa myös muuhun sisältöön kuuluvia objekteja. Niiden käyttöalue on `ExternalContent`, joten skripti voi lukea objektien tietoja mutta ei muuttaa niitä. `Object.Destroy` ja `DestroyImmediate` edellyttävät, että kohde kuuluu skriptin omaan sisältöön.

Koska prefab-resurssien käyttöalue on `None`, prefab-resurssin kahvalla ei voi tehdä edes lukukutsuja. Resurssia voi käyttää ainoastaan kutsumalla metodia `Instantiate` maailmaskriptissä.

## ScriptableObject [#scriptableobject]

`ScriptableObject` esiintyy vain kantaluokkaviitteenä, eikä tyypillä ole sidontaluokkaa. Siksi kenttää, jonka arvona on `ScriptableObject`, ei siirretä moduuliin. Tallenna jaetut tiedot `[WasmSerialized]`-attribuutilla merkittyihin luokkiin `WasmBehaviour`-komponentissa tai asetuksille varatun käyttäytymiskomponentin tavallisiin kenttiin. Katso [Serialisointi](../serialization.md).

## System.IO [#systemio]

Skriptillä ei ole käytettävissään tiedostojärjestelmää, ja WASI-tuonnit on toteutettu `WasmStubs`-luokan tynkinä. Taulukossa kuvataan niiden toiminta.

| Tuonti | Toiminta |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Palauttavat arvon `8` (`EBADF`). |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Palauttavat arvon `0` tuottamatta tietoja. |
| `environ_get`, `environ_sizes_get` | Palauttavat arvon `0` ja tyhjän tulosteen. |
| `clock_time_get` | Käyttää oikeita kelloja. |
| `random_get`, `mono_wasm_browser_entropy` | Täyttävät puskurin tyypin `System.Random` tuottamilla arvoilla. |
| `sched_yield`, `poll_oneoff` | Palauttavat arvon `0`. |

Tallenna maailmojen pysyvät tiedot [tiedostotallennustilaan](../file-storage.md). Koska `random_get` tuottaa satunnaisluvut tyypillä `System.Random`, luvut eivät ole kryptografisesti turvallisia.

## System.Net ja vastakkeet [#systemnet-and-sockets]

Skripti ei voi käyttää TCP:tä, UDP:tä eikä HTTP:tä suoraan. Käytä [verkkorajapintaa](../networking.md) viestintään instanssin muiden pelaajien kanssa. Maailmoille on määritelty käyttöoikeudet `HttpApiAllowed` ja `HttpAllowedDomains`, mutta tässä buildissa ei ole niitä vastaavaa HTTP-isäntäfunktiota. Lisätietoja on sivulla [Maailman käyttöoikeudet](../world-permissions.md).

## Prosessit, P/Invoke ja Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| Rajapinta | Tila |
| --- | --- |
| `System.Diagnostics.Process` | Aliprosesseja ei voi käynnistää. |
| `[DllImport]` | Moduuli voi tuoda vain CVR:n linkittäjän määrittelemiä funktioita. Muut tuonnit linkittyvät tyhjiin tynkiin. |
| `System.Reflection.Emit` | Ei ole yhteensopiva NativeAOT-työkaluketjun kanssa. Luotu projekti asettaa myös määrityksen `IlcDisableReflection`, ellet ota reflektiota käyttöön kohdassa `CCKWasmProjectDescriptor`. Reflektion käyttöönotto kasvattaa moduulia huomattavasti. |

## Säikeet ja asynkronisuus [#threads-and-async]

Wasmtimen asetuksissa WASM-säikeet eivät ole käytössä, joten `System.Threading.Thread` ei voi käynnistää uutta säiettä. `Task`- ja `async`-koodi kääntyy, mutta virtuaalikone suorittaa kaiken työn ainoassa säikeessään sen käynnistäneen tapahtumakutsun aikana. Lisäksi jokainen Unityn ja CVR:n sidonta heittää poikkeuksen `InvalidOperationException`, jos sitä kutsutaan muusta kuin pääsäikeestä.

## Tapahtumavälityksen rajoitukset [#disallowed-events]

Isäntä ei missään tilanteessa välitä skripteille tapahtumia `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eikä `OnConnectedToServer`. Tapahtumien välityksestä kertoo [Tapahtumat](../events.md).

## Vaihtoehdot eri käyttötarkoituksiin [#summary]

| Kun haluat | Käytä |
| --- | --- |
| Lukea tai kirjoittaa tiedoston | [Tiedostotallennustila](../file-storage.md) (maailmoissa, vaatii käyttöoikeuden) |
| Lähettää tietoja muille pelaajille | [Verkkorajapinta](../networking.md) |
| Lukea näppäimistön tai hiiren syötteitä | Maailmoissa `Input`. Kaikissa sisältötyypeissä voit käyttää [CVR:n syötteitä](cvr-input.md). |
| Luoda objekteja ajon aikana | Maailmoissa `Instantiate`. Luonti ei onnistu avatarien tai esineiden skripteissä. |
| Lukea käyttäjän tunnisteen | `Player.GetUserId()` ja maailman käyttöoikeus `AccessUserIdentity` |
| Ladata resurssin ajon aikana | Lisää viittaus resurssiin jo koontivaiheessa. |
| Suorittaa koodia toisessa säikeessä | Ei mahdollista. |

## Aiheesta lisää [#related]

Kaikki sidotut jäsenet on koottu sivulle [Rajapinnan sidonnat](bindings-surface.mdx). Vain maailmoissa toimivista jäsenistä ja kutsuissa tehtävistä käyttöoikeustarkistuksista kertoo [UnityEngine-rajapinta](unity-surface.md). Sivulla [Käyttöoikeudet](../permissions.md) selitetään, miksi kutsu voi heittää poikkeuksen, vaikka jäsenelle on sidonta.
