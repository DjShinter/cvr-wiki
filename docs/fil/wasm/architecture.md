---
title: Arkitektura ng WASM
description: Pagkakagamit ng Wasmtime sa CVR, paghahati ng mga host binding sa world linker at prop linker, at paggamit ng tig-isang Store sa bawat root ng content.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

Sa bawat session, gumagawa ang CVR ng isang `Engine` ng Wasmtime na ginagamit ng lahat ng module at dalawang `Linker`, ang world linker at prop linker. Sa world linker ginagawa ang mga instance ng world, samantalang sa prop linker ginagawa ang sa mga prop at avatar. Pareho ang laman ng dalawang linker maliban sa mga import na para lamang sa world. May sariling `Store` at `Instance` ang bawat root ng content na may na-compile na module, at ginagamit ang mga epoch ng Wasmtime para ihinto ang tawag kapag lumampas ito sa compute budget na sinusukat sa millisecond. Inilalarawan dito kung bakit maaaring magkaiba ang resulta ng isang tawag sa prop at sa world, at kung ano mismo ang kinakatawan ng isang handle.

## Mga layer ng runtime [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Layer | Nilalaman |
| --- | --- |
| WASM module ng script (guest) | Nag-i-import mula sa `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` at `wasi_snapshot_preview1`. Kabilang sa mga export nito ang `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` at ang mga entry point na `scripting_call_*`. |
| Wasmtime ABI | Mga value na `i32`, `i64`, `f32` at `f64`, kasama ang linear memory ng module. |
| `WasmVM` (host, tig-isa sa bawat root ng content) | Ang `Store`, `Module`, `Instance` at `VMData` ng isang world, prop o avatar. |
| World linker at prop linker | `BindingManager.BindWorld` at `BindingManager.BindProp` ang naglalagay ng mga binding. Sa una nagli-link ang mga world, at sa ikalawa ang mga prop at avatar. |
| `WasmManager` | Ang `Config` at `Engine` na ginagamit ng buong proseso sa pamamagitan ng wrapper na `CVR.Wasmtime`. |

## Mga object ng Wasmtime na hawak ng WasmManager [#shared-objects-wasmmanager]

Ang `WasmManager` ang may hawak sa mga object ng Wasmtime na ginagamit sa buong proseso.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

Ginagawa ng `Awake()` ang `Config` na naka-enable ang epoch interruption, reference types, multi-value, bulk memory, debug info, SIMD at mga WASM exception. Laging naka-disable ang threads. Pagkatapos ay ginagawa nito ang `Engine` at ang dalawang linker, nirerehistro ang exception table (`BindingManager.Initialize`), inilalagay ang mga binding sa bawat linker at sinisimulan ang background thread na `WasmEpochTimer`. Sa Windows, itinatakda rin nito sa 1 ms ang resolution ng system timer para tumpak na masukat ang budget.

Sariling assembly ng CVR ang `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`) na nagsisilbing wrapper ng Wasmtime. Kasama ang mga native runtime para sa `win-x64` at `android-aarch64` sa loob ng `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Sa mga lumang CCK, ang package na `Wasmtime.Dotnet` 34.0.2 ang kasama.

## Mga linker para sa world at prop [#two-linkers-world-and-prop]

Ang `WasmScripting.BindingManager` ang naglalagay ng mga binding sa dalawang linker, at kasama rin sa CCK ang class na ito.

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

Sa `BindProp`, ang pinapatakbo lamang ay ang mga stub ding iyon, `RegisterBindings.RegisterProp` at `BindManualShared`. Mula sa `BindManualShared` ang `Debug.Log*`, `Object.Destroy*` at `GameObject.GetComponent*`, pati ang mga API ng CVR na nasa parehong linker. Kabilang sa mga API na iyon ang Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop at ang mga helper ng WasmUtils.

Itinatakda ng `WasmScriptingBridge` kung aling linker ang gagamitin ng bawat VM.

| Uri ng content | Naglo-load ng module | Linker |
| --- | --- | --- |
| World | `SetupWasmInScene`, kapag tapos nang mag-load ang scene ng world | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (task sa pag-load ng content) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (task sa pag-load ng content) | `WasmManager.PropLinker` |

Ipinapasa ng bridge ang napiling linker sa `WasmVM.Setup`. Sa test mode ng CCK sa editor, pareho ang paraan ng pagpili at batay ito sa `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Mga binding na nasa world linker lamang [#what-only-the-world-linker-has]

| Kategorya | Mga member |
| --- | --- |
| Mga binder na kasama nang buo | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Ibinabalik sa prop linker ng mga import para sa compatibility ang isang overload ng `Graphics.DrawMeshInstanced` at ang `RenderParams.lightProbeProxyVolume`. |
| Paggawa ng mga object | `Object.Instantiate*`, `GameObject.AddComponent` at mga constructor gaya ng `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (lahat ng overload maliban sa isa) at `new RenderTexture`, pati ang `RenderTexture.GetTemporary`, `Sprite.Create` at `AudioClip.Create`. |
| Mga setter para sa global na state | Mga setter ng `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, mga setting ng shadow sa `QualitySettings`, `Random.InitState`, pagpaparehistro ng data at mga link ng `NavMesh`, at `NavMeshSurface.BuildNavMesh`. |
| Direktang pag-render | `Camera.Render*`, mga command buffer ng camera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` at `GraphicsBuffer.SetData` / `GetData`. |
| Mga API ng CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Makikita ang mga listahan para sa bawat type sa [Saklaw ng mga Binding](api/bindings-surface.mdx) at [Saklaw ng mga Binding ng UnityEngine](api/unity-surface.md).

Nakakapag-link pa rin ang prop o avatar module kahit mag-import ito ng function na para lamang sa world, dahil ginagawan ng `WasmVM.FillNonLinkedWithEmptyStubs` ng stub ang bawat import ng function na walang katumbas na binding. Zero ang inilalagay ng stub sa mga resulta, kaya walang epekto ang tawag at nagbabalik ito ng `0`, `false` o `default`. Kung object ang dapat ibalik, handle na `0` ang makukuha. Dahil `-1` lamang ang kumakatawan sa null, ginagawan ito ng module ng wrapper para sa isang object na hindi null. Kaya sa prop, maaaring magbalik ng object ang tawag na para lamang sa world, at saka pa lang mag-error kapag ginamit ang object.

## Mga binding na awtomatikong binuo at direktang isinulat [#generated-and-hand-written-bindings]

Para sa bawat type ng Unity na may awtomatikong binuong binding, may isang class sa `WasmScripting.Bindings.<Namespace>` sa `Assembly-CSharp.dll` ng laro at ng CCK. Kabilang dito ang `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` at `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. May tig-isang method na `BindWorld` at `BindProp` ang bawat class, at isa sa dalawang iyon ang tinatawag ng `WasmScripting.Bindings.RegisterBindings` para sa bawat type.

Direktang isinulat ang mga binding para sa mga tawag na nangangailangan ng espesyal na marshalling o kontrol sa access. Nasa mga class na `WasmScripting.Bindings.Manual` ang mga ito (`DebugLinks`, `ObjectLinks`, `GameObjectLinks` at `GraphicsBufferLinks`). Direktang isinulat din ang lahat ng binding ng CVR (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` at iba pa), at may katumbas na kopya ang bawat isa sa CCK.

Ang mga tawag sa Unity na kailangang bantayan ay dumadaan sa mga guard (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards` at `WasmInputGate`) na sumusuri kung valid ang mga argument at naglilimita sa mga value sa itinakdang range. Nasa [seksiyon tungkol sa mga guard sa Mga limitasyon](limits.md#guards) ang listahan.

May binder din ang laro para sa compatibility sa Unity 2022, ang `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. Huli itong tinatawag ng `RegisterWorld` at `RegisterProp`, at pinapayagan itong palitan ang mga nakarehistrong binding na kapangalan ng mga idinaragdag nito. Pareho ang binder sa dalawang linker. Para sa mga lumang pangalan ng import na ginagamit pa ng CCK module (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` at humigit-kumulang 130 pa), tinatawag nito ang mga katumbas na member sa Unity 6. Nakalista ang mga ito sa [Mga import para sa compatibility](api/unity-surface.md#compatibility-imports).

Ganito ang anyo ng mga pangalan ng import: `<Type>_<kind>_<Member>_<overload>`, gaya ng `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` at `GameObject_ctor_2`. Sa module na `CVR` nag-i-import ang mga API ng CVR (`Player_fn_GetUserId_1`), samantalang ginagamit ng mga API ng Unity ang module na kapangalan ng kani-kanilang namespace (`UnityEngine`, `TMPro`, ...).

## WasmVM bilang runtime ng bawat root [#per-root-runtime-wasmvm]

Sa bawat root na may `WasmVMAnchor`, may isang `WasmVM` component (type na `WasmVM`). Hawak ng VM ang `Module`, na nilo-load mula sa cache sa disk kapag tugma ang hash ng mga byte nito, at ang `Store`, na ginagawa sa shared na `Engine`. Hawak din ng VM ang `Instance` na ginagawa ng `linker.Instantiate(store, module)` at ang `VMData`, na naglalaman ng `WasmAccessManager`, ng `memory` ng guest, ng mga guest export na `scripting_alloc` at `scripting_raise_exception`, at ng reference pabalik sa VM.

Thread-static ang `VMData.Current`. Itinatakda ito ng VM bago ang bawat tawag sa guest at binabasa ito ng bawat binding. Naglalabas ng `InvalidOperationException` ang binding kapag tumakbo ito sa thread na iba sa main thread (`WasmBindingUtils.ThrowIfNotMainThread`).

## Paghinto ng tawag kapag ubos na ang budget [#preemption]

Kinukuwenta ng `WasmVM.StartEpochTimer` ang budget sa millisecond mula sa compute bucket ng bawat VM bago nito tawagin ang `WasmManager.StartEpochTimer(store, budgetMs)`, na nagtatakda sa epoch deadline ng store sa 1 at gumigising sa timer thread. Kung tumatakbo pa ang tawag sa guest pagsapit sa limitasyon, tinatawag ng thread ang `Engine.IncrementEpoch()` at nagkakaroon ng trap sa guest. Mas malaki ang bucket na nakalaan sa mga world kaysa sa mga prop at avatar. Nasa [seksiyon tungkol sa compute budget sa Mga limitasyon](limits.md#compute-budget) ang mga halaga.

## Mga handle ng object [#object-handles]

Sa pagtawid sa ABI, kinakatawan ang mga host object ng 64-bit na handle na ginagawa ng `WasmAccessManager`. Nasa mababang 32 bit ang index ng slot, nasa mataas na 32 bit ang bersiyon, at `-1` ang null na handle. Nakatala rin sa bawat slot ang saklaw ng object (`Self`, `ExternalContent`, ...) noong gawan ito ng wrapper. Naglalabas ng `WasmInvalidHandleException` ("Handle ... is stale") kapag ginamit ang handle ng object na na-destroy o napalitan na.

## Buod ng proseso ng pag-build [#build-time-summary]

Sa pag-build gamit ang CCK, kinokolekta ng `WasmBuildProcessor` ang bawat `WasmBehaviour` at ang mga script na nakalista sa `CCKWasmProjectDescriptor`. Pagkatapos ay binubuo nito ang `WasmModule.csproj`, pinapatakbo ang `dotnet publish` at iniimbak ang `Assets/WasmModule.wasm` sa `WasmVMAnchor` ng root. Nakadetalye ang bawat hakbang sa [Build pipeline ng WASM](build-pipeline.md).

## Pinagmulan [#source]

| Uri | Saklaw |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, parehong linker at ang epoch timer thread. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Pagrehistro ng `BindWorld` / `BindProp` para sa bawat type. |
| `WasmVM` | Store, cache ng module, compute bucket at paglalagay ng mga stub para sa mga nawawalang binding. |
| `WasmAccessManager` | Talaan ng mga handle at pagtukoy ng saklaw. |
| `WasmScriptingBridge` | Pagpili ng linker batay sa uri ng content. |

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Lifecycle ng runtime](runtime-lifecycle.md) ang mga yugto mula sa pag-load ng module hanggang sa paglilinis ng runtime. Tinalakay sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang mga pagsusuri sa may-ari at saklaw sa bawat binding, at nasa [Mga limitasyon](limits.md) ang compute budget, mga guard at mga quota.
