---
title: Tilgjengelig UnityEngine-API
description: "Unity-API-et i WASM-skript i ChilloutVR: medlemmer bare for verdener, sikkerhetsgrenser for teksturer, shadere, fysikk og lyd, og navn i Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

Skriptet bruker det vanlige Unity-API-et, med `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` og `UnityEngine.EventSystems`. Det meste fungerer som i Unity. Denne siden forklarer forskjellene, hvilke objekter du kan endre, hva som bare fungerer i verdensskript, hvilke grenser spillet setter for enkelte kall, og hvilke eldre Unity-navn du må bruke. [Bindingsoversikten](bindings-surface.mdx) viser alle medlemmer med binding, og hver type har sin egen side i [Typereferansen](/wasm/api/types/).

## Lesing og endring av objekter [#reading-and-changing-objects]

Medlemmer som leser (lesemetoder og metoder som bare returnerer en verdi), fungerer på både ditt eget innhold og annet innhold i scenen. Medlemmer som endrer noe (settere og metoder som `SetActive`, `AddForce` eller `Play`), krever at objektet tilhører ditt eget innhold. Spillet sjekker også objekter som sendes inn som argumenter. For `renderer.sharedMaterial = material` må derfor både gjengivelseskomponenten og materialet tilhøre ditt eget innhold. Statiske medlemmer som `Physics.Raycast`, `Time.time` eller `Camera.main` har ikke noe målobjekt og fungerer i alle verdens- og propskript. [API-referansen](index.md#your-own-content) forklarer hva som regnes som eget innhold.

Ressurser som skriptet refererer til fra egne felt (materialer, mesher, teksturer og lydklipp), regnes som dine egne. En ressurs som leses fra et annet objekt, følger objektets eierskap. Et materiale du henter fra gjengivelseskomponenten til en annen prop, regnes som annet innhold. Du kan derfor lese egenskapene, men kan verken endre materialet eller tilordne det til dine egne gjengivelseskomponenter.

Et avvist kall kaster et unntak med en melding som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` I avatarskript kaster alle medlemmer som har tilgangskontroll, unntak i gjeldende spillbuild, også ved lesing. Bare `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` og `Object.GetHashCode` kjører der.

### Objekter fra raycasts og overlappsøk [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` og de øvrige fysikkspørringene kan returnere collidere som tilhører spillere, avatarer, andre propper og selve spillet. Du kan lese `transform`, `gameObject`, `parent` eller `position` på en slik collider uansett hvem den tilhører. Et kall på den kaster unntak hvis du prøver å endre den (den tilhører annet innhold), eller hvis objektet er ødelagt siden spørringen. Sjekk `WasmUtils.GetScopeContext(hit.collider)` før du endrer noe du treffer. [Veiledningen i propskripting](../prop-scripting.md) har et fullstendig eksempel med en raycast.

## Typer forbeholdt verdensskript [#world-only-types]

Alle medlemmene på disse typene fungerer bare i verdensskript. I propper og avatarer kompilerer de uten å ha noen virkning.

| Type | Funksjon |
| --- | --- |
| `Input` | Leser tastatur, mus og knapper (se [Inndata](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU-buffere og igangsetting av GPU-beregninger, inkludert `GraphicsBuffer.SetData` og `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` og `BuildGenericAvatar` |
| `Graphics` | Direkte tegning og `Blit`. Én overlastet variant er felles, nemlig `DrawMeshInstanced` med tolv argumenter, som slutter med `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. I en prop må meshen, materialet, egenskapsblokken, kameraet og probevolumet tilhøre ditt eget innhold eller være `null` |
| `RenderParams` | Alle konstruktører og egenskaper unntatt `lightProbeProxyVolume`, som propper kan bruke |

## Medlemmer forbeholdt verdensskript [#world-only-members]

Disse medlemmene på felles typer fungerer bare i verdensskript. De oppretter objekter, endrer tilstand som hele instansen deler, eller gjengir direkte. I propper og avatarer kompilerer de uten å ha noen virkning.

| Gruppe | Medlemmer |
| --- | --- |
| Objektoppretting | `Object.Instantiate` (alle overlastede varianter) og `GameObject.AddComponent` |
| Objektoppretting | Konstruktører for `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overlastede varianter unntatt `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Objektoppretting | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` og `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Delt tilstand | Alle settere på `RenderSettings` (tåke, omgivelseslys, skyboks, sol, refleksjoner) |
| Delt tilstand | `Shader.SetGlobal*` |
| Delt tilstand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Delt tilstand | `Time.timeScale`, `Random.InitState` |
| Delt tilstand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Delt tilstand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` og setteren for `avoidancePredictionTime` |
| Delt tilstand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Delt tilstand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkte gjengivelse | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, og `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Direkte gjengivelse | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkte gjengivelse | `Texture2D.ReadPixels` |
| Lydinnstillinger | Setterne for `AudioSource.priority` og `AudioSource.spatialize` |

Propskript kan fortsatt lese disse egenskapene, for eksempel `RenderSettings.fogColor`, `Time.timeScale` eller `AudioSource.priority`. Bare skriving er forbeholdt verdener. To medlemmer med eldre navn fra Unity 2022 fungerer i propper selv om gruppen er forbeholdt verdensskript, nemlig `new PhysicMaterial(...)` og konstruktøren for `Texture2D` med åtte argumenter. Konstruktører for verdier som `new MaterialPropertyBlock()`, `new Gradient()` eller `new Keyframe(...)` fungerer også i propper.

`AudioSource.SetSpatializerFloat` har ingen virkning i noen av innholdstypene og returnerer `false` (se [Utilgjengelige API-er](not-exposed.md#in-the-module-but-not-callable)).

## Grenser og sikkerhetsregler [#limits-and-safety-rules]

For enkelte kall sjekker spillet verdiene eller justerer dem til tillatt intervall. Verdier utenfor grensene fører enten til at kallet kaster et unntak med den oppgitte meldingen (spillet logger det som en `InvalidOperationException`), eller at verdiene justeres uten melding.

| Område | Regel | Ved overskridelse |
| --- | --- | --- |
| Teksturstørrelse | Bredde, høyde og dybde fra 1 til 16384, høyst 1 GiB per tekstur eller rendertekstur (mipkjeden medregnet) | Kaster unntak med `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` eller, for en rendertekstur, `RenderTexture size is too large: ...` |
| Uinitialiserte teksturer | `createUninitialized: true` avvises | Kaster unntak med `Uninitialized texture creation is not allowed ...` |
| Globale shaderegenskaper | `Shader.SetGlobal*` godtar bare en ID fra `Shader.PropertyToID` for et navn som begynner med `_CCK`, `_AudioTexture` eller `_Udon`. Bare de overlastede variantene med ID finnes | Kaster unntak med `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Tyngdekraft | `Physics.gravity` og `Physics2D.gravity` må være endelige og ha en størrelse på høyst 1000 | Kaster unntak med `Physics.gravity magnitude is capped at 1000.` eller `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` og `Physics2D.gravity must be a finite number.` for `Physics2D.gravity`) |
| Skygger | `QualitySettings.shadowDistance` begrenses til intervallet fra 0 til 10000, kaskadeinndelingen til intervallet fra 0 til 1 | Verdien justeres til tillatt intervall |
| Lag og områder | Lag i `Physics2D.SetLayerCollisionMask` og områder i `NavMesh.SetAreaCost` fra 0 til 31 | Kaster unntak med `Layer index must be 0..31.` eller `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` begrenses til intervallet fra 0 til 60. `NavMesh.RemoveSettings` fjerner bare agentinnstillinger som verdenen din har opprettet | Verdien justeres, eller kallet kaster unntak med `Only agent settings created by this world's scripts can be removed.` |
| Lys | `Light.cullingMask` utelater lag 13, 14 og 15, som spillet reserverer | De tilsvarende bitene nullstilles |
| Lydklipp | `AudioClip.Create` krever 1 til 8 kanaler, 1000 til 192000 Hz og høyst 48 000 000 lydprøver totalt for alle kanalene | Kaster unntak med `AudioClip.Create: invalid length/channels/frequency.` eller `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` spiller av klippet som ren 3D-lyd gjennom utgangen for lydeffekter i verdenen, med volumet begrenset til intervallet fra 0 til 1. Spillet konfigurerer prioritet og romlig lydbehandling på samme måte som spillet selv konfigurerer lyd fra verdener eller propper, avhengig av hvilken type skript som startet avspillingen. En `AudioSource` som et verdensskript legger til med `AddComponent`, bruker også utgangen for lydeffekter i verdenen.

Dette verdensskriptet styrer en global shaderegenskap som alle materialer i verdenen kan lese som `_CCKPulse`:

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

## Tilbakestilling ved utlasting av verdenen [#what-resets-when-the-world-unloads]

Når spilleren forlater verdenen, tilbakestiller spillet delt tilstand slik at den ikke påvirker neste verden. `Time.timeScale` settes tilbake til 1, tyngdekraften til `(0, -9.81, 0)` i 3D og 2D, alle kollisjonsmasker for 2D-lag til å omfatte alle lag, og skyggeavstanden til 50 med fire kaskader og standard kaskadeinndeling. Spillet nullstiller globale shaderegenskaper som skriptene har skrevet, frigjør midlertidige renderteksturer du ikke har frigjort, og fjerner NavMesh-data, -forbindelser og agentinnstillinger som skriptene har lagt til. Den lokale spillerens bevegelsesinnstillinger tilbakestilles også, se [LocalPlayer.CharacterController](character-controller.md). Mens verdenen er innlastet, tilbakestilles ingenting automatisk. Tilbakestill derfor innstillingene selv når den skriptstyrte sekvensen er over.

## Inndata [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` og de øvrige) fungerer bare i verdensskript. I gjeldende spillbuild filtrerer ingenting denne avlesningen, så en tast spilleren trykker på mens en meny er i bruk, registreres også av skriptet. Hvis dette er viktig for funksjonen, må du selv ignorere tastetrykk mens ditt eget brukergrensesnitt ikke er i bruk. `Input` gir ingen nyttig informasjon om VR-kontrollere, og propper og avatarer har ikke tilgang til den. [CVR Input](cvr-input.md) er derfor som regel et bedre valg.

## Navn fra Unity 2022 [#unity-2022-names]

CCKs WASM-modul ble laget med Unity 2022, mens spillet kjører Unity 6, der flere medlemmer har fått nye navn. Skriptet må bruke navnene fra Unity 2022, og spillet videresender kallene til medlemmene i Unity 6. De fungerer i verdener og propper etter de vanlige reglene for eget innhold, og kaster unntak i avatarer som alle andre medlemmer med tilgangskontroll.

| Navn i skriptet | Medlem som brukes i spillet |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` og de tilsvarende på `Rigidbody2D`, `AreaEffector2D` og `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, konstruktørene og alle egenskapene | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (skrivebeskyttet) | `Physics2D.bounceThreshold` |

Disse fungerer også med formen fra 2022: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` og `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` og `GetPhysicsShapePointCount`, `Physics.BakeMesh`, lesemetodene på `Physics` og `Physics2D` for `autoSyncTransforms`, fysikksøkene i `Physics2D` med `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` og `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` og `valid`, `NavMeshLink.costModifier` (en `int` i skriptet), konstruktøren for `GlobalKeyword`, `Create`, `name` og `ToString` og metodene for nøkkelord på `CommandBuffer` som tar denne typen som argument, medlemmene på `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` og `TMP_CharacterInfo`, som `TMP_Text.enableWordWrapping` og `enableKerning`, og de overlastede variantene `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` og `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situasjon | Hva som skjer |
| --- | --- |
| Du bruker et Unity 6-navn som `linearVelocity`, `linearDamping`, `textWrappingMode` eller `PhysicsMaterial` | Byggingen feiler fordi modulen ikke har et slikt medlem |
| `Object.GetInstanceID`, `TMP_Asset` med lesemetodene `hashCode`, `instanceID` og `materialHashCode`, `TMP_FontAsset.version` eller `TMP_SpriteAsset.version` på annet innhold | Kaster unntak. Disse avlesningene krever eget innhold. Sammenlign objekter med `==` eller bruk `GetHashCode()` i stedet |
| `TMP_TextInfo.Clear` eller `ClearLineInfo` | Kjører, men tømmer ingenting |

## Relatert [#related]

[Bindingsoversikten](bindings-surface.mdx) viser alle typer og medlemmer med binding, [Utilgjengelige API-er](not-exposed.md) beskriver det som mangler, og [CVR-API-et](cvr-bindings.md) dokumenterer ChilloutVR-typene.
