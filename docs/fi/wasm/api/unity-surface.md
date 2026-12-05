---
title: UnityEngine-rajapinta
description: Miten peli luo ja nimeää Unityn ja TMPro:n sidonnat, mitkä ovat vain maailman skriptien käytössä ja miten tarkistukset rajoittavat niitä.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Kun skriptisi käyttää Unityn tyyppiä, kutsu kulkee generoidun sidontaluokan kautta. Kullakin sidotulla tyypillä on yksi `<Type>Links`-luokka, jonka metodit `BindWorld` ja `BindProp` rekisteröivät sidonnat eri linkittäjiin. Maailman skriptit saavat käyttöönsä noin 6 970 Unity-funktiota ja avatarien ja esineiden skriptit noin 6 640. Vain maailman skriptit voivat luoda objekteja, muuttaa globaalia tilaa, käyttää GPU-laskentaa ja renderöidä suoraan. Jokaiselle kutsulle tehdään käyttöaluetarkistus. Riskialttiimmat kutsut kulkevat myös suojaluokkien kautta, jotka rajaavat tai hylkäävät arvoja.

[Rajapinnan sidonnat](bindings-surface.mdx) sisältää luettelon kaikista sidotuista tyypeistä. Tällä sivulla kerrotaan, miten sidonnat toimivat.

## Sidontaluokkien sijainti

| Sijainti | Nimiavaruus (kaikki DLL:ssä `Assembly-CSharp.dll`) | Sisältö |
| --- | --- | --- |
| CCK ja peli | `WasmScripting.Bindings.<Namespace>` (esimerkiksi `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Yksi generoitu sidontaluokka tyyppiä kohti |
| CCK ja peli | `WasmScripting.Bindings.Manual` | Käsin kirjoitetut `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK ja peli | `WasmScripting` | Suojaluokat |
| Vain pelin public-nightly-haara | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022:n yhteensopivuustuonnit, joita public-scripting-koontiversio ei rekisteröi |

`WasmScripting.Bindings.RegisterBindings` kutsuu jokaista sidontaluokkaa. Luokan alussa on merkintä automaattisesta generoinnista. CCK käyttää omaa kopiotaan skriptien ajamiseen editorin testitilassa. Pelin kopio ajetaan peliasiakkaassa.

## Tuontimoduulit ja nimet

Unity-sidonnat määritellään WASM-tuontimoduuleissa, jotka on nimetty .NET-nimiavaruuden mukaan.

| Tuontimoduuli | Funktioita maailman linkittäjässä |
| --- | --- |
| `UnityEngine` | Noin 5 110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Luvut kattavat pelin koontiversioon generoidut funktiot. Käsin kirjoitetut sidontaluokat lisäävät muutaman funktion, kuten `Debug_fn_Log_1` ja `Object_fn_Instantiate_1`.

Funktioiden nimet noudattavat muotoa `<Type>_<kind>_<Member>_<overload>`.

| Laji | Esimerkki | Merkitys |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Ominaisuuden lukumetodi |
| `set` | `Transform_set_position_1` | Ominaisuuden kirjoitusmetodi |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metodi, jonka lopussa oleva numero erottaa ylikuormitukset toisistaan |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktori |

Sisäkkäisten tyyppien kohdalla tyyppiosassa käytetään alaviivaa (`ParticleSystem_MainModule_get_duration_1`). Sinun ei tarvitse kirjoittaa näitä nimiä itse, sillä CCK:n lataama vieraan ajoympäristö (moduuli 0.0.86) tarjoaa niiden ympärille tavallisen Unity-rajapinnan.

## Kaksi linkittäjää

`BindingManager` luo linkittäjät kerran istuntoa kohti.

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

`BindProp` kutsuu vain `RegisterBindings.RegisterProp`-metodia ja yhteisiä käsin kirjoitettuja sidontaluokkia. Maailman sisältö linkitetään `WasmManager.WorldLinker`-linkittäjällä ja avatarit ja esineet `WasmManager.PropLinker`-linkittäjällä (`WasmScriptingBridge`). Avatarin skriptillä on käytössään samat sidonnat kuin esineen skriptillä.

Puuttuva funktio ei estä lataamista. Ennen instansointia `WasmVM` korvaa jokaisen tuonnin, jolle ei löydy sidontaa, nollatuloksen palauttavalla tyngällä. Jos esineen skripti kutsuu vain maailmoille tarkoitettua funktiota, se saa tulokseksi `0`, `false`, nollilla täytetyn tietuerakenteen tai tyhjän merkkijonon ilman poikkeusta. Jos paluuarvon pitäisi olla objekti, moduuli saa kahvan `0` ja käärii sen joksikin muuksi objektiksi kuin pyytämäksesi. Vain `-1` tarkoittaa null-arvoa. Jos jaettua koodia saatetaan ajaa esineessä, tarkista sisältötyyppi ennen kuin käytät vain maailmoille tarkoitettua kutsua.

## Vain maailmoissa käytettävät tyypit

Seitsemässä sidontaluokassa `BindProp` on tyhjä. Nämä ovat `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` ja `AvatarBuilder`. Myös käsin kirjoitetut `GraphicsBuffer.SetData` ja `GetData` ovat vain maailmojen käytössä. Vanhemmissa koontiversioissa Unity 2022:n yhteensopivuussidontaluokka toi esineiden käyttöön kaksi jäsentä. Ne olivat 12 argumentin `Graphics.DrawMeshInstanced`-ylikuormitus (jonka viimeiset argumentit ovat `Camera`, `LightProbeUsage` ja `LightProbeProxyVolume`) sekä `RenderParams.lightProbeProxyVolume`. Nykyinen pelin koontiversio ei rekisteröi yhteensopivuussidontaluokkaa, joten kummallakaan ei enää ole sidontaa ja kaikki esineistä tehdyt `Graphics`-kutsut osuvat tynkiin.

## Vain maailmoissa käytettävät jäsenet

Yhteisissäkin sidontaluokissa on jäseniä, joita esineiden linkittäjä ei tarjoa. Ne liittyvät objektien luomiseen, globaaliin tilaan ja suoraan renderöintiin.

| Ryhmä | Jäsenet |
| --- | --- |
| Objektien luominen | `Object.Instantiate` (kaikki neljä ylikuormitusta) ja `GameObject.AddComponent` (käsin kirjoitettu, `BindWorldOnly`) |
| Objektien luominen | Konstruktorit `GameObject`, `Material`, `Mesh`, `Texture2D` (kaikki ylikuormitukset), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` ja `RenderParams`. Aiemmin `new PhysicMaterial(...)` oli esineiden käytössä yhteensopivuussidontaluokan kautta. Pelin nykyinen koontiversio ei sido sitä kumpaankaan linkittäjään. |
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

Voit lukea näitä ominaisuuksia kaikista sisältötyypeistä (esimerkiksi `RenderSettings.fogColor` tai `Time.timeScale`). Vain kirjoittaminen on rajattu maailman skripteihin.

## Käyttöoikeustarkistukset

Jokainen generoitu funktio selvittää, mihin sen kahvat viittaavat, ja kutsuu `CheckAccess`-metodia ennen Unityn käyttämistä.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Tarkistus ei enää ota sisältötyyppiä argumenttina, sillä linkittäjä on jo rajannut skriptin käytettävissä olevat kutsut. Tarkistuksessa huomioidaan kaksi asiaa.

| Tarkistettava tieto | Arvot |
| --- | --- |
| Jokaisen kutsussa käytetyn kahvan käyttöalue | `Self` (omassa sisällössä), `ExternalContent` (kaikki muu skenessä, myös CVR:n objektit) tai `None` (prefab-resurssit, joihin ei ole pääsyä) |
| Ajossa olevan skriptin omistaja | Esineille `Self` tai `Other`, maailmoille `Any` |

Generoidut sidontaluokat käyttävät seuraavia maskeja.

| Jäsenen laji | Käyttöaluemaski | Vaikutus |
| --- | --- | --- |
| Lukumetodit ja muut vain tietoa lukevat metodit | `Self` tai `ExternalContent` | Voit lukea skenestä kaikkea muuta paitsi prefab-resursseja, myös pelaajia ja pelin omia objekteja. |
| Kirjoitusmetodit ja muut tilaa muuttavat metodit | `Self` | Voit muuttaa vain oman sisältösi objekteja. Myös argumentteina annetut objektit tarkistetaan. |
| Staattiset jäsenet | `Self` tai `Self` / `ExternalContent` | Kohteen käyttöalueeksi annetaan `Any`, joten käyttöaluetarkistus menee aina läpi ja vain omistajuustarkistus vaikuttaa. |

Jokainen generoitu sidontaluokka antaa omistajaksi `Any`. Tässä pelin koontiversiossa `CVRScriptContext` tunnistaa vain `CVRSpawnable`-esineet ja `CVRWorld`-maailmat. Avatarin juuriobjekti saa siksi omistajaksi `None`, joka ei läpäise edes `Any`-omistajamaskin tarkistusta. Avatarin skriptiltä evätään siis jokainen Unity-kutsu, jossa ajetaan `CheckAccess`. Katso [Käyttöoikeudet](../permissions.md).

Epäonnistunut tarkistus aiheuttaa vierasmoduulissa `WasmAccessDeniedException`-poikkeuksen, jonka viesti voi olla esimerkiksi `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Kaikki sidonnat aiheuttavat myös `InvalidOperationException`-poikkeuksen, jos niitä kutsutaan pääsäikeen ulkopuolelta.

### Säde- ja päällekkäisyystestien palauttamat objektit

`Physics.Raycast`, `OverlapSphere` ja muut kyselyt voivat palauttaa törmäyttimiä, jotka kuuluvat pelaajille, avatareille, muille esineille tai pelille itselleen. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` antaa jokaiselle skenessä olevalle tuhoamattomalle objektille käyttöalueen `Self` (omassa sisällössä) tai `ExternalContent` (kaikki muu, myös objektit, joilla on tunniste `ABI_INTERNAL_OBJECT`). Pelin nykyisessä koontiversiossa tällaisen törmäyttimen `transform`-, `gameObject`-, `parent`- tai `position`-ominaisuuden lukeminen läpäisee siis tarkistuksen. Pelin luettelotyyppi määrittelee myös arvon `GameInternal`, mutta sitä ei anneta millekään objektille.

Kutsu aiheuttaa poikkeuksen kolmessa tapauksessa. Näin käy, jos kahvan käyttöalue on `None` (prefab-resurssi), objekti on tuhottu kahvan saamisen jälkeen (`WasmInvalidHandleException`, vanhentunut kahva) tai kutsut sen kirjoitusmetodia (vaatii käyttöalueen `Self`). Tarkista `WasmUtils.GetScopeContext(obj)` ennen osuman hierarkiassa kulkemista. Se on kevyt tapa välttää nämä kolme tilannetta. Katso [Esineiden skriptausopas](../prop-scripting.md#raycasting-from-a-prop).

## Suojaukset

Osa sidonnoista kulkee suojaluokkien kautta ennen Unity-kutsua. Suojaluokat ovat `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` ja `WasmScripting.WasmInputGate`. CCK:ssa on vastaavat luokat sen omassa `WasmScripting`-nimiavaruudessa (Assembly-CSharp.dll).

| Suojaluokka | Rajoitukset |
| --- | --- |
| `WasmTextureGuards` | Tekstuurikonstruktorit ja `RenderTexture.GetTemporary` hylkäävät tekstuurit, joiden jokin ulottuvuus ylittää 16384 tai koko ylittää 1 GiB. Alustamattoman tekstuurin luominen (`createUninitialized: true`) aiheuttaa poikkeuksen. Skriptin vapauttamatta jättämät tilapäiset tekstuurit vapautetaan, kun maailma puretaan muistista. |
| `WasmShaderGuards` | `Shader.SetGlobal*` hyväksyy vain `Shader.PropertyToID`-metodilta saadun tunnisteen nimelle, joka alkaa merkkijonolla `_CCK`, `_AudioTexture` tai `_Udon`. Asetetut globaalit arvot nollataan, kun maailma puretaan muistista. |
| `WasmGlobalStateGuards` | Painovoiman voimakkuuden on oltava äärellinen ja enintään 1000. Varjoetäisyys rajataan välille 0..10000 ja varjokaskadien jakokohdat välille 0..1. Taso- ja alueindeksien on oltava välillä 0..31. Skriptien lisäämät NavMesh-tiedot, linkit ja agenttiasetukset kirjataan talteen. `RemoveSettings` poistaa vain tämän maailman luomia asetuksia. |
| `WasmEngineGuards` | Kun `Light.cullingMask` kirjoitetaan, tasot 13, 14 ja 15 poistetaan (maski `57344`). `AudioClip.Create` vaatii vähintään yhden ja enintään kahdeksan kanavaa sekä näytteenottotaajuudeksi vähintään 1 000 ja enintään 192 000 Hz. Näytteitä saa olla yhteensä enintään 48 000 000. `AudioSource.PlayClipAtPoint` ja `GameObject.AddComponent<AudioSource>` ohjaavat äänen maailman äänimikseriryhmään. `Destroy` poistaa objektin myös sisällön siivousluettelosta. |
| `WasmInputGate` | `Input`-luku palauttaa `0`, `false` tai tyhjän merkkijonon, kun CVR estää syötteen esimerkiksi kohdistuksen ollessa valikossa. |

Kun maailma puretaan muistista, `WasmGlobalStateGuards.RestoreAll` palauttaa globaalin tilan. Se asettaa `Time.timeScale = 1` ja palauttaa painovoimaksi `(0, -9.81, 0)`. Se palauttaa myös kaikki 2D-tasojen törmäysmaskit, varjoetäisyyden ja varjokaskadit sekä siivoaa varjostimet, tekstuurit ja NavMeshin yllä kuvatulla tavalla.

## Yhteensopivuustuonnit

Pelin aiemmat koontiversiot rekisteröivät `Legacy2022Links.Register`-metodin sekä `RegisterWorld`- että `RegisterProp`-metodin lopussa ja sallivat aiempien sidontojen korvaamisen linkittäjässä. Metodi määritteli noin 130 vanhan Unity 2022 -sidontaluokan tuontinimeä, jotta aiempia sidontoja vasten kootut moduulit linkittyivät edelleen. Mukana olivat `PhysicMaterial_*`-nimet (Unity 6:ssa tyypin nimi on `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, vanhemmat `Physics2D`- ja `Rigidbody2D`-jäsenet sekä useat `TMP_Text`-jäsenet. Sidontaluokka oli mukana vain pelissä.

Tällä sivustolla seurattu public-scripting-koontiversio ei enää rekisteröi sidontaluokkaa, mutta public-nightly rekisteröi sen edelleen. CCK:n WASM-moduuli tuo edelleen nämä nimet, joten peli korvaa ne tyhjillä tyngillä. Niitä käyttävä skripti kääntyy ja latautuu. Kutsulla ei ole vaikutusta, ja se palauttaa oletusarvon. [Puuttuvat rajapinnat](not-exposed.md#unity-2022-names-the-game-no-longer-binds) luettelee nimet ja niitä korvaavat jäsenet.

## Aiheeseen liittyvää

[Rajapinnan sidonnat](bindings-surface.mdx) luettelee kaikki sidotut tyypit ja merkitsee vain maailmoissa käytettävät tyypit. [Puuttuvat rajapinnat](not-exposed.md) kertoo, mille tyypeille ja jäsenille ei ole sidontaa. [Käyttöoikeudet](../permissions.md) käsittelee käyttöalueen ja omistajuuden säännöt, ja [CVR:n isäntäfunktiot](cvr-bindings.md) dokumentoi `CVR`-tuontimoduulin.
