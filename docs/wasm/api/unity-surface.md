---
title: UnityEngine Surface
description: How the Unity and TMPro binders are generated, named, split between the world and prop linkers, access-checked and guarded.
tags: [wasm, api, unity]
---

TL;DR: Each bound Unity type has one generated `<Type>Links` binder class with a `BindWorld` and a `BindProp` method, registered into two separate linkers. World scripts get about 6,970 Unity functions, avatar and prop scripts about 6,640. The difference is object construction, global state, GPU compute and direct rendering, which only worlds get. Every call is scope-checked, and the riskier ones also pass through guard classes that clamp or reject values.

For the full list of bound types, see [Bindings Surface](bindings-surface.mdx). This page explains how that surface works.

## Where the binders live

| Where | Namespace (all in `Assembly-CSharp.dll`) | Contents |
| --- | --- | --- |
| CCK and game | `WasmScripting.Bindings.<Namespace>` (for example `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | one generated binder per type |
| CCK and game | `WasmScripting.Bindings.Manual` | hand-written `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK and game | `WasmScripting` | guard classes |
| Game only | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | compatibility imports |

`WasmScripting.Bindings.RegisterBindings` in the `Bindings/` folder calls every binder. Its header marks it as auto-generated. The CCK copy exists so editor test mode can run scripts, and the game copy is what runs in the client.

## Import modules and names

Unity bindings are defined in WASM import modules named after the .NET namespace:

| Import module | Functions (world linker) |
| --- | --- |
| `UnityEngine` | about 5,110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

The counts are generated functions in the game build. The hand-written binders add a few more (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Function names follow `<Type>_<kind>_<Member>_<overload>`:

| Kind | Example | Meaning |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | property getter |
| `set` | `Transform_set_position_1` | property setter |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | method; the suffix numbers the overloads |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | constructor |

Nested types use an underscore in the type part (`ParticleSystem_MainModule_get_duration_1`). You never write these names. The guest runtime that the CCK downloads (module 0.0.86) wraps them in the normal Unity API.

## Two linkers

`BindingManager` builds the linkers once per session (`BindingManager`):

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

`BindProp` calls `RegisterBindings.RegisterProp` and the shared manual binders only. World content links against `WasmManager.WorldLinker`. Avatars and props both link against `WasmManager.PropLinker` (`WasmScriptingBridge`). So there is no separate avatar surface: an avatar script sees exactly what a prop script sees.

A function that is missing from a linker is not an error at load. Before instantiation, `WasmVM` fills every unresolved import with a stub that returns zeroes. A prop script that calls a world-only function therefore gets `0`, `false`, a zero struct or an empty string and no exception. An object result is handle `0`, which the module wraps as a non-null object that is not the one you asked for, because only `-1` means null. Check the content type before you rely on a world-only call.

## World-only types

Seven binders have an empty `BindProp`: `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` and `AvatarBuilder`. The hand-written `GraphicsBuffer.SetData` / `GetData` are world-only too. The compatibility binder `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, which both linkers register, adds a few of their members back for props: the twelve argument `Graphics.DrawMeshInstanced` overload (ending in `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) and `RenderParams.lightProbeProxyVolume`. Every other `Graphics` call, including the shorter `DrawMeshInstanced` overloads, is a stub in props.

## World-only members

Shared binders still keep some members out of the prop linker. They fall into three groups.

| Group | Members |
| --- | --- |
| Object creation | `Object.Instantiate` (all four overloads) and `GameObject.AddComponent` (hand-written, `BindWorldOnly`) |
| Object creation | Constructors: `GameObject`, `Material`, `Mesh`, `Texture2D` (all but the eight argument overload that ends in `mipmapLimitGroupName`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. `new PhysicMaterial(...)` is bound for props through the compatibility binder. |
| Object creation | Factories: `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Global state | Every `RenderSettings` setter (fog, ambient, skybox, sun, reflections) |
| Global state | `Shader.SetGlobal*` |
| Global state | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global state | `Time.timeScale`, `Random.InitState` |
| Global state | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global state | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global state | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global state | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direct rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, and the `AddCommandBuffer` / `RemoveCommandBuffer` family |
| Direct rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direct rendering | `Texture2D.ReadPixels` |

Reading the same properties (for example `RenderSettings.fogColor` or `Time.timeScale`) works from every content type.

## Access checks

Every generated function resolves its handles and calls `CheckAccess` before it touches Unity:

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

There is no content-type argument any more. The linker already decided what the script can call. The check compares two things:

| Check | Values |
| --- | --- |
| **Scope** of each handle the call touches | `Self` (inside your own content), `ExternalContent` (anything else in the scene, including CVR objects), or `None` (prefab assets, never accessible) |
| **Owner** of the running script | `Self` or `Other` for props, `Any` for worlds |

The generated binders use these masks:

| Member kind | Scope mask | Effect |
| --- | --- | --- |
| Getters and read-only methods | `Self` or `ExternalContent` | You can read anything in the scene except prefab assets, including players and the game's own objects. |
| Setters and mutating methods | `Self` | You can only change objects inside your own content. Object arguments are checked too. |
| Static members | `Self` or `Self` / `ExternalContent` | The target scope is passed as `Any`, so the scope check always passes and only the owner check applies. |

Every generated binder passes owner `Any`. In this game build, `CVRScriptContext` only recognizes `CVRSpawnable` (prop) and `CVRWorld` (world). An avatar root gets owner `None`, which fails even an `Any` owner mask. So avatar scripts are denied on every Unity call that runs `CheckAccess`. See [Permissions](../permissions.md).

A failed check raises `WasmAccessDeniedException` inside the guest with a message such as `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Every binding also throws `InvalidOperationException` if it is called off the main thread.

### Objects returned by raycasts and overlaps

`Physics.Raycast`, `OverlapSphere` and the other queries can return colliders that belong to players, avatars, other props and the game itself. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` gives every live scene object scope `Self` (inside your content) or `ExternalContent` (everything else, including objects tagged `ABI_INTERNAL_OBJECT`), so reading such a collider's `transform`, `gameObject`, `parent` or `position` passes the check in the current game build. The game's enum also declares `GameInternal`, but nothing assigns it. A call does throw when the handle has scope `None` (a prefab asset), when the object has been destroyed since you got the handle (`WasmInvalidHandleException`, stale handle), and when you call a setter on it (scope `Self` required). Checking `WasmUtils.GetScopeContext(obj)` before you walk a hit's hierarchy is cheap insurance against all three; see [Prop Scripting Guide](../prop-scripting.md#raycasting-from-a-prop).

## Guards

Some bindings go through guard classes instead of calling Unity directly. The guards are in the `WasmScripting` namespace (`WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards`, `WasmScripting.WasmInputGate`), and the CCK mirrors them under the `WasmScripting` namespace (Assembly-CSharp.dll).

| Guard | What it enforces |
| --- | --- |
| `WasmTextureGuards` | Texture constructors and `RenderTexture.GetTemporary` reject any dimension above 16384 and any texture over 1 GiB. Uninitialized texture creation (`createUninitialized: true`) throws. Temporaries that a script never released are released on world unload. |
| `WasmShaderGuards` | `Shader.SetGlobal*` only accepts an id from `Shader.PropertyToID` for a name starting with `_CCK`, `_AudioTexture` or `_Udon`. Written globals are reset on world unload. |
| `WasmGlobalStateGuards` | Gravity magnitude is capped at 1000 and must be finite. Shadow distance is clamped to 0..10000 and cascade splits to 0..1. Layer and area indices must be 0..31. NavMesh data, links and agent settings that scripts add are tracked, and `RemoveSettings` only removes settings this world created. |
| `WasmEngineGuards` | `Light.cullingMask` writes drop layers 13 to 15 (mask `57344`). `AudioClip.Create` needs 1 to 8 channels, 1000 to 192000 Hz, and at most 48,000,000 total samples. `AudioSource.PlayClipAtPoint` and `GameObject.AddComponent<AudioSource>` route output to the world audio mixer group. `Destroy` also removes the object from the content's cleanup list. |
| `WasmInputGate` | `Input` reads return `0`, `false` or an empty string while CVR blocks input, for example while a menu has focus. |

On world unload, `WasmGlobalStateGuards.RestoreAll` resets the global state: `Time.timeScale = 1`, gravity back to `(0, -9.81, 0)`, all 2D layer collision masks, the shadow distance and cascades, plus the shader, texture and NavMesh cleanup above.

## Compatibility imports

The game registers `Legacy2022Links.Register` at the end of both `RegisterWorld` and `RegisterProp`, with linker shadowing allowed. It defines about 130 import names from the older Unity 2022 binder, so modules built against the previous surface keep linking. Examples: the `PhysicMaterial_*` names (Unity 6 calls the type `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, older `Physics2D` and `Rigidbody2D` members, and several `TMP_Text` members. This file exists only in the game, not in the CCK.

## Related

[Bindings Surface](bindings-surface.mdx) lists every bound type, with world-only types marked, and [Not Exposed](not-exposed.md) covers what has no binding. [Permissions](../permissions.md) has the scope and owner rules in full, and [CVR Host Functions](cvr-bindings.md) documents the `CVR` import module.
