---
title: "CCK and RCC Bindings"
description: "CCK components and Realistic Car Controller types reachable from ChilloutVR Lua through the CVR.CCK and RCC modules."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
---

Two modules give Lua access to CCK components and vehicles. `require("CVR.CCK")` exposes 83 CCK component types along with their enums and a few constructors, and `require("RCC")` exposes 20 Realistic Car Controller types. If you are porting an older script, note that `CVRAvatarPickupMarker`, `SpawnablePickupMarker` and the video player's `ControlPermission` are no longer reachable in the current game build.

How wrappers work in general is explained in the [Bindings Catalog](./bindings), and what each component actually does is on the [CCK component pages](/cck/).

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

The module registers 83 CCK types. The tables below group them by purpose.

### Avatar & pickup

| Wrapped type | Summary |
| --- | --- |
| `CVRAvatar` | The avatar root component. `voicePitch`, `voiceGain`, viseme settings, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | One advanced-tagging entry on an avatar (tag type and tag mask). |
| `CVRPickupObject` | Pickup component: `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`. |
| `CVRAttachment` | Attaches an object to a bone or tracker: `AttachmentType`, `BoneType`, `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Prop pickup / snap support. |

### Advanced avatar settings

| Wrapped type | Summary |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Menu pointer instance. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS trigger zone / pointer target. |

### Spawnable / networked state

| Wrapped type | Summary |
| --- | --- |
| `CVRSpawnable` | The prop root component. `props`, `subSyncs`, spawn metadata, `SpawnableType`, `PropPrivacy`. |
| `CVRSpawnableValue` | One synced value on a spawnable. |
| `CVRSpawnableMenuValue` | Menu-bound spawnable value (created via `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Sub-transform sync on a spawnable (created via `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Trigger zone on a spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Generic networked object syncer and its driver task (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Network-stream parameters: `ReferenceType`. |
| `CVRVariableBuffer` | Shared variable buffer across scripts. |

### Drivers

| Wrapped type | Summary |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Drive Animator parameters from CCK sources (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Body-IK enable/disable zones (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Audio-material driving (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Material/shader driving at runtime (`Type`). |
| `CVRCustomRenderTextureUpdater` | Refreshes a CRT. |

### Interaction

| Wrapped type | Summary |
| --- | --- |
| `CVRInteractable` | Marks an object as interactable. `CustomTrigger()` fires its custom-trigger actions, and `CustomTriggerAtIndex(int)` fires one action by index. |
| `CVRInteractableAction` | One bind-able action (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typed operation payload on an action (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Toggle-state zones. |
| `CVRAction` | Marker action component. |
| `CVRPointer` | Pointer component (menu / interaction). |
| `Interactable` | Base interactable from `ABI_RC.Core.InteractionSystem.Base`. |

### World / instance

| Wrapped type | Summary |
| --- | --- |
| `CVRBuilderSpawnable` | World-side spawnable registration. |
| `CVRDataStore` | World data-store component. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Distance-based constraints and LOD. |
| `CVRMovementParent` | Makes a transform a player-movement parent. |
| `CVRNavController` | Nav-mesh driver for AI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | World object catalogs / libraries. |
| `CVRMirror` | Mirror component. |
| `CVRPortalMarker` | Portal destination marker. |
| `CVRSkyboxManipulator` | Runtime skybox control. |
| `CVRCameraHelper` | Camera-frustum helper. |
| `CVRBlitter` | RenderTexture blitter. |
| `CVRSharedPhysicsController` | Shared physics-scene controller. |
| `FluidVolume` | Swimmable volume. |
| `GravityZone` | Zone-local gravity override. |
| `GameInstanceController` | Per-instance controller. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Scoreboard UI. |
| `ControlPoint` | Capture-point objective. |

### Haptics / face-tracking

| Wrapped type | Summary |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptic zones. |
| `CVRFaceTracking` | Face-tracking parameter access. |
| `CVRParticleSound` | Plays sound on particle collision. |

### Combat / damage

| Wrapped type | Summary |
| --- | --- |
| `CombatSystem` | Combat ruleset (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Damage events. |
| `Health`, `ObjectHealth` | HP components. |
| `GunController` | Gun controller. |
| `ForceApplicator` | Push/knockback source. |
| `PhysicsInfluencer` | Per-object physics influence. |

### Video

| Wrapped type | Summary |
| --- | --- |
| `CVRVideoPlayer` | Video player: `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Playlist playback. |

### Shaders

| Wrapped type | Summary |
| --- | --- |
| `PlayerMaterialParser` | Parse per-player shader-global values. |

### Scripting bridge

| Wrapped type | Summary |
| --- | --- |
| `CVRBaseLuaBehaviour` | Base class of any CVR Lua behaviour. See [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Client-side Lua behaviour on props/avatars. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct: one row of `BoundObjects` (name and reference). |
| `CVRAssetInfo` | `AssetType`, GUID, upload info on the asset root. |

### CCK-module enums (accessed without a wrapper instance)

`CVR_CCKLuaModule` registers these with `UserData.CreateStatic`, so you can write `CCK.PropPrivacy.Private` directly. The registered enums are `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### CCK-module constructors

You get most CCK types from the scene, but a few can be created from Lua:

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller)

```lua
RCC = require("RCC")
```

| Wrapped type | Summary |
| --- | --- |
| `RCC` | Main facade. |
| `RCC_CarControllerV3` | Vehicle controller: throttle, brake, steer, gear, audio settings, wheel damage. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Physics substep config struct. |
| `RCC_CarControllerV3.Gear` | Per-gear ratio struct. |
| `RCC_Camera`, `RCC_CinematicCamera` | Vehicle camera rigs. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Vehicle cosmetic parts. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Global RCC state / config. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | World-placed vehicle support. |
| `RCC_Inputs` | Input struct (throttle/brake/steering/handbrake/clutch). |

The module's enums are `AudioType`, `IndicatorsOn`, `WheelDamage` and `WheelType`, all nested under `RCC_CarControllerV3`.
