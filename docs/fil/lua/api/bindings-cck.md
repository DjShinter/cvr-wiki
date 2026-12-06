---
title: "Mga Binding ng CCK at RCC"
description: "Mga component ng CCK at mga type ng Realistic Car Controller na magagamit sa Lua ng ChilloutVR mula sa mga module na CVR.CCK at RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Dalawang module ang nagbibigay sa Lua ng access sa mga component ng CCK at sa mga sasakyan. Nagbibigay ang `require("CVR.CCK")` ng 83 type ng component ng CCK, kasama ang mga enum at ilang constructor, habang nagbibigay ang `require("RCC")` ng 20 type ng Realistic Car Controller. Sa pag-angkop ng lumang script, tandaan na hindi na magagamit sa kasalukuyang build ng laro ang `CVRAvatarPickupMarker`, `SpawnablePickupMarker` at ang `ControlPermission` ng video player.

Ipinaliliwanag sa [Katalogo ng mga Binding](./bindings) kung paano gumagana ang mga wrapper, habang inilalarawan sa [mga pahina ng mga component ng CCK](/cck/) ang gamit ng bawat component.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Nirerehistro ng module ang 83 type ng CCK, na nakapangkat sa mga talahanayan ayon sa gamit.

### Avatar at pickup [#avatar--pickup]

| Uri | Buod |
| --- | --- |
| `CVRAvatar` | Component sa root ng avatar, na may `voicePitch`, `voiceGain`, mga setting ng viseme, `CVRAvatarVisemeMode` at `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Isang entry para sa advanced tagging ng avatar, na may type at mask ng tag. |
| `CVRPickupObject` | Component para sa pickup na may `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` at `IsGrabbedByMe`. |
| `CVRAttachment` | Nagkakabit ng object sa bone o tracker gamit ang `AttachmentType`, `BoneType` at `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Mga type para sa pagkuha at pag-snap ng prop. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Uri | Buod |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instance ng pointer para sa menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Trigger zone ng AAS na tina-target ng pointer. |

### Spawnable at state na naka-sync sa network [#spawnable--networked-state]

| Uri | Buod |
| --- | --- |
| `CVRSpawnable` | Component sa root ng prop, na may `props`, `subSyncs`, metadata ng pag-spawn, `SpawnableType` at `PropPrivacy`. |
| `CVRSpawnableValue` | Isang value ng spawnable na naka-sync. |
| `CVRSpawnableMenuValue` | Value ng spawnable na naka-bind sa menu at ginagawa gamit ang `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Type para sa pag-sync ng sub-transform ng spawnable. Gamitin ang `CCK.NewCVRSpawnableSubSync()` para gumawa ng instance. |
| `CVRSpawnableTrigger` | Zone na nagsisilbing trigger sa spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Pangkalahatang component para sa pag-sync ng object sa network at ang task na kumokontrol sa pag-sync (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Mga parameter na ipinapadala bilang stream sa network (`ReferenceType`). |
| `CVRVariableBuffer` | Buffer kung saan maaaring magbahagi ng mga variable ang mga script. |

### Mga driver [#drivers]

| Uri | Buod |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Gumagamit ng mga source ng CCK upang kontrolin ang mga parameter ng Animator (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Mga zone kung saan ine-enable o dini-disable ang body IK (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Gumagamit ng audio upang kontrolin ang material (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Kinokontrol ang mga material o shader sa runtime (`Type`). |
| `CVRCustomRenderTextureUpdater` | Nagre-refresh ng CRT. |

:::note[Mga paparating na pagbabago sa public-nightly]
Mula sa build 27128313 (2026-12-03), may property ang wrapper ng `CVRCustomRenderTextureUpdater` na `updatePeriod : float`, na nagtatakda ng pagitan ng mga update sa segundo (`0` para mag-update sa bawat frame). Mababasa ito ng mga avatar, prop at world script anuman ang may-ari ng component, habang walang access dito ang mga event script. Maaari lamang itakda ang property kung nasa content na kinalalagyan ng script ang component (saklaw na `SELF`). Tingnan ang [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaksiyon [#interaction]

| Uri | Buod |
| --- | --- |
| `CVRInteractable` | Minamarkahan ang object bilang interactable. Pinapagana ng `CustomTrigger()` ang mga action ng custom trigger, habang isang action na tinukoy ayon sa index ang pinapagana ng `CustomTriggerAtIndex(int)`. |
| `CVRInteractableAction` | Isang action na maaaring i-bind (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Payload ng operation ng action, na may tiyak na type (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Mga zone para sa state ng toggle. |
| `CVRAction` | Component na nagmamarka ng action. |
| `CVRPointer` | Component na nagsisilbing pointer sa menu o para sa interaksiyon. |
| `Interactable` | Base class ng mga interactable sa `ABI_RC.Core.InteractionSystem.Base`. |

### World at instance [#world--instance]

| Uri | Buod |
| --- | --- |
| `CVRBuilderSpawnable` | Nagrerehistro ng spawnable mula sa world. |
| `CVRDataStore` | Component na nagsisilbing imbakan ng data sa world. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Mga constraint at LOD na nakabatay sa distansya. |
| `CVRMovementParent` | Nagtatakda ng transform bilang parent na sinusundan ng galaw ng manlalaro. |
| `CVRNavController` | Gumagamit ng NavMesh upang kontrolin ang paggalaw ng AI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Mga katalogo at library para sa mga object sa world. |
| `CVRMirror` | Component para sa salamin. |
| `CVRPortalMarker` | Nagmamarka ng destinasyon ng portal. |
| `CVRSkyboxManipulator` | Kinokontrol ang skybox sa runtime. |
| `CVRCameraHelper` | Helper na ginagamit sa frustum ng camera. |
| `CVRBlitter` | Nagbi-blit ng RenderTexture. |
| `CVRSharedPhysicsController` | Kumokontrol sa pinagsasaluhang physics scene. |
| `FluidVolume` | Volume kung saan maaaring lumangoy. |
| `GravityZone` | Pinapalitan ang gravity sa loob lamang ng zone. |
| `GameInstanceController` | Kumokontrol sa isang instance. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Mga type para sa UI ng scoreboard. |
| `ControlPoint` | Puntong kailangang sakupin bilang objective. |

### Haptics at face tracking [#haptics--face-tracking]

| Uri | Buod |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Mga zone para sa haptics. |
| `CVRFaceTracking` | Nagbibigay ng access sa mga parameter ng face tracking. |
| `CVRParticleSound` | Nagpe-play ng tunog kapag may collision ang particle. |

:::note[Mga paparating na pagbabago sa public-nightly]
Mula sa build 27075534 (2026-12-02), kasama sa wrapper ng `CVRFaceTracking` ang mga member sa ibaba. Gaya ng mga dati nang property ng wrapper, mababasa ang mga ito ng mga avatar, prop at world script anuman ang may-ari ng component, habang walang access dito ang mga event script. Maaari lamang itakda ang dalawang property na `PauseBuiltIn` kung nasa content na kinalalagyan ng script ang component (saklaw na `SELF`). Sa `CCK.CVRFaceTracking` naman magagamit ang static helper. Inilalarawan sa [CVR Face Tracking](/cck/components/cvr-face-tracking) kung ano ang kinokontrol ng mga member na ito.

| Member | Paglalarawan |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Maaaring basahin o itakda. Nagsasaad kung maaaring i-pause ng component ang built-in na pagkurap kapag nagma-map ito ng expression para sa pagpikit ng mata. |
| `PauseBuiltInGaze : bool` | Maaaring basahin o itakda. Nagsasaad kung maaaring i-pause ng component ang built-in na paggalaw ng mata kapag nagma-map ito ng expression para sa direksiyon ng tingin. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Nagbabalik ng true ang static na method kung may kahit isang aktibong component sa listahan na naka-enable ang face tracking at nagproseso ng mga expression ng mata o bibig sa huling lokal na update nito habang may kaukulang tracking data. Para sa mata, kailangang may nakatakdang `FaceMesh` at nasa Unified Expressions mode ang component. Para sa bibig, maaaring alinmang mode. Ipinapakita ng `eyes` at `mouth` kung aling mga expression ang naproseso. Hindi kailanman binibilang ang mga remote na kopya. |

Inalis sa build 27128313 (2026-12-03) ang iba pang member na idinagdag sa build 27075534, kabilang ang `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions` at `SyncUpdatedMouthExpressions`, pati ang mga static na `AnyBlinkingOverride` at `AnyGazeOverride`. Kung gumagamit ng mga member na ito ang script sa naunang nightly build, alisin ang mga reference sa kanila sa script.
:::

### Combat at damage [#combat--damage]

| Uri | Buod |
| --- | --- |
| `CombatSystem` | Mga patakarang sinusunod sa combat (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Mga event na nauugnay sa damage. |
| `Health`, `ObjectHealth` | Mga component na humahawak sa HP. |
| `GunController` | Kumokontrol sa baril. |
| `ForceApplicator` | Naglalapat ng puwersa para sa pagtulak o knockback. |
| `PhysicsInfluencer` | Nakaaapekto sa physics ng indibidwal na object. |

### Video [#video]

| Uri | Buod |
| --- | --- |
| `CVRVideoPlayer` | Video player na may `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` at `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Mga type para sa pag-play ng playlist. |

### Mga shader [#shaders]

| Uri | Buod |
| --- | --- |
| `PlayerMaterialParser` | Nagpa-parse ng mga global na value ng shader ng bawat manlalaro. |

### Mga binding para sa pag-script [#scripting-bridge]

| Uri | Buod |
| --- | --- |
| `CVRBaseLuaBehaviour` | Base class ng bawat Lua behaviour ng CVR, na inilalarawan sa [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua behaviour ng prop o avatar na tumatakbo sa client. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct para sa isang hanay ng `BoundObjects` na naglalaman ng pangalan at reference. |
| `CVRAssetInfo` | Naglalaman ng `AssetType`, GUID at mga detalye ng pag-upload sa root ng asset. |

### Mga enum ng CCK module (walang kailangang instance ng wrapper) [#cck-module-enums-accessed-without-a-wrapper-instance]

Gumagamit ang `CVR_CCKLuaModule` ng `UserData.CreateStatic` upang irehistro ang mga enum, kaya maaaring direktang isulat ang `CCK.PropPrivacy.Private`. Kabilang sa mga nirerehistro ang `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` at `Type` (`CVRMaterialDriverTask.Type`).

### Mga constructor ng CCK module [#cck-module-constructors]

Sa scene kinukuha ang karamihan sa mga type ng CCK, pero maaaring gumawa ng mga instance ng ilan sa mga ito mula sa Lua gamit ang mga constructor sa ibaba.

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
| `RCC` | Pangunahing interface ng RCC. |
| `RCC_CarControllerV3` | Controller ng sasakyan na humahawak sa throttle, preno, pagliko, gear, mga setting ng audio at damage sa gulong. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct para sa mga setting ng physics substep. |
| `RCC_CarControllerV3.Gear` | Struct na naglalaman ng ratio ng isang gear. |
| `RCC_Camera`, `RCC_CinematicCamera` | Mga rig para sa camera ng sasakyan. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Mga piyesa para sa itsura ng sasakyan. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Mga type para sa global na state at configuration ng RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Mga type na inilalagay sa world bilang suporta sa mga sasakyan. |
| `RCC_Inputs` | Struct para sa mga input ng throttle, preno, pagliko, handbrake at clutch. |

Ang `AudioType`, `IndicatorsOn`, `WheelDamage` at `WheelType` ang mga enum ng module at lahat ay nasa loob ng `RCC_CarControllerV3`.
