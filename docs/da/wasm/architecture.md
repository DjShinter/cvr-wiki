---
title: Arkitektur
description: CVR's integration af Wasmtime, fordelingen af værtsbindinger mellem verdenslinkeren og proplinkeren samt en separat Store for hvert rodobjekt.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

Ved starten af hver session opretter CVR én fælles `Engine` i Wasmtime og to instanser af `Linker`. Verdensmoduler instansieres via verdenslinkeren, mens props og avatarer bruger proplinkeren, som har de samme importer bortset fra dem, der er forbeholdt verdener. Hvert rodobjekt med et kompileret modul får sin egen `Store` og `Instance`, og Wasmtime bruger epoker til at afbryde kald, der overskrider deres beregningsbudget i millisekunder. Arkitekturen forklarer både, hvorfor et kald kan opføre sig anderledes i en prop end i en verden, og hvad en objektreference repræsenterer.

## Lag i WASM-arkitekturen [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Lag | Indhold |
| --- | --- |
| WASM-modul (gæst) | Importerer funktioner fra `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` og `wasi_snapshot_preview1` og eksporterer `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` og indgangspunkterne `scripting_call_*`. |
| Wasmtimes ABI | Værdier af typerne `i32`, `i64`, `f32` og `f64` samt modulets lineære hukommelse. |
| `WasmVM` (vært, én pr. rodobjekt) | `Store`, `Module`, `Instance` og `VMData` for en verden, en prop eller en avatar. |
| Verdenslinker og proplinker | `BindingManager.BindWorld` og `BindingManager.BindProp` registrerer bindingerne i henholdsvis verdenslinkeren og proplinkeren. Verdener linkes til verdenslinkeren, mens props og avatarer linkes til proplinkeren. |
| `WasmManager` | Giver adgang til den fælles `Config` og `Engine` via wrapperen `CVR.Wasmtime`. |

## Fælles Wasmtime-objekter i WasmManager [#shared-objects-wasmmanager]

De Wasmtime-objekter, som hele processen deler, tilhører `WasmManager`.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` opretter `Config` og slår afbrydelse via epoker, referencetyper, flere returværdier, blokoperationer på hukommelsen, fejlfindingsoplysninger, SIMD og WASM-undtagelser til. Understøttelse af tråde i WASM er altid slået fra. Metoden opretter derefter `Engine` og begge linkere, registrerer undtagelsestabellen (`BindingManager.Initialize`), registrerer bindingerne i hver linker og starter baggrundstråden `WasmEpochTimer`. På Windows sætter metoden også systemtimerens opløsning til 1 ms, så tidsbudgettet måles præcist.

Wrapperen til Wasmtime ligger i CVR's egen assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), og de platformspecifikke kørselsmiljøer til `win-x64` og `android-aarch64` ligger under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Tidligere CCK-versioner kom i stedet med pakken `Wasmtime.Dotnet` 34.0.2.

## Verdenslinkeren og proplinkeren [#two-linkers-world-and-prop]

`WasmScripting.BindingManager` registrerer bindingerne i begge linkere, og CCK bruger den samme klasse.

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

`BindProp` registrerer kun de samme stubbe og kalder `RegisterBindings.RegisterProp` og `BindManualShared`. Gennem `BindManualShared` får begge linkere bindingerne til `Debug.Log*`, `Object.Destroy*` og `GameObject.GetComponent*` samt de fælles CVR-API'er Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop og hjælpefunktionerne i WasmUtils.

`WasmScriptingBridge` vælger linker for hver VM.

| Indholdstype | Indlæsning | Linker |
| --- | --- | --- |
| Verden | `SetupWasmInScene`, når verdenens scene er indlæst | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (som led i indlæsningen af indholdet) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (som led i indlæsningen af indholdet) | `WasmManager.PropLinker` |

Broen sender den valgte linker til `WasmVM.Setup`. CCK's testtilstand i editoren vælger linkeren på samme måde ud fra `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Bindinger forbeholdt verdener [#what-only-the-world-linker-has]

| Gruppe | Medlemmer |
| --- | --- |
| Hele bindingsklasser | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Kompatibilitetsimporterne giver også proplinkeren én overbelastning af `Graphics.DrawMeshInstanced` samt `RenderParams.lightProbeProxyVolume`. |
| Oprettelse af objekter | `Object.Instantiate*`, `GameObject.AddComponent`, konstruktører som `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (alle overbelastninger på nær én) og `new RenderTexture` samt `RenderTexture.GetTemporary`, `Sprite.Create` og `AudioClip.Create`. |
| Ændring af global tilstand | Skrivemetoder for `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skyggeindstillingerne i `QualitySettings`, `Random.InitState`, registrering af data og forbindelser i `NavMesh` samt `NavMeshSurface.BuildNavMesh`. |
| Direkte rendering | `Camera.Render*`, kommandobuffere til kameraer, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` og `GetData`. |
| CVR-API'er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

[Bindingskataloget](api/bindings-surface.mdx) og [UnityEngine-grænsefladen](api/unity-surface.md) viser bindingerne for de enkelte typer.

Et modul til en prop eller en avatar kan stadig linkes, selv om det importerer en funktion, der er forbeholdt verdener, fordi `WasmVM.FillNonLinkedWithEmptyStubs` indsætter en stub for hver funktionsimport uden binding. Kaldet har ingen virkning, og stubben nulstiller resultatet, så det bliver `0`, `false` eller `default`. Hvis kaldet skal returnere et objekt, får modulet referencen `0`. Da kun `-1` betyder null, laver modulet en wrapper, der ikke er null. I en prop kan fejlen derfor først vise sig, når scriptet bruger det returnerede objekt.

## Genererede og håndskrevne bindinger [#generated-and-hand-written-bindings]

De genererede Unity-bindinger ligger i `WasmScripting.Bindings.<Namespace>` i `Assembly-CSharp.dll` i både spillet og CCK. Der er én klasse pr. type, f.eks. `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` og `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Hver klasse har metoderne `BindWorld` og `BindProp`, og `WasmScripting.Bindings.RegisterBindings` vælger mellem dem for hver type.

Når et Unity-kald kræver særlig konvertering og overførsel af data eller en særskilt adgangskontrol, bruges de håndskrevne bindingsklasser i `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks` og `GraphicsBufferLinks`). CVR-bindingerne er alle håndskrevne (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` osv.), og CCK har tilsvarende kopier.

Unity-kald, der kræver ekstra kontrol, går gennem `WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards` og `WasmInputGate`. Klasserne validerer argumenterne og begrænser værdierne til de tilladte intervaller. Se [afsnittet om ekstra kontroller under Grænser](limits.md#guards).

Spillet har også en bindingsklasse til kompatibilitet med Unity 2022, `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, som både `RegisterWorld` og `RegisterProp` kalder til sidst. Linkerne tillader, at klassens definitioner får forrang. Klassen håndterer de ældre importnavne, som CCK-modulet stadig bruger (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` og ca. 130 andre), ved at kalde medlemmerne fra Unity 6. Begge linkere bruger de samme kompatibilitetsbindinger. Se listen under [Kompatibilitetsimporter](api/unity-surface.md#compatibility-imports).

Importerne navngives efter mønstret `<Type>_<kind>_<Member>_<overload>`, som det ses i `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` og `GameObject_ctor_2`. CVR-API'erne bruger importmodulet `CVR` (`Player_fn_GetUserId_1`), mens importmodulerne til Unity-API'erne har navn efter de tilsvarende .NET-navnerum (`UnityEngine`, `TMPro` osv.).

## Kørselsmiljø pr. rodobjekt med WasmVM [#per-root-runtime-wasmvm]

Hvert rodobjekt med et `WasmVMAnchor` får én `WasmVM`-komponent (`WasmVM`). VM'en har et `Module`, som den indlæser fra cachen på disken, hvis hashværdien for modulets byte stemmer overens, og en `Store`, som oprettes på den fælles `Engine`. VM'en har også den `Instance`, som `linker.Instantiate(store, module)` opretter, og en `VMData`, der indeholder `WasmAccessManager`, gæstens `memory`, de eksporterede gæstefunktioner `scripting_alloc` og `scripting_raise_exception` samt en reference tilbage til VM'en.

Det statiske felt `VMData.Current` har en værdi pr. tråd, som VM'en sætter før hvert kald til gæsten, og som alle bindinger læser. Hvis en binding kaldes fra en anden tråd end hovedtråden, kaster den `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Afbrydelse via epoker [#preemption]

`WasmVM.StartEpochTimer` beregner budgettet i millisekunder ud fra VM'ens tidspulje og kalder `WasmManager.StartEpochTimer(store, budgetMs)`, som sætter epokefristen for VM'ens Store til 1 og vækker timertråden. Hvis gæstekaldet stadig kører, når budgettet er opbrugt, kalder timertråden `Engine.IncrementEpoch()`, så Wasmtime afbryder gæstens kørsel med en WASM-trap. Verdener får en større tidspulje end props og avatarer. Se [beregningsbudgettet under Grænser](limits.md#compute-budget) for de konkrete tal.

## Objektreferencer [#object-handles]

Når et værtsobjekt passerer ABI-grænsen, repræsenteres det af en reference på 64 bit, som `WasmAccessManager` opretter. De nederste 32 bit angiver pladsens indeks, og de øverste 32 bit angiver versionsnummeret. Værdien `-1` er nullreferencen. På hver plads registreres også det adgangsområde (`Self`, `ExternalContent` osv.), som objektet havde, da det blev pakket ind. Bruger scriptet en reference, efter at objektet er destrueret eller erstattet, udløser det `WasmInvalidHandleException` ("Handle ... is stale").

## Buildforløbet i CCK [#build-time-summary]

Når et build startes i CCK, samler `WasmBuildProcessor` alle `WasmBehaviour`-komponenter og de scripts, der er angivet på `CCKWasmProjectDescriptor`. Buildprocessoren genererer derefter `WasmModule.csproj`, kører `dotnet publish` og gemmer `Assets/WasmModule.wasm` på rodobjektets `WasmVMAnchor`. De enkelte trin er beskrevet i [Buildforløbet](build-pipeline.md).

## Kilde [#source]

| Type | Opgave |
| --- | --- |
| `WasmManager` | Administrerer `Config`, `Engine`, begge linkere og epoketimerens tråd. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registrerer bindingerne til hver type via `BindWorld` eller `BindProp`. |
| `WasmVM` | Står for Store, modulcache, tidspulje og indsættelse af stubbe. |
| `WasmAccessManager` | Holder styr på referencetabellen og fastlægger adgangsområder. |
| `WasmScriptingBridge` | Vælger linker ud fra indholdstypen. |

## Relaterede sider [#related]

[Kørselsforløbet](runtime-lifecycle.md) følger et modul fra indlæsning til oprydning. [Tilladelser](permissions.md) beskriver, hvordan hver binding kontrollerer ejer og adgangsområde, mens [Grænser](limits.md) gennemgår beregningsbudgettet, de ekstra kontroller og kvoterne.
