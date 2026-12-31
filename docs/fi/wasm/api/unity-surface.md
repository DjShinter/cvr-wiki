---
title: UnityEngine-rajapinta
description: "Unity-rajapinta ChilloutVR:n WASM-skripteissä: vain maailmojen jäsenet, tekstuurien, varjostimien, fysiikan ja äänen turvarajat sekä Unity 2022:n nimet."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

Skripti käyttää tavallisia Unityn rajapintoja: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` ja `UnityEngine.EventSystems`. Suurin osa niistä toimii kuten Unityssa. Sivulla kuvataan eroavaisuudet, kuten skriptin oikeus muuttaa eri objekteja, vain maailmaskripteille varatut toiminnot, pelin asettamat kutsukohtaiset rajoitukset ja käytettävät vanhemman Unity-version nimet. Sivulla [Rajapinnan sidonnat](bindings-surface.mdx) luetellaan kaikki sidotut jäsenet, ja kullekin tyypille on oma sivu [tyyppiviitteessä](/wasm/api/types/).

## Objektien lukeminen ja muuttaminen [#reading-and-changing-objects]

Tietoa lukevat jäsenet (lukumetodit ja vain tietoa palauttavat metodit) hyväksyvät kohteekseen sekä oman sisällön että skenen muun sisällön. Tilaa muuttavat jäsenet (kirjoitusmetodit ja esimerkiksi `SetActive`, `AddForce` ja `Play`) edellyttävät omaan sisältöön kuuluvaa kohdetta. Sama tarkistus tehdään myös argumentteina annettaville objekteille, joten esimerkiksi lauseessa `renderer.sharedMaterial = material` sekä renderöijän että materiaalin on kuuluttava omaan sisältöön. Staattisilla jäsenillä, kuten `Physics.Raycast`, `Time.time` ja `Camera.main`, ei ole kohdeobjektia, joten ne toimivat kaikissa maailman ja propin skripteissä. Sivulla [Rajapintaviite](index.md#your-own-content) määritellään, mikä kuuluu omaan sisältöön.

Resurssit, joihin skripti viittaa kentistään (materiaalit, meshit, tekstuurit ja äänileikkeet), lasketaan omaan sisältöön kuuluviksi. Toiselta objektilta luettu resurssi puolestaan kuuluu samaan sisältöön kuin kyseinen objekti. Esimerkiksi toisen propin renderöijältä luettu materiaali on muuta sisältöä, joten sen ominaisuuksia voi lukea, mutta niitä ei voi muuttaa eikä materiaalia voi asettaa omille renderöijille.

Hylätty kutsu aiheuttaa poikkeuksen, jonka viesti voi olla esimerkiksi `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Avatarin skripteissä jokainen käyttöoikeudet tarkistava jäsen aiheuttaa pelin nykyisessä buildissa poikkeuksen, myös pelkät lukukutsut. Vain `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` ja `Object.GetHashCode` toimivat.

### Säde- ja päällekkäisyystestien palauttamat objektit [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` ja muut kyselyt voivat palauttaa pelaajien, avatarien, muiden propien ja pelin omia törmäyttimiä. Tällaisen törmäyttimen ominaisuudet `transform`, `gameObject`, `parent` ja `position` ovat luettavissa riippumatta siitä, mihin sisältöön törmäytin kuuluu. Kutsu aiheuttaa poikkeuksen, jos skripti yrittää muuttaa törmäytintä sen kuuluessa muuhun sisältöön tai jos objekti on tuhottu kyselyn jälkeen. Tarkista `WasmUtils.GetScopeContext(hit.collider)` ennen muutoksia osumakohteeseen. Sivulla [Propien skriptausopas](../prop-scripting.md) on toimiva esimerkki sädetestistä.

## Vain maailmoissa käytettävät tyypit [#world-only-types]

Näiden tyyppien kaikki jäsenet toimivat vain maailmaskripteissä. Propeissa ja avatareissa kutsut kääntyvät, mutta niillä ei ole vaikutusta.

| Tyyppi | Toiminta |
| --- | --- |
| `Input` | Näppäimistön, hiiren ja painikkeiden syötteiden lukeminen (katso [Syötteet](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU-puskurit ja laskentatehtävien käynnistäminen, mukaan lukien `GraphicsBuffer.SetData` ja `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` ja `BuildGenericAvatar` |
| `Graphics` | Suora piirtäminen ja `Blit`. Yksi ylikuormitus on käytettävissä myös propeissa, 12 argumentin `DrawMeshInstanced`, jonka viimeiset argumentit ovat `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. Propissa meshin, materiaalin, ominaisuuslohkon, kameran ja valoluotaintilavuuden on kuuluttava omaan sisältöön tai oltava `null` |
| `RenderParams` | Kaikki konstruktorit ja ominaisuudet paitsi `lightProbeProxyVolume`, joka toimii myös propeissa |

## Vain maailmoissa käytettävät jäsenet [#world-only-members]

Seuraavat yhteisten tyyppien jäsenet toimivat vain maailmaskripteissä. Ne luovat objekteja, muuttavat koko instanssin jakamaa tilaa tai renderöivät suoraan. Propeissa ja avatareissa kutsut kääntyvät, mutta niillä ei ole vaikutusta.

| Ryhmä | Jäsenet |
| --- | --- |
| Objektien luominen | `Object.Instantiate` (kaikki ylikuormitukset) ja `GameObject.AddComponent` |
| Objektien luominen | Tyyppien `GameObject`, `Material`, `Mesh`, `Texture2D` (kaikki ylikuormitukset paitsi `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` konstruktorit |
| Objektien luominen | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` ja `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Jaettu tila | Kaikki tyypin `RenderSettings` kirjoitusmetodit (sumu, ympäristövalaistus, skybox, aurinko, heijastukset) |
| Jaettu tila | `Shader.SetGlobal*` |
| Jaettu tila | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Jaettu tila | `Time.timeScale`, `Random.InitState` |
| Jaettu tila | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Jaettu tila | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` ja ominaisuuden `avoidancePredictionTime` kirjoitusmetodi |
| Jaettu tila | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Jaettu tila | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Suora renderöinti | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` sekä `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Suora renderöinti | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Suora renderöinti | `Texture2D.ReadPixels` |
| Ääniasetukset | Ominaisuuksien `AudioSource.priority` ja `AudioSource.spatialize` kirjoitusmetodit |

Propeissa näitä ominaisuuksia, esimerkiksi `RenderSettings.fogColor`, `Time.timeScale` tai `AudioSource.priority`, voi edelleen lukea. Vain kirjoittaminen on varattu maailmoille. Unity 2022:n vanhoista nimistä kaksi jäsentä toimii propeissa, vaikka niiden ryhmä on varattu maailmoille: `new PhysicMaterial(...)` ja kahdeksan argumentin `Texture2D`-konstruktori. Myös arvokonstruktorit, kuten `new MaterialPropertyBlock()`, `new Gradient()` ja `new Keyframe(...)`, toimivat propeissa.

`AudioSource.SetSpatializerFloat` ei tee mitään missään sisältötyypissä ja palauttaa arvon `false` (katso [Puuttuvat rajapinnat](not-exposed.md#in-the-module-but-not-callable)).

## Rajoitukset ja turvasäännöt [#limits-and-safety-rules]

Peli tarkistaa tai rajaa joidenkin kutsujen argumentteja. Sallitun alueen ulkopuolella oleva arvo joko aiheuttaa kutsussa poikkeuksen taulukossa annetulla viestillä (peli kirjaa sen lokiin `InvalidOperationException`-poikkeuksena) tai rajataan sallitulle välille ilman ilmoitusta.

| Kohde | Sääntö | Rajojen ylityksen seuraus |
| --- | --- | --- |
| Tekstuurin koko | Leveys, korkeus ja syvyys välillä 1 ja 16 384, enintään 1 GiB tekstuuria tai renderöintitekstuuria kohden (mip-tasot mukaan luettuina) | Poikkeus `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` tai renderöintitekstuurille `RenderTexture size is too large: ...` |
| Alustamattomat tekstuurit | `createUninitialized: true` hylätään | Poikkeus `Uninitialized texture creation is not allowed ...` |
| Varjostimien globaalit ominaisuudet | `Shader.SetGlobal*` hyväksyy vain `Shader.PropertyToID`-metodin palauttaman tunnisteen nimelle, joka alkaa merkkijonolla `_CCK`, `_AudioTexture` tai `_Udon`. Käytössä ovat vain tunnisteen ottavat ylikuormitukset | Poikkeus `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Painovoima | Ominaisuuksien `Physics.gravity` ja `Physics2D.gravity` arvojen on oltava äärellisiä, ja vektorin pituus saa olla enintään 1000 | Poikkeus `Physics.gravity magnitude is capped at 1000.` tai `Physics.gravity must be a finite number.` (vastaavat viestit `Physics2D.gravity magnitude is capped at 1000.` ja `Physics2D.gravity must be a finite number.` ominaisuudelle `Physics2D.gravity`) |
| Varjot | `QualitySettings.shadowDistance` rajataan välille 0 ja 10 000, varjokaskadien jakokohdat välille 0 ja 1 | Arvo rajataan |
| Tasot ja alueet | Metodin `Physics2D.SetLayerCollisionMask` tasot ja metodin `NavMesh.SetAreaCost` alueet välillä 0 ja 31 | Poikkeus `Layer index must be 0..31.` tai `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` rajataan välille 0 ja 60. `NavMesh.RemoveSettings` poistaa vain oman maailman luomia agenttiasetuksia | Arvo rajataan tai syntyy poikkeus `Only agent settings created by this world's scripts can be removed.` |
| Valot | `Light.cullingMask` poistaa pelin varaamat tasot 13, 14 ja 15 | Kyseiset bitit nollataan |
| Äänileikkeet | `AudioClip.Create` edellyttää 1:stä 8:aan kanavaa, näytteenottotaajuutta välillä 1 000 ja 192 000 Hz ja enintään 48 000 000 näytettä kaikkien kanavien osalta yhteensä | Poikkeus `AudioClip.Create: invalid length/channels/frequency.` tai `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` toistaa äänileikkeen täysin kolmiulotteisena maailman äänitehostelähdön kautta, ja äänenvoimakkuus rajataan välille 0 ja 1. Peli asettaa äänen prioriteetin ja tilallistuksen oman maailma- tai prop-äänensä mukaisesti sen mukaan, kumpi skriptityyppi toisti äänen. Kun maailmaskripti lisää `AudioSource`-komponentin metodilla `AddComponent`, myös sen ääni ohjataan maailman äänitehostelähtöön.

Tämä maailmaskripti ohjaa varjostimen globaalia ominaisuutta, jonka mikä tahansa maailman materiaali voi lukea nimellä `_CCKPulse`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Maailmasta poistuttaessa palautuva tila [#what-resets-when-the-world-unloads]

Kun pelaaja poistuu maailmasta, peli palauttaa jaetun tilan, jottei se siirry seuraavaan maailmaan. `Time.timeScale` palautuu arvoon 1, painovoima arvoon `(0, -9.81, 0)` sekä 3D- että 2D-fysiikassa, kaikki 2D-tasojen törmäysmaskit kattamaan kaikki tasot ja varjoetäisyys arvoon 50 neljällä varjokaskadilla ja oletusjakokohdilla. Skriptien kirjoittamat varjostimien globaalit ominaisuudet nollataan, vapauttamatta jätetyt tilapäiset renderöintitekstuurit vapautetaan ja skriptien lisäämät NavMesh-tiedot, linkit ja agenttiasetukset poistetaan. Myös paikallisen pelaajan liikkumisasetukset palautetaan (katso [LocalPlayer.CharacterController](character-controller.md)). Maailman sisällä asetukset eivät palaudu itsestään, joten palauta arvot skriptistä, kun skriptattu kohtaus on ohi.

## Syötteet [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` ja muut) toimii vain maailmaskripteissä. Pelin nykyisessä buildissa mikään ei suodata näitä lukukutsuja, joten myös valikkoa käytettäessä painetut näppäimet välittyvät skriptille. Jos tällä on merkitystä, jätä näppäinpainallukset huomiotta, kun skriptin oma käyttöliittymä ei ole käytössä. `Input` ei tarjoa käyttökelpoista tietoa VR-ohjaimista eikä ole lainkaan käytettävissä propeissa tai avatareissa, joten [CVR:n syötteet](cvr-input.md) on yleensä parempi vaihtoehto.

## Unity 2022:n nimet [#unity-2022-names]

CCK:n WASM-moduuli on tehty Unity 2022:n pohjalta, mutta peli käyttää Unity 6:ta, jossa useita jäseniä on nimetty uudelleen. Käytä skriptissä Unity 2022:n nimiä, jotka peli ohjaa vastaaville Unity 6:n jäsenille. Ne toimivat maailmoissa ja propeissa tavallisten omaa sisältöä koskevien sääntöjen mukaan ja aiheuttavat avatareissa poikkeuksen muiden käyttöoikeudet tarkistavien jäsenten tavoin.

| Skriptissä käytettävä nimi | Vastaava jäsen pelissä |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` ja samat jäsenet tyypeillä `Rigidbody2D`, `AreaEffector2D` ja `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, sen konstruktorit ja kaikki ominaisuudet | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (vain luku) | `Physics2D.bounceThreshold` |

Myös seuraavat jäsenet toimivat Unity 2022:n mukaisessa muodossaan: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` ja `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` ja `GetPhysicsShapePointCount`, `Physics.BakeMesh`, tyyppien `Physics` ja `Physics2D` ominaisuuden `autoSyncTransforms` lukumetodit, tyypin `Physics2D` törmäystestit `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` ja `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` ja `valid`, `NavMeshLink.costModifier` (skriptissä tyyppiä `int`), tyypin `GlobalKeyword` konstruktori ja jäsenet `Create`, `name` ja `ToString` sekä tyypin `CommandBuffer` avainsanametodit, jotka ottavat tämän tyypin argumenttina. Lisäksi toimivat tyyppien `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` ja `TMP_CharacterInfo` jäsenet, kuten `TMP_Text.enableWordWrapping` ja `enableKerning`, sekä ylikuormitukset `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` ja `BaseMeshEffect.ModifyMesh(Mesh)`.

| Tilanne | Seuraus |
| --- | --- |
| Skriptissä käytetään Unity 6:n nimeä, kuten `linearVelocity`, `linearDamping`, `textWrappingMode` tai `PhysicsMaterial` | Koonti epäonnistuu, koska moduulissa ei ole kyseistä jäsentä |
| Muulle sisällölle kutsutaan metodia `Object.GetInstanceID` tai tyypin `TMP_Asset` ominaisuuksien `hashCode`, `instanceID` ja `materialHashCode` lukumetodeja tai luetaan ominaisuutta `TMP_FontAsset.version` tai `TMP_SpriteAsset.version` | Syntyy poikkeus, sillä nämä lukukutsut edellyttävät omaa sisältöä. Vertaa objekteja operaattorilla `==` tai käytä metodia `GetHashCode()` |
| `TMP_TextInfo.Clear` tai `ClearLineInfo` | Suoritetaan, mutta ei tyhjennä mitään |

## Aiheesta lisää [#related]

Sivulla [Rajapinnan sidonnat](bindings-surface.mdx) luetellaan kaikki sidotut tyypit ja jäsenet, sivulla [Puuttuvat rajapinnat](not-exposed.md) kuvataan puuttuvat toiminnot ja sivulla [CVR-rajapinta](cvr-bindings.md) ChilloutVR:n tyypit.
