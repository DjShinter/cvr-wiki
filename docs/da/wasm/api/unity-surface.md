---
title: UnityEngine-grænsefladen
description: Unity-API'ets adfærd i WASM-scripts i ChilloutVR, typer og medlemmer forbeholdt verdensscripts, sikkerhedsgrænser for teksturer, shadere, fysik og lyd, nulstilling ved verdensskift og navnene fra Unity 2022, der skal bruges i koden.
tags: [wasm, api, unity]
sourceHash: "11708eeb6cd0"
---

Scriptet bruger Unitys almindelige API, herunder `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` og `UnityEngine.EventSystems`. Det meste fungerer som i Unity. Denne side gennemgår forskellene, herunder hvilke objekter scriptet må ændre, hvilke medlemmer der er forbeholdt verdensscripts, hvilke grænser spillet sætter for visse kald, og hvilke ældre Unity-navne du skal bruge i koden. [Bindingskataloget](bindings-surface.mdx) viser alle medlemmer med bindinger, og hver type har sin egen side i [typereferencen](/wasm/api/types/).

## Læsning og ændring af objekter [#reading-and-changing-objects]

Medlemmer, der læser (læsemetoder og metoder, der kun returnerer en værdi), accepterer både scriptets eget og andres indhold i scenen. Medlemmer, der ændrer noget (skrivemetoder og metoder som `SetActive`, `AddForce` eller `Play`), kræver, at objektet tilhører scriptets eget indhold. Spillet kontrollerer også objekter, der bruges som argumenter, så `renderer.sharedMaterial = material` kræver, at både rendereren og materialet tilhører scriptets eget indhold. Statiske medlemmer som `Physics.Raycast`, `Time.time` og `Camera.main` har intet målobjekt og virker i alle verdensscripts og propscripts. [API-referencen](index.md#your-own-content) beskriver, hvad der regnes som eget indhold.

Assets, som scriptet refererer til fra sine felter (materialer, mesh, teksturer og lydklip), regnes som eget indhold. Et asset, der læses fra et andet objekt, har samme tilhørsforhold som det pågældende objekt. Et materiale, som scriptet læser fra en anden props renderer, er eksempelvis andet indhold. Scriptet kan derfor læse materialets egenskaber, men hverken ændre dem eller tildele materialet til sine egne renderere.

Et afvist kald kaster en undtagelse med en meddelelse som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` I avatarscripts kaster alle medlemmer med adgangskontrol en undtagelse i det aktuelle spilbuild, også ved læsning. Kun `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` og `Object.GetHashCode` virker der.

### Objekter fra raycasts og overlaptest [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` og de øvrige fysikforespørgsler kan returnere collidere, der tilhører spillere, avatarer, andre props eller selve spillet. Scriptet kan læse en sådan colliders `transform`, `gameObject`, `parent` eller `position`, uanset hvem den tilhører. Et kald kaster en undtagelse, hvis scriptet forsøger at ændre et objekt i andet indhold, eller hvis objektet er destrueret siden forespørgslen. Kontrollér `WasmUtils.GetScopeContext(hit.collider)`, inden scriptet ændrer det ramte objekt. [Vejledningen til udvikling af propscripts](../prop-scripting.md) indeholder et udførligt eksempel på et raycast.

## Typer forbeholdt verdener [#world-only-types]

Alle medlemmer af disse typer virker kun i verdensscripts. I propscripts og avatarscripts kan de kompileres, men har ingen virkning.

| Type | Funktion |
| --- | --- |
| `Input` | Læsning af tastatur-, muse- og knapinput (se [Input](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU-buffere og afvikling af GPU-beregninger, inklusive `GraphicsBuffer.SetData` og `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` og `BuildGenericAvatar` |
| `Graphics` | Direkte rendering og `Blit`. Én overbelastning er fælles, nemlig `DrawMeshInstanced` med tolv argumenter, der ender med `Camera`, `LightProbeUsage` og `LightProbeProxyVolume`. I et propscript kræver den, at mesh, materiale, egenskabsblok, kamera og probevolumen tilhører scriptets eget indhold eller er `null` |
| `RenderParams` | Alle konstruktører og egenskaber undtagen `lightProbeProxyVolume`, som props også kan bruge |

## Medlemmer forbeholdt verdener [#world-only-members]

Disse medlemmer af fælles typer virker kun i verdensscripts. De opretter objekter, ændrer tilstand, der er fælles for hele instansen, eller udfører rendering direkte. I propscripts og avatarscripts kan de kompileres, men har ingen virkning.

| Gruppe | Medlemmer |
| --- | --- |
| Oprettelse af objekter | `Object.Instantiate` (alle overbelastninger) og `GameObject.AddComponent` |
| Oprettelse af objekter | Konstruktører for `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overbelastninger undtagen `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Oprettelse af objekter | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` og `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Fælles tilstand | Alle skrivemetoder i `RenderSettings` (tåge, omgivelseslys, skybox, sol og refleksioner) |
| Fælles tilstand | `Shader.SetGlobal*` |
| Fælles tilstand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Fælles tilstand | `Time.timeScale`, `Random.InitState` |
| Fælles tilstand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Fælles tilstand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` og skrivemetoden for `avoidancePredictionTime` |
| Fælles tilstand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Fælles tilstand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkte rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` samt `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Direkte rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkte rendering | `Texture2D.ReadPixels` |
| Lydindstillinger | Skrivemetoderne for `AudioSource.priority` og `AudioSource.spatialize` |

Propscripts kan stadig læse disse egenskaber, f.eks. `RenderSettings.fogColor`, `Time.timeScale` eller `AudioSource.priority`. Kun skrivning er forbeholdt verdener. To medlemmer med de gamle Unity 2022-navne virker i propscripts, selv om deres gruppe er forbeholdt verdener: `new PhysicMaterial(...)` og konstruktøren for `Texture2D` med otte argumenter. Konstruktører for værdier som `new MaterialPropertyBlock()`, `new Gradient()` eller `new Keyframe(...)` virker også i propscripts.

`AudioSource.SetSpatializerFloat` har ingen virkning i nogen indholdstype og returnerer `false` (se [API'er uden bindinger](not-exposed.md#in-the-module-but-not-callable)).

## Grænser og sikkerhedsregler [#limits-and-safety-rules]

Spillet kontrollerer visse kald eller begrænser deres værdier til et bestemt interval. Værdier uden for grænserne får enten kaldet til at kaste en undtagelse med den viste meddelelse (spillet skriver den til loggen som en `InvalidOperationException`) eller bliver begrænset uden en fejlmeddelelse.

| Område | Regel | Ved overskridelse |
| --- | --- | --- |
| Teksturstørrelse | Bredde, højde og dybde fra 1 til 16.384, højst 1 GiB pr. tekstur eller rendertekstur (inklusive mipkæden) | Kaster en undtagelse med `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` eller, for en rendertekstur, `RenderTexture size is too large: ...` |
| Teksturer uden initialisering | `createUninitialized: true` afvises | Kaster en undtagelse med `Uninitialized texture creation is not allowed ...` |
| Globale shaderværdier | `Shader.SetGlobal*` accepterer kun et id fra `Shader.PropertyToID` for et navn, der begynder med `_CCK`, `_AudioTexture` eller `_Udon`. Kun overbelastninger med id findes | Kaster en undtagelse med `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Tyngdekraft | `Physics.gravity` og `Physics2D.gravity` skal være endelige med en størrelse på højst 1.000 | Kaster en undtagelse med `Physics.gravity magnitude is capped at 1000.` eller `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` og `Physics2D.gravity must be a finite number.` for `Physics2D.gravity`) |
| Skygger | `QualitySettings.shadowDistance` begrænses til intervallet fra 0 til 10.000 og kaskadegrænserne til intervallet fra 0 til 1 | Værdien begrænses |
| Lag og områder | Lag i `Physics2D.SetLayerCollisionMask` og områder i `NavMesh.SetAreaCost` fra 0 til 31 | Kaster en undtagelse med `Layer index must be 0..31.` eller `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` begrænses til intervallet fra 0 til 60. `NavMesh.RemoveSettings` fjerner kun agentindstillinger, som din verden har oprettet | Værdien begrænses, eller kaldet kaster en undtagelse med `Only agent settings created by this world's scripts can be removed.` |
| Lys | `Light.cullingMask` udelader lag 13, 14 og 15, som spillet reserverer | De pågældende bits nulstilles |
| Lydklip | `AudioClip.Create` kræver 1 til 8 kanaler, 1.000 til 192.000 Hz og højst 48.000.000 samples i alt på tværs af alle kanaler | Kaster en undtagelse med `AudioClip.Create: invalid length/channels/frequency.` eller `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` afspiller klippet som ren 3D-lyd via udgangen for verdenens lydeffekter, med lydstyrken begrænset til intervallet fra 0 til 1. Spillet konfigurerer afspilningen ligesom sine egne lyde fra verdener eller props (prioritet og rumlig lyd), alt efter hvilken type script der afspiller klippet. En `AudioSource`, som et verdensscript tilføjer med `AddComponent`, bruger også udgangen for verdenens lydeffekter.

Dette verdensscript styrer en global shaderværdi, som alle materialer i verdenen kan læse under navnet `_CCKPulse`.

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

## Nulstilling, når verdenen forlades [#what-resets-when-the-world-unloads]

Når spilleren forlader verdenen, gendanner spillet den fælles tilstand, så den ikke følger med til næste verden. `Time.timeScale` sættes tilbage til 1, tyngdekraften til `(0, -9.81, 0)` i 3D og 2D, alle 2D-kollisionsmasker til alle lag, og skyggeafstanden til 50 med fire kaskader og standardgrænserne. Globale shaderværdier, som dine scripts har skrevet, nulstilles. Midlertidige renderteksturer, der endnu ikke er frigivet, frigives, og NavMesh-data, forbindelser og agentindstillinger, som dine scripts har tilføjet, fjernes. Spillet nulstiller også den lokale spillers bevægelsesindstillinger, se [LocalPlayer.CharacterController](character-controller.md). I selve verdenen nulstilles intet automatisk, så gendan selv indstillingerne, når en scriptstyret sekvens slutter.

## Input [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` og de øvrige medlemmer) virker kun i verdensscripts. I det aktuelle spilbuild filtreres disse værdier ikke, så et tastetryk fra en spiller, der bruger en menu, når også scriptet. Hvis det har betydning, så ignorér selv tastetryk, når din egen brugerflade ikke er i brug. `Input` giver ingen brugbare oplysninger om VR-controllere og findes slet ikke i propscripts og avatarscripts, så [CVR-input](cvr-input.md) er som regel et bedre valg.

## Navne fra Unity 2022 [#unity-2022-names]

CCK's WASM-modul blev lavet ud fra Unity 2022, mens spillet kører Unity 6, hvor flere medlemmer har fået nye navne. Scriptet skal bruge navnene fra Unity 2022, som spillet videresender til de tilsvarende medlemmer i Unity 6. De virker i verdener og props efter de sædvanlige regler om eget indhold og kaster en undtagelse på avatarer ligesom alle andre medlemmer med adgangskontrol.

| Navn i koden | Medlem, som spillet bruger |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag`, og de tilsvarende på `Rigidbody2D`, `AreaEffector2D` og `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, dets konstruktører og alle egenskaber | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (kun læsning) | `Physics2D.bounceThreshold` |

Disse medlemmer virker også i deres form fra 2022: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` og `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` og `GetPhysicsShapePointCount`, `Physics.BakeMesh`, læsemetoderne i `Physics` og `Physics2D` for `autoSyncTransforms`, forespørgslerne i `Physics2D` med `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` og `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` og `valid`, `NavMeshLink.costModifier` (en `int` i scriptet), konstruktøren for `GlobalKeyword`, `Create`, `name` og `ToString` samt nøgleordsmetoderne i `CommandBuffer`, der tager en sådan værdi, medlemmerne i `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` og `TMP_CharacterInfo` som `TMP_Text.enableWordWrapping` og `enableKerning`, samt overbelastningerne `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` og `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situation | Virkning |
| --- | --- |
| Du bruger et Unity 6-navn som `linearVelocity`, `linearDamping`, `textWrappingMode` eller `PhysicsMaterial` | Buildet fejler, fordi modulet ikke har et sådant medlem |
| `Object.GetInstanceID`, læsemetoderne i `TMP_Asset` for `hashCode`, `instanceID` og `materialHashCode`, `TMP_FontAsset.version` eller `TMP_SpriteAsset.version` på andet indhold | Kaster en undtagelse, da disse læsemetoder kræver eget indhold. Sammenlign objekter med `==`, eller brug `GetHashCode()` i stedet |
| `TMP_TextInfo.Clear` eller `ClearLineInfo` | Kører, men rydder ingenting |

## Relaterede sider [#related]

[Bindingskataloget](bindings-surface.mdx) viser alle bundne typer og medlemmer, [API'er uden bindinger](not-exposed.md) beskriver, hvad der mangler, og [CVR-API'et](cvr-bindings.md) dokumenterer ChilloutVR-typerne.
