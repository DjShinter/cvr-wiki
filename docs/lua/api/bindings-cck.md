---
title: "CCK and RCC Bindings"
description: "CCK components and Realistic Car Controller types reachable from ChilloutVR Lua through the CVR.CCK and RCC modules."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
---

Two modules give Lua access to CCK components and vehicles. `require("CVR.CCK")` exposes 83 CCK component types along with their enums and a few constructors, and `require("RCC")` exposes 20 Realistic Car Controller types. If you are porting an older script, note that `CVRAvatarPickupMarker`, `SpawnablePickupMarker` and the video player's `ControlPermission` are no longer reachable in the current game build.

The rows below summarise each type rather than list every member. How Unity and CCK types behave in Lua is explained in the [Bindings Catalog](./bindings), and what each component does is on the [CCK component pages](/cck/). You can read any component you can reach. Setting a field needs the component to be inside your own content, and so do most methods, but some methods work on anyone's component, for example `CVRSpawnable.SetValue`, most `CVRPickupObject` methods (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, the respawn setters, `UseDown` and `UseUp`), `CVRAttachment.DeAttach`, the damage methods on `Health`, `ObjectHealth` and `CombatSystem`, `CVRAudioDriver.PlaySound`, and `CallGlobalFunction`, `Crash` and `Destroy` on a `CVRLuaClientBehaviour`. Scripts on other content can call these on your props too, so don't build a prop that breaks when one of them is called from outside.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

The module has 83 CCK types, grouped by purpose below. A few of them only work in world scripts: `CVRVideoPlayer` and its playlists, and `CVRVariableBuffer`.

### Avatar & pickup

| Type | Summary |
| --- | --- |
| `CVRAvatar` | The avatar root component: `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, blink and eye movement settings, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | One advanced-tagging entry on an avatar (tag type and tag mask). |
| `CVRPickupObject` | Pickup component: `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Attaches an object to a bone or tracker: `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Prop pickup / snap support. |

### Advanced avatar settings

| Type | Summary |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Menu pointer instance. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS trigger zone / pointer target. |

### Spawnable / networked state

| Type | Summary |
| --- | --- |
| `CVRSpawnable` | The prop root component: `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. `Delete()` on your own prop removes it for everyone when the spawner's client calls it and only hides it on other clients. `ForceUpdate` and `SetSyncTickRate` still exist so older scripts load, but they do nothing. |
| `CVRSpawnableValue` | One synced value on a spawnable. |
| `CVRSpawnableMenuValue` | Menu-bound spawnable value (created via `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Sub-transform sync on a spawnable (created via `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Trigger zone on a spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Syncs a world object's position, rotation, active state and holder for everyone in the instance. See [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Feeds game values such as time, input or tracking into animator parameters, variable buffers or sync values. See [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | A float value other CCK components can read and drive: `value`, `defaultValue`, `SetValue`. World scripts only. |

### Drivers

| Type | Summary |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` is the state behaviour that sets animator parameters when a state is entered or left, and `CVRAnimatorDriver` copies animated slots into other animators' parameters. See [Animator Driver](/cck/state-behaviours/animator-driver) and [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | The state behaviour that turns the local player's IK for a body part on or off. See [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` switches an AudioSource between clips (`PlaySound`, `PlayNext`, `PlayPrev`); `CVRAudioMaterialParser` copies audio data into shader parameters. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Set material and shader properties from animated slots, the object's velocity or global values. |
| `CVRCustomRenderTextureUpdater` | Refreshes a CRT. |

`CVRCustomRenderTextureUpdater` has an `updatePeriod : float` property, the number of seconds between updates (`0` updates every frame). Any script can read it; you can only set it on a component inside your own content. See [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interaction

| Type | Summary |
| --- | --- |
| `CVRInteractable` | Marks an object as interactable. `CustomTrigger()` fires its custom-trigger actions, and `CustomTriggerAtIndex(int)` fires one action by index. |
| `CVRInteractableAction` | One bind-able action (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typed operation payload on an action (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Toggle-state zones. |
| `CVRAction` | Marker action component. |
| `CVRPointer` | Pointer component (menu / interaction). |
| `Interactable` | The base type of `CVRInteractable`, so a `CVRInteractable` has these read-only members too. `IsHovering` and `IsInteracting` tell you whether the local player is pointing at it or holding interact on it. `HoveringController` and `InteractingController` give the local player's [`ControllerRay`](./bindings#cvr) that does it (an empty object when there is none, so check `IsHovering` or `IsInteracting` first), and `HoveringControllers` and `InteractingControllers` list every such ray. `IsInteractable` says whether the interact button works on it at all, `CanInteract` whether it is free to use right now, `AllowMultipleInteractions` whether several rays can use it at once (never on a `CVRInteractable`), and `IsInteractableWithinRange(position)` whether `position` is close enough to use it. |

### World / instance

| Type | Summary |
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

| Type | Summary |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptic zones. |
| `CVRFaceTracking` | Face-tracking parameter access. |
| `CVRParticleSound` | Plays sound on particle collision. |

`CVRFaceTracking` has the members below besides the component's regular fields. Any script can read them, and you can only set the two `PauseBuiltIn` properties on a component inside your own content. See [CVR Face Tracking](/cck/components/cvr-face-tracking) for what they control.

| Member | Description |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Read and write. Whether this component may pause the built-in blinking when it maps an eye-closed expression. |
| `PauseBuiltInGaze : bool` | Read and write. Whether this component may pause the built-in eye movement when it maps an eye-look expression. |
| `AnySyncExpressions(components) : bool, bool, bool` | Static, reached as `CCK.CVRFaceTracking.AnySyncExpressions`. It needs a C# list of face tracking components, and Lua can't build one: passing a table of the components you get from `GetComponent` raises an error. You can't use this helper from Lua in the current game build. |

If you wrote a script against the nightly builds before 2026.4.0, drop `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` and `AnyGazeOverride`: they were removed again before the stable release.

### Combat / damage

| Type | Summary |
| --- | --- |
| `CombatSystem` | The world's combat rules: health, armor, shield and respawning for the local player. See [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Damage events. |
| `Health`, `ObjectHealth` | HP components. |
| `GunController` | Gun controller. |
| `ForceApplicator` | Push/knockback source. |
| `PhysicsInfluencer` | Per-object physics influence. |

### Video

| Type | Summary |
| --- | --- |
| `CVRVideoPlayer` | World scripts only. Video player: `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | World scripts only. Playlists and their entries. |

### Shaders

| Type | Summary |
| --- | --- |
| `PlayerMaterialParser` | Parse per-player shader-global values. |

### Scripting bridge

| Type | Summary |
| --- | --- |
| `CVRBaseLuaBehaviour` | Base class of any CVR Lua behaviour. See [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Client-side Lua behaviour on props/avatars. |
| `CVRBaseLuaBehaviour.BoundObject` | One Bound Objects entry (name and reference). |
| `CVRAssetInfo` | `AssetType`, GUID, upload info on the asset root. |

### CCK enums

The module also holds the CCK enums, so you can write `CCK.PropPrivacy.owner` directly (the other value is `CCK.PropPrivacy.everyone`). The enums are `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Creating CCK objects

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

| Type | Summary |
| --- | --- |
| `RCC` | Main facade. Creating it and its static members only work in world scripts. |
| `RCC_CarControllerV3` | Vehicle controller: throttle, brake, steer, gear, audio settings, wheel damage. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Physics substep config struct. |
| `RCC_CarControllerV3.Gear` | Per-gear ratio struct. |
| `RCC_Camera`, `RCC_CinematicCamera` | Vehicle camera rigs. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Vehicle cosmetic parts. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Global RCC state / config. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | World-placed vehicle support. |
| `RCC_Inputs` | Input struct (throttle/brake/steering/handbrake/clutch). |

The module's enums are `AudioType`, `IndicatorsOn`, `WheelDamage` and `WheelType`, all nested under `RCC_CarControllerV3`.
