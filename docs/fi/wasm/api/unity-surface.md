---
title: UnityEngine-rajapinta
description: Unityn ja TMPro:n sidontojen muodostus ja nimet, maailmaskripteille varatut sidonnat sekä niiden käyttöoikeustarkistukset ja suojaukset.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Kun WASM-skripti käyttää Unityn tyyppiä, kutsu kulkee generoidun sidontaluokan kautta. Kullakin sidotulla tyypillä on oma `<Type>Links`-luokka, jonka metodit `BindWorld` ja `BindProp` rekisteröivät sidonnat eri linkittäjiin. Maailmaskripteillä on käytössään noin 7 100 Unity-funktiota, kun taas avatarien ja propien skripteillä niitä on noin 6 770. Ero syntyy siitä, että objektien luonti, globaalin tilan muuttaminen, GPU-laskenta ja suora renderöinti on varattu maailmaskripteille. Jokaisesta kutsusta tarkistetaan käyttöalue, ja riskialttiimmissa kutsuissa suojaluokka lisäksi rajaa arvoja tai hylkää ne.

Sidontojen toiminta kuvataan tällä sivulla, ja kaikki sidotut tyypit on lueteltu sivulla [Rajapinnan sidonnat](bindings-surface.mdx).

## Sidontaluokkien sijainti [#where-the-binders-live]

| Sijainti | Nimiavaruus (kaikki DLL:ssä `Assembly-CSharp.dll`) | Sisältö |
| --- | --- | --- |
| CCK ja peli | `WasmScripting.Bindings.<Namespace>` (esimerkiksi `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Yksi generoitu sidontaluokka tyyppiä kohti |
| CCK ja peli | `WasmScripting.Bindings.Manual` | Käsin kirjoitetut `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK ja peli | `WasmScripting` | Suojaluokat |
| Vain pelissä | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022:n yhteensopivuustuonnit, jotka rekisteröidään kumpaankin linkittäjään |

`WasmScripting.Bindings.RegisterBindings` kutsuu kaikkia sidontaluokkia, ja sen alussa oleva merkintä kertoo, että luokka generoidaan automaattisesti. CCK:ssa on oma kopio, jotta skriptejä voi suorittaa editorin testitilassa, ja peliasiakas käyttää pelin kopiota.

## Tuontimoduulit ja funktioiden nimet [#import-modules-and-names]

Kukin Unity-sidonta määritellään siinä WASM-tuontimoduulissa, joka on nimetty tyypin .NET-nimiavaruuden mukaan.

| Tuontimoduuli | Funktioita maailman linkittäjässä |
| --- | --- |
| `UnityEngine` | Noin 5 200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Taulukon luvut kattavat pelin buildiin generoidut funktiot, mukaan lukien [yhteensopivuustuonnit](#compatibility-imports). Käsin kirjoitetut sidontaluokat tarjoavat lisäksi muutamia funktioita, kuten `Debug_fn_Log_1` ja `Object_fn_Instantiate_1`.

Funktion nimi muodostuu kaavan `<Type>_<kind>_<Member>_<overload>` mukaan.

| Laji | Esimerkki | Merkitys |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Ominaisuuden lukumetodi |
| `set` | `Transform_set_position_1` | Ominaisuuden kirjoitusmetodi |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metodi, jonka lopussa oleva numero erottaa ylikuormitukset toisistaan |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktori |

Jos tyyppi on sisäkkäinen, tyyppiosan nimet erotetaan toisistaan alaviivalla (`ParticleSystem_MainModule_get_duration_1`). Skriptissä käytetään tavallista Unity-rajapintaa, jonka kautta CCK:n lataama vierasmoduulin ajoympäristö (moduuli 0.0.86) välittää kutsut näille funktioille.

## Maailman ja propin linkittäjät [#two-linkers]

`BindingManager` alustaa molemmat linkittäjät kerran kunkin istunnon aikana.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` kutsuu ainoastaan `RegisterBindings.RegisterProp`-metodia ja yhteisiä käsin kirjoitettuja sidontaluokkia. Maailman moduuli linkitetään `WasmManager.WorldLinker`-linkittäjällä, kun taas avatarien ja propien moduulit käyttävät kumpikin `WasmManager.PropLinker`-linkittäjää (`WasmScriptingBridge`). Avatareille ei ole omia sidontoja, joten avatarin skripti käyttää samoja sidontoja kuin propin skripti.

Funktio voi puuttua linkittäjästä ilman latausvirhettä, sillä ennen instansointia `WasmVM` korvaa jokaisen ilman sidontaa jääneen tuonnin nollatuloksen palauttavalla tyngällä. Jos propin skripti kutsuu vain maailmoille tarkoitettua funktiota, se saa ilman poikkeusta tulokseksi `0`, `false`, nollilla täytetyn tietuerakenteen tai tyhjän merkkijonon. Jos kutsun pitäisi palauttaa objekti, moduuli saa kahvan `0` ja luo sille kääreen, sillä vain `-1` tarkoittaa null-arvoa. Kääre ei viittaa pyydettyyn objektiin. Jos samaa koodia voidaan suorittaa myös propissa, tarkista sisältötyyppi, ennen kuin käytät vain maailmoille tarkoitettua kutsua.

## Vain maailmoissa käytettävät tyypit [#world-only-types]

Metodi `BindProp` on tyhjä seitsemässä sidontaluokassa, jotka vastaavat tyyppejä `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` ja `AvatarBuilder`. Vain maailmaskriptit voivat käyttää myös käsin kirjoitettuja sidontoja `GraphicsBuffer.SetData` ja `GetData`. Yhteensopivuussidontaluokka rekisteröi samat funktiot kumpaankin linkittäjään ja tuo siten propien käyttöön kaksi jäsentä. Ne ovat 12 argumentin `Graphics.DrawMeshInstanced`-ylikuormitus (jonka viimeiset argumentit ovat `Camera`, `LightProbeUsage` ja `LightProbeProxyVolume`) sekä ominaisuus `RenderParams.lightProbeProxyVolume`. Kun propin skripti kutsuu tätä `DrawMeshInstanced`-ylikuormitusta, polygoniverkon, materiaalin, ominaisuuslohkon, kameran ja valoluotaintilavuuden on joko kuuluttava propin omaan sisältöön tai oltava null-arvoja. Propissa kaikki muut `Graphics`-kutsut ja kaikki `RenderParams`-konstruktorit ovat tynkiä.

## Vain maailmoissa käytettävät jäsenet [#world-only-members]

Yhteisissäkin sidontaluokissa on jäseniä, jotka jäävät propin linkittäjän ulkopuolelle. Ne liittyvät objektien luontiin, globaaliin tilaan tai suoraan renderöintiin.

| Ryhmä | Jäsenet |
| --- | --- |
| Objektien luominen | `Object.Instantiate` (kaikki neljä ylikuormitusta) ja `GameObject.AddComponent` (käsin kirjoitettu, `BindWorldOnly`) |
| Objektien luominen | Konstruktorit `GameObject`, `Material`, `Mesh`, `Texture2D` (kaikki ylikuormitukset paitsi `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` ja `RenderParams`. Yhteensopivuussidontaluokka lisää konstruktorin `new PhysicMaterial(...)` ja kahdeksan argumentin `Texture2D`-konstruktorin kumpaankin linkittäjään, joten ne toimivat myös propeissa. |
| Objektien luominen | Tehdasmetodit `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures` ja `Collider2D.CreateMesh` |
| Globaali tila | Kaikki `RenderSettings`-kirjoitusmetodit (sumu, ympäristövalaistus, skybox, aurinko ja heijastukset) |
| Globaali tila | `Shader.SetGlobal*` |
| Globaali tila | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Globaali tila | `Time.timeScale`, `Random.InitState` |
| Globaali tila | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Globaali tila | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Globaali tila | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Globaali tila | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Suora renderöinti | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` sekä `AddCommandBuffer`- ja `RemoveCommandBuffer`-metodien muunnelmat |
| Suora renderöinti | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Suora renderöinti | `Texture2D.ReadPixels` |

Näitä ominaisuuksia, kuten `RenderSettings.fogColor` ja `Time.timeScale`, voi lukea kaikkien sisältötyyppien skripteistä. Vain maailmaskriptit voivat kirjoittaa niihin.

## Käyttöoikeustarkistukset [#access-checks]

Generoitu funktio selvittää ensin, mihin sen käyttämät kahvat viittaavat, ja tarkistaa sitten käyttöoikeudet `CheckAccess`-metodilla ennen Unityn rajapinnan kutsumista.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Koska linkittäjä on jo rajannut skriptin käytettävissä olevat kutsut, tarkistus ei enää tarvitse sisältötyyppiä argumentiksi. Tarkistettavia tietoja ovat kutsussa käytettyjen kahvojen käyttöalueet ja skriptin omistajuus.

| Tarkistettava tieto | Arvot |
| --- | --- |
| Jokaisen kutsussa käytetyn kahvan käyttöalue | `Self` (omassa sisällössä), `ExternalContent` (kaikki muu skenessä, myös CVR:n objektit) tai `None` (prefab-resurssit, joihin ei ole pääsyä) |
| Ajossa olevan skriptin omistaja | Esineille `Self` tai `Other`, maailmoille `Any` |

Generoitu sidontaluokka valitsee käyttöaluemaskin jäsenen lajin mukaan.

| Jäsenen laji | Käyttöaluemaski | Vaikutus |
| --- | --- | --- |
| Lukumetodit ja muut vain tietoa lukevat metodit | `Self` tai `ExternalContent` | Voit lukea skenestä kaikkea muuta paitsi prefab-resursseja, myös pelaajia ja pelin omia objekteja. |
| Kirjoitusmetodit ja muut tilaa muuttavat metodit | `Self` | Voit muuttaa vain oman sisältösi objekteja. Myös argumentteina annetut objektit tarkistetaan. |
| Staattiset jäsenet | `Self` tai `Self` / `ExternalContent` | Kohteen käyttöalueeksi annetaan `Any`, joten käyttöaluetarkistus menee aina läpi ja vain omistajuustarkistus vaikuttaa. |

Kaikki generoidut sidontaluokat käyttävät omistajamaskia `Any`, mutta pelin tässä buildissa `CVRScriptContext` tunnistaa vain `CVRSpawnable`-propit ja `CVRWorld`-maailmat. Avatarin juuriobjektin omistajakonteksti on siksi `None`, jota edes `Any`-omistajamaski ei hyväksy. Avatarin skriptissä hylätään näin jokainen Unity-kutsu, johon sisältyy `CheckAccess`-tarkistus. Omistajuuden ehdot kuvataan sivulla [Käyttöoikeudet](../permissions.md).

Jos tarkistus hylkää kutsun, vierasmoduulissa syntyy `WasmAccessDeniedException`-poikkeus, jonka viesti voi olla esimerkiksi `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Jos mitä tahansa sidontaa kutsutaan muussa kuin pääsäikeessä, se aiheuttaa `InvalidOperationException`-poikkeuksen.

### Säde- ja päällekkäisyystestien palauttamat objektit [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` ja muut kyselyt voivat palauttaa pelaajien, avatarien, muiden propien tai pelin omia törmäyttimiä. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` määrittää jokaisen skenessä olevan, tuhoamattoman objektin käyttöalueen. Käyttöalue on `Self` skriptin omalle sisällölle ja `ExternalContent` kaikelle muulle, myös tunnisteella `ABI_INTERNAL_OBJECT` merkityille objekteille. Siksi tällaisen törmäyttimen `transform`-, `gameObject`-, `parent`- tai `position`-ominaisuuden lukeminen läpäisee tarkistuksen pelin nykyisessä buildissa. Pelin luettelotyypissä on myös arvo `GameInternal`, jota peli ei anna millekään objektille.

Kutsu aiheuttaa poikkeuksen, jos kahvan käyttöalue on `None` (prefab-resurssi), objekti on tuhottu kahvan saamisen jälkeen (vanhentuneesta kahvasta seuraa `WasmInvalidHandleException`) tai kutsu kohdistuu kirjoitusmetodiin, joka vaatii käyttöalueen `Self`. Tarkista käyttöalue kutsulla `WasmUtils.GetScopeContext(obj)`, ennen kuin etenet osumakohteen objektihierarkiassa. Tarkistus on kevyt tapa varautua kaikkiin kolmeen tilanteeseen. Sen käyttö kuvataan [propien skriptausoppaassa](../prop-scripting.md#raycasting-from-a-prop).

## Suojaukset [#guards]

Osassa sidonnoista Unity-kutsu kulkee suojaluokan kautta. Nämä luokat ovat `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` ja `WasmScripting.WasmInputGate`, joista on vastaavat kopiot CCK:n omassa `WasmScripting`-nimiavaruudessa (Assembly-CSharp.dll).

| Suojaluokka | Rajoitukset |
| --- | --- |
| `WasmTextureGuards` | Tekstuurikonstruktorit ja `RenderTexture.GetTemporary` hylkäävät tekstuurit, joiden jokin ulottuvuus ylittää 16384 tai koko ylittää 1 GiB. Alustamattoman tekstuurin luominen (`createUninitialized: true`) aiheuttaa poikkeuksen. Skriptin vapauttamatta jättämät tilapäiset tekstuurit vapautetaan, kun maailma puretaan muistista. |
| `WasmShaderGuards` | `Shader.SetGlobal*` hyväksyy vain `Shader.PropertyToID`-metodilta saadun tunnisteen nimelle, joka alkaa merkkijonolla `_CCK`, `_AudioTexture` tai `_Udon`. Asetetut globaalit arvot nollataan, kun maailma puretaan muistista. |
| `WasmGlobalStateGuards` | Painovoiman voimakkuuden on oltava äärellinen ja enintään 1000. Varjoetäisyys rajataan välille 0..10000 ja varjokaskadien jakokohdat välille 0..1. Taso- ja alueindeksien on oltava välillä 0..31. Skriptien lisäämät NavMesh-tiedot, linkit ja agenttiasetukset kirjataan talteen. `RemoveSettings` poistaa vain tämän maailman luomia asetuksia. |
| `WasmEngineGuards` | Kun `Light.cullingMask` kirjoitetaan, tasot 13, 14 ja 15 poistetaan (maski `57344`). `AudioClip.Create` vaatii vähintään yhden ja enintään kahdeksan kanavaa sekä näytteenottotaajuudeksi vähintään 1 000 ja enintään 192 000 Hz. Näytteitä saa olla yhteensä enintään 48 000 000. `AudioSource.PlayClipAtPoint` ja `GameObject.AddComponent<AudioSource>` ohjaavat äänen maailman äänimikseriryhmään. `Destroy` poistaa objektin myös sisällön siivousluettelosta. |
| `WasmInputGate` | `Input`-luku palauttaa `0`, `false` tai tyhjän merkkijonon, kun CVR estää syötteen esimerkiksi kohdistuksen ollessa valikossa. |

Kun maailma puretaan muistista, `WasmGlobalStateGuards.RestoreAll` palauttaa globaalin tilan. Metodi palauttaa aikakertoimen (`Time.timeScale = 1`), painovoiman (`(0, -9.81, 0)`), kaikki 2D-tasojen törmäysmaskit, varjoetäisyyden ja varjokaskadit. Samalla se hoitaa taulukossa kuvatut varjostimiin, tekstuureihin ja NavMeshiin liittyvät toimet.

## Yhteensopivuustuonnit [#compatibility-imports]

CCK:n WASM-moduuli on generoitu Unity 2022:n pohjalta, mutta peli käyttää Unity 6:ta, jossa useiden jäsenten nimi tai allekirjoitus on muuttunut. Sekä `RegisterBindings.RegisterWorld` että `RegisterBindings.RegisterProp` kutsuvat viimeiseksi metodia `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register`. Rekisteröinti sallii aiempien sidontojen korvaamisen, ja kumpaankin linkittäjään lisätään samat 134 funktiota. Sidontaluokka on vain pelissä, ja sen rekisteröivät sekä public-scripting- että public-nightly-haaran buildit.

Useimmat näistä funktioista vastaavat tuonteihin, joita yksikään Unity 6:n sidontaluokka ei määrittele, ja välittävät kutsun uudelleennimetylle jäsenelle.

| Nimi CCK-moduulissa | Pelissä käytettävä jäsen |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (myös tyypeissä `Rigidbody2D`, `AreaEffector2D` ja `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (konstruktorit ja kaikki ominaisuudet) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (vain luku) | `Physics2D.bounceThreshold` |

Muut funktiot kutsuvat samannimistä jäsentä. Näitä ovat `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` ja `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` ja `GetPhysicsShapePointCount`, `Physics.BakeMesh` sekä tyyppien `Physics` ja `Physics2D` ominaisuuden `autoSyncTransforms` lukumetodit. Mukana ovat myös tyypin `Physics2D` törmäystestit `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` ja `LinecastNonAlloc`, neljä `RaycastNonAlloc`- ja kaksi `GetRayIntersectionNonAlloc`-ylikuormitusta, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` ja `valid` sekä tyyppien `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` ja `TMP_CharacterInfo` jäsenet. Yhteensopivuustuonteihin kuuluu lisäksi muutama ylikuormitus (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, kahdeksan argumentin `Texture2D`-konstruktori ja `BaseMeshEffect.ModifyMesh(Mesh)`). Metodit `TMP_TextInfo.Clear` ja `ClearLineInfo` on sidottu, mutta ne vain tarkistavat käyttöoikeuden tyhjentämättä mitään.

Yhdeksän funktiota korvaa generoidun sidonnan, koska moduuli kutsuu niitä eri allekirjoituksella. Näitä ovat `NavMeshLink.costModifier` (moduulissa kokonaisluku, Unity 6:ssa liukuluku), tyypin `CommandBuffer` metodien `EnableKeyword`, `DisableKeyword` ja `SetKeyword` ylikuormitukset, jotka ottavat `GlobalKeyword`-tyyppisen argumentin, sekä tyypin `GlobalKeyword` konstruktori ja jäsenet `Create`, `name` ja `ToString`. Moduulissa `GlobalKeyword` esitetään kahvana, ja yhteensopivuusversiot hyväksyvät sen kahvana.

Kaikki yhteensopivuusfunktiot käyttävät omistajamaskia `Any` ja tavallisia käyttöaluemaskeja. Useimmat lukumetodit hyväksyvät kohteen käyttöalueella `Self` tai `ExternalContent`, kun taas kirjoitusmetodit ja muut tilaa muuttavat metodit vaativat käyttöalueen `Self`. Käyttöalueen `Self` vaativat myös lukukutsu `Object.GetInstanceID`, tyypin `TMP_Asset` ominaisuuksien `hashCode`, `instanceID` ja `materialHashCode` lukumetodit sekä `TMP_FontAsset.version` ja `TMP_SpriteAsset.version`. Siksi `GetInstanceID` aiheuttaa poikkeuksen, jos kutsu kohdistuu toisen pelaajan tai toisen propin objektiin. Avatarissa kaikki yhteensopivuuskutsut aiheuttavat poikkeuksen muiden käyttöoikeudet tarkistavien kutsujen tavoin.

## Aiheesta lisää [#related]

Kaikki sidotut tyypit ja vain maailmoille varattujen tyyppien merkinnät löytyvät sivulta [Rajapinnan sidonnat](bindings-surface.mdx). Sidontaa vaille jääneet tyypit ja jäsenet on koottu sivulle [Puuttuvat rajapinnat](not-exposed.md). Käyttöalueen ja omistajuuden säännöt kuvataan sivulla [Käyttöoikeudet](../permissions.md) ja `CVR`-tuontimoduuli sivulla [CVR:n isäntäfunktiot](cvr-bindings.md).
