---
title: UnityEngine-grænsefladen
description: Hvordan spillet genererer og navngiver bindinger til Unity og TMPro, hvilke bindinger der kun er til verdensscripts, og hvordan adgangskontrol og ekstra kontroller begrænser dem.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Når dit script bruger en Unity-type, går kaldet gennem en genereret bindingsklasse. Hver bundet type har én `<Type>Links`-klasse med metoderne `BindWorld` og `BindProp`, som registrerer bindingerne i hver sin linker. Verdensscripts har adgang til ca. 6.970 Unity-funktioner, mens avatar- og prop-scripts har ca. 6.640. Kun verdener kan oprette objekter, ændre global tilstand, køre GPU-beregninger og rendere direkte. Alle kald kontrolleres for adgangsområde. Kald, der kræver ekstra sikkerhedskontrol, går også gennem kontrolklasser, som begrænser eller afviser værdier.

[Bindingskatalog](bindings-surface.mdx) viser alle bundne typer. Her kan du se, hvordan bindingerne virker.

## Hvor bindingsklasserne ligger

| Hvor | Navnerum (alle i `Assembly-CSharp.dll`) | Indhold |
| --- | --- | --- |
| CCK og spillet | `WasmScripting.Bindings.<Namespace>` (f.eks. `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Én genereret bindingsklasse pr. type |
| CCK og spillet | `WasmScripting.Bindings.Manual` | Håndskrevne klasser `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK og spillet | `WasmScripting` | Kontrolklasser |
| Kun spillet, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importer til kompatibilitet med Unity 2022, som public-scripting-buildet udelader |

`WasmScripting.Bindings.RegisterBindings` kalder hver bindingsklasse, og kildekodens indledning angiver, at koden er genereret automatisk. CCK har sin egen kopi til at køre scripts i editorens testtilstand. Spilklienten bruger spillets kopi.

## Importmoduler og navne

Unity-bindingerne ligger i WASM-importmoduler med navn efter .NET-navnerummet.

| Importmodul | Funktioner (linker til verdener) |
| --- | --- |
| `UnityEngine` | ca. 5.110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Tallene dækker de genererede funktioner i spilbuildet. De håndskrevne bindingsklasser tilføjer et par stykker mere (`Debug_fn_Log_1`, `Object_fn_Instantiate_1` osv.).

Funktionsnavnene følger mønstret `<Type>_<kind>_<Member>_<overload>`.

| Art | Eksempel | Betydning |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Læsemetode for en egenskab |
| `set` | `Transform_set_position_1` | Skrivemetode for en egenskab |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metode, hvor det sidste tal angiver overbelastningen |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktør |

Indlejrede typer bruger en understregning i typedelen (`ParticleSystem_MainModule_get_duration_1`). Du bruger det almindelige Unity-API, fordi gæstens kørselsmiljø, som CCK henter (modul 0.0.86), pakker importerne ind for dig.

## De to linkere

`BindingManager` opretter linkerne én gang pr. session.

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

`BindProp` kalder kun `RegisterBindings.RegisterProp` og de fælles håndskrevne bindingsklasser. Verdensindhold linkes med `WasmManager.WorldLinker`, og både avatarer og props linkes med `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatarscripts har dermed adgang til de samme importer som prop-scripts.

En manglende funktion i linkeren giver ingen fejl ved indlæsning. Før modulet instansieres, udfylder `WasmVM` hver manglende import med en stub, der nulstiller resultatet. Et prop-script, der kalder en funktion kun til verdener, får derfor `0`, `false`, en nulstillet struct eller en tom streng uden en undtagelse. Hvis kaldet skal returnere et objekt, får det referencen `0`. Kun `-1` betyder null, så modulet pakker referencen ind som et objekt. Det indpakkede objekt svarer ikke til det, du bad om. Hvis fælles kode kan køre i en prop, så tjek indholdstypen, før du bruger resultatet af et kald, der kun virker i verdener.

## Typer kun til verdener

Syv bindingsklasser har en tom `BindProp`. Det gælder `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` og `AvatarBuilder`. De håndskrevne bindinger til `GraphicsBuffer.SetData` og `GetData` er også kun til verdener. Tidligere builds gjorde to medlemmer tilgængelige for props via bindingsklassen til kompatibilitet med Unity 2022. Det var overbelastningen af `Graphics.DrawMeshInstanced` med tolv argumenter (den, der ender med `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) og `RenderParams.lightProbeProxyVolume`. Det aktuelle spilbuild registrerer ikke længere den bindingsklasse. Begge medlemmer mangler derfor en binding til props, og alle `Graphics`-kald i props ender i stubs.

## Medlemmer kun til verdener

Også i de fælles bindingsklasser udelader linkeren til props nogle medlemmer. Det gælder oprettelse af objekter, global tilstand og direkte rendering.

| Gruppe | Medlemmer |
| --- | --- |
| Oprettelse af objekter | `Object.Instantiate` (alle fire overbelastninger) og `GameObject.AddComponent` (håndskrevne bindinger, `BindWorldOnly`) |
| Oprettelse af objekter | Konstruktørerne til `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overbelastninger), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. Tidligere havde props adgang til `new PhysicMaterial(...)` via kompatibilitetsbindingen. I det aktuelle spilbuild er den konstruktør slet ikke bundet. |
| Oprettelse af objekter | Fabriksmetoderne `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Global tilstand | Alle skrivemetoder i `RenderSettings` (tåge, omgivelseslys, skybox, sol, refleksioner) |
| Global tilstand | `Shader.SetGlobal*` |
| Global tilstand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global tilstand | `Time.timeScale`, `Random.InitState` |
| Global tilstand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global tilstand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global tilstand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global tilstand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkte rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` og metoderne i gruppen `AddCommandBuffer` / `RemoveCommandBuffer` |
| Direkte rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkte rendering | `Texture2D.ReadPixels` |

Alle indholdstyper kan stadig læse disse egenskaber, f.eks. `RenderSettings.fogColor` eller `Time.timeScale`. Kun verdener kan ændre dem.

## Adgangskontrol

Hver genereret funktion slår sine referencer op og kalder `CheckAccess`, før den bruger Unity.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Linkeren har allerede afgjort, hvad scriptet kan kalde, så kontrollen behøver ikke længere indholdstypen som argument. Den tjekker disse to værdier.

| Kontrol | Værdier |
| --- | --- |
| Adgangsområdet for hver reference i kaldet | `Self` (i dit eget indhold), `ExternalContent` (alt andet i scenen, herunder CVR-objekter) eller `None` (prefab-assets, som aldrig er tilgængelige) |
| Ejeren af det kørende script | `Self` eller `Other` for props, `Any` for verdener |

De genererede bindingsklasser bruger disse masker.

| Medlemstype | Maske for adgangsområde | Virkning |
| --- | --- | --- |
| Læsemetoder og metoder, der kun læser | `Self` eller `ExternalContent` | Du kan læse alt i scenen, også spillere og spillets egne objekter. Prefab-assets er undtaget. |
| Skrivemetoder og metoder, der ændrer tilstand | `Self` | Du kan kun ændre objekter i dit eget indhold. Kontrollen gælder også objekter, du sender med som argumenter. |
| Statiske medlemmer | `Self` eller `Self` / `ExternalContent` | Målets adgangsområde sendes som `Any`, så kontrollen af adgangsområdet altid går igennem. Kun ejerkontrollen gælder. |

Alle genererede bindingsklasser bruger `Any` som ejermaske. I dette spilbuild genkender `CVRScriptContext` kun `CVRSpawnable` (prop) og `CVRWorld` (verden). En avatars rodobjekt får derfor ejerkonteksten `None`, som afvises selv med ejermasken `Any`. Alle Unity-kald fra avatarscripts afvises derfor, hvis de kører `CheckAccess`. Se [Tilladelser](../permissions.md).

En afvist adgangskontrol udløser `WasmAccessDeniedException` i gæsten med en besked som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Alle bindinger kaster også `InvalidOperationException`, hvis de kaldes uden for hovedtråden.

### Objekter fra raycasts og overlapforespørgsler

`Physics.Raycast`, `OverlapSphere` og de øvrige forespørgsler kan returnere collidere fra spillere, avatarer, andre props og selve spillet. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` giver hvert eksisterende objekt i scenen adgangsområdet `Self` (i dit eget indhold) eller `ExternalContent` (alt andet, herunder objekter mærket med `ABI_INTERNAL_OBJECT`). I det aktuelle spilbuild går kontrollen derfor igennem, når du læser colliderens `transform`, `gameObject`, `parent` eller `position`. Spillets enumtype definerer også `GameInternal`, men det tildeles aldrig.

Et kald kaster en undtagelse i tre tilfælde. Det sker, hvis referencen har adgangsområdet `None` (et prefab-asset), hvis objektet er blevet destrueret, siden du fik referencen (`WasmInvalidHandleException`, forældet reference), eller hvis du kalder en skrivemetode på objektet (kræver `Self`). Du kan gardere dig mod alle tre tilfælde ved at tjekke `WasmUtils.GetScopeContext(obj)`, før du følger hierarkiet fra et objekt, du har ramt. Se [Guide til scripting på props](../prop-scripting.md#raycasting-from-a-prop).

## Ekstra kontroller

Nogle bindinger går gennem en kontrolklasse, før de når Unity. Klasserne er `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` og `WasmScripting.WasmInputGate`. CCK har tilsvarende kopier i sit eget `WasmScripting`-navnerum (Assembly-CSharp.dll).

| Kontrolklasse | Hvad den håndhæver |
| --- | --- |
| `WasmTextureGuards` | Teksturkonstruktører og `RenderTexture.GetTemporary` afviser dimensioner over 16.384 og teksturer over 1 GiB. Forsøg på at oprette en tekstur uden initialisering (`createUninitialized: true`) kaster en undtagelse. Når verdenen fjernes fra hukommelsen, frigives midlertidige teksturer, som scriptet endnu ikke har frigivet. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepterer kun et id fra `Shader.PropertyToID` for et navn, der begynder med `_CCK`, `_AudioTexture` eller `_Udon`. De globale værdier, scriptet har ændret, nulstilles, når verdenen fjernes fra hukommelsen. |
| `WasmGlobalStateGuards` | Tyngdekraftens størrelse skal være endelig og må højst være 1.000. Skyggeafstanden begrænses til intervallet fra 0 til 10.000, og kaskadegrænserne til intervallet fra 0 til 1. Indekser for lag og områder skal ligge fra 0 til 31. Klassen holder styr på de NavMesh-data, forbindelser og agentindstillinger, som scripts tilføjer. `RemoveSettings` fjerner kun indstillinger, som denne verden har oprettet. |
| `WasmEngineGuards` | Ved skrivning til `Light.cullingMask` fjernes lag 13 til 15 (masken `57344`). `AudioClip.Create` kræver 1 til 8 kanaler, 1.000 til 192.000 Hz og højst 48.000.000 samples i alt. `AudioSource.PlayClipAtPoint` og `GameObject.AddComponent<AudioSource>` sender lyden til verdens mixergruppe. `Destroy` fjerner også objektet fra indholdets oprydningsliste. |
| `WasmInputGate` | Læsninger fra `Input` returnerer `0`, `false` eller en tom streng, mens CVR blokerer input, f.eks. når en menu har fokus. |

Når verdenen fjernes fra hukommelsen, gendanner `WasmGlobalStateGuards.RestoreAll` den globale tilstand. Den sætter tidsskalaen til 1 (`Time.timeScale = 1`) og tyngdekraften tilbage til `(0, -9.81, 0)`, gendanner alle kollisionsmasker for 2D-lag, skyggeafstanden og kaskaderne og rydder op i shadere, teksturer og NavMesh som beskrevet ovenfor.

## Importer til kompatibilitet

Tidligere spilbuilds kaldte `Legacy2022Links.Register` til sidst i både `RegisterWorld` og `RegisterProp`, og linkerne lod nye definitioner få forrang for de eksisterende. Registreringen tilføjede ca. 130 importnavne fra den gamle Unity 2022-bindingsklasse, så moduler bygget mod den tidligere API-grænseflade stadig kunne linkes. Det omfattede navnene på formen `PhysicMaterial_*` (Unity 6 kalder typen `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, ældre medlemmer af `Physics2D` og `Rigidbody2D` samt flere medlemmer af `TMP_Text`. Bindingsklassen fandtes kun i spillet og fulgte aldrig med CCK.

Det public-scripting-build, som denne guide dækker, registrerer ikke længere bindingsklassen. Den registreres stadig på public-nightly. CCK's WASM-modul importerer stadig de navne, så spillet udfylder dem med tomme stubs. Dit script kan kompileres og indlæses, men kaldet gør ingenting og returnerer en standardværdi. Se [API'er uden bindinger](not-exposed.md#unity-2022-names-the-game-no-longer-binds) for navnene og deres erstatninger.

## Se også

[Bindingskatalog](bindings-surface.mdx) viser alle bundne typer og markerer dem, der kun findes til verdener. [API'er uden bindinger](not-exposed.md) gennemgår dem, der mangler. [Tilladelser](../permissions.md) gennemgår alle regler for adgangsområder og ejere, og [CVR-værtsfunktioner](cvr-bindings.md) dokumenterer importmodulet `CVR`.
