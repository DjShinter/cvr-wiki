---
title: UnityEngine Surface
description: How the Unity API behaves in ChilloutVR WASM scripts, which types and members only world scripts get, the safety limits on textures, shaders, physics and audio, what resets when the world unloads, and the Unity 2022 names to write.
tags: [wasm, api, unity]
---

Your script uses the normal Unity API: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` and `UnityEngine.EventSystems`. Most of it behaves as it does in Unity. This page covers what is different: whose objects you may change, what only world scripts get, the limits the game puts on some calls, and the older Unity names you have to write. [Bindings Surface](bindings-surface.mdx) lists every bound member, and each type has a page in the [Type Reference](/wasm/api/types/).

## Reading and changing objects

Members that read (getters and methods that only return something) accept your own content and other content in the scene. Members that change something (setters and methods such as `SetActive`, `AddForce` or `Play`) need your own content, and an object you pass in is checked the same way, so `renderer.sharedMaterial = material` needs both the renderer and the material to be yours. Static members such as `Physics.Raycast`, `Time.time` or `Camera.main` have no target and work in every world and prop script. [API Reference](index.md#your-own-content) says what counts as your own content.

Assets your script references from its fields (materials, meshes, textures, audio clips) count as your own. An asset you read from another object belongs to that object's side: a material you read from another prop's renderer is other content, so you can read its properties but not change it or assign it to your own renderers.

A refused call throws with a message such as `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` In avatar scripts every member with an access check throws in the current game build, reads included; only `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` and `Object.GetHashCode` run there.

### Objects returned by raycasts and overlaps

`Physics.Raycast`, `OverlapSphere` and the other queries can return colliders of players, avatars, other props and the game itself. You can read such a collider's `transform`, `gameObject`, `parent` or `position` whoever it belongs to. A call on it throws when you try to change it (it is other content) and when the object has been destroyed since the query. Check `WasmUtils.GetScopeContext(hit.collider)` before you change anything you hit; the [Prop Scripting Guide](../prop-scripting.md) has a worked raycast.

## World-only types

Every member of these types works in world scripts only. In props and avatars they compile and do nothing.

| Type | What it does |
| --- | --- |
| `Input` | Keyboard, mouse and button reads (see [Input](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU buffers and compute dispatch, including `GraphicsBuffer.SetData` and `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` and `BuildGenericAvatar` |
| `Graphics` | Direct drawing and `Blit`. One overload is shared: the twelve-argument `DrawMeshInstanced` that ends in `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`, which in a prop needs the mesh, material, property block, camera and probe volume to be your own or `null` |
| `RenderParams` | Every constructor and property except `lightProbeProxyVolume`, which props can use |

## World-only members

These members of shared types work in world scripts only. They create objects, change state the whole instance shares, or render directly. In props and avatars they compile and do nothing.

| Group | Members |
| --- | --- |
| Object creation | `Object.Instantiate` (all overloads) and `GameObject.AddComponent` |
| Object creation | Constructors of `GameObject`, `Material`, `Mesh`, `Texture2D` (every overload except `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Object creation | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` and `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Shared state | Every `RenderSettings` setter (fog, ambient light, skybox, sun, reflections) |
| Shared state | `Shader.SetGlobal*` |
| Shared state | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Shared state | `Time.timeScale`, `Random.InitState` |
| Shared state | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Shared state | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` and the `avoidancePredictionTime` setter |
| Shared state | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Shared state | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direct rendering | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, and `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Direct rendering | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direct rendering | `Texture2D.ReadPixels` |
| Audio settings | The `AudioSource.priority` and `AudioSource.spatialize` setters |

Reading those properties still works in props, for example `RenderSettings.fogColor`, `Time.timeScale` or `AudioSource.priority`; only the writes are world-only. Two members from the old Unity 2022 names work in props although their group is world-only: `new PhysicMaterial(...)` and the eight-argument `Texture2D` constructor. Value constructors such as `new MaterialPropertyBlock()`, `new Gradient()` or `new Keyframe(...)` work in props as well.

`AudioSource.SetSpatializerFloat` does nothing in any content type and returns `false` (see [Not Exposed](not-exposed.md#in-the-module-but-not-callable)).

## Limits and safety rules

Some calls are checked or clamped by the game. Values outside the limits make the call throw with the message shown (the game logs it as an `InvalidOperationException`), or are clamped silently.

| Area | Rule | When you break it |
| --- | --- | --- |
| Texture size | Width, height and depth from 1 to 16384, at most 1 GiB per texture or render texture (mip chain included) | Throws `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...`, or for a render texture `RenderTexture size is too large: ...` |
| Uninitialized textures | `createUninitialized: true` is refused | Throws `Uninitialized texture creation is not allowed ...` |
| Shader globals | `Shader.SetGlobal*` only takes an ID from `Shader.PropertyToID` for a name starting with `_CCK`, `_AudioTexture` or `_Udon`. Only the ID overloads exist | Throws `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Gravity | `Physics.gravity` and `Physics2D.gravity` must be finite with a magnitude of at most 1000 | Throws `Physics.gravity magnitude is capped at 1000.` or `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` and `Physics2D.gravity must be a finite number.` for `Physics2D.gravity`) |
| Shadows | `QualitySettings.shadowDistance` is clamped to 0 to 10000, the cascade splits to 0 to 1 | Clamped |
| Layers and areas | `Physics2D.SetLayerCollisionMask` layers and `NavMesh.SetAreaCost` areas from 0 to 31 | Throws `Layer index must be 0..31.` or `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` is clamped to 0 to 60. `NavMesh.RemoveSettings` only removes agent settings your world created | Clamped, or throws `Only agent settings created by this world's scripts can be removed.` |
| Lights | `Light.cullingMask` drops layers 13, 14 and 15, which the game reserves | Those bits are cleared |
| Audio clips | `AudioClip.Create` needs 1 to 8 channels, 1000 to 192000 Hz and at most 48,000,000 samples across all channels | Throws `AudioClip.Create: invalid length/channels/frequency.` or `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` plays the clip fully 3D, with the volume clamped to 0 to 1, through the world sound effects output, and the game sets it up like its own world audio or prop audio (priority and spatialization), depending on which kind of script played it. An `AudioSource` a world script adds with `AddComponent` goes to the world sound effects output too.

This world script drives a shader global that any material in the world can read as `_CCKPulse`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## What resets when the world unloads

When the player leaves the world, the game puts shared state back so it cannot leak into the next world: `Time.timeScale` goes back to 1, gravity to `(0, -9.81, 0)` in 3D and 2D, every 2D layer collision mask to all layers, the shadow distance to 50 with four cascades and the default splits. Shader globals your scripts wrote are cleared, temporary render textures you never released are released, and NavMesh data, links and agent settings your scripts added are removed. The local player's movement settings are reset as well, see [LocalPlayer.CharacterController](character-controller.md). Inside your world nothing resets on its own, so set things back yourself when a scripted moment ends.

## Input

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` and the rest) works in world scripts only. In the current game build nothing blanks these reads, so a key the player presses while using a menu reaches your script as well; if that matters, ignore keys yourself while your own UI is not in use. `Input` knows nothing about VR controllers in a useful way, and props and avatars don't have it at all, so [CVR Input](cvr-input.md) is usually the better choice.

## Unity 2022 names

The CCK WASM module was made from Unity 2022, while the game runs Unity 6, where several members were renamed. Your script has to use the Unity 2022 names, and the game passes them on to the Unity 6 members. They work in worlds and props with the usual own-content rules, and throw in avatars like every checked member.

| Name you write | What it drives in the game |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag`, and the same on `Rigidbody2D`, `AreaEffector2D` and `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, its constructors and every property | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (read only) | `Physics2D.bounceThreshold` |

These also work under their 2022 form: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` and `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` and `GetPhysicsShapePointCount`, `Physics.BakeMesh`, the `Physics` and `Physics2D` `autoSyncTransforms` getters, the `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` and `GetRayIntersectionNonAlloc` casts, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` and `valid`, `NavMeshLink.costModifier` (an `int` in your script), the `GlobalKeyword` constructor, `Create`, `name` and `ToString` and the `CommandBuffer` keyword methods that take one, the `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` and `TMP_CharacterInfo` members such as `TMP_Text.enableWordWrapping` and `enableKerning`, and the overloads `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` and `BaseMeshEffect.ModifyMesh(Mesh)`.

| Situation | What happens |
| --- | --- |
| You write a Unity 6 name such as `linearVelocity`, `linearDamping`, `textWrappingMode` or `PhysicsMaterial` | The build fails, because the module has no such member |
| `Object.GetInstanceID`, the `TMP_Asset` `hashCode`, `instanceID` and `materialHashCode` getters, `TMP_FontAsset.version` or `TMP_SpriteAsset.version` on other content | Throws: these reads need your own content. Compare objects with `==` or use `GetHashCode()` instead |
| `TMP_TextInfo.Clear` or `ClearLineInfo` | Run, but clear nothing |

## Related

[Bindings Surface](bindings-surface.mdx) lists every bound type and member, [Not Exposed](not-exposed.md) covers what is missing, and [CVR API](cvr-bindings.md) documents the ChilloutVR types.
