---
title: "Mga Binding ng CCK at RCC"
description: "Mga CCK component at Realistic Car Controller type na magagamit sa ChilloutVR Lua sa pamamagitan ng mga module na CVR.CCK at RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

May dalawang module na nagbibigay ng access sa mga CCK component at sasakyan mula sa Lua. Sa `require("CVR.CCK")`, magagamit mo ang 83 type ng CCK component kasama ang mga enum at ilang constructor. Sa `require("RCC")` naman, magagamit mo ang 20 type ng Realistic Car Controller. Kung inaangkop mo ang isang lumang script, tandaan na wala nang access sa `CVRAvatarPickupMarker`, `SpawnablePickupMarker` at sa `ControlPermission` ng video player sa kasalukuyang build ng laro.

Nasa [Katalogo ng mga Binding](./bindings) kung paano gumagana ang mga wrapper. Para malaman kung ano ang ginagawa ng bawat component, tingnan ang [mga page ng CCK component](/cck/).

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

Nagrerehistro ang module ng 83 CCK type. Pinangkat ang mga ito sa mga table ayon sa gamit.

### Avatar at pickup

| Type na may wrapper | Buod |
| --- | --- |
| `CVRAvatar` | Root component ng avatar. `voicePitch`, `voiceGain`, settings ng viseme, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Isang entry ng advanced tagging sa avatar (type at mask ng tag). |
| `CVRPickupObject` | Component para sa pickup. `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`. |
| `CVRAttachment` | Ikinakabit ang isang object sa bone o tracker. `AttachmentType`, `BoneType`, `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Suporta sa paghawak at pag-snap ng prop. |

### Advanced Avatar Settings

| Type na may wrapper | Buod |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instance ng pointer sa menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Trigger zone ng AAS na nagsisilbing target ng pointer. |

### Spawnable at state na naka-sync sa network

| Type na may wrapper | Buod |
| --- | --- |
| `CVRSpawnable` | Root component ng prop. `props`, `subSyncs`, metadata ng pag-spawn, `SpawnableType`, `PropPrivacy`. |
| `CVRSpawnableValue` | Isang naka-sync na value sa spawnable. |
| `CVRSpawnableMenuValue` | Value ng spawnable na nakatali sa menu (gamitin ang `CCK.NewCVRSpawnableMenuValue()` para gumawa nito). |
| `CVRSpawnableSubSync` | Pag-sync ng sub-transform ng spawnable (gamitin ang `CCK.NewCVRSpawnableSubSync()` para gumawa nito). |
| `CVRSpawnableTrigger` | Trigger zone sa spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Pangkalahatang pang-sync ng object sa network at ang task na nagpapatakbo nito (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Mga parameter na ipinapadala sa network stream. `ReferenceType`. |
| `CVRVariableBuffer` | Buffer ng mga variable na pinaghahatian ng mga script. |

### Mga driver

| Type na may wrapper | Buod |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Kinokontrol ang mga parameter ng Animator gamit ang mga source mula sa CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Mga zone na nag-e-enable o nagdi-disable ng body IK (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Pagkontrol ng material gamit ang audio (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Pagkontrol ng material o shader sa runtime (`Type`). |
| `CVRCustomRenderTextureUpdater` | Nire-refresh ang CRT. |

:::note[Darating sa public-nightly]
Simula sa build 27128313 (2026-12-03), nasa wrapper ng `CVRCustomRenderTextureUpdater` ang property na `updatePeriod : float`, na nagsasaad kung ilang segundo ang pagitan ng mga update (mag-a-update kada frame kapag `0`). Mababasa ito ng mga avatar, prop at world script kahit kanino ang component. Walang access ang mga event script, at mase-set mo lang ito sa component na nasa sarili mong content (saklaw na `SELF`). Tingnan ang [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaksiyon

| Type na may wrapper | Buod |
| --- | --- |
| `CVRInteractable` | Minamarkahan ang isang object bilang interactable. Tina-trigger ng `CustomTrigger()` ang mga custom trigger action nito, at isang action ayon sa index ang tina-trigger ng `CustomTriggerAtIndex(int)`. |
| `CVRInteractableAction` | Isang action na puwedeng i-bind (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Payload na may type para sa operation ng action (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Mga zone para sa toggle state. |
| `CVRAction` | Component na nagsisilbing marker ng action. |
| `CVRPointer` | Pointer component para sa menu o interaksiyon. |
| `Interactable` | Base na interactable mula sa `ABI_RC.Core.InteractionSystem.Base`. |

### World at instance

| Type na may wrapper | Buod |
| --- | --- |
| `CVRBuilderSpawnable` | Pagrehistro ng spawnable sa world. |
| `CVRDataStore` | Component para sa data store ng world. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Mga constraint at LOD na nakadepende sa distansya. |
| `CVRMovementParent` | Ginagawang parent ng galaw ng manlalaro ang isang transform. |
| `CVRNavController` | Driver ng NavMesh para sa AI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Mga katalogo at library ng object sa world. |
| `CVRMirror` | Component ng salamin. |
| `CVRPortalMarker` | Marker ng destinasyon ng portal. |
| `CVRSkyboxManipulator` | Pangkontrol ng skybox sa runtime. |
| `CVRCameraHelper` | Helper para sa frustum ng camera. |
| `CVRBlitter` | Pang-blit ng RenderTexture. |
| `CVRSharedPhysicsController` | Controller ng pinaghahatiang physics scene. |
| `FluidVolume` | Volume na puwedeng languyan. |
| `GravityZone` | Nag-o-override ng gravity sa loob ng zone. |
| `GameInstanceController` | Controller para sa bawat instance. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | UI ng scoreboard. |
| `ControlPoint` | Objective na kailangang i-capture. |

### Haptics at face tracking

| Type na may wrapper | Buod |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Mga haptic zone. |
| `CVRFaceTracking` | Access sa mga parameter ng face tracking. |
| `CVRParticleSound` | Nagpapatunog kapag may collision ang particle. |

:::note[Darating sa public-nightly]
Simula sa build 27075534 (2026-12-02), kasama na sa wrapper ng `CVRFaceTracking` ang mga miyembro sa ibaba. Gaya ng dati nang mga property ng wrapper, mababasa ang mga ito ng mga avatar, prop at world script kahit kanino ang component. Walang access ang mga event script. Mase-set mo lang ang dalawang `PauseBuiltIn` property sa component na nasa sarili mong content (saklaw na `SELF`). Nasa `CCK.CVRFaceTracking` ang static helper. Tingnan ang [CVR Face Tracking](/cck/components/cvr-face-tracking) para malaman kung ano ang kinokontrol ng mga ito.

| Miyembro | Paglalarawan |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Read-write. Kung puwedeng i-pause ng component ang built-in na pagkurap kapag nagma-map ito ng expression na nakapikit ang mata. |
| `PauseBuiltInGaze : bool` | Read-write. Kung puwedeng i-pause ng component ang built-in na paggalaw ng mata kapag nagma-map ito ng expression para sa direksiyon ng tingin. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Static. True kung may aktibong component sa listahan na naka-on ang face tracking at, sa huling lokal na update nito, naproseso nito ang expression ng mata (naka-set ang `FaceMesh` at nasa Unified Expressions mode) habang may eye tracking data, o naproseso nito ang expression ng bibig (sa alinmang mode) habang may mouth tracking data. Makikita sa `eyes` at `mouth` kung alin ang naproseso. Hindi binibilang ang mga remote na kopya. |

Inalis sa build 27128313 (2026-12-03) ang iba pang miyembrong idinagdag ng build 27075534, kabilang ang `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions` at `SyncUpdatedMouthExpressions`, pati ang mga static na `AnyBlinkingOverride` at `AnyGazeOverride`. Alisin ang mga ito sa script mo kung ginamit mo ang mga ito sa naunang nightly build.
:::

### Combat at damage

| Type na may wrapper | Buod |
| --- | --- |
| `CombatSystem` | Mga patakaran ng combat (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Mga event ng damage. |
| `Health`, `ObjectHealth` | Mga component para sa HP. |
| `GunController` | Controller ng baril. |
| `ForceApplicator` | Pinagmumulan ng tulak o knockback. |
| `PhysicsInfluencer` | Impluwensiya sa physics ng bawat object. |

### Video

| Type na may wrapper | Buod |
| --- | --- |
| `CVRVideoPlayer` | Video player. `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Playback ng playlist. |

### Mga shader

| Type na may wrapper | Buod |
| --- | --- |
| `PlayerMaterialParser` | Pina-parse ang mga global na value ng shader para sa bawat manlalaro. |

### Koneksiyon sa mga script

| Type na may wrapper | Buod |
| --- | --- |
| `CVRBaseLuaBehaviour` | Base class ng lahat ng CVR Lua behaviour. Tingnan ang [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua behaviour na tumatakbo sa client para sa mga prop o avatar. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct para sa isang row ng `BoundObjects` (pangalan at reference). |
| `CVRAssetInfo` | `AssetType`, GUID at impormasyon ng upload sa root ng asset. |

### Mga enum ng CCK module (magagamit kahit walang instance ng wrapper)

Nirerehistro ito ng `CVR_CCKLuaModule` gamit ang `UserData.CreateStatic`, kaya puwede mong isulat nang direkta ang `CCK.PropPrivacy.Private`. Ang mga nakarehistrong enum ay `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Mga constructor ng CCK module

Sa scene mo makukuha ang karamihan sa mga CCK type. Puwede kang gumawa ng ilan sa mga ito mula sa Lua gamit ang mga constructor sa ibaba.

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

| Type na may wrapper | Buod |
| --- | --- |
| `RCC` | Pangunahing facade ng RCC. |
| `RCC_CarControllerV3` | Controller ng sasakyan para sa throttle, preno, pagpihit, gear, settings ng audio at damage sa gulong. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct ng configuration ng mga physics substep. |
| `RCC_CarControllerV3.Gear` | Struct ng ratio ng bawat gear. |
| `RCC_Camera`, `RCC_CinematicCamera` | Mga camera rig ng sasakyan. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Mga cosmetic na piyesa ng sasakyan. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Global na state at configuration ng RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Suporta para sa mga sasakyang nakalagay sa world. |
| `RCC_Inputs` | Struct ng input (throttle, preno, pagpihit, handbrake at clutch). |

Ang mga enum ng module ay `AudioType`, `IndicatorsOn`, `WheelDamage` at `WheelType`. Lahat ay nasa loob ng `RCC_CarControllerV3`.
