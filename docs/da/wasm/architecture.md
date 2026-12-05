---
title: Arkitektur
description: Hvordan CVR integrerer Wasmtime, fordeler værtsbindingerne mellem en linker til verdener og en linker til props og bruger én Store pr. rodobjekt.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

For hver session opretter CVR én fælles Wasmtime-`Engine` og to `Linker`-instanser. Verdensmoduler bruger linkeren til verdener. Moduler til props og avatarer bruger linkeren til props, som udelader de importer, der kun findes til verdener. Hvert rodobjekt med et kompileret modul får sin egen `Store` og `Instance`. Hvis et kald overskrider sit beregningsbudget i millisekunder, afbryder Wasmtime det ved hjælp af epoker. Her kan du se, hvorfor et kald kan opføre sig anderledes i en prop end i en verden, og hvordan objektreferencer fungerer.

## Lag

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Lag | Hvad det indeholder |
| --- | --- |
| Dit WASM-modul (gæsten) | Importerer fra `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` og `wasi_snapshot_preview1`. Eksporterer `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` og indgangspunkterne `scripting_call_*`. |
| Wasmtime ABI | Værdier af typerne `i32`, `i64`, `f32` og `f64` samt modulets lineære hukommelse. |
| `WasmVM` (værten, én pr. rodobjekt) | `Store`, `Module`, `Instance` og `VMData` for én verden, prop eller avatar. |
| Linkere til verdener og props | `BindingManager.BindWorld` og `BindingManager.BindProp` registrerer bindingerne i hver sin linker. Verdener linkes med den første, props og avatarer med den anden. |
| `WasmManager` | Fælles `Config` og `Engine` via wrapperen `CVR.Wasmtime`. |

## Fælles objekter i WasmManager

`WasmManager` ejer de Wasmtime-objekter, som hele processen deler.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` opretter `Config` med afbrydelse via epoker, referencetyper, flere returværdier, blokoperationer på hukommelsen, fejlfindingsoplysninger, SIMD og WASM-undtagelser slået til. Tråde er altid slået fra i WASM. Derefter opretter metoden `Engine` og begge linkere, registrerer undtagelsestabellen (`BindingManager.Initialize`), udfylder bindingerne i hver linker og starter baggrundstråden `WasmEpochTimer`. På Windows sætter den også systemtimerens opløsning til 1 ms, så tidsbudgettet måles præcist.

CVR's egen assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`) fungerer som wrapper om Wasmtime. De platformspecifikke kørselsmiljøer til `win-x64` og `android-aarch64` ligger under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Tidligere CCK-versioner leverede pakken `Wasmtime.Dotnet` 34.0.2.

## De to linkere til verdener og props

`WasmScripting.BindingManager` registrerer bindingerne i linkerne. Den samme klasse følger med CCK.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` registrerer kun de samme stubs og kalder `RegisterBindings.RegisterProp` og `BindManualShared`. `BindManualShared` registrerer `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` og de CVR-API'er, som begge linkere har. Det gælder Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop og hjælpefunktionerne i WasmUtils.

`WasmScriptingBridge` afgør, hvilken linker en VM bruger.

| Indhold | Indlæses af | Linker |
| --- | --- | --- |
| Verden | `SetupWasmInScene`, efter at verdensscenen er indlæst | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (opgaven, der indlæser indhold) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (opgaven, der indlæser indhold) | `WasmManager.PropLinker` |

I CCK's testtilstand i editoren afgør `CVRAssetInfo.type` valget på samme måde (`WasmScripting.WasmVM`).

### Bindinger kun til verdener

| Gruppe | Medlemmer |
| --- | --- |
| Hele bindingsklasser | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Oprettelse af objekter | `Object.Instantiate*`, `GameObject.AddComponent`, konstruktører som `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` og `new RenderTexture` samt `RenderTexture.GetTemporary`, `Sprite.Create` og `AudioClip.Create`. |
| Ændring af global tilstand | Skrivemetoderne til `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skyggeindstillinger i `QualitySettings`, `Random.InitState`, registrering af data og forbindelser i `NavMesh` samt `NavMeshSurface.BuildNavMesh`. |
| Direkte rendering | `Camera.Render*`, kommandobuffere til kameraer, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` og `GetData`. |
| CVR-API'er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Du finder listerne for de enkelte typer i [Bindingskatalog](api/bindings-surface.mdx) og på siden om [UnityEngine-grænsefladen](api/unity-surface.md).

Et prop- eller avatarmodul kan stadig linkes, selv om det importerer en funktion, der kun findes til verdener. `WasmVM.FillNonLinkedWithEmptyStubs` indsætter en stub for hver manglende funktionsimport. Stubben nulstiller resultatet, så kaldet ikke gør noget og returnerer `0`, `false` eller `default`. Hvis resultatet er et objekt, får det referencen `0`. Kun `-1` betyder null, så modulet pakker referencen ind som et objekt. Hvis du bruger sådan et kald i en prop, kan fejlen derfor først vise sig, når du bruger objektet.

## Genererede og håndskrevne bindinger

De genererede Unity-bindinger ligger i `WasmScripting.Bindings.<Namespace>`, med én klasse pr. type i `Assembly-CSharp.dll` i både spillet og CCK. Eksempler er `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` og `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Hver klasse har metoderne `BindWorld` og `BindProp`. `WasmScripting.Bindings.RegisterBindings` kalder den ene eller den anden for hver type.

Kald, der kræver særlig konvertering og overførsel af data eller særlig adgangsstyring, bruger håndskrevne bindinger i klasserne under `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Alle CVR-bindingerne er håndskrevne (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` osv.), og CCK har tilsvarende kopier.

Unity-kald, der kræver ekstra sikkerhedskontrol, går gennem kontrolklasserne `WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards` og `WasmInputGate`. De validerer argumenterne og holder værdierne inden for de tilladte intervaller. Se [afsnittet om ekstra kontroller under Grænser](limits.md#guards).

Tidligere builds registrerede også `Legacy2022Links` i begge linkere for at bevare kompatibiliteten med Unity 2022. Det aktuelle spilbuild bruger tomme stubs til de gamle importnavne. Du finder navnene under [API'er uden bindinger](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Importnavne følger mønstret `<Type>_<kind>_<Member>_<overload>`, f.eks. `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` og `GameObject_ctor_2`. CVR-API'er bruger importmodulet `CVR` (`Player_fn_GetUserId_1`), mens Unity-API'er bruger et modul med navn efter deres navnerum (`UnityEngine`, `TMPro` osv.).

## WasmVM som kørselsmiljø pr. rodobjekt

Hvert rodobjekt med et `WasmVMAnchor` får én `WasmVM`-komponent (`WasmVM`). VM'en ejer et `Module`, som indlæses fra cachen på disken, hvis hashværdien for modulets bytes stemmer overens. Den ejer også en `Store`, der oprettes på den fælles `Engine`, og den `Instance`, som `linker.Instantiate(store, module)` opretter. Dens `VMData` indeholder `WasmAccessManager`, gæstens `memory`, gæstens eksporter `scripting_alloc` og `scripting_raise_exception` samt en reference tilbage til VM'en.

`VMData.Current` er statisk pr. tråd. Alle bindinger læser feltet, og VM'en sætter det før hvert kald ind i gæsten. En binding, der kører uden for hovedtråden, kaster `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Afbrydelse af kørsel

`WasmVM.StartEpochTimer` beregner et tidsbudget i millisekunder ud fra VM'ens pulje af beregningstid og kalder `WasmManager.StartEpochTimer(store, budgetMs)`. Det sætter instansens relative epokefrist til 1 og vækker timertråden. Hvis gæstens kald stadig kører, når tiden er brugt, kalder tråden `Engine.IncrementEpoch()`, så Wasmtime afbryder gæstens kørsel med en WASM-trap. Verdener har en større pulje end props og avatarer. Se tallene i [afsnittet om beregningsbudget under Grænser](limits.md#compute-budget).

## Objektreferencer

Værtsobjekter passerer ABI-grænsen som 64-bit-referencer, som `WasmAccessManager` opretter. De nederste 32 bit angiver pladsens indeks, de øverste 32 bit angiver en version, og `-1` er null-referencen. Hver plads gemmer også objektets adgangsområde (`Self`, `ExternalContent` osv.), som det var, da objektet blev pakket ind. Hvis du bruger en reference til et objekt, der er destrueret eller erstattet, får du `WasmInvalidHandleException` ("Handle ... is stale").

## Under build

Når du bygger med CCK, samler `WasmBuildProcessor` alle `WasmBehaviour`-komponenter og de scripts, der står på `CCKWasmProjectDescriptor`. Den genererer `WasmModule.csproj`, kører `dotnet publish` og gemmer `Assets/WasmModule.wasm` på rodobjektets `WasmVMAnchor`. [Buildforløb](build-pipeline.md) gennemgår hvert trin.

## Kilde

| Type | Ansvar |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, begge linkere og tråden til epoketimeren. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registrering via `BindWorld` eller `BindProp` for hver type. |
| `WasmVM` | Store, modulcache, pulje af beregningstid og indsættelse af stubs. |
| `WasmAccessManager` | Referencetabel og opslag af adgangsområder. |
| `WasmScriptingBridge` | Valg af linker efter indholdstype. |

## Se også

[Livscyklus under kørsel](runtime-lifecycle.md) følger et modul fra indlæsning til nedlukning. [Tilladelser](permissions.md) forklarer, hvordan hver binding kontrollerer ejerskab og adgangsområde. [Grænser](limits.md) gennemgår beregningsbudgettet, de ekstra kontroller og kvoterne.
