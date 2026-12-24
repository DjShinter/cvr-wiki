---
title: Mga Host Function ng CVR
description: "Reperensiya ng lahat ng import sa WASM module na CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions at FileStorage), kasama ang mga linker na nagbibigay ng binding at ang mga pagsusuri ng access."
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Sa import module na `CVR` dumaraan ang lahat ng function na partikular sa CVR na maaaring tawagin ng script, mula sa mga function para sa mga manlalaro at prop hanggang sa networking at storage ng file. Naglalaman ang module ng 226 na host function na isinulat nang mano-mano, gaya ng `Player_fn_GetUserId_1`. Para lamang sa mga world script ang mga binding ng World, WorldSettings, WorldPermissions at FileStorage. Magagamit sa mga world, prop at avatar script ang iba pang binding. Nilalaktawan ng karamihan sa mga getter ang `CheckAccess`, samantalang sinusuri ng mga mutator ang may-ari at saklaw.

Saklaw ng mga talahanayan ang CCK 4.0.3-Preview.2-WASM (bersiyon 0.0.86 ng WASM module) kapag ginagamit sa public-scripting na build ng laro noong 2026-12-08 (build 27217775), ang stable release na 2026.4.0 na may suporta sa scripting. Ini-import ng module ng CCK ang lahat ng 226 na function ng laro sa mga pangalan ding ginagamit ng laro. Nagdedeklara rin ang module ng 12 import na `CVRClone_*` na walang depinisyon sa laro, kaya nai-compile ang `CVR.CVRClone` pero stub lamang ito sa lahat ng linker (tingnan ang [Mga API na Hindi Available](not-exposed.md#in-the-module-but-not-callable)).

## Mga kombensiyon sa reperensiya [#conventions]

Nasa module na `CVR` ang lahat ng import, at sumusunod ang mga pangalan sa mga format na `<Type>_fn_<Method>_<n>` at `<Type>_get_<Property>_<n>` (tingnan ang [Reperensiya ng API](index.md#import-naming)).

Nakalista sa kolum na C# API ang mga member na ginagamit sa code, ayon sa mga stub ng CCK sa mga namespace na `CVR` at `WasmScripting` (`Assembly-CSharp.dll`). Ipinapakita naman ng May-ari at Saklaw ang mga mask na ipinapasa sa `CheckAccess(owner, scope, targetScope)`. Ang `none` ay nangangahulugang hindi tinatawag ng function ang `CheckAccess`. Kung ang saklaw ng isang handle na ipinasa bilang argument ang itinutugma sa mask ng saklaw, makikita sa selda ang pangalan ng argument na iyon, gaya ng `Self (target)`. Sa ilalim ng bawat pamagat ng seksiyon, ang "all" ay tumutukoy sa world linker at prop linker (para sa mga prop at avatar), at ang "world" ay nangangahulugang para lamang sa mga world script ang mga import. Sa mga prop o avatar script, stub na nagbabalik ng default na value ang pumapalit sa mga import na para lamang sa world.

Naglalabas din ang bawat function ng `InvalidOperationException` kapag tinawag mula sa ibang thread bukod sa main thread ng Unity.

Nalalapat sa lahat ng talahanayan ang limitasyon para sa mga avatar na inilalarawan sa [Reperensiya ng API](index.md#world-linker-versus-prop-linker). Sa build na ito, `None` ang context ng may-ari ng avatar script, kaya naglalabas ng `WasmAccessDeniedException` ang anumang function na may mask ng may-ari kapag tinawag mula sa avatar, kahit `Any` ang mask. Ang mga function lamang na may markang `none` ang gumagana sa avatar script.

## Player [#player]

May binding sa parehong linker (all) ang C# type na `CVR.Player`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Kabilang sa resulta ang lokal na manlalaro |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Ibinabalik ang `Guid.Empty` maliban kung ipinagkaloob ng world ang `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Hindi kailangan ng pahintulot mula sa world |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | `short` na ID na tumutukoy sa padadalhan ng mensahe sa network |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Ibinabalik ang isang `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Ibinabalik ang isang `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Naglalabas ng `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Naglalabas ng `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Ibinabalik ang isang `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Ibinabalik ang `CVR.Prop[]` |

Para baguhin ang posisyon ng lokal na manlalaro, gamitin ang [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition` at iba pa). Iwasang gamitin para rito ang mga function na `SetOrigin*` na nakalista sa itaas.

## LocalPlayer [#localplayer]

May binding sa parehong linker (all) ang C# type na `CVR.LocalPlayer`. Nasa nested class na `LocalPlayer.CharacterController` ang mga function para sa paggalaw at physics ng lokal na manlalaro. Nasa [LocalPlayer.CharacterController](character-controller.md) ang reperensiya ng class na iyon.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player` handle ng lokal na manlalaro |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Itinatago ang ulo ng lokal na avatar sa view ng camera na iyon. Kailangang nasa loob ng content ng script ang camera |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Sa pag-port ng lumang script, gamitin ang mga kapalit ng `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision` at mga kahalintulad na function. Nasa `LocalPlayer` dati ang mga lumang function na ito, at nasa `LocalPlayer.CharacterController` na ang mga kapalit.

## Avatar [#avatar]

May binding sa parehong linker (all) ang C# type na `CVR.Avatar`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Ibinabalik ang avatar kung saan tumatakbo ang script, o `null` kung nasa labas ng avatar ang script |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Walang limitasyon sa saklaw, kaya maaaring magtakda ng value ang world o prop script para sa anumang avatar |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

May binding sa parehong linker (all) ang C# type na `CVR.AvatarPoint`, na ibinabalik ng `Player.GetViewPoint()` at `GetVoicePoint()`. Hindi tumatawag sa `CheckAccess` ang alinman sa mga function na nakalista rito.

| Import | C# API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (world space) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (world space) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Nasa talahanayan ang mga signature na idineklara sa module ng CCK.

| C# API | Resulta | Ibinabalik ng laro |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Reference transform, o `null` kung walang reference transform ang avatar (tingnan sa ibaba) |
| `Vector3 GetPointPosition()` | posisyon sa world space | Posisyon ng reference transform, o posisyon ng fallback point kung walang reference transform |
| `Vector3 GetLocalPointPosition()` | posisyon sa local space | Posisyon ayon sa coordinate system ng bone sa ulo para sa viewpoint o ng parent na bone para sa voice point |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Posisyon ng point na binawasan ng posisyon ng root ng avatar |
| `Quaternion GetPointRotation()` | rotation sa world space | |
| `Quaternion GetLocalPointRotation()` | rotation sa local space | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotation ng point kung ang rotation ng root ng avatar ang batayan |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | mga direksiyon sa world space | Mga axis ng reference transform, o mga axis ng fallback point kung walang reference transform |

Binubuo ng `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` at `AvatarHeadPoint` sa `Assembly-CSharp.dll` ang mga point na ito. Kapag nag-load ang avatar, gumagawa ang laro ng reference transform para sa viewpoint bilang child ng bone sa ulo ng avatar. Para naman sa voice point, ginagawang parent ang bone na pinili sa voice parent setting ng avatar. Inilalagay ng laro ang reference transform sa posisyon ng viewpoint o voice point at iniikot ito para magkatugma ang direksiyon ng harap nito at ng avatar sa rest pose. Kaya kasabay ng bone sa ulo ang paggalaw at pag-ikot ng viewpoint, kasama ang pagtingala o pagyuko ayon sa galaw ng bone. Hiwalay sa camera ang viewpoint, kaya gamitin ang `Camera.main` kung kailangang eksaktong tumugma sa crosshair ang direksiyon ng pagtutok. Tingnan ang [Mga Camera ng CVR](cvr-camera.md#the-players-view-cameramain).

Kung hindi humanoid ang avatar o may flag na nagsasaad na nakatago ang point, gumagamit ang bawat getter ng fallback point na 1.6 m sa itaas ng object ng manlalaro. Walang nagtatakda sa flag na iyon sa kasalukuyang build ng laro. Kapareho ng rotation ng object ng manlalaro ang rotation ng fallback point, kaya walang pitch ang forward vector ng fallback point. Ang mga transform na ginagamit bilang reference at fallback ay nasa mga GameObject na may tag na `ABI_INTERNAL_OBJECT`. `ExternalContent` ang saklaw ng mga handle, kaya mababasa ang mga transform pero hindi maaaring ilipat.

## Prop [#prop]

May binding sa parehong linker (all) ang C# type na `CVR.Prop`, na nagsisilbing wrapper ng `CVRSpawnable`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Ibinabalik ang prop kung saan tumatakbo ang script, o `null` kung nasa labas ng prop ang script |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Tinatawag ang `CVRSpawnable.Delete()`. Maaaring tawagin mula sa world o mula sa prop script sa client ng nag-spawn ng prop |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Tinatanggihan pa rin ng "Any (target)" ang handle na may saklaw na `None`, gaya ng handle ng isang prefab asset.

## Portal [#portal]

May binding sa parehong linker (all) ang C# type na `CVR.Portal`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Binabalewala ang tawag kapag hindi na valid ang portal |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking [#networking]

May binding sa parehong linker (all) ang C# type na `WasmScripting.Networking`. Hindi tumatawag sa `CheckAccess` ang alinman sa mga function nito. Nasa [Networking](../networking.md) ang paliwanag tungkol sa pagdaloy ng mga mensahe at sa mga budget.

| Import | C# API | Mga detalye |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` o `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Tinatanggap ng host ang `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Ang guest ang humahawak sa loopback, at hindi kailanman naglalagay ang host ng mensahe sa queue para sa lokal na client |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Ibinabalik ang true kung lalampas sa 262144 byte ang queue o kung ang mensahe pa lamang, kasama ang 15 byte para sa mga header, ay lampas na sa limitasyong 8128 byte kada batch |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Kasalukuyang nagamit na bahagi ng burst budget, na kinukuwenta sa paghahati ng nagamit na halaga sa 32768. Hindi nililimitahan sa isang takdang range ang resulta |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Placeholder sa kasalukuyang build ng laro. Ibinabalik ang raw handle na `0` nang hindi hinahanap ang may-ari, kaya ang natatanggap ng guest ay isang `Player` wrapper na walang katumbas na manlalaro. Laging false ang `GetInstanceOwner() == LocalPlayer.PlayerObject`. Gamitin ang pattern sa [Networking](../networking.md#authority-patterns) na pumipili ng pinakamababang network ID |
| `Networking_get_Ping_1` | `Ping` | Sinusukat sa millisecond |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Ibinabalik ang `0` sa build na ito ng laro |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Kasalukuyang Unix time sa ms na binawasan ng oras ng pagsisimula, kaya sa build na ito, katumbas ng kasalukuyang Unix time ang resulta |

Dumaraan ang mga papasok na mensahe sa guest export na `CVR_Networking_OnReceiveMessage`, na lumilitaw sa script bilang delegate na `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

May binding sa parehong linker (all) ang C# type na `WasmScripting.WasmUtils`. Para sa `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` at `WasmUtils_fn_CrashVM_1`, walang public na stub sa `CVR.CCK.Wasm` ng CCK. Sa loob lamang ng WASM module ng CCK tinatawag ang mga function na ito. Sa host, nakahati ang mga function sa `WasmScripting.UtilBindings` at `WasmScripting.WasmUtilsBindings`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Saklaw ng handle na nakikita ng host |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Context ng may-ari ng kasalukuyang VM |
| `WasmUtils_fn_IsDestroyed_1` | runtime | none | none | Ibinabalik ang true kapag wala na ang object na tinutukoy ng wrapper. Sa editor, ginagawa rin ng `ProxyExtensions.IsDestroyed()` ang pagsusuring iyon sa C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | runtime | Any | Self (GameObject) | Nagdaragdag ng `WasmRuntimeBehaviour`, saka tinatawag ang `LateInitialize` gamit ang ID ng behaviour |
| `WasmUtils_fn_CrashVM_1` | runtime | none | none | Nagmamarka sa VM bilang nag-crash at naglalabas ng exception |

Sa guest mismo kinukuha ng `WasmUtils.GetObjectContext()` ang resulta, kaya wala itong host import.

## World [#world]

Sa world linker lamang (world) may binding ang C# type na `CVR.World`.

| Import | C# API | Mga detalye |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Naglalabas ng `NotImplementedException` sa build na ito ng laro |
| `World_get_Name_1` | `Name` | Naglalabas ng `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Naglalabas ng `NotImplementedException` |

## WorldSettings [#worldsettings]

Sa world linker lamang (world) may binding ang C# type na `CVR.WorldSettings`, na tinalakay sa [Mga Setting ng World](world-settings.md).

| Import | C# API | May-ari | Saklaw | Tinatawag |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Sa world linker lamang (world) may binding ang C# type na `WasmScripting.WorldPermissions`. Ang `WasmScripting.WorldPermissionsBindings` ang host binding sa CCK at sa laro. Tingnan din ang [Mga pahintulot sa world](../world-permissions.md).

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Binabasa sa guest memory ang set ng mga hinihinging pahintulot at maaaring magbukas ng prompt para sa pahintulot |

Dumaraan sa guest export na `CVR_WorldPermissions_OnWorldPermissionsChanged` ang set ng mga pahintulot na ipinagkaloob, at mababasa ang set na iyon sa `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Sa world linker lamang (world) may binding ang C# type na `WasmScripting.FileStorage`. Sinusuri ng bawat function ang `(Any, Any)`, pagkatapos ay naglalabas ng exception ang `FileStorageManager` kung walang `FileStorageApiAllowed` ang world. Nasa [Storage ng File](../file-storage.md) ang mga detalye.

| Import | C# API |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## Mga API sa labas ng module na CVR [#not-in-the-cvr-module]

May ilang API na kaugnay ng CVR na nasa labas ng module na ito. Walang host function ang `CVR.CVRInput` dahil binabasa nito ang struct na isinusulat ng host sa guest memory (tingnan ang [CVR Input](cvr-input.md)). May mga stub naman sa CCK para sa `CVR.CVRCamera`, pero wala itong host function sa build na ito (tingnan ang [Mga Camera ng CVR](cvr-camera.md)). Isinulat nang mano-mano ang mga binding para sa `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` at `GameObject.GetComponent*` / `AddComponent`. Nasa import module na `UnityEngine` ang mga binding, at nasa namespace na `WasmScripting.Bindings.Manual` sa `Assembly-CSharp.dll` ang implementasyon (tingnan ang [Saklaw ng mga Binding](bindings-surface.mdx)).

## Pinagmulan [#source]

| Code | Gamit |
| --- | --- |
| Namespace na `WasmScripting` sa `Assembly-CSharp.dll` | Mga kopya ng mga host binding sa CCK. |
| Mga CCK stub sa mga namespace na `CVR` at `WasmScripting` (`Assembly-CSharp.dll`) | C# API na ginagamit sa pag-compile ng script. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Mga kopya ng mga host binding sa laro. |
| `BindingManager` | Nagtatakda kung aling mga grupo ng binding ang napupunta sa bawat linker. |
| `WasmNetworkManager` | Namamahala sa queue at mga limitasyon sa networking. |

## Mga kaugnay na pahina [#related]

Nasa [Reperensiya ng API](index.md) ang paliwanag tungkol sa paghahati ng mga binding sa mga linker at sa modelo ng pagsusuri ng access. Tingnan din ang [LocalPlayer.CharacterController](character-controller.md) at [Mga Pahintulot at Pagkontrol ng Access](../permissions.md).
