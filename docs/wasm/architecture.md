---
title: Architecture
description: How CVR embeds Wasmtime, splits host bindings into a world linker and a prop linker, and runs one Store per content root.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
---

TL;DR: CVR creates one shared Wasmtime `Engine` and two `Linker`s per session: a world linker and a prop linker. Worlds instantiate against the world linker; props and avatars instantiate against the prop linker, which simply lacks the world-only imports. Each content root with a compiled module gets its own `Store` and `Instance`. Preemption uses a millisecond compute budget per call, enforced through Wasmtime epochs.

## Layered picture

```text
+---------------------------------------------------------------+
| Guest (WASM module compiled from your C#)                     |
|  imports: "CVR", "UnityEngine", "UnityEngine.UI", "TMPro",    |
|           ..., "env", "wasi_snapshot_preview1"                |
|  exports: _initialize, scripting_initialize,                  |
|           scripting_create_instance, scripting_alloc,         |
|           scripting_raise_exception, scripting_call_*, ...    |
+---------------------------------------------------------------+
                               |
                 Wasmtime ABI (i32 / i64 / f32 / f64, memory)
                               |
+---------------------------------------------------------------+
| Host (CVR client, CVR.Wasmtime wrapper)                       |
|  WasmManager:  Config, Engine (shared)                        |
|                WorldLinker  <- BindingManager.BindWorld       |
|                PropLinker   <- BindingManager.BindProp        |
|  WasmVM (per content root): Store, Module, Instance, VMData   |
+---------------------------------------------------------------+
```

## Shared objects: WasmManager

`WasmManager` owns the process-wide Wasmtime objects:

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` builds the `Config` with epoch interruption, reference types, multi-value, bulk memory, debug info, SIMD and WASM exceptions all enabled. Threads are never enabled. It then creates the `Engine`, both linkers, registers the exception table (`BindingManager.Initialize`), binds each linker, and starts a background `WasmEpochTimer` thread. On Windows it also raises the system timer resolution to 1 ms so the budget timer is accurate.

The Wasmtime wrapper is CVR's own `CVR.Wasmtime` assembly (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), with native runtimes for `win-x64` and `android-aarch64` under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. It replaced the `Wasmtime.Dotnet` 34.0.2 package that older CCKs shipped.

## Two linkers: world and prop

`WasmScripting.BindingManager` (the same class ships in the CCK) fills the linkers:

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

`BindProp` runs the same stubs, `RegisterBindings.RegisterProp` and `BindManualShared`, and nothing else. `BindManualShared` adds `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` and the CVR APIs that both linkers carry: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop and the WasmUtils helpers.

Which linker a VM uses is decided by `WasmScriptingBridge`:

| Content | Loaded by | Linker |
| --- | --- | --- |
| World | `SetupWasmInScene` after the world scene loads | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (content loader task) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (content loader task) | `WasmManager.PropLinker` |

The CCK editor test mode makes the same choice from `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### What only the world linker has

| Group | Members |
| --- | --- |
| Whole binders | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. The compatibility binder gives props back the twelve argument `Graphics.DrawMeshInstanced` overload and `RenderParams.lightProbeProxyVolume`. |
| Object creation | `Object.Instantiate*`, `GameObject.AddComponent`, and constructors such as `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (all but one overload), `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Global state setters | `RenderSettings.*` setters, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, `QualitySettings` shadow settings, `Random.InitState`, `NavMesh` data and link registration, `NavMeshSurface.BuildNavMesh`. |
| Direct rendering | `Camera.Render*`, camera command buffers, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` / `GetData`. |
| CVR APIs | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

The per-type lists are on [Bindings Surface](api/bindings-surface.mdx) and [UnityEngine Surface](api/unity-surface.md).

A prop or avatar module that imports a world-only function still links: `WasmVM.FillNonLinkedWithEmptyStubs` defines every unresolved function import as a stub that zeroes its results. The call does nothing and returns `0`, `false` or `default`. An object result is handle `0`, which the module wraps as a non-null object, because only `-1` means null.

## Generated and hand-written bindings

**Generated Unity bindings** are one class per type in `WasmScripting.Bindings.<Namespace>` (`Assembly-CSharp.dll`, in the game and the CCK): `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks`, `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Each has a `BindWorld` and a `BindProp` method, and `WasmScripting.Bindings.RegisterBindings` calls one or the other for every type.

**Manual Unity bindings** cover calls that need special marshalling or gating: the `WasmScripting.Bindings.Manual` classes (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). **CVR bindings** are hand-written: `WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` and so on, with matching copies in the CCK.

**Guards** (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) wrap risky Unity calls with clamps and validation. See [Limits](limits.md#guards).

For **legacy names**, the game also registers `Legacy2022Links` into both linkers, so a few import names from older generated bindings keep resolving.

Import naming follows `<Type>_<kind>_<Member>_<overload>`: `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1`, `GameObject_ctor_2`. CVR APIs use the import module `CVR` (`Player_fn_GetUserId_1`); Unity APIs use a module named after their namespace (`UnityEngine`, `TMPro`, ...).

## Per-root runtime: WasmVM

Each root carrying a `WasmVMAnchor` gets one `WasmVM` component (`WasmVM`). It owns a `Module`, loaded from the on-disk cache when the module bytes hash matches, and a `Store` created on the shared `Engine`. It also owns an `Instance` produced by `linker.Instantiate(store, module)` and a `VMData` with the `WasmAccessManager`, the guest `memory`, the guest `scripting_alloc` and `scripting_raise_exception` exports, and a back-reference to the VM.

`VMData.Current` is a thread-static that every binding reads, and the VM sets it before each call into the guest. Bindings throw `InvalidOperationException` when they run off the main thread (`WasmBindingUtils.ThrowIfNotMainThread`).

## Preemption

`WasmVM.StartEpochTimer` computes a budget in milliseconds from a per-VM compute bucket, then calls `WasmManager.StartEpochTimer(store, budgetMs)`. That sets the store's epoch deadline to 1 and wakes the timer thread. If the guest call is still running when the budget elapses, the thread calls `Engine.IncrementEpoch()` and the guest traps. Worlds get a larger bucket than props and avatars. The numbers are on [Limits](limits.md#compute-budget).

## Object handles

Host objects cross the ABI as 64-bit handles built by `WasmAccessManager`: the low 32 bits are a slot index and the high 32 bits a version. `-1` is the null handle. Each slot also records the object's scope (`Self`, `ExternalContent`, ...) at the time it was wrapped. A handle to a destroyed or replaced object fails with `WasmInvalidHandleException` ("Handle ... is stale").

## Build-time summary

At CCK build, `WasmBuildProcessor` collects every `WasmBehaviour` and the scripts listed on `CCKWasmProjectDescriptor`, generates `WasmModule.csproj`, runs `dotnet publish`, and stores `Assets/WasmModule.wasm` on the root's `WasmVMAnchor`. Details: [Build Pipeline](build-pipeline.md).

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

[Runtime Lifecycle](runtime-lifecycle.md) describes the call flow from load to teardown, [Permissions](permissions.md) the owner and scope checks inside each binding, and [Limits](limits.md) the compute budget, guards and quotas.
