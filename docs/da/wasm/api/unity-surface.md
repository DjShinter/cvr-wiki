---
title: UnityEngine-grænsefladen
description: Automatisk generering og navngivning af bindinger til Unity og TMPro, bindinger forbeholdt verdensscripts samt adgangskontrol og ekstra kontroller.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Når et script bruger en Unity-type, går kaldet gennem en genereret bindingsklasse. For hver bundet type findes der én `<Type>Links`-klasse med metoderne `BindWorld` og `BindProp`, som registrerer bindingerne i hver sin linker. Verdensscripts har adgang til ca. 7.100 Unity-funktioner, mens avatarscripts og propscripts har adgang til ca. 6.770. Forskellen skyldes, at oprettelse af objekter, ændring af global tilstand, GPU-beregninger og direkte rendering er forbeholdt verdener. Ved hvert kald kontrollerer spillet adgangsområdet, og kald, som kræver ekstra kontrol, går gennem kontrolklasser, der begrænser eller afviser værdierne.

[Bindingskataloget](bindings-surface.mdx) viser alle bundne typer, mens denne side beskriver, hvordan bindingerne fungerer.

## Bindingsklasser i CCK og spillet [#where-the-binders-live]

| Placering | Navnerum (alle i `Assembly-CSharp.dll`) | Indhold |
| --- | --- | --- |
| CCK og spillet | `WasmScripting.Bindings.<Namespace>` (f.eks. `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Én genereret bindingsklasse for hver type |
| CCK og spillet | `WasmScripting.Bindings.Manual` | De håndskrevne bindingsklasser `DebugLinks`, `ObjectLinks`, `GameObjectLinks` og `GraphicsBufferLinks` |
| CCK og spillet | `WasmScripting` | Kontrolklasser |
| Kun spillet | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitetsimporter til Unity 2022, som spillet registrerer i begge linkere |

`WasmScripting.Bindings.RegisterBindings` kalder hver bindingsklasse, og øverst i kildekoden står der, at den er genereret automatisk. CCK har sin egen kopi, så scripts kan køre i editorens testtilstand, mens spilklienten bruger spillets kopi.

## Importmoduler og funktionsnavne [#import-modules-and-names]

Hvert WASM-importmodul til Unity-bindinger har navn efter det tilsvarende .NET-navnerum.

| Importmodul | Funktioner i verdenslinkeren |
| --- | --- |
| `UnityEngine` | ca. 5.200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Tallene omfatter de genererede funktioner i klientbuildet, inklusive [kompatibilitetsimporterne](#compatibility-imports). De håndskrevne bindingsklasser tilføjer enkelte funktioner som `Debug_fn_Log_1` og `Object_fn_Instantiate_1`.

Funktionerne navngives efter mønstret `<Type>_<kind>_<Member>_<overload>`.

| Kategori | Eksempel | Betydning |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Læsemetode til en egenskab |
| `set` | `Transform_set_position_1` | Skrivemetode til en egenskab |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metode med et tal til sidst, der identificerer overbelastningen |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktør |

For indlejrede typer adskilles navnene i typedelen med en understregning (`ParticleSystem_MainModule_get_duration_1`). Du behøver aldrig skrive importnavnene selv, for gæstens kørselsmiljø, som CCK henter (modul 0.0.86), gør funktionerne tilgængelige gennem det almindelige Unity-API.

## Verdenslinkeren og proplinkeren [#two-linkers]

`BindingManager` opretter de to linkere én gang pr. session.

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

`BindProp` kalder kun `RegisterBindings.RegisterProp` og de fælles håndskrevne bindingsklasser. `WasmManager.WorldLinker` bruges til verdener og `WasmManager.PropLinker` til både avatarer og props (`WasmScriptingBridge`). Da avatarer og props deler linker, ser deres scripts præcis de samme importer.

En funktion uden binding forhindrer ikke modulet i at blive indlæst, fordi `WasmVM` inden instansieringen indsætter en stub, der nulstiller resultatet, for hver manglende import. Når et propscript kalder en funktion, som er forbeholdt verdener, får det derfor `0`, `false`, en nulstillet struct eller en tom streng, uden at der udløses en undtagelse. Skal kaldet returnere et objekt, er resultatet referencen `0`. Da kun `-1` betyder null, laver modulet en wrapper, der ikke er null, selv om referencen ikke peger på det ønskede objekt. Kontrollér indholdstypen, hvis den samme kode kan køre på en prop, og koden afhænger af et kald, der kun virker i verdener.

## Typer forbeholdt verdener [#world-only-types]

Metoden `BindProp` er tom i syv bindingsklasser, nemlig `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` og `AvatarBuilder`. Det er også kun verdensscripts, der har adgang til de håndskrevne bindinger til `GraphicsBuffer.SetData` og `GetData`. Kompatibilitetsklassen registrerer de samme funktioner i begge linkere og giver dermed props adgang til to medlemmer af typerne. Det er overbelastningen af `Graphics.DrawMeshInstanced` med tolv argumenter (den, der ender med `Camera`, `LightProbeUsage` og `LightProbeProxyVolume`) samt `RenderParams.lightProbeProxyVolume`. Når et propscript kalder denne overbelastning af `DrawMeshInstanced`, skal mesh, materiale, egenskabsblok, kamera og probevolumen enten høre til scriptets eget indhold eller være null. Alle andre `Graphics`-kald og alle konstruktører for `RenderParams` ender i stubbe på props.

## Medlemmer forbeholdt verdener [#world-only-members]

Proplinkeren udelader også nogle medlemmer af de fælles bindingsklasser, nemlig dem, der vedrører oprettelse af objekter, global tilstand eller direkte rendering.

| Gruppe | Medlemmer |
| --- | --- |
| Oprettelse af objekter | `Object.Instantiate` (alle fire overbelastninger) og `GameObject.AddComponent` med håndskrevne bindinger (`BindWorldOnly`) |
| Oprettelse af objekter | Konstruktører for `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overbelastninger bortset fra `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` og `RenderParams`. Kompatibilitetsklassen tilføjer `new PhysicMaterial(...)` og konstruktøren for `Texture2D` med otte argumenter til begge linkere, så de også virker på props. |
| Oprettelse af objekter | Fabriksmetoderne `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` og `ReleaseTemporary`, `Texture2D.PackTextures` samt `Collider2D.CreateMesh` |
| Global tilstand | Alle skrivemetoder for `RenderSettings` (tåge, omgivelseslys, skybox, sol og refleksioner) |
| Global tilstand | `Shader.SetGlobal*` |
| Global tilstand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global tilstand | `Time.timeScale`, `Random.InitState` |
| Global tilstand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global tilstand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global tilstand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global tilstand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkte rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` samt varianterne af `AddCommandBuffer` og `RemoveCommandBuffer` |
| Direkte rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkte rendering | `Texture2D.ReadPixels` |

Scripts kan stadig læse egenskaber som `RenderSettings.fogColor` eller `Time.timeScale` på alle indholdstyper, mens skriveadgangen er forbeholdt verdener.

## Adgangskontrol [#access-checks]

Inden en genereret funktion kalder Unity, slår den sine referencer op og kalder `CheckAccess` som vist her.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Selve kontrollen behøver ikke længere indholdstypen som argument, fordi linkeren allerede har fastlagt, hvad scriptet kan kalde. Kontrollen tager højde for både referencernes adgangsområde og scriptets ejer.

| Kontrol | Værdier |
| --- | --- |
| Adgangsområde for hver reference, kaldet bruger | `Self` (i scriptets eget indhold), `ExternalContent` (alt andet i scenen, også CVR-objekter) eller `None` (prefabassets, som aldrig er tilgængelige) |
| Ejer af det script, der kører | `Self` eller `Other` for props og `Any` for verdener |

Masken i en genereret bindingsklasse afhænger af, hvilken slags medlem der er tale om.

| Medlemstype | Maske for adgangsområde | Virkning |
| --- | --- | --- |
| Læsemetoder og metoder uden skriveadgang | `Self` eller `ExternalContent` | Scriptet kan læse data fra alt i scenen, inklusive spillere og spillets egne objekter, mens prefabassets er undtaget. |
| Skrivemetoder og metoder, der ændrer tilstand | `Self` | Scriptet kan kun ændre objekter i sit eget indhold, og kontrollen omfatter også objekter, der sendes med som argumenter. |
| Statiske medlemmer | `Self` eller `Self` / `ExternalContent` | Kontrollen af adgangsområdet lykkes altid, fordi bindingen angiver målets adgangsområde som `Any`. Derfor er det kun ejerkontrollen, der har betydning. |

Alle genererede bindingsklasser bruger `Any` som ejermaske, men `CVRScriptContext` genkender i det aktuelle klientbuild kun `CVRSpawnable` (prop) og `CVRWorld` (verden). Avatarens rodobjekt får derfor ejerkonteksten `None`, som selv ejermasken `Any` afviser. Det betyder, at alle Unity-kald fra avatarscripts, der går gennem `CheckAccess`, bliver afvist. Se [Tilladelser](../permissions.md).

Afvises et kald ved adgangskontrollen, udløses `WasmAccessDeniedException` i gæsten med en fejlmeddelelse som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Alle bindinger kaster desuden `InvalidOperationException`, hvis de kaldes fra en anden tråd end hovedtråden.

### Objekter fra raycasts og overlaptest [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` og de øvrige fysikforespørgsler kan returnere collidere, der tilhører spillere, avatarer, andre props eller selve spillet. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` tildeler alle eksisterende objekter i scenen enten `Self` (objekter i scriptets eget indhold) eller `ExternalContent` (alle øvrige objekter, også dem, der er mærket med `ABI_INTERNAL_OBJECT`). I det aktuelle klientbuild godkender adgangskontrollen derfor læsning af colliderens `transform`, `gameObject`, `parent` eller `position`. Spillets enumtype indeholder også `GameInternal`, som aldrig tildeles.

Et kald udløser en undtagelse, hvis referencen har adgangsområdet `None` (et prefabasset), hvis objektet er destrueret, siden referencen blev oprettet (`WasmInvalidHandleException` på grund af en forældet reference), eller hvis scriptet kalder en skrivemetode på objektet (kræver `Self`). Et opslag med `WasmUtils.GetScopeContext(obj)` er en enkel måde at gardere sig mod alle tre tilfælde, inden scriptet følger hierarkiet fra det ramte objekt. Se [vejledningen til udvikling af propscripts](../prop-scripting.md#raycasting-from-a-prop).

## Ekstra kontroller [#guards]

Nogle bindinger bruger en kontrolklasse som mellemled til Unity. Det drejer sig om `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` og `WasmScripting.WasmInputGate`. CCK leverer tilsvarende klasser i sit eget navnerum `WasmScripting` (Assembly-CSharp.dll).

| Kontrolklasse | Regler |
| --- | --- |
| `WasmTextureGuards` | Teksturkonstruktører og `RenderTexture.GetTemporary` afviser teksturer, hvis en dimension overstiger 16.384, eller hvis teksturen fylder mere end 1 GiB. Forsøg på at oprette en tekstur uden initialisering (`createUninitialized: true`) udløser en undtagelse. Midlertidige teksturer, som scriptet endnu ikke har frigivet, frigives, når klienten fjerner verdenen fra hukommelsen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepterer kun id'er, som `Shader.PropertyToID` har givet til navne, der begynder med `_CCK`, `_AudioTexture` eller `_Udon`. Når klienten fjerner verdenen fra hukommelsen, nulstilles de globale værdier, som scriptet har skrevet. |
| `WasmGlobalStateGuards` | Tyngdekraftens størrelse skal være endelig og må højst være 1.000. Klassen holder skyggeafstanden inden for intervallet fra 0 til 10.000 og kaskadegrænserne inden for intervallet fra 0 til 1. Indekser for lag og områder skal ligge fra 0 til 31. Klassen registrerer de NavMesh-data, forbindelser og agentindstillinger, som scripts tilføjer, så `RemoveSettings` kun fjerner indstillinger, der blev oprettet i den aktuelle verden. |
| `WasmEngineGuards` | Ved skrivning til `Light.cullingMask` udelader klassen lag 13 til 15 (masken `57344`). `AudioClip.Create` kræver 1 til 8 kanaler, en samplefrekvens på 1.000 til 192.000 Hz og højst 48.000.000 samples i alt. `AudioSource.PlayClipAtPoint` og `GameObject.AddComponent<AudioSource>` sender lyden til verdenens lydmixergruppe, og `Destroy` fjerner også objektet fra indholdets oprydningsliste. |
| `WasmInputGate` | Så længe CVR blokerer input, f.eks. mens en menu har fokus, returnerer læsning fra `Input` værdien `0`, `false` eller en tom streng. |

Når klienten fjerner verdenen fra hukommelsen, gendanner `WasmGlobalStateGuards.RestoreAll` den globale tilstand ved at sætte tidsskalaen tilbage til 1 (`Time.timeScale = 1`) og tyngdekraften til `(0, -9.81, 0)`. Metoden gendanner også alle kollisionsmasker for 2D-lag, skyggeafstanden og kaskaderne og rydder op i shadere, teksturer og NavMesh som beskrevet ovenfor.

## Kompatibilitetsimporter til Unity 2022 [#compatibility-imports]

CCK's WASM-modul er genereret ud fra Unity 2022, mens spillet kører på Unity 6, hvor flere af medlemmerne har fået nye navne eller signaturer. Både `RegisterBindings.RegisterWorld` og `RegisterBindings.RegisterProp` kalder til sidst `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register`. Linkerne tillader, at klassens definitioner får forrang, så de samme 134 funktioner registreres i verdenslinkeren og proplinkeren. Bindingsklassen findes kun i spillet, og både public-scripting og public-nightly registrerer den.

De fleste af funktionerne håndterer importer, som Unity 6-bindingsklasserne ikke definerer, og videresender kaldet til det medlem, der har fået nyt navn.

| Navn i CCK-modulet | Medlem, som spillet bruger |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (også på `Rigidbody2D`, `AreaEffector2D` og `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (konstruktører og alle egenskaber) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (kun læsning) | `Physics2D.bounceThreshold` |

De øvrige funktioner kalder medlemmerne under de samme navne. Det gælder `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` og `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` og `GetPhysicsShapePointCount`, `Physics.BakeMesh` samt læsemetoderne i `Physics` og `Physics2D` for `autoSyncTransforms`. I `Physics2D` gælder det også kaldene `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` og `LinecastNonAlloc` samt fire overbelastninger af `RaycastNonAlloc` og to af `GetRayIntersectionNonAlloc`. Det samme gælder `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` og `valid`, medlemmerne i `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` og `TMP_CharacterInfo` samt nogle få overbelastninger (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, konstruktøren for `Texture2D` med otte argumenter og `BaseMeshEffect.ModifyMesh(Mesh)`). Spillet binder `TMP_TextInfo.Clear` og `ClearLineInfo`, men udfører kun adgangskontrollen, så metoderne rydder ingen data.

Ni funktioner erstatter bindinger, som de genererede bindingsklasser allerede definerer, fordi modulet bruger andre signaturer. Det gælder `NavMeshLink.costModifier` (et heltal i modulet og et flydende kommatal i Unity 6), de overbelastninger i `CommandBuffer` af `EnableKeyword`, `DisableKeyword` og `SetKeyword`, som tager en `GlobalKeyword`, samt konstruktøren til `GlobalKeyword` og medlemmerne `Create`, `name` og `ToString`. Modulet repræsenterer `GlobalKeyword` med en reference, som kompatibilitetsbindingerne accepterer.

Alle kompatibilitetsfunktioner bruger ejermasken `Any` og de sædvanlige masker for adgangsområdet. De fleste læsemetoder accepterer målobjekter med `Self` eller `ExternalContent`, mens skrivemetoder og andre metoder, der ændrer tilstand, kræver `Self`. Nogle få læsemetoder kræver også `Self`. Det gælder `Object.GetInstanceID`, læsemetoderne i `TMP_Asset` for `hashCode`, `instanceID` og `materialHashCode` samt `TMP_FontAsset.version` og `TMP_SpriteAsset.version`. Kald til `GetInstanceID` på et objekt i en anden spillers indhold eller i en anden prop kaster derfor en undtagelse. På avatarer kaster alle kompatibilitetsfunktionerne en undtagelse ligesom alle andre kald med adgangskontrol.

## Relaterede sider [#related]

[Bindingskataloget](bindings-surface.mdx) viser alle bundne typer og markerer dem, der er forbeholdt verdener, mens [API'er uden bindinger](not-exposed.md) beskriver de dele af API'et, der mangler bindinger. De fulde regler for adgangsområder og ejere står under [Tilladelser](../permissions.md), og [CVR-værtsfunktioner](cvr-bindings.md) dokumenterer importmodulet `CVR`.
