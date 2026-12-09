---
title: Bindinger for UnityEngine og TMPro
description: Generering og navngiving av bindinger, API-er forbeholdt verdensskript og begrensninger fra tilgangskontroller og vaktklasser.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Når et skript kaller Unity-API-et, går kallet via bindingsklassen som er generert for typen. Hver type med bindinger har én `<Type>Links`-klasse, der metodene `BindWorld` og `BindProp` registrerer bindingene i hver sin lenker. Verdensskript har rundt 7 100 Unity-funksjoner til rådighet, mens avatar- og propskript har rundt 6 770, fordi bare verdensskript får bindingene for objektoppretting, global tilstand, GPU-beregninger og direkte gjengivelse. Bindingen kontrollerer tilgangsområdet ved hvert kall, og kall med større risiko går i tillegg via vaktklasser som justerer verdier til tillatte grenser eller avviser dem.

Denne siden beskriver hvordan bindingene fungerer. [Bindingsoversikten](bindings-surface.mdx) har den fullstendige listen over typer med bindinger.

## Plassering av bindingsklassene [#where-the-binders-live]

| Plassering | Navnerom (alle i `Assembly-CSharp.dll`) | Innhold |
| --- | --- | --- |
| CCK og spillet | `WasmScripting.Bindings.<Namespace>` (for eksempel `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Én generert bindingsklasse per type |
| CCK og spillet | `WasmScripting.Bindings.Manual` | De håndskrevne bindingsklassene `DebugLinks`, `ObjectLinks`, `GameObjectLinks` og `GraphicsBufferLinks` |
| CCK og spillet | `WasmScripting` | Vaktklasser |
| Bare i spillet | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitetsimporter for Unity 2022, som spillet registrerer i begge lenkerne |

`WasmScripting.Bindings.RegisterBindings` kaller hver bindingsklasse og er merket som automatisk generert i filhodet. CCK har en egen kopi for å kunne kjøre skript i testmodus i Unity-editoren, mens klienten bruker kopien i spillet.

## Importmoduler og navn [#import-modules-and-names]

Hver WASM-importmodul for Unity-bindinger har samme navn som det tilsvarende .NET-navnerommet.

| Importmodul | Antall funksjoner i verdenslenkeren |
| --- | --- |
| `UnityEngine` | rundt 5 200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Tabellen teller de genererte funksjonene i spillbuilden, inkludert [kompatibilitetsimportene](#compatibility-imports). De håndskrevne bindingsklassene legger til noen få utover dette (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Funksjonene får navn på formen `<Type>_<kind>_<Member>_<overload>`.

| Medlemstype | Eksempel | Betydning |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Lesemetode som henter verdien til en egenskap |
| `set` | `Transform_set_position_1` | Setter som endrer verdien til en egenskap |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metode, med et tall til slutt som angir hvilken overlastet variant det er |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktør |

For nestede typer skiller en understrek typenavnene fra hverandre i typedelen av importnavnet (`ParticleSystem_MainModule_get_duration_1`). CCK laster ned gjestens kjøremiljø (modul 0.0.86), som gir tilgang til importene gjennom det vanlige Unity-API-et, så du slipper å skrive importnavnene selv.

## Verdenslenkeren og proplenkeren [#two-linkers]

`BindingManager` oppretter begge lenkerne én gang per økt.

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

`BindProp` kaller bare `RegisterBindings.RegisterProp` og de felles håndskrevne bindingsklassene. Verdener lenkes mot `WasmManager.WorldLinker`, mens både avatarer og propper lenkes mot `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatarer har ingen egen lenker, så avatarskript får nøyaktig de samme bindingene som propskript.

Innlastingen går gjennom selv om lenkeren mangler en funksjon. Før instansiering gir `WasmVM` hver import uten binding en stub som nullstiller resultatet. Når et propskript kaller en funksjon som er forbeholdt verdener, får skriptet derfor `0`, `false`, en nullstilt struktur eller en tom streng uten at kallet kaster et unntak. For objektresultater får skriptet håndtaket `0`. Siden bare `-1` betyr null, pakker modulen inn håndtaket som et objekt, selv om det ikke er objektet skriptet ba om. Sjekk innholdstypen før du baserer felles kode på et kall som er forbeholdt verdener, hvis koden også kan kjøre i en prop.

## Typer forbeholdt verdensskript [#world-only-types]

Sju bindingsklasser har en tom `BindProp`-metode. Det er klassene for `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` og `AvatarBuilder`. De håndskrevne bindingene for `GraphicsBuffer.SetData` og `GetData` er også forbeholdt verdensskript. Kompatibilitetsklassen registrerer de samme funksjonene i begge lenkerne, slik at propskript får tilgang til to av medlemmene. Det gjelder varianten av `Graphics.DrawMeshInstanced` med tolv argumenter (der de tre siste er `Camera`, `LightProbeUsage` og `LightProbeProxyVolume`) og `RenderParams.lightProbeProxyVolume`. Når et propskript bruker denne varianten av `DrawMeshInstanced`, må meshen, materialet, egenskapsblokken, kameraet og probevolumet enten ligge i eget innhold eller ha verdien null. Alle andre kall til `Graphics` og alle konstruktører for `RenderParams` går til stubber i propskript.

## Medlemmer forbeholdt verdensskript [#world-only-members]

Proplenkeren utelater også enkelte medlemmer i de felles bindingsklassene. De gjelder objektoppretting, global tilstand og direkte gjengivelse.

| Gruppe | Medlemmer |
| --- | --- |
| Objektoppretting | `Object.Instantiate` (alle fire overlastede varianter) og `GameObject.AddComponent` (håndskrevet binding, `BindWorldOnly`) |
| Objektoppretting | Konstruktørene for `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overlastede varianter unntatt `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` og `RenderParams`. Kompatibilitetsklassen legger til `new PhysicMaterial(...)` og konstruktøren for `Texture2D` med åtte argumenter i begge lenkerne, så begge fungerer i propper. |
| Objektoppretting | Fabrikkmetodene `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures` og `Collider2D.CreateMesh` |
| Global tilstand | Samtlige settere i `RenderSettings` (tåke, omgivelseslys, skyboks, sol og refleksjoner) |
| Global tilstand | `Shader.SetGlobal*` |
| Global tilstand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global tilstand | `Time.timeScale`, `Random.InitState` |
| Global tilstand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global tilstand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global tilstand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global tilstand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkte gjengivelse | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` og metodene i samme gruppe som `AddCommandBuffer` og `RemoveCommandBuffer` |
| Direkte gjengivelse | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkte gjengivelse | `Texture2D.ReadPixels` |

Skript for alle innholdstyper kan fortsatt lese disse egenskapene (for eksempel `RenderSettings.fogColor` eller `Time.timeScale`), mens bare verdensskript kan skrive til dem.

## Tilgangskontroller [#access-checks]

Før en generert funksjon gjør noe i Unity, slår den opp håndtakene den bruker, og kaller `CheckAccess`.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Siden lenkeren allerede har avgjort hvilke funksjoner skriptet kan kalle, trenger funksjonen ikke lenger å få innholdstypen som argument. Tilgangskontrollen vurderer tilgangsområde og eierskap.

| Kontroll | Verdier |
| --- | --- |
| Tilgangsområdet for hvert håndtak i kallet | `Self` (skriptets eget innhold), `ExternalContent` (alt annet i scenen, også CVR-objekter) eller `None` (prefab-ressurser, som aldri er tilgjengelige) |
| Eier av skriptet som gjør kallet | `Self` eller `Other` for propper, `Any` for verdener |

Masken for tilgangsområdet avhenger av hva slags medlem skriptet bruker.

| Medlemstype | Maske for tilgangsområde | Virkning |
| --- | --- | --- |
| Lesemetoder for egenskaper og andre metoder som bare leser | `Self` eller `ExternalContent` | Skriptet kan lese alt i scenen, også spillere og spillets egne objekter, med unntak av prefab-ressurser. |
| Settere og metoder som endrer tilstand | `Self` | Skriptet kan bare endre objekter i sitt eget innhold, og bindingen kontrollerer også objektene skriptet sender inn som argumenter. |
| Statiske medlemmer | `Self` eller `Self` / `ExternalContent` | Bindingen sender inn `Any` som målets tilgangsområde, slik at sjekken av tilgangsområdet alltid går gjennom og bare eierkontrollen avgjør om kallet får tilgang. |

Alle genererte bindingsklasser bruker eiermasken `Any`. I gjeldende spillbuild gjenkjenner `CVRScriptContext` imidlertid bare `CVRSpawnable` (prop) og `CVRWorld` (verden), så avatarens rotobjekt får eierkonteksten `None`. Selv med eiermasken `Any` fører den eierkonteksten til at alle Unity-kall fra avatarskript avvises når bindingen kjører `CheckAccess`. Se [Tillatelser](../permissions.md).

Når tilgangskontrollen avviser et kall, kaster bindingen `WasmAccessDeniedException` i gjesten med en melding som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Kall utenfor hovedtråden får alle bindinger til å kaste `InvalidOperationException`.

### Objekter fra raycasts og overlappsøk [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` og andre fysikkspørringer kan returnere collidere som tilhører spillere, avatarer, andre propper eller selve spillet. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` gir hvert sceneobjekt som fortsatt finnes, tilgangsområdet `Self` (skriptets eget innhold) eller `ExternalContent` (alt annet, også objekter merket `ABI_INTERNAL_OBJECT`). I gjeldende spillbuild går tilgangskontrollen derfor gjennom når skriptet leser `transform`, `gameObject`, `parent` eller `position` på en slik collider. Spillets enum inneholder også `GameInternal`, men ingen objekter får den verdien.

Kallet kaster et unntak i tre tilfeller. Håndtaket kan ha tilgangsområdet `None` fordi det viser til en prefab-ressurs, objektet kan være destruert siden skriptet fikk håndtaket (`WasmInvalidHandleException`, håndtaket er ikke lenger gyldig), eller skriptet kan ha kalt en setter uten tilgangsområdet `Self`. Sjekk `WasmUtils.GetScopeContext(obj)` før du går gjennom hierarkiet til objektet som ble truffet. Det koster lite og kan spare skriptet for alle tre feilene. Se [Veiledning for propskript](../prop-scripting.md#raycasting-from-a-prop).

## Vaktklasser [#guards]

Noen bindinger går via vaktklassene `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` og `WasmScripting.WasmInputGate` før de kaller Unity. CCK har tilsvarende klasser i sitt eget navnerom `WasmScripting` (Assembly-CSharp.dll).

| Vaktklasse | Regler |
| --- | --- |
| `WasmTextureGuards` | Teksturkonstruktører og `RenderTexture.GetTemporary` avviser teksturer med en dimensjon over 16 384 eller en størrelse over 1 GiB. Et kall som prøver å opprette en tekstur uten å initialisere den (`createUninitialized: true`), kaster et unntak. Spillet frigjør gjenværende midlertidige teksturer når det laster ut verdenen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bare en ID fra `Shader.PropertyToID` dersom navnet begynner med `_CCK`, `_AudioTexture` eller `_Udon`. Når spillet laster ut verdenen, tilbakestiller det de globale verdiene skriptene har satt. |
| `WasmGlobalStateGuards` | Størrelsen på tyngdekraften må være endelig og kan være høyst 1 000. Klassen begrenser skyggeavstanden til intervallet fra 0 til 10 000 og kaskadegrensene til intervallet fra 0 til 1. Lag- og områdeindekser må ligge fra 0 til 31. Klassen holder oversikt over NavMesh-data, forbindelser og agentinnstillinger som skriptene legger til, slik at `RemoveSettings` bare fjerner innstillinger som er opprettet i denne verdenen. |
| `WasmEngineGuards` | Når et skript skriver til `Light.cullingMask`, fjerner vaktklassen lag 13 til 15 fra masken (maske `57344`). `AudioClip.Create` krever 1 til 8 kanaler, en samplingsfrekvens fra 1 000 til 192 000 Hz og høyst 48 000 000 lydprøver til sammen. `AudioSource.PlayClipAtPoint` og `GameObject.AddComponent<AudioSource>` leder lyden til lydmiksergruppen for verdenen. `Destroy` fjerner i tillegg objektet fra innholdets oppryddingsliste. |
| `WasmInputGate` | Når CVR blokkerer inndata, for eksempel fordi en meny har fokus, returnerer lesekall mot `Input` verdien `0`, `false` eller en tom streng. |

Når spillet laster ut verdenen, tilbakestiller `WasmGlobalStateGuards.RestoreAll` den globale tilstanden. Metoden setter `Time.timeScale = 1` og gir tyngdekraften verdien `(0, -9.81, 0)` igjen. Den gjenoppretter også kollisjonsmaskene for alle 2D-lag, skyggeavstanden og kaskadegrensene og rydder opp i shadere, teksturer og NavMesh som beskrevet ovenfor.

## Kompatibilitetsimporter [#compatibility-imports]

CCKs WASM-modul er generert for Unity 2022, mens spillet kjører Unity 6, der flere av medlemmene har fått nye navn eller signaturer. Både `RegisterBindings.RegisterWorld` og `RegisterBindings.RegisterProp` kaller `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register` til slutt og lar kompatibilitetsbindingene overstyre eksisterende bindinger. Dermed får verdenslenkeren og proplenkeren de samme 134 funksjonene. Kompatibilitetsklassen finnes bare i spillet, og både public-scripting og public-nightly registrerer den.

De fleste av disse funksjonene dekker importer som bindingsklassene for Unity 6 mangler, og videresender kallet til medlemmet med det nye navnet.

| Navn i CCK-modulen | Medlemmet spillet bruker |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (også i `Rigidbody2D`, `AreaEffector2D` og `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (konstruktørene og alle egenskapene) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (bare lesing) | `Physics2D.bounceThreshold` |

De øvrige funksjonene bruker medlemmene med samme navn. Det gjelder `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` og `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` og `GetPhysicsShapePointCount`, `Physics.BakeMesh`, lesing av `autoSyncTransforms` i `Physics` og `Physics2D`, spørringene `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` og `LinecastNonAlloc` i `Physics2D` samt fire varianter av `RaycastNonAlloc` og to av `GetRayIntersectionNonAlloc`. Det gjelder også `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` og `valid`, medlemmer i `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` og `TMP_CharacterInfo` og noen overlastede varianter (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, konstruktøren for `Texture2D` med åtte argumenter og `BaseMeshEffect.ModifyMesh(Mesh)`). `TMP_TextInfo.Clear` og `ClearLineInfo` har bindinger, men de kjører bare tilgangskontrollen og tømmer ingenting.

Ni funksjoner overstyrer bindinger som de genererte bindingsklassene allerede definerer, fordi modulen bruker en annen signatur. Det gjelder `NavMeshLink.costModifier` (et heltall i modulen og et flyttall i Unity 6), de overlastede variantene av `EnableKeyword`, `DisableKeyword` og `SetKeyword` i `CommandBuffer` som tar en `GlobalKeyword`, samt konstruktøren for `GlobalKeyword`, `Create`, `name` og `ToString`. Modulen representerer `GlobalKeyword` som et håndtak, og kompatibilitetsvariantene tar imot håndtaket.

Alle kompatibilitetsfunksjonene bruker eiermasken `Any` og de vanlige maskene for tilgangsområde. De fleste lesekall godtar målobjekter i `Self` eller `ExternalContent`, mens settere og metoder som endrer tilstand, krever `Self`. Enkelte lesekall krever også `Self`. Det gjelder `Object.GetInstanceID`, lesing av `hashCode`, `instanceID` og `materialHashCode` i `TMP_Asset` samt `TMP_FontAsset.version` og `TMP_SpriteAsset.version`. Et kall til `GetInstanceID` på et objekt som tilhører en annen spiller eller en annen prop, kaster derfor unntak. I avatarskript kaster alle disse funksjonene unntak, som alle andre kall med tilgangskontroll.

## Relaterte sider [#related]

[Bindingsoversikten](bindings-surface.mdx) viser alle typer med bindinger og markerer dem som er forbeholdt verdener. [API-er som ikke er tilgjengelige](not-exposed.md) viser hvilke bindinger som mangler. [Tillatelser](../permissions.md) beskriver de fullstendige reglene for tilgangsområde og eierskap, og [Vertsfunksjoner i CVR](cvr-bindings.md) dokumenterer importmodulen `CVR`.
