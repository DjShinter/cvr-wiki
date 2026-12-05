---
title: Arkitektur
description: Slik bygger CVR inn Wasmtime, fordeler vertsbindingene mellom en verdenslenker og en rekvisittlenker og bruker én Store per innholdsrot.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

For hver økt oppretter CVR én felles Wasmtime-`Engine` og to `Linker`-objekter, en verdenslenker og en rekvisittlenker. Verdener instansieres med verdenslenkeren. Rekvisitter og avatarer instansieres med rekvisittlenkeren, som inneholder de samme bindingene bortsett fra importene som bare er for verdener. Hver innholdsrot med en kompilert modul får sin egen `Store` og `Instance`. Hvis et kall overskrider beregningsbudsjettet i millisekunder, avbryter Wasmtime det ved hjelp av epoker. Her ser du hvorfor et kall kan oppføre seg ulikt i en verden og en rekvisitt, og hva et håndtak inneholder.

## Lag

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
| WASM-modulen din (gjesten) | Importer fra `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` og `wasi_snapshot_preview1`. Eksporterer `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` og inngangspunktene `scripting_call_*`. |
| Wasmtime ABI | Verdier av typene `i32`, `i64`, `f32` og `f64`, samt modulens lineære minne. |
| `WasmVM` (vert, én per innholdsrot) | `Store`, `Module`, `Instance` og `VMData` for én verden, rekvisitt eller avatar. |
| Verdenslenker og rekvisittlenker | Fylles av `BindingManager.BindWorld` og `BindingManager.BindProp`. Verdener bruker den første lenkeren, rekvisitter og avatarer den andre. |
| `WasmManager` | Felles `Config` og `Engine` via innpakningen `CVR.Wasmtime`. |

## Felles objekter i WasmManager

`WasmManager` eier Wasmtime-objektene som hele prosessen deler.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` oppretter `Config` med epokeavbrudd, referansetyper, flere returverdier, blokkoperasjoner på minne, feilsøkingsinformasjon, SIMD og WASM-unntak aktivert. Trådstøtte i WASM er alltid slått av. Deretter oppretter metoden `Engine` og begge lenkerne, registrerer unntakstabellen (`BindingManager.Initialize`), fyller lenkerne og starter `WasmEpochTimer` i en bakgrunnstråd. På Windows setter metoden også systemets tidsoppløsning til 1 ms, slik at tidsmålingen av beregningsbudsjettet blir presis.

CVR bruker sin egen Wasmtime-innpakning i assemblyen `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Plattformspesifikke kjøremiljøer for `win-x64` og `android-aarch64` ligger under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Eldre CCK-versjoner brukte pakken `Wasmtime.Dotnet` 34.0.2.

## Verdenslenkeren og rekvisittlenkeren

`WasmScripting.BindingManager` fyller lenkerne. Den samme klassen følger med CCK.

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

`BindProp` registrerer bare de samme stubbene og kaller `RegisterBindings.RegisterProp` og `BindManualShared`. `BindManualShared` legger til `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` og CVR-API-ene som begge lenkerne har. Det gjelder Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop og hjelpefunksjonene i WasmUtils.

`WasmScriptingBridge` velger hvilken lenker den virtuelle maskinen bruker.

| Innhold | Lastes inn av | Lenker |
| --- | --- | --- |
| Verden | `SetupWasmInScene` etter at verdensscenen er lastet inn | `WasmManager.WorldLinker` |
| Rekvisitt | `SetupWasmOnGameObject` (oppgave i innholdslasteren) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (oppgave i innholdslasteren) | `WasmManager.PropLinker` |

Testmodusen i CCK-editoren gjør det samme valget ut fra `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Bindinger som bare finnes i verdenslenkeren

| Gruppe | Medlemmer |
| --- | --- |
| Hele bindingsklasser | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Objektoppretting | `Object.Instantiate*`, `GameObject.AddComponent`, konstruktører som `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` og `new RenderTexture`, samt `RenderTexture.GetTemporary`, `Sprite.Create` og `AudioClip.Create`. |
| Settere for global tilstand | Setterne i `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skyggeinnstillingene i `QualitySettings`, `Random.InitState`, registrering av `NavMesh`-data og -forbindelser, `NavMeshSurface.BuildNavMesh`. |
| Direkte gjengivelse | `Camera.Render*`, kommandobuffere for kameraer, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` og `GetData`. |
| CVR-API-er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Se [Bindingsoversikt](api/bindings-surface.mdx) og [Oversikt over UnityEngine](api/unity-surface.md) for lister per type.

En rekvisitt- eller avatarmodul kan fortsatt lenkes når den importerer en funksjon som bare finnes i verdenslenkeren. `WasmVM.FillNonLinkedWithEmptyStubs` gir hver funksjonsimport uten binding en stub som nullstiller resultatet. Kallet gjør ingenting og returnerer `0`, `false` eller `default`. Hvis resultatet er et objekt, får du håndtaket `0`. Bare `-1` betyr null, så modulen pakker håndtaket inn som et objekt som ikke er null. Hvis du bruker et slikt kall i en rekvisitt, kan du derfor få et objekt som først gir feil når du bruker det senere.

## Genererte og håndskrevne bindinger

De genererte Unity-bindingene har én klasse per type i `WasmScripting.Bindings.<Namespace>`, i `Assembly-CSharp.dll` både i spillet og i CCK. Eksempler er `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` og `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Hver klasse har metodene `BindWorld` og `BindProp`, og `WasmScripting.Bindings.RegisterBindings` kaller én av dem for hver type.

Kall som trenger særskilt konvertering av data eller egne tilgangsvilkår, har håndskrevne bindinger i klassene i `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). CVR-bindingene er alle håndskrevne (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` og så videre) og har tilsvarende kopier i CCK.

Unity-kall som kan få uønskede følger, går gjennom vaktklasser (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) som validerer argumentene og holder verdiene innenfor bestemte grenser. Se [vaktklassene under Begrensninger](limits.md#guards).

Tidligere spillbygg registrerte også en bindingsklasse for kompatibilitet med Unity 2022, `Legacy2022Links`, i begge lenkerne. Gjeldende spillbygg registrerer den ikke, så de eldre importnavnene kobles nå til tomme stubber. Se listen i [API-er som ikke er tilgjengelige](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Importnavn følger mønsteret `<Type>_<kind>_<Member>_<overload>`, for eksempel `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` og `GameObject_ctor_2`. CVR-API-ene bruker importmodulen `CVR` (`Player_fn_GetUserId_1`). Unity-API-ene bruker en modul med samme navn som navnerommet (`UnityEngine`, `TMPro`, ...).

## Kjøremiljø per innholdsrot i WasmVM

Hvert rotobjekt med et `WasmVMAnchor` får én `WasmVM`-komponent (`WasmVM`). Den virtuelle maskinen eier en `Module`, som lastes fra hurtigbufferen på disk når hashverdien til moduldataene samsvarer, og en `Store` som opprettes på den felles `Engine`. Den eier også `Instance` som `linker.Instantiate(store, module)` oppretter, og en `VMData` som inneholder `WasmAccessManager`, gjestens `memory`, gjesteeksportene `scripting_alloc` og `scripting_raise_exception` og en referanse tilbake til den virtuelle maskinen.

`VMData.Current` er en trådlokal statisk variabel som alle bindinger leser. Den virtuelle maskinen setter den før hvert kall til gjesten. En binding som kjøres utenfor hovedtråden, kaster `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Avbrudd ved tidsgrensen

`WasmVM.StartEpochTimer` beregner et budsjett i millisekunder fra beregningspotten til den virtuelle maskinen. Så kaller metoden `WasmManager.StartEpochTimer(store, budgetMs)`, som setter epokefristen for lageret til 1 og vekker tråden som holder styr på tiden. Hvis gjestekallet fortsatt kjører når budsjettet er brukt opp, kaller tråden `Engine.IncrementEpoch()`, og kjøringen i gjesten avbrytes. Verdener får en større pott enn rekvisitter og avatarer. Se tallene under [beregningsbudsjett i Begrensninger](limits.md#compute-budget).

## Objekthåndtak

Vertsobjekter krysser ABI-grensen som 64-biters håndtak opprettet av `WasmAccessManager`. De nederste 32 bitene er en plassindeks, de øverste 32 er en versjon, og `-1` er nullhåndtaket. Hver plass lagrer også objektets tilgangsområde (`Self`, `ExternalContent`, ...) slik det var da objektet ble pakket inn. Hvis du bruker et håndtak til et objekt som er ødelagt eller erstattet, får du `WasmInvalidHandleException` («Handle ... is stale»).

## Hva CCK gjør når du bygger

Når du bygger med CCK, samler `WasmBuildProcessor` inn alle `WasmBehaviour`-komponentene og skriptene som er oppført i `CCKWasmProjectDescriptor`, genererer `WasmModule.csproj`, kjører `dotnet publish` og lagrer `Assets/WasmModule.wasm` på rotobjektets `WasmVMAnchor`. [Byggeprosessen](build-pipeline.md) går gjennom hvert trinn.

## Kilde

| Type | Innhold |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, begge lenkerne og tråden som styrer epokeavbrudd. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registrering av `BindWorld` og `BindProp` per type. |
| `WasmVM` | Lager, modulbuffer, beregningspott og utfylling med stubber. |
| `WasmAccessManager` | Håndtakstabell og oppslag av tilgangsområde. |
| `WasmScriptingBridge` | Valg av lenker per innholdstype. |

## Relatert

[Livsløp ved kjøring](runtime-lifecycle.md) følger en modul fra innlasting til opprydding. [Tillatelser](permissions.md) forklarer hvordan hver binding sjekker eier og tilgangsområde, og [Begrensninger](limits.md) dekker beregningsbudsjett, vaktklasser og kvoter.
