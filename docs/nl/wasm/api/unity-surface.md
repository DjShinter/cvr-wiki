---
title: Beschikbare UnityEngine-API
description: "Unity-API in ChilloutVR WASM-scripts: API-elementen alleen voor werelden, veiligheidslimieten voor texturen, shaders, fysica en audio, en Unity 2022-namen."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

WASM-scripts gebruiken de gebruikelijke Unity-API: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` en `UnityEngine.EventSystems`. Het grootste deel werkt zoals in Unity. Deze pagina beschrijft de verschillen: welke objecten een script mag wijzigen, welke mogelijkheden alleen wereldscripts hebben, welke limieten het spel aan bepaalde aanroepen stelt en welke oudere Unity-namen nodig zijn. [Beschikbare bindings](bindings-surface.mdx) bevat alle gebonden API-elementen. Elk type heeft een eigen pagina in het [typenoverzicht](/wasm/api/types/).

## Objecten uitlezen en wijzigen [#reading-and-changing-objects]

API-elementen die alleen gegevens uitlezen (getters en methoden die uitsluitend een waarde teruggeven) werken op eigen content en op andere content in de scène. API-elementen die iets wijzigen (setters en methoden zoals `SetActive`, `AddForce` of `Play`) werken alleen op eigen content. Objecten die als argument worden doorgegeven, ondergaan dezelfde controle. Bij `renderer.sharedMaterial = material` moeten dus zowel de renderer als het materiaal tot de eigen content behoren. Statische API-elementen zoals `Physics.Raycast`, `Time.time` of `Camera.main` hebben geen doelobject en werken in alle wereld- en propscripts. De [API-naslag](index.md#your-own-content) beschrijft wat als eigen content geldt.

Assets waarnaar de velden van het script verwijzen (materialen, meshes, texturen en audioclips) gelden als eigen content. Een asset die via een ander object wordt uitgelezen, valt in dezelfde categorie als dat object. Een materiaal van de renderer van een andere prop geldt bijvoorbeeld als andere content. Het script mag de eigenschappen ervan uitlezen, maar het materiaal niet wijzigen of aan eigen renderers toewijzen.

Een geweigerde aanroep leidt tot een uitzondering met een melding zoals `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` In de huidige spelbuild leiden in avatarscripts alle API-elementen met een toegangscontrole tot een uitzondering, ook bij het uitlezen. Alleen `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` en `Object.GetHashCode` werken daar.

### Objecten uit raycasts en overlapqueries [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` en de overige queries kunnen colliders van spelers, avatars, andere props en het spel zelf teruggeven. Het script kan van al deze colliders de `transform`, `gameObject`, `parent` of `position` uitlezen, ongeacht de eigenaar. Een aanroep leidt tot een uitzondering bij een poging om zo'n collider te wijzigen (als andere content) of als het object sinds de query is vernietigd. Controleer `WasmUtils.GetScopeContext(hit.collider)` voordat een geraakt object wordt gewijzigd. De [Handleiding voor propscripts](../prop-scripting.md) bevat een uitgewerkt raycastvoorbeeld.

## Typen voor wereldscripts [#world-only-types]

Alle API-elementen van deze typen werken uitsluitend in wereldscripts. In props en avatars compileren de aanroepen wel, maar hebben ze geen effect.

| Type | Functie |
| --- | --- |
| `Input` | Invoer van toetsenbord, muis en knoppen uitlezen (zie [Invoer](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU-buffers en het starten van compute-bewerkingen, inclusief `GraphicsBuffer.SetData` en `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` en `BuildGenericAvatar` |
| `Graphics` | Rechtstreeks tekenen en `Blit`. Eén overload is ook beschikbaar voor props: de variant van `DrawMeshInstanced` met twaalf argumenten die eindigt op `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. In props moeten de mesh, het materiaal, het property block, de camera en het probevolume tot de eigen content behoren of `null` zijn |
| `RenderParams` | Alle constructors en eigenschappen behalve `lightProbeProxyVolume`, dat ook in props werkt |

## API-elementen voor wereldscripts [#world-only-members]

De volgende API-elementen van gedeelde typen werken uitsluitend in wereldscripts. Daarmee worden objecten aangemaakt, instellingen voor de hele instantie gewijzigd of beelden rechtstreeks gerenderd. In props en avatars compileren de aanroepen wel, maar hebben ze geen effect.

| Groep | API-elementen |
| --- | --- |
| Objecten aanmaken | `Object.Instantiate` (alle overloads) en `GameObject.AddComponent` |
| Objecten aanmaken | Constructors van `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overloads behalve `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Objecten aanmaken | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` en `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Gedeelde toestand | Alle setters van `RenderSettings` (mist, omgevingslicht, skybox, zon, reflecties) |
| Gedeelde toestand | `Shader.SetGlobal*` |
| Gedeelde toestand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Gedeelde toestand | `Time.timeScale`, `Random.InitState` |
| Gedeelde toestand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Gedeelde toestand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` en de setter van `avoidancePredictionTime` |
| Gedeelde toestand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Gedeelde toestand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Rechtstreeks renderen | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, en `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Rechtstreeks renderen | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Rechtstreeks renderen | `Texture2D.ReadPixels` |
| Audio-instellingen | De setters van `AudioSource.priority` en `AudioSource.spatialize` |

Propscripts kunnen deze eigenschappen wel uitlezen, bijvoorbeeld `RenderSettings.fogColor`, `Time.timeScale` of `AudioSource.priority`. Alleen het instellen is voorbehouden aan wereldscripts. Met de oude Unity 2022-namen zijn twee API-elementen ook in props beschikbaar, hoewel hun groep alleen voor werelden geldt: `new PhysicMaterial(...)` en de constructor van `Texture2D` met acht argumenten. Constructors voor waarden, zoals `new MaterialPropertyBlock()`, `new Gradient()` of `new Keyframe(...)`, werken eveneens in props.

`AudioSource.SetSpatializerFloat` heeft in geen enkel contenttype effect en geeft `false` terug (zie [Niet beschikbaar](not-exposed.md#in-the-module-but-not-callable)).

## Limieten en veiligheidsregels [#limits-and-safety-rules]

Het spel controleert of begrenst de waarden bij sommige aanroepen. Waarden buiten het toegestane bereik leiden tot een uitzondering met de aangegeven melding (het spel registreert deze als een `InvalidOperationException`) of worden zonder melding begrensd.

| Onderdeel | Regel | Gevolg bij overschrijding |
| --- | --- | --- |
| Textuurgrootte | Breedte, hoogte en diepte van 1 tot 16384, maximaal 1 GiB per textuur of rendertextuur (inclusief mipketen) | Uitzondering met `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...`, of voor een rendertextuur `RenderTexture size is too large: ...` |
| Niet-geïnitialiseerde texturen | `createUninitialized: true` wordt geweigerd | Uitzondering met `Uninitialized texture creation is not allowed ...` |
| Globale shadereigenschappen | `Shader.SetGlobal*` accepteert alleen een ID uit `Shader.PropertyToID` voor een naam die begint met `_CCK`, `_AudioTexture` of `_Udon`. Alleen de overloads met een ID zijn beschikbaar | Uitzondering met `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Zwaartekracht | `Physics.gravity` en `Physics2D.gravity` moeten eindig zijn en een grootte van maximaal 1000 hebben | Uitzondering met `Physics.gravity magnitude is capped at 1000.` of `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` en `Physics2D.gravity must be a finite number.` voor `Physics2D.gravity`) |
| Schaduwen | `QualitySettings.shadowDistance` wordt begrensd op 0 tot 10000 en de cascadegrenzen op 0 tot 1 | Waarde wordt begrensd |
| Lagen en gebieden | Laagindices voor `Physics2D.SetLayerCollisionMask` en gebiedsindices voor `NavMesh.SetAreaCost` van 0 tot 31 | Uitzondering met `Layer index must be 0..31.` of `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` wordt begrensd op 0 tot 60. `NavMesh.RemoveSettings` verwijdert alleen agentinstellingen die de eigen wereld heeft aangemaakt | Waarde wordt begrensd of een uitzondering met `Only agent settings created by this world's scripts can be removed.` |
| Lichtbronnen | `Light.cullingMask` laat de lagen 13, 14 en 15 weg, omdat het spel die reserveert | De bijbehorende bits worden gewist |
| Audioclips | `AudioClip.Create` vereist 1 tot 8 kanalen, 1000 tot 192000 Hz en maximaal 48.000.000 samples voor alle kanalen samen | Uitzondering met `AudioClip.Create: invalid length/channels/frequency.` of `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` speelt de clip volledig in 3D af via de geluidsuitvoer voor wereldeffecten, met een volume begrensd op 0 tot 1. Het spel configureert de prioriteit en ruimtelijke weergave zoals bij eigen wereld- of propaudio, afhankelijk van het type script dat de clip afspeelt. Ook een `AudioSource` die een wereldscript toevoegt met `AddComponent` gebruikt de geluidsuitvoer voor wereldeffecten.

Dit wereldscript stelt een globale shadereigenschap in die elk materiaal in de wereld kan uitlezen als `_CCKPulse`:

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

## Herstel van instellingen bij het verlaten van de wereld [#what-resets-when-the-world-unloads]

Wanneer de speler de wereld verlaat, herstelt het spel de gedeelde toestand zodat wijzigingen niet doorwerken in de volgende wereld. `Time.timeScale` wordt weer 1, de zwaartekracht wordt `(0, -9.81, 0)` in 3D en 2D, alle 2D-laagbotsingsmaskers gelden weer voor alle lagen en de schaduwafstand wordt 50 met vier cascades en de standaardcascadegrenzen. Globale shadereigenschappen die scripts hebben ingesteld, worden gewist. Het spel geeft tijdelijke rendertexturen vrij die nog niet zijn vrijgegeven en verwijdert door scripts toegevoegde NavMesh-gegevens, links en agentinstellingen. Ook de bewegingsinstellingen van de lokale speler worden hersteld, zie [LocalPlayer.CharacterController](character-controller.md). Binnen de wereld gebeurt dit niet automatisch. Herstel daarom de instellingen zodra de door het script bestuurde scène is afgelopen.

## Invoer [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` en de overige API-elementen) werkt alleen in wereldscripts. De huidige spelbuild onderdrukt deze invoer niet. Een toets die de speler tijdens menubediening indrukt, bereikt dus ook het script. Negeer zo nodig toetsaanslagen wanneer de eigen interface niet in gebruik is. `Input` biedt geen bruikbare informatie over VR-controllers en is helemaal niet beschikbaar in props en avatars. Daardoor is [CVR Input](cvr-input.md) meestal geschikter.

## Unity 2022-namen [#unity-2022-names]

De WASM-module van de CCK is gebaseerd op Unity 2022, terwijl het spel Unity 6 gebruikt, waarin verschillende API-elementen zijn hernoemd. Gebruik in het script de Unity 2022-namen. Het spel koppelt die aan de API-elementen van Unity 6. In werelden en props gelden de gebruikelijke regels voor eigen content. In avatars leiden ze net als alle API-elementen met een toegangscontrole tot een uitzondering.

| Naam in het script | Bijbehorend API-element in het spel |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag`, en hetzelfde voor `Rigidbody2D`, `AreaEffector2D` en `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, de bijbehorende constructors en alle eigenschappen | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (alleen-lezen) | `Physics2D.bounceThreshold` |

Ook de volgende API-elementen werken met hun Unity 2022-naam: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` en `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` en `GetPhysicsShapePointCount`, `Physics.BakeMesh`, de getters van `Physics` en `Physics2D` voor `autoSyncTransforms`, de casts van `Physics2D`: `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` en `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` en `valid`, `NavMeshLink.costModifier` (een `int` in het script), de constructor van `GlobalKeyword`, `Create`, `name` en `ToString` en de keywordmethoden van `CommandBuffer` die een dergelijke waarde accepteren, de API-elementen van `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` en `TMP_CharacterInfo` zoals `TMP_Text.enableWordWrapping` en `enableKerning`, en de overloads `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` en `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situatie | Gevolg |
| --- | --- |
| Het script gebruikt een Unity 6-naam zoals `linearVelocity`, `linearDamping`, `textWrappingMode` of `PhysicsMaterial` | De build mislukt omdat de module dat API-element niet kent |
| `Object.GetInstanceID`, bij `TMP_Asset` de getters `hashCode`, `instanceID` en `materialHashCode`, `TMP_FontAsset.version` of `TMP_SpriteAsset.version` op andere content | Uitzondering omdat deze leesacties eigen content vereisen. Vergelijk objecten met `==` of gebruik `GetHashCode()` |
| `TMP_TextInfo.Clear` of `ClearLineInfo` | De aanroepen worden uitgevoerd, maar wissen niets |

## Verwante onderwerpen [#related]

[Beschikbare bindings](bindings-surface.mdx) bevat alle gebonden typen en API-elementen, [Niet beschikbaar](not-exposed.md) beschrijft wat ontbreekt en [CVR-API](cvr-bindings.md) behandelt de ChilloutVR-typen.
