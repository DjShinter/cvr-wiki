---
title: Arkitektura ng WASM
description: Paano ginagamit ng CVR ang Wasmtime, hinahati ang mga host binding sa world linker at prop linker, at nagpapatakbo ng tig-isang Store sa bawat root ng content.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

Sa bawat session, gumagawa ang CVR ng isang shared na `Engine` ng Wasmtime at dalawang `Linker`, ang world linker at prop linker. Sa world linker ginagawa ang mga instance ng world. Sa prop linker naman ang mga prop at avatar. Pareho ang laman ng dalawang linker maliban sa mga import na para lang sa world. May sariling `Store` at `Instance` ang bawat root ng content na may na-compile na module. Gamit ang mga epoch ng Wasmtime, pinapahinto ang tawag kapag lumampas ito sa compute budget na sinusukat sa millisecond. Basahin ang pahinang ito kung gusto mong malaman kung bakit iba ang epekto ng isang tawag sa prop at sa world, o kung ano mismo ang isang handle.

## Mga layer

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Layer | Laman |
| --- | --- |
| WASM module mo (guest) | Mga import mula sa `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` at `wasi_snapshot_preview1`. Ine-export nito ang `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` at ang mga entry point na `scripting_call_*`. |
| Wasmtime ABI | Mga value na `i32`, `i64`, `f32` at `f64`, pati ang linear memory ng module. |
| `WasmVM` (host, isa sa bawat root ng content) | Ang `Store`, `Module`, `Instance` at `VMData` ng isang world, prop o avatar. |
| World linker at prop linker | Pinupunan ng `BindingManager.BindWorld` at `BindingManager.BindProp`. Nagli-link ang mga world sa una, at ang mga prop at avatar sa pangalawa. |
| `WasmManager` | Ang shared na `Config` at `Engine`, sa pamamagitan ng wrapper na `CVR.Wasmtime`. |

## Mga shared na object sa WasmManager

Hawak ng `WasmManager` ang mga Wasmtime object na ginagamit ng buong process.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

Binubuo ng `Awake()` ang `Config` na naka-enable ang epoch interruption, reference types, multi-value, bulk memory, debug info, SIMD at mga WASM exception. Hindi kailanman ine-enable ang threads. Pagkatapos, ginagawa nito ang `Engine` at ang dalawang linker, nirerehistro ang exception table (`BindingManager.Initialize`), nilalagyan ng mga binding ang bawat linker at pinapatakbo ang `WasmEpochTimer` sa background thread. Sa Windows, ginagawa rin nitong 1 ms ang resolution ng system timer para tumpak ang pagsukat ng budget.

Ang sariling `CVR.Wasmtime` assembly ng CVR (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`) ang wrapper ng Wasmtime. Ang mga native runtime para sa `win-x64` at `android-aarch64` ay nasa `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Ang package na `Wasmtime.Dotnet` 34.0.2 ang kasama sa mga lumang CCK.

## Ang dalawang linker para sa world at prop

Pinupunan ng `WasmScripting.BindingManager` ang mga linker. Kasama rin ang class na ito sa CCK.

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

Parehong mga stub ang pinapatakbo ng `BindProp`, kasama ang `RegisterBindings.RegisterProp` at `BindManualShared`. Sa `BindManualShared` nanggagaling ang `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` at ang mga API ng CVR na nasa parehong linker. Ang mga API na iyon ay Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop at ang mga helper ng WasmUtils.

`WasmScriptingBridge` ang pumipili kung anong linker ang gagamitin ng VM.

| Content | Naglo-load | Linker |
| --- | --- | --- |
| World | `SetupWasmInScene` pagkatapos mag-load ang scene ng world | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (task na naglo-load ng content) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (task na naglo-load ng content) | `WasmManager.PropLinker` |

Ganoon din ang pagpili sa test mode ng CCK editor, batay sa `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Mga nasa world linker lang

| Grupo | Mga miyembro |
| --- | --- |
| Mga binder na kasama nang buo | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Paggawa ng object | `Object.Instantiate*`, `GameObject.AddComponent`, at mga constructor gaya ng `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`, pati `RenderTexture.GetTemporary`, `Sprite.Create` at `AudioClip.Create`. |
| Mga setter ng global na state | Mga setter ng `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, mga setting ng shadow sa `QualitySettings`, `Random.InitState`, pagpaparehistro ng data at link sa `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Direktang pag-render | `Camera.Render*`, mga command buffer ng camera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` / `GetData`. |
| Mga API ng CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Nasa [Saklaw ng mga Binding](api/bindings-surface.mdx) at [Saklaw ng mga Binding ng UnityEngine](api/unity-surface.md) ang listahan para sa bawat type.

Nag-li-link pa rin ang prop o avatar module na nag-i-import ng function na para lang sa world. Ginagawan kasi ng `WasmVM.FillNonLinkedWithEmptyStubs` ng stub ang bawat import ng function na hindi mahanap, at zero ang inilalagay nito sa mga resulta. Walang ginagawa ang tawag at nagbabalik ito ng `0`, `false` o `default`. Kung object ang resulta, handle na `0` ang ibinabalik. `-1` lang ang ibig sabihin ay null, kaya bina-wrap ito ng module bilang object na hindi null. Kaya posibleng magbalik ng object ang tawag na para lang sa world mula sa isang prop, at saka lang mag-error kapag ginamit mo ito.

## Mga binding na awtomatikong ginawa at mano-manong isinulat

May tig-isang class sa `WasmScripting.Bindings.<Namespace>` para sa mga binding ng bawat type ng Unity na awtomatikong ginawa. Nasa `Assembly-CSharp.dll` ang mga ito sa laro at sa CCK. Halimbawa ang `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` at `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Bawat isa ay may method na `BindWorld` at `BindProp`, at isa sa dalawa ang tinatawag ng `WasmScripting.Bindings.RegisterBindings` para sa bawat type.

May mga binding na mano-manong isinulat para sa mga tawag na may espesyal na marshalling o paghihigpit sa access. Nasa mga class ng `WasmScripting.Bindings.Manual` ang mga ito (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Mano-manong isinulat ang lahat ng binding ng CVR (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` at iba pa), at may katumbas na mga kopya ang CCK.

Dumadaan sa mga guard (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) ang mga tawag sa Unity na mas delikado. Nililimitahan ng mga guard ang mga argument sa itinakdang range at vini-validate ang mga ito. Nasa [seksyon ng mga guard sa Mga Limitasyon](limits.md#guards) ang listahan.

Nirerehistro rin ng mga lumang build ang `Legacy2022Links` sa parehong linker para sa compatibility sa Unity 2022. Hindi na ito nirerehistro ng kasalukuyang build ng laro, kaya mapupunta na sa mga stub na walang ginagawa ang mga lumang pangalan ng import. Nasa [Mga API na Hindi Available](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds) ang listahan.

Sumusunod ang mga pangalan ng import sa pattern na `<Type>_<kind>_<Member>_<overload>`, gaya ng `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` at `GameObject_ctor_2`. Gamit ng mga API ng CVR ang import module na `CVR` (`Player_fn_GetUserId_1`). Gamit naman ng mga API ng Unity ang module na kapangalan ng namespace nila (`UnityEngine`, `TMPro`, ...).

## Runtime ng bawat root sa WasmVM

Ang bawat root na may `WasmVMAnchor` ay nagkakaroon ng isang `WasmVM` component (`WasmVM`). Hawak ng VM ang `Module`, na nilo-load mula sa cache sa disk kapag tugma ang hash ng bytes ng module, at ang `Store` na ginawa sa shared na `Engine`. Hawak din nito ang `Instance` na ginawa ng `linker.Instantiate(store, module)`, at ang `VMData` na naglalaman ng `WasmAccessManager`, ng `memory` ng guest, ng mga guest export na `scripting_alloc` at `scripting_raise_exception`, at ng reference pabalik sa VM.

Thread-static ang `VMData.Current`. Binabasa ito ng bawat binding at sine-set ito ng VM bago ang bawat tawag sa guest. Nagti-throw ng `InvalidOperationException` kapag tumakbo ang binding sa ibang thread kaysa sa main thread (`WasmBindingUtils.ThrowIfNotMainThread`).

## Pagpapatigil ng tawag kapag ubos na ang budget

Kinukuwenta ng `WasmVM.StartEpochTimer` ang budget sa millisecond mula sa compute bucket ng VM at tinatawag ang `WasmManager.StartEpochTimer(store, budgetMs)`. Sine-set nito sa 1 ang epoch deadline ng store at ginigising ang timer thread. Kung tumatakbo pa ang tawag sa guest kapag naubos ang budget, tinatawag ng thread ang `Engine.IncrementEpoch()` at nagkakaroon ng trap sa guest. Mas malaki ang bucket ng mga world kaysa sa mga prop at avatar. Nasa [seksyon ng compute budget sa Mga Limitasyon](limits.md#compute-budget) ang mga bilang.

## Mga handle ng object

Tumatawid sa ABI ang mga host object bilang mga 64-bit na handle na ginawa ng `WasmAccessManager`. Index ng slot ang nasa mababang 32 bit, version ang nasa mataas na 32 bit, at `-1` ang null na handle. Itinatala rin sa bawat slot ang saklaw ng object (`Self`, `ExternalContent`, ...) noong ni-wrap ito. Nagti-throw ng `WasmInvalidHandleException` ("Handle ... is stale") kapag gumamit ka ng handle para sa object na na-destroy o napalitan na.

## Ano ang nangyayari sa build

Kapag nag-build ka gamit ang CCK, kinokolekta ng `WasmBuildProcessor` ang bawat `WasmBehaviour` at ang mga script na nakalista sa `CCKWasmProjectDescriptor`. Pagkatapos, ginagawa nito ang `WasmModule.csproj`, pinapatakbo ang `dotnet publish` at inilalagay ang `Assets/WasmModule.wasm` sa `WasmVMAnchor` ng root. Nasa [Build Pipeline](build-pipeline.md) ang bawat hakbang.

## Source

| Type | Saklaw |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, dalawang linker at epoch timer thread. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Pagrehistro ng `BindWorld` / `BindProp` para sa bawat type. |
| `WasmVM` | Store, cache ng module, compute bucket at pagdagdag ng mga stub. |
| `WasmAccessManager` | Table ng mga handle at pagtukoy ng saklaw. |
| `WasmScriptingBridge` | Pagpili ng linker ayon sa uri ng content. |

## Kaugnay na mga pahina

Sinusundan ng [Lifecycle sa Runtime](runtime-lifecycle.md) ang module mula sa pag-load hanggang sa paglilinis nito. Nasa [Mga Pahintulot](permissions.md) ang pagsusuri ng may-ari at saklaw sa loob ng bawat binding, at nasa [Mga Limitasyon](limits.md) ang compute budget, mga guard at mga quota.
