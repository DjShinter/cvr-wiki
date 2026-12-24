---
title: Architecture
description: How CVR embeds Wasmtime, splits host bindings into a world linker and a prop linker, and runs one Store per content root.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
---

Each session, CVR creates one shared Wasmtime `Engine` and two `Linker`s, a world linker and a prop linker. Worlds instantiate against the world linker. Props and avatars instantiate against the prop linker, which is the same thing minus the world-only imports. Every content root with a compiled module gets its own `Store` and `Instance`, and a call that runs past its millisecond compute budget is stopped through Wasmtime epochs. Read this page if you want to know why a call behaves differently in a prop than in a world, or what a handle actually is.

## Layers

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Layer | What it holds |
| --- | --- |
| Your WASM module (guest) | Imports from `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` and `wasi_snapshot_preview1`. Exports `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` and the `scripting_call_*` entry points. |
| Wasmtime ABI | `i32`, `i64`, `f32` and `f64` values plus the module's linear memory. |
| `WasmVM` (host, one per content root) | The `Store`, `Module`, `Instance` and `VMData` of one world, prop or avatar. |
| World and prop linkers | Filled by `BindingManager.BindWorld` and `BindingManager.BindProp`. Worlds link against the first, props and avatars against the second. |
| `WasmManager` | The shared `Config` and `Engine`, through the `CVR.Wasmtime` wrapper. |

## Shared objects: WasmManager

`WasmManager` owns the Wasmtime objects that the whole process shares.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` builds the `Config` with epoch interruption, reference types, multi-value, bulk memory, debug info, SIMD and WASM exceptions enabled; threads are never enabled. It then creates the `Engine` and both linkers, registers the exception table (`BindingManager.Initialize`), binds each linker and starts a background `WasmEpochTimer` thread. On Windows it also raises the system timer resolution to 1 ms so the budget timer is accurate.

The Wasmtime wrapper is CVR's own `CVR.Wasmtime` assembly (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), with native runtimes for `win-x64` and `android-aarch64` under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Older CCKs shipped the `Wasmtime.Dotnet` 34.0.2 package instead.

## Two linkers: world and prop

`WasmScripting.BindingManager` fills the linkers, and the same class ships in the CCK.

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

`BindProp` runs only the same stubs, `RegisterBindings.RegisterProp` and `BindManualShared`. `BindManualShared` is where `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` and the CVR APIs that both linkers carry come from. Those CVR APIs are Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop and the WasmUtils helpers.

`WasmScriptingBridge` decides which linker a VM uses.

| Content | Loaded by | Linker |
| --- | --- | --- |
| World | `SetupWasmInScene` after the world scene loads | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (content loader task) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (content loader task) | `WasmManager.PropLinker` |

The bridge passes the chosen linker into `WasmVM.Setup`. The CCK editor test mode makes the same choice from `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### What only the world linker has

| Group | Members |
| --- | --- |
| Whole binders | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. The compatibility imports put one `Graphics.DrawMeshInstanced` overload and `RenderParams.lightProbeProxyVolume` back into the prop linker. |
| Object creation | `Object.Instantiate*`, `GameObject.AddComponent`, and constructors such as `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (all but one overload), `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Global state setters | `RenderSettings.*` setters, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, `QualitySettings` shadow settings, `Random.InitState`, `NavMesh` data and link registration, `NavMeshSurface.BuildNavMesh`. |
| Direct rendering | `Camera.Render*`, camera command buffers, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` / `GetData`. |
| CVR APIs | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

:::note[Coming in public-nightly]
Since build 27458709 (2026-12-17), the `AudioSource.priority` and `AudioSource.spatialize` setters are world-only too, and `AudioSource.SetSpatializerFloat` is gone from both linkers. In a prop or avatar those setters do nothing, and `SetSpatializerFloat` returns `false` everywhere.
:::

The per-type lists are on [Bindings Surface](api/bindings-surface.mdx) and [UnityEngine Surface](api/unity-surface.md).

A prop or avatar module that imports a world-only function still links, because `WasmVM.FillNonLinkedWithEmptyStubs` defines every unresolved function import as a stub that zeroes its results. The call does nothing and returns `0`, `false` or `default`. An object result comes back as handle `0`, and since only `-1` means null, the module wraps it as a non-null object. That is why a world-only call in a prop can hand you an object that only fails later.

## Generated and hand-written bindings

The generated Unity bindings are one class per type in `WasmScripting.Bindings.<Namespace>`, in `Assembly-CSharp.dll` of both the game and the CCK. Examples are `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` and `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Each has a `BindWorld` and a `BindProp` method, and `WasmScripting.Bindings.RegisterBindings` calls one or the other for every type.

Calls that need special marshalling or gating have manual bindings instead, in the `WasmScripting.Bindings.Manual` classes (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). The CVR bindings are all hand-written (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` and so on), with matching copies in the CCK.

Risky Unity calls are wrapped by guards (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) that clamp and validate their arguments. The [guards section of Limits](limits.md#guards) lists them.

The game also has a Unity 2022 compatibility binder, `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, that `RegisterWorld` and `RegisterProp` both call last, with linker shadowing allowed. It answers the older import names the CCK module still uses (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` and about 130 more) by calling the Unity 6 members, and it is the same in both linkers. [Compatibility imports](api/unity-surface.md#compatibility-imports) lists them.

Import names follow the pattern `<Type>_<kind>_<Member>_<overload>`, as in `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` and `GameObject_ctor_2`. CVR APIs use the import module `CVR` (`Player_fn_GetUserId_1`), and Unity APIs use a module named after their namespace (`UnityEngine`, `TMPro`, ...).

## Per-root runtime: WasmVM

Each root carrying a `WasmVMAnchor` gets one `WasmVM` component (`WasmVM`). The VM owns a `Module`, loaded from the on-disk cache when the hash of the module bytes matches, and a `Store` created on the shared `Engine`. It also owns the `Instance` that `linker.Instantiate(store, module)` produces, and a `VMData` holding the `WasmAccessManager`, the guest `memory`, the guest's `scripting_alloc` and `scripting_raise_exception` exports, and a back-reference to the VM.

`VMData.Current` is a thread-static that every binding reads, and the VM sets it before each call into the guest. A binding that runs off the main thread throws `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Preemption

`WasmVM.StartEpochTimer` works out a budget in milliseconds from a per-VM compute bucket and calls `WasmManager.StartEpochTimer(store, budgetMs)`, which sets the store's epoch deadline to 1 and wakes the timer thread. If the guest call is still running when the budget runs out, the thread calls `Engine.IncrementEpoch()` and the guest traps. Worlds get a larger bucket than props and avatars; the numbers are in the [compute budget section of Limits](limits.md#compute-budget).

## Object handles

Host objects cross the ABI as 64-bit handles built by `WasmAccessManager`. The low 32 bits are a slot index, the high 32 bits are a version, and `-1` is the null handle. Each slot also records the object's scope (`Self`, `ExternalContent`, ...) as it was when the object was wrapped. Using a handle to a destroyed or replaced object fails with `WasmInvalidHandleException` ("Handle ... is stale").

## Build-time summary

When you build with the CCK, `WasmBuildProcessor` collects every `WasmBehaviour` and the scripts listed on `CCKWasmProjectDescriptor`, generates `WasmModule.csproj`, runs `dotnet publish` and stores `Assets/WasmModule.wasm` on the root's `WasmVMAnchor`. [Build Pipeline](build-pipeline.md) goes through each step.

## Source

| Type | Covers |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, both linkers, epoch timer thread. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Per-type `BindWorld` / `BindProp` registration. |
| `WasmVM` | Store, module cache, compute bucket, stub filling. |
| `WasmAccessManager` | Handle table and scope resolution. |
| `WasmScriptingBridge` | Linker choice per content type. |

## Related

[Runtime Lifecycle](runtime-lifecycle.md) follows a module from load to teardown, [Permissions](permissions.md) explains the owner and scope checks inside each binding, and [Limits](limits.md) has the compute budget, guards and quotas.
