---
title: "Mga binding ng CCK at RCC"
description: "Mga component ng CCK at mga type ng Realistic Car Controller na magagamit sa Lua ng ChilloutVR mula sa mga module na CVR.CCK at RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Dalawang module ang nagbibigay ng access sa mga component ng CCK at sa mga sasakyan mula sa Lua. Sa `require("CVR.CCK")`, magagamit ang 83 type ng mga component ng CCK, kasama ang mga enum at ilang constructor ng mga ito. Sa `require("RCC")`, magagamit ang 20 type ng Realistic Car Controller. Sa pag-port ng lumang script, tandaan na hindi na magagamit sa kasalukuyang build ng laro ang `CVRAvatarPickupMarker`, `SpawnablePickupMarker` at ang `ControlPermission` ng video player.

Buod ng bawat type ang nasa mga hanay sa ibaba. Ipinaliliwanag sa [Katalogo ng mga binding](./bindings) kung paano gumagana sa Lua ang mga type ng Unity at CCK, at nasa [mga pahina ng component ng CCK](/cck/) ang gamit ng bawat component. Puwedeng basahin ang anumang component na maa-access ng script. Kailangang nasa content mismo ng script ang component upang maitakda ang field nito o magamit ang karamihan sa mga method. Gayunman, gumagana ang ilang method sa component ng sinumang may-ari, gaya ng `CVRSpawnable.SetValue`, karamihan sa mga method ng `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, mga setter para sa respawn, `UseDown` at `UseUp`), `CVRAttachment.DeAttach`, mga method para sa damage ng `Health`, `ObjectHealth` at `CombatSystem`, `CVRAudioDriver.PlaySound`, at `CallGlobalFunction`, `Crash` at `Destroy` ng isang `CVRLuaClientBehaviour`. Puwede ring tawagin ng mga script ng ibang content ang mga method na ito sa prop, kaya tiyaking maayos pa rin ang takbo ng prop kahit may tumawag sa alinman sa mga ito mula sa labas.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Nasa module ang 83 type ng CCK, na pinangkat ayon sa gamit sa ibaba. Sa mga script ng world lamang gumagana ang ilan sa mga ito, kabilang ang `CVRVideoPlayer` at mga playlist nito, at ang `CVRVariableBuffer`.

### Avatar at pickup [#avatar--pickup]

| Uri | Buod |
| --- | --- |
| `CVRAvatar` | Root component ng avatar na may `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, mga setting sa pagkurap at paggalaw ng mata, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Isang entry sa advanced tagging ng avatar (type at mask ng tag). |
| `CVRPickupObject` | Component para sa pickup na may `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Nagkakabit ng object sa bone o tracker, na may `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Suporta sa pickup at snapping ng prop. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Uri | Buod |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instance ng pointer ng menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Trigger zone at target ng pointer para sa AAS. |

### Spawnable at state na naka-sync sa network [#spawnable--networked-state]

| Uri | Buod |
| --- | --- |
| `CVRSpawnable` | Root component ng prop na may `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. Kapag tinawag ng client ng nag-spawn ang `Delete()` sa sariling prop, inaalis ang prop para sa lahat. Kapag tinawag sa ibang client, itinatago lamang ang prop sa client na iyon. Nananatili ang `ForceUpdate` at `SetSyncTickRate` upang ma-load ang mga lumang script, pero wala nang ginagawa ang mga ito. |
| `CVRSpawnableValue` | Isang naka-sync na value ng spawnable. |
| `CVRSpawnableMenuValue` | Value ng spawnable na naka-bind sa menu (ginagawa gamit ang `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Pag-sync ng sub-transform ng spawnable (ginagawa gamit ang `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Trigger zone sa spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Sini-sync ang posisyon, rotation, active na state at kung sino ang humahawak sa object ng world para sa lahat ng nasa instance. Tingnan ang [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Ipinapasa ang mga value mula sa laro gaya ng oras, input o tracking sa mga parameter ng Animator, variable buffer o sync value. Tingnan ang [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Float na value na puwedeng basahin at kontrolin ng ibang component ng CCK, na may `value`, `defaultValue`, `SetValue`. Sa mga script ng world lamang. |

### Mga driver [#drivers]

| Uri | Buod |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Ang `AnimatorDriver` ay state behaviour na nagtatakda ng mga parameter ng Animator kapag pumapasok o lumalabas sa isang state, habang kinokopya ng `CVRAnimatorDriver` ang mga naka-animate na slot sa mga parameter ng ibang Animator. Tingnan ang [Animator Driver](/cck/state-behaviours/animator-driver) at [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | State behaviour na nag-o-on o nag-o-off ng IK ng lokal na manlalaro para sa isang bahagi ng katawan. Tingnan ang [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Nagpapalit ng clip sa AudioSource ang `CVRAudioDriver` (`PlaySound`, `PlayNext`, `PlayPrev`). Kinokopya naman ng `CVRAudioMaterialParser` ang audio data sa mga parameter ng shader. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Nagtatakda ng mga property ng material at shader mula sa mga naka-animate na slot, velocity ng object o mga global na value. |
| `CVRCustomRenderTextureUpdater` | Nire-refresh ang CRT. |

May property ang `CVRCustomRenderTextureUpdater` na `updatePeriod : float`, na nagsasaad ng bilang ng segundo sa pagitan ng mga update (nag-a-update bawat frame kapag `0`). Mababasa ito ng anumang script, pero maitatakda lamang sa component na nasa sariling content. Tingnan ang [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interaksiyon [#interaction]

| Uri | Buod |
| --- | --- |
| `CVRInteractable` | Minamarkahan ang object bilang interactable. Tiniti-trigger ng `CustomTrigger()` ang mga custom-trigger action nito, at ng `CustomTriggerAtIndex(int)` ang isang action ayon sa index. |
| `CVRInteractableAction` | Isang action na puwedeng i-bind (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Payload ng operation na may tiyak na type sa isang action (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Mga zone para sa pag-toggle ng state. |
| `CVRAction` | Component na marker ng action. |
| `CVRPointer` | Component para sa pointer (menu o interaksiyon). |
| `Interactable` | Base type ng `CVRInteractable`, kaya mayroon din ang isang `CVRInteractable` ng mga read-only na member na ito. Isinasaad ng `IsHovering` at `IsInteracting` kung nakaturo rito ang lokal na manlalaro o patuloy na pinipindot ang interact button. Ibinabalik ng `HoveringController` at `InteractingController` ang [`ControllerRay`](./bindings#cvr) ng lokal na manlalaro na gumagawa nito (walang laman na object kung wala, kaya suriin muna ang `IsHovering` o `IsInteracting`). Inililista naman ng `HoveringControllers` at `InteractingControllers` ang lahat ng ganoong ray. Isinasaad ng `IsInteractable` kung gumagana rito ang interact button, ng `CanInteract` kung magagamit ito sa kasalukuyan, ng `AllowMultipleInteractions` kung puwedeng gamitin ito ng maraming ray nang sabay (hindi ito posible sa `CVRInteractable`), at ng `IsInteractableWithinRange(position)` kung sapat ang lapit ng `position` para magamit ito. |

### World at instance [#world--instance]

| Uri | Buod |
| --- | --- |
| `CVRBuilderSpawnable` | Pagpaparehistro ng spawnable sa world. |
| `CVRDataStore` | Component para sa storage ng data ng world. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Mga constraint at LOD batay sa distansya. |
| `CVRMovementParent` | Ginagawang parent ng manlalaro para sa paggalaw ang isang transform. |
| `CVRNavController` | Driver ng NavMesh para sa AI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Mga katalogo at library ng object ng world. |
| `CVRMirror` | Component para sa salamin. |
| `CVRPortalMarker` | Marker ng destinasyon ng portal. |
| `CVRSkyboxManipulator` | Kontrol ng skybox sa runtime. |
| `CVRCameraHelper` | Helper para sa frustum ng camera. |
| `CVRBlitter` | Blitter para sa RenderTexture. |
| `CVRSharedPhysicsController` | Controller para sa pinagsasaluhang physics scene. |
| `FluidVolume` | Volume kung saan puwedeng lumangoy. |
| `GravityZone` | Override ng gravity sa loob ng zone. |
| `GameInstanceController` | Controller ng bawat instance. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | UI ng scoreboard. |
| `ControlPoint` | Objective na capture point. |

### Haptics at face tracking [#haptics--face-tracking]

| Uri | Buod |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Mga haptic zone. |
| `CVRFaceTracking` | Access sa mga parameter ng face tracking. |
| `CVRParticleSound` | Nagpe-play ng tunog kapag may collision ng particle. |

Bukod sa mga karaniwang field ng component, mayroon ding mga member sa ibaba ang `CVRFaceTracking`. Mababasa ang mga ito ng anumang script. Maitatakda lamang ang dalawang property na `PauseBuiltIn` sa component na nasa sariling content. Tingnan ang [CVR Face Tracking](/cck/components/cvr-face-tracking) para sa gamit ng mga ito.

| Member | Paglalarawan |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Puwedeng basahin at baguhin. Kung puwedeng i-pause ng component ang built-in na pagkurap kapag nagma-map ito ng expression ng nakapikit na mata. |
| `PauseBuiltInGaze : bool` | Puwedeng basahin at baguhin. Kung puwedeng i-pause ng component ang built-in na paggalaw ng mata kapag nagma-map ito ng expression ng direksiyon ng tingin. |
| `AnySyncExpressions(components) : bool, bool, bool` | Static, na maa-access bilang `CCK.CVRFaceTracking.AnySyncExpressions`. Nangangailangan ito ng C# list ng mga component para sa face tracking, na hindi magagawa sa Lua. Maglalabas ng error ang pagpasa ng table na naglalaman ng mga component na nakuha mula sa `GetComponent`. Hindi magagamit ang helper na ito mula sa Lua sa kasalukuyang build ng laro. |

Para sa mga script na ginawa batay sa mga nightly build bago ang 2026.4.0, alisin ang `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` at `AnyGazeOverride`. Inalis muli ang mga ito bago ang stable release.

### Combat at damage [#combat--damage]

| Uri | Buod |
| --- | --- |
| `CombatSystem` | Mga patakaran sa combat ng world, kabilang ang health, armor, shield at pag-respawn ng lokal na manlalaro. Tingnan ang [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Mga event ng damage. |
| `Health`, `ObjectHealth` | Mga component para sa HP. |
| `GunController` | Controller ng baril. |
| `ForceApplicator` | Pinagmumulan ng puwersa para sa pagtulak o knockback. |
| `PhysicsInfluencer` | Impluwensiya sa physics ng bawat object. |

### Video [#video]

| Uri | Buod |
| --- | --- |
| `CVRVideoPlayer` | Sa mga script ng world lamang. Video player na may `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Sa mga script ng world lamang. Mga playlist at mga entry ng mga ito. |

### Mga shader [#shaders]

| Uri | Buod |
| --- | --- |
| `PlayerMaterialParser` | Nagpa-parse ng mga global na value ng shader para sa bawat manlalaro. |

### Bridge para sa pag-script [#scripting-bridge]

| Uri | Buod |
| --- | --- |
| `CVRBaseLuaBehaviour` | Base class ng lahat ng CVR Lua behaviour. Tingnan ang [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua behaviour sa client para sa mga prop at avatar. |
| `CVRBaseLuaBehaviour.BoundObject` | Isang entry sa Bound Objects (pangalan at reference). |
| `CVRAssetInfo` | `AssetType`, GUID at impormasyon sa upload sa root ng asset. |

### Mga enum ng CCK [#cck-enums]

Nasa module rin ang mga enum ng CCK, kaya puwedeng direktang isulat ang `CCK.PropPrivacy.owner` (ang isa pang value ay `CCK.PropPrivacy.everyone`). Ang mga enum ay `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Paggawa ng mga object ng CCK [#creating-cck-objects]

Makukuha mula sa scene ang karamihan sa mga type ng CCK, pero may ilang puwedeng gawin mula sa Lua:

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| Uri | Buod |
| --- | --- |
| `RCC` | Pangunahing interface. Sa mga script ng world lamang puwedeng gumawa ng instance nito at gumamit ng mga static na member nito. |
| `RCC_CarControllerV3` | Controller ng sasakyan na sumasaklaw sa throttle, preno, steering, gear, mga setting ng audio at damage ng gulong. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct para sa mga setting ng physics substep. |
| `RCC_CarControllerV3.Gear` | Struct para sa ratio ng bawat gear. |
| `RCC_Camera`, `RCC_CinematicCamera` | Mga camera rig ng sasakyan. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Mga cosmetic na bahagi ng sasakyan. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Global na state at mga setting ng RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Suporta sa mga sasakyan na inilalagay sa world. |
| `RCC_Inputs` | Struct ng input (throttle, preno, steering, handbrake at clutch). |

Ang mga enum ng module ay `AudioType`, `IndicatorsOn`, `WheelDamage` at `WheelType`, na lahat ay nested sa `RCC_CarControllerV3`.
