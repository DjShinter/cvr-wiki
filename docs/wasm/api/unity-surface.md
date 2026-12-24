---
title: UnityEngine Surface
description: How the game generates and names the Unity and TMPro bindings, which ones only world scripts get, and how access checks and guards limit them.
tags: [wasm, api, unity]
---

When your script touches a Unity type, the call goes through a generated binder: each bound type has one `<Type>Links` class with a `BindWorld` and a `BindProp` method, registered into two separate linkers. World scripts get about 7,100 Unity functions and avatar and prop scripts about 6,770. The difference is object construction, global state, GPU compute and direct rendering, which only worlds get. Every call is scope-checked, and the riskier ones also go through guard classes that clamp or reject values.

[Bindings Surface](bindings-surface.mdx) has the full list of bound types; this page is about how that surface works.

## Where the binders live

| Where | Namespace (all in `Assembly-CSharp.dll`) | Contents |
| --- | --- | --- |
| CCK and game | `WasmScripting.Bindings.<Namespace>` (for example `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | one generated binder per type |
| CCK and game | `WasmScripting.Bindings.Manual` | hand-written `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK and game | `WasmScripting` | guard classes |
| Game only | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 compatibility imports, registered into both linkers |

`WasmScripting.Bindings.RegisterBindings` calls every binder, and its header marks it as auto-generated. The CCK has its own copy so that editor test mode can run scripts, while the game copy is what runs in the client.

## Import modules and names

Unity bindings are defined in WASM import modules named after the .NET namespace.

| Import module | Functions (world linker) |
| --- | --- |
| `UnityEngine` | about 5,200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

These counts are the generated functions in the game build, including the [compatibility imports](#compatibility-imports). The hand-written binders add a few more (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Function names follow `<Type>_<kind>_<Member>_<overload>`.

| Kind | Example | Meaning |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | property getter |
| `set` | `Transform_set_position_1` | property setter |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | method; the suffix numbers the overloads |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | constructor |

Nested types use an underscore in the type part (`ParticleSystem_MainModule_get_duration_1`). You never write these names yourself, because the guest runtime that the CCK downloads (module 0.0.86) wraps them in the normal Unity API.

## Two linkers

`BindingManager` builds the linkers once per session.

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

`BindProp` calls only `RegisterBindings.RegisterProp` and the shared manual binders. World content links against `WasmManager.WorldLinker`, and avatars and props both link against `WasmManager.PropLinker` (`WasmScriptingBridge`). There is no separate avatar surface, so an avatar script sees exactly what a prop script sees.

A function that is missing from a linker is not an error at load. Before instantiation, `WasmVM` fills every unresolved import with a stub that returns zeroes, so a prop script that calls a world-only function gets `0`, `false`, a zero struct or an empty string and no exception. An object result is handle `0`, which the module wraps as a non-null object that is not the one you asked for, because only `-1` means null. If shared code might run in a prop, check the content type before you rely on a world-only call.

## World-only types

Seven binders have an empty `BindProp`: `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` and `AvatarBuilder`. The hand-written `GraphicsBuffer.SetData` / `GetData` are world-only too. The compatibility binder registers the same functions into both linkers, so it brings two members of these types back for props: the twelve-argument `Graphics.DrawMeshInstanced` overload (the one ending in `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) and `RenderParams.lightProbeProxyVolume`. In a prop that `DrawMeshInstanced` overload needs the mesh, material, property block, camera and probe volume to be inside your own content or null. Every other `Graphics` call is a stub in props, and so is every `RenderParams` constructor.

## World-only members

Even in the shared binders, some members are kept out of the prop linker. Most of them fall into object creation, global state and direct rendering, plus two audio settings.

| Group | Members |
| --- | --- |
| Object creation | `Object.Instantiate` (all four overloads) and `GameObject.AddComponent` (hand-written, `BindWorldOnly`) |
| Object creation | Constructors: `GameObject`, `Material`, `Mesh`, `Texture2D` (every overload except `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. The compatibility binder adds `new PhysicMaterial(...)` and the eight-argument `Texture2D` constructor to both linkers, so those two work in props. |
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
| Audio settings | The `AudioSource.priority` and `AudioSource.spatialize` setters |

Reading these properties (for example `RenderSettings.fogColor`, `Time.timeScale` or `AudioSource.priority`) still works in props; only the writes are world-only. Avatar scripts throw on the reads as well, because every getter with an access check fails for them (see [Access checks](#access-checks)).

`AudioSource.SetSpatializerFloat` is missing from both linkers, so it is a stub for every content type and returns `false` (see [Not Exposed](not-exposed.md#in-the-module-but-not-callable)).

## Access checks

Every generated function resolves its handles and calls `CheckAccess` before it touches Unity, like this:

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

There is no content-type argument any more, because the linker has already decided what the script can call. The check compares two things.

| Check | Values |
| --- | --- |
| Scope of each handle the call touches | `Self` (inside your own content), `ExternalContent` (anything else in the scene, including CVR objects), or `None` (prefab assets, never accessible) |
| Owner of the running script | `Self` or `Other` for props, `Any` for worlds |

The generated binders use these masks.

| Member kind | Scope mask | Effect |
| --- | --- | --- |
| Getters and read-only methods | `Self` or `ExternalContent` | You can read anything in the scene except prefab assets, including players and the game's own objects. |
| Setters and mutating methods | `Self` | You can only change objects inside your own content. Object arguments are checked too. |
| Static members | `Self` or `Self` / `ExternalContent` | The target scope is passed as `Any`, so the scope check always passes and only the owner check applies. |

Every generated binder passes owner `Any`. In this game build, though, `CVRScriptContext` only recognizes `CVRSpawnable` (prop) and `CVRWorld` (world), so an avatar root gets owner `None`, which fails even an `Any` owner mask. Avatar scripts are therefore denied on every Unity call that runs `CheckAccess`. See [Permissions](../permissions.md).

A failed check raises `WasmAccessDeniedException` inside the guest with a message such as `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Every binding also throws `InvalidOperationException` if it is called off the main thread.

### Objects returned by raycasts and overlaps

`Physics.Raycast`, `OverlapSphere` and the other queries can return colliders that belong to players, avatars, other props and the game itself. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` gives every live scene object scope `Self` (inside your content) or `ExternalContent` (everything else, including objects tagged `ABI_INTERNAL_OBJECT`), so in the current game build reading such a collider's `transform`, `gameObject`, `parent` or `position` passes the check. The game's enum also declares `GameInternal`, but nothing assigns it.

A call does throw in three cases: when the handle has scope `None` (a prefab asset), when the object has been destroyed since you got the handle (`WasmInvalidHandleException`, stale handle), and when you call a setter on it (scope `Self` required). Checking `WasmUtils.GetScopeContext(obj)` before you walk a hit's hierarchy is cheap insurance against all three; see [Prop Scripting Guide](../prop-scripting.md#raycasting-from-a-prop).

## Guards

Some bindings go through guard classes instead of calling Unity directly. The guards are `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` and `WasmScripting.WasmInputGate`, and the CCK has matching copies in its own `WasmScripting` namespace (Assembly-CSharp.dll).

| Guard | What it enforces |
| --- | --- |
| `WasmTextureGuards` | Texture constructors and `RenderTexture.GetTemporary` reject any dimension above 16384 and any texture over 1 GiB. Uninitialized texture creation (`createUninitialized: true`) throws. Temporaries that a script never released are released on world unload. |
| `WasmShaderGuards` | `Shader.SetGlobal*` only accepts an id from `Shader.PropertyToID` for a name starting with `_CCK`, `_AudioTexture` or `_Udon`. Written globals are reset on world unload. |
| `WasmGlobalStateGuards` | Gravity magnitude is capped at 1000 and must be finite. Shadow distance is clamped to 0..10000 and cascade splits to 0..1. Layer and area indices must be 0..31. NavMesh data, links and agent settings that scripts add are tracked, and `RemoveSettings` only removes settings this world created. |
| `WasmEngineGuards` | `Light.cullingMask` writes drop layers 13 to 15 (mask `57344`). `AudioClip.Create` needs 1 to 8 channels, 1000 to 192000 Hz, and at most 48,000,000 total samples. `AudioSource.PlayClipAtPoint` and `GameObject.AddComponent<AudioSource>` route output to the world audio mixer group. `PlayClipAtPoint` also registers its temporary source with the game's audio system, as world audio for a world script and as prop audio otherwise. `Destroy` also removes the object from the content's cleanup list. |
| `WasmInputGate` | `Input` reads return `0`, `false` or an empty string while CVR blocks input, for example while a menu has focus. |

When the world unloads, `WasmGlobalStateGuards.RestoreAll` resets the global state: `Time.timeScale = 1`, gravity back to `(0, -9.81, 0)`, all 2D layer collision masks, the shadow distance and cascades, plus the shader, texture and NavMesh cleanup above.

## Compatibility imports

The CCK WASM module was generated against Unity 2022, while the game runs Unity 6, where several of those members were renamed or changed signature. `RegisterBindings.RegisterWorld` and `RegisterBindings.RegisterProp` both end by calling `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register` with linker shadowing allowed, so the same 134 functions land in the world linker and the prop linker. The binder only exists in the game, not in the CCK, and both the public-scripting and the public-nightly builds register it.

Most of these functions answer imports that no Unity 6 binder defines and pass the call to the renamed member.

| Name in the CCK module | What the game runs |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (also on `Rigidbody2D`, `AreaEffector2D`, `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (constructors and every property) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (read only) | `Physics2D.bounceThreshold` |

The rest call the member of the same name: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` and `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` and `GetPhysicsShapePointCount`, `Physics.BakeMesh`, the `Physics` and `Physics2D` `autoSyncTransforms` getters, the `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` and `LinecastNonAlloc` casts plus four `RaycastNonAlloc` and two `GetRayIntersectionNonAlloc` overloads, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` and `valid`, the `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` and `TMP_CharacterInfo` members, and a few overloads (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, the eight-argument `Texture2D` constructor, `BaseMeshEffect.ModifyMesh(Mesh)`). `TMP_TextInfo.Clear` and `ClearLineInfo` are bound but only run the access check, so they clear nothing.

Nine functions replace a binding the generated binders already define, because the module calls them with a different signature: `NavMeshLink.costModifier` (a whole number in the module, a float in Unity 6), the `CommandBuffer` `EnableKeyword`, `DisableKeyword` and `SetKeyword` overloads that take a `GlobalKeyword`, and the `GlobalKeyword` constructor, `Create`, `name` and `ToString`. In the module `GlobalKeyword` is a handle, and the compatibility versions accept it as one.

Every compatibility function uses owner `Any` and the usual scope masks: most getters accept `Self` or `ExternalContent` targets, and setters and mutating methods need `Self`. A few reads are stricter and need `Self` too: `Object.GetInstanceID`, the `TMP_Asset` `hashCode`, `instanceID` and `materialHashCode` getters, and `TMP_FontAsset.version` and `TMP_SpriteAsset.version`. Calling `GetInstanceID` on another player's or another prop's object therefore throws. As with every checked call, all of them throw in avatars.

## Related

[Bindings Surface](bindings-surface.mdx) lists every bound type, with world-only types marked, and [Not Exposed](not-exposed.md) covers what has no binding. [Permissions](../permissions.md) has the scope and owner rules in full, and [CVR Host Functions](cvr-bindings.md) documents the `CVR` import module.
