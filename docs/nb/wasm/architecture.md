---
title: Arkitektur
description: Wasmtime i CVR, fordeling av vertsbindinger mellom verdenslenkeren og proplenkeren og bruk av ett Wasmtime-lager per rotobjekt.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

For hver økt oppretter CVR én felles Wasmtime-`Engine` og to `Linker`-objekter. CVR instansierer verdener med verdenslenkeren og bruker proplenkeren for propper og avatarer. Proplenkeren har de samme bindingene, med unntak av importene som er forbeholdt verdener. Hvert rotobjekt med en kompilert modul får sin egen `Store` og `Instance`, og Wasmtime bruker epoker til å avbryte kall som går over beregningsbudsjettet målt i millisekunder. Denne arkitekturen forklarer hvorfor samme kall kan oppføre seg ulikt i en prop og en verden, og hva skriptet får når det mottar et håndtak.

## Lag [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Lag | Innhold |
| --- | --- |
| WASM-modulen (gjesten) | Modulen importerer fra `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` og `wasi_snapshot_preview1` og eksporterer `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` og inngangspunktene `scripting_call_*`. |
| Wasmtimes ABI | Verdier av typene `i32`, `i64`, `f32` og `f64` og modulens lineære minne. |
| `WasmVM` (vert, én per rotobjekt) | `Store`, `Module`, `Instance` og `VMData` for en enkelt verden, prop eller avatar. |
| Verdenslenker og proplenker | `BindingManager.BindWorld` registrerer bindingene for verdener, mens `BindingManager.BindProp` registrerer dem for propper og avatarer. |
| `WasmManager` | Felles `Config` og `Engine`, tilgjengelige gjennom innpakningen `CVR.Wasmtime`. |

## Felles objekter i WasmManager [#shared-objects-wasmmanager]

`WasmManager` eier Wasmtime-objektene som er felles for hele prosessen.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` oppretter `Config` med støtte for epokeavbrudd, referansetyper, flere returverdier, blokkoperasjoner på minne, feilsøkingsinformasjon, SIMD og WASM-unntak. Trådstøtten i WASM er alltid av. Metoden oppretter så `Engine` og de to lenkerne, registrerer unntakstabellen (`BindingManager.Initialize`), legger inn bindingene i hver lenker og starter bakgrunnstråden `WasmEpochTimer`. På Windows setter metoden også systemets tidsoppløsning til 1 ms slik at tråden kan måle beregningstiden presist.

CVR har sin egen innpakning for Wasmtime i `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), med plattformspesifikke kjøremiljøer for `win-x64` og `android-aarch64` under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Med eldre CCK-versjoner fulgte i stedet pakken `Wasmtime.Dotnet` 34.0.2.

## Verdenslenkeren og proplenkeren [#two-linkers-world-and-prop]

`WasmScripting.BindingManager`, som også følger med CCK, registrerer bindingene i de to lenkerne.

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

`BindProp` nøyer seg med å registrere de samme stubbene og kalle `RegisterBindings.RegisterProp` og `BindManualShared`. Fra `BindManualShared` får begge lenkerne `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` og de felles CVR-API-ene. Det omfatter Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop og hjelpefunksjonene i WasmUtils.

`WasmScriptingBridge` velger lenker for den virtuelle maskinen ut fra innholdstypen.

| Innhold | Lastes inn av | Lenker |
| --- | --- | --- |
| Verden | `SetupWasmInScene` etter at spillet har lastet inn scenen for verdenen | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` som del av innholdslastingen | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` som del av innholdslastingen | `WasmManager.PropLinker` |

`WasmScriptingBridge` sender den valgte lenkeren til `WasmVM.Setup`. I testmodus i Unity-editoren bruker CCK `CVRAssetInfo.type` til å velge lenker på samme måte (`WasmScripting.WasmVM`).

### Bindinger forbeholdt verdenslenkeren [#what-only-the-world-linker-has]

| Gruppe | Medlemmer |
| --- | --- |
| Hele bindingsklasser | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Kompatibilitetsimportene gir proplenkeren igjen tilgang til én overlastet variant av `Graphics.DrawMeshInstanced` og til `RenderParams.lightProbeProxyVolume`. |
| Objektoppretting | `Object.Instantiate*`, `GameObject.AddComponent`, konstruktører som `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (alle overlastede varianter unntatt én) og `new RenderTexture`, samt `RenderTexture.GetTemporary`, `Sprite.Create` og `AudioClip.Create`. |
| Endringer i global tilstand | Settere i `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skyggeinnstillinger i `QualitySettings`, `Random.InitState`, registrering av data og forbindelser i `NavMesh` og `NavMeshSurface.BuildNavMesh`. |
| Direkte gjengivelse | `Camera.Render*`, kameraets kommandobuffere, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` og `GetData`. |
| CVR-API-er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

[Bindingsoversikten](api/bindings-surface.mdx) og [Bindinger for UnityEngine og TMPro](api/unity-surface.md) viser hva som er tilgjengelig for hver type.

En prop- eller avatarmodul kan lenkes selv om den importerer en funksjon som er forbeholdt verdenslenkeren. Det skyldes at `WasmVM.FillNonLinkedWithEmptyStubs` gir hver funksjonsimport uten binding en stub som returnerer `0`, `false` eller `default` uten å gjøre noe. Hvis kallet skal returnere et objekt, får modulen håndtaket `0`. Siden bare `-1` betyr null, pakker modulen inn håndtaket som et objekt. Et slikt kall fra en prop kan derfor gi skriptet et tilsynelatende gyldig objekt som først gir feil når skriptet prøver å bruke det.

## Genererte og håndskrevne bindinger [#generated-and-hand-written-bindings]

For hver Unity-type med bindinger finnes det én generert klasse i `WasmScripting.Bindings.<Namespace>`, i `Assembly-CSharp.dll` både i spillet og i CCK. Det gjelder for eksempel `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` og `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Hver klasse har metodene `BindWorld` og `BindProp`, og `WasmScripting.Bindings.RegisterBindings` velger hvilken av dem som skal kalles for hver type.

Når et kall krever særskilt klargjøring av data for overføring eller egne tilgangsregler, ligger bindingen i en av de håndskrevne klassene i `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Alle CVR-bindingene er håndskrevne (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` og flere), og CCK har tilsvarende kopier.

Unity-kall med større risiko går via vaktklasser (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) som validerer argumentene og justerer verdier til de tillatte grensene. Se [vaktklassene under Begrensninger](limits.md#guards).

Spillet har også en kompatibilitetsklasse for Unity 2022, `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. Både `RegisterWorld` og `RegisterProp` kaller den til slutt og lar den overstyre eksisterende bindinger. Klassen har samme virkemåte i begge lenkerne. Den håndterer de eldre importnavnene som CCK-modulen fortsatt bruker (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` og rundt 130 andre) ved å kalle de tilsvarende medlemmene i Unity 6. Se [Kompatibilitetsimporter](api/unity-surface.md#compatibility-imports) for hele listen.

Importene har navn på formen `<Type>_<kind>_<Member>_<overload>`, som i `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` og `GameObject_ctor_2`. CVR-API-ene bruker importmodulen `CVR` (`Player_fn_GetUserId_1`), mens Unity-API-ene bruker moduler oppkalt etter sine respektive navnerom (`UnityEngine`, `TMPro`, ...).

## WasmVM som kjøremiljø for hvert rotobjekt [#per-root-runtime-wasmvm]

Hvert rotobjekt med en `WasmVMAnchor`-komponent får én `WasmVM`-komponent (`WasmVM`). Den virtuelle maskinen eier en `Module`, som den henter fra mellomlageret på disk hvis hashverdien for modulens byte samsvarer, og en `Store` som opprettes på den felles `Engine`. Til maskinen hører også en `Instance` fra `linker.Instantiate(store, module)` og en `VMData` med `WasmAccessManager`, gjestens `memory`, gjesteeksportene `scripting_alloc` og `scripting_raise_exception` og en referanse tilbake til maskinen.

Før hvert kall til gjesten setter den virtuelle maskinen `VMData.Current`, en trådlokal statisk variabel som alle bindingene leser. Ved kall utenfor hovedtråden kaster bindingen `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Avbrudd ved overskredet beregningsbudsjett [#preemption]

`WasmVM.StartEpochTimer` beregner tidsbudsjettet i millisekunder ut fra beregningspotten til den virtuelle maskinen og kaller `WasmManager.StartEpochTimer(store, budgetMs)`. Det setter epokefristen for Wasmtime-lageret til 1 og vekker tråden som følger med på tiden. Hvis gjestekallet fortsatt kjører når tiden er ute, kaller tråden `Engine.IncrementEpoch()`, slik at kjøringen i gjesten avbrytes. Verdener får en større beregningspott enn propper og avatarer. De konkrete verdiene står under [beregningsbudsjett i Begrensninger](limits.md#compute-budget).

## Objekthåndtak [#object-handles]

Vertsobjekter passerer ABI-grensen som 64-biters håndtak som `WasmAccessManager` oppretter. De 32 laveste bitene angir en indeks i håndtakstabellen, og de 32 høyeste angir en versjon. Verdien `-1` er nullhåndtaket. På hver plass i tabellen ligger også tilgangsområdet (`Self`, `ExternalContent`, ...) som objektet hadde da det ble pakket inn. Hvis skriptet bruker et håndtak til et objekt som siden er destruert eller erstattet, får det `WasmInvalidHandleException` («Handle ... is stale»).

## Bygging med CCK [#build-time-summary]

Under bygging samler `WasmBuildProcessor` inn alle `WasmBehaviour`-komponenter og alle skript som står oppført i `CCKWasmProjectDescriptor`. Deretter genererer prosessoren `WasmModule.csproj`, kjører `dotnet publish` og lagrer `Assets/WasmModule.wasm` på rotobjektets `WasmVMAnchor`. [Byggeprosessen](build-pipeline.md) beskriver hvert trinn.

## Kilde [#source]

| Type | Innhold |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, begge lenkerne og tråden som tar tiden for epokeavbrudd. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registrering via `BindWorld` og `BindProp` for hver type. |
| `WasmVM` | Wasmtime-lageret, mellomlageret for moduler, beregningspotten og stubbene for import uten binding. |
| `WasmAccessManager` | Tabellen over håndtak og oppslag av objektenes tilgangsområder. |
| `WasmScriptingBridge` | Valg av lenker etter innholdstype. |

## Relaterte sider [#related]

[Livssyklusen til skript](runtime-lifecycle.md) følger en modul fra innlasting til opprydding. [Tillatelser](permissions.md) forklarer hvordan hver binding kontrollerer eier og tilgangsområde, og [Begrensninger](limits.md) beskriver beregningsbudsjett, vaktklasser og kvoter.
