---
title: Mga Host Function ng CVR
description: "Lahat ng import sa WASM module na CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), kasama ang mga linker na may binding at mga pagsusuri ng access."
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Dumadaan sa import module na `CVR` ang lahat ng function na partikular sa CVR na puwedeng tawagin ng script mo, mula sa mga manlalaro at prop hanggang sa networking at storage ng file. Mayroon itong 226 na mano-manong isinulat na host function, gaya ng `Player_fn_GetUserId_1`. Para lang sa mga world script ang mga binding ng World, WorldSettings, WorldPermissions at FileStorage. May binding ang iba pa para sa mga world, prop at avatar. Nilalaktawan ng karamihan sa mga getter ang `CheckAccess`. Sinusuri naman ng mga mutator ang may-ari at saklaw.

Para sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) at sa public-scripting na build ng laro noong 2026-11-28 (build 27001621) ang mga table sa ibaba. Ini-import ng module ng CCK ang lahat ng 226 na function ng laro gamit ang parehong mga pangalan. Nagdedeklara rin ito ng 12 import na `CVRClone_*` na walang katumbas na function sa laro, kaya nagko-compile ang `CVR.CVRClone` pero stub lang ito sa lahat ng linker (tingnan ang [Mga Hindi Available](not-exposed.md#in-the-module-but-not-callable)).

## Paano basahin ang mga table

Nasa module na `CVR` ang lahat ng import. Ang mga pangalan ay nasa format na `<Type>_fn_<Method>_<n>` at `<Type>_get_<Property>_<n>` (tingnan ang [Reperensiya ng API](index.md#import-naming)).

Nasa column na C# API ang miyembrong isusulat mo sa code, mula sa mga CCK stub sa namespace na `CVR` at `WasmScripting` (`Assembly-CSharp.dll`). Ang May-ari at Saklaw ang mga mask na ipinapasa sa `CheckAccess(owner, scope, targetScope)`. Kapag `none` ang nakalagay, walang tawag sa `CheckAccess`. Kung sinusuri ang scope mask laban sa isang handle na ipinasa bilang argument, nakalagay sa cell ang pangalan ng argument, gaya ng `Self (target)`. Sa ilalim ng bawat heading, ang "all" ay para sa world linker at prop linker (prop at avatar). Ang "world" ay para lang sa world script. Kapag ginamit sa prop o avatar script ang import na para lang sa world, stub ang tatakbo at magbabalik ito ng default na value.

Magti-throw din ng `InvalidOperationException` ang bawat function kapag tinawag mo ito sa thread na iba sa main thread ng Unity.

Tandaan ang limitasyon para sa avatar na nasa [Reperensiya ng API](index.md#world-linker-versus-prop-linker). Sa build na ito, `None` ang context ng may-ari ng avatar script, kaya magti-throw ng `WasmAccessDeniedException` ang bawat tawag mula sa avatar kung may owner mask ang row, kahit `Any` pa iyon. Mga row lang na may markang `none` ang gumagana sa avatar script.

## Player

Parehong linker (all). C# type na `CVR.Player`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Kasama ang lokal na manlalaro |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Ibinabalik ang `Guid.Empty` kung walang ibinigay na `AccessUserIdentity` ang world |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Gumagana kahit walang pahintulot mula sa world |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | `short` na ID na ginagamit para tukuyin ang padadalhan ng mensahe sa network |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Nagbabalik ng `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Nagbabalik ng `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Magti-throw ng `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Magti-throw ng `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Nagbabalik ng `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Nagbabalik ng `CVR.Prop[]` |

Para igalaw ang lokal na manlalaro, gamitin ang [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition`, at iba pa). Magti-throw ng exception ang mga function na `SetOrigin*` sa itaas kapag tinawag.

## LocalPlayer

Parehong linker (all). C# type na `CVR.LocalPlayer`. Nasa nested class na `LocalPlayer.CharacterController` ang galaw at physics ng lokal na manlalaro. May sarili itong page na [LocalPlayer.CharacterController](character-controller.md).

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player` handle ng sarili mong manlalaro |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Itinatago ang ulo ng lokal na avatar para sa camera na iyon. Dapat nasa loob ng content mo ang camera |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Kung nagpo-port ka ng lumang script, nasa `LocalPlayer.CharacterController` na ang mga kapalit ng mga function gaya ng `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision`. Wala na sa `LocalPlayer` ang mga lumang function na iyon.

## Avatar

Parehong linker (all). C# type na `CVR.Avatar`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Avatar kung saan tumatakbo ang script na ito. `null` sa labas ng avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Puwedeng i-set ng world o prop script sa kahit anong avatar |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Parehong linker (all). C# type na `CVR.AvatarPoint`, na ibinabalik ng `Player.GetViewPoint()` at `GetVoicePoint()`. Walang tumatawag sa `CheckAccess` sa mga function na ito.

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

Ito ang mga signature ayon sa deklarasyon ng module ng CCK.

| C# API | Resulta | Ibinabalik ng laro |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Ang reference na transform, o `null` kung wala nito ang avatar (tingnan sa ibaba) |
| `Vector3 GetPointPosition()` | posisyon sa world space | Posisyon ng reference na transform, o ang fallback na point kung wala nito |
| `Vector3 GetLocalPointPosition()` | posisyon sa local space | Relative sa bone sa ulo (viewpoint) o sa parent na bone ng voice point |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Posisyon ng point na binawasan ng posisyon ng root ng avatar |
| `Quaternion GetPointRotation()` | rotation sa world space | |
| `Quaternion GetLocalPointRotation()` | rotation sa local space | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotation ng point relative sa rotation ng root ng avatar |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | mga direksiyon sa world space | Mga axis ng reference na transform, o ng fallback na point kung walang reference |

Ang `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` at `AvatarHeadPoint` sa `Assembly-CSharp.dll` ang gumagawa ng mga puntong ito. Kapag nag-load ang avatar, gumagawa ang laro ng reference na transform para sa viewpoint bilang child ng bone sa ulo ng avatar. Para sa voice point, ginagamit ang bone na pinili sa voice parent setting ng avatar. Inilalagay ang transform sa posisyon ng viewpoint o voice point at iniikot ito para tumapat ang harap nito sa harap ng avatar sa rest pose. Kaya gumagalaw at umiikot ang viewpoint kasabay ng bone sa ulo, pati sa pagtingala o pagyuko kung ganoon ang galaw ng bone. Kung kailangan mong tumutok nang eksakto sa crosshair, gamitin ang `Camera.main` (tingnan ang [Mga Camera ng CVR](cvr-camera.md#the-players-view-cameramain)).

Kung hindi humanoid ang avatar o kung minarkahang nakatago ang point, gagamit ang bawat getter ng fallback na point na 1.6 m sa ibabaw ng object ng manlalaro. Walang nagse-set sa flag na iyon sa kasalukuyang build ng laro. Pareho ang rotation ng fallback na point at ng object ng manlalaro, kaya walang pitch ang forward vector nito. Ang reference at fallback na transform ay mga game object na may tag na `ABI_INTERNAL_OBJECT`. Saklaw na `ExternalContent` ang mga handle nila, kaya read-only ang access mo.

## Prop

Parehong linker (all). Wrapper ng `CVRSpawnable` ang C# type na `CVR.Prop`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Prop kung saan tumatakbo ang script na ito. `null` sa labas ng prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Tinatawag ang `CVRSpawnable.Delete()`. Gumagana mula sa world at sa prop script sa client ng nag-spawn nito |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Sa "Any (target)", tatanggihan pa rin ang handle na may saklaw na `None` (isang prefab asset).

## Portal

Parehong linker (all). C# type na `CVR.Portal`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Binabalewala ang tawag kung hindi na valid ang portal |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Parehong linker (all). C# type na `WasmScripting.Networking`. Walang tumatawag sa `CheckAccess` sa mga function na ito. Tingnan ang [Networking](../networking.md) para sa paraan ng pagpapadala ng mensahe at sa mga limitasyon nito.

| Import | C# API | Mga detalye |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` o `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Tinatanggap ng host ang `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Sa guest hinahawakan ang loopback. Walang inilalagay na mensahe ang host sa queue para sa lokal na client |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | True kung lalampas sa 262144 byte ang queue o kung lampas sa 8128 byte na limit ng batch ang mensahe kasama ang 15 byte ng mga header |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Kasalukuyang nagamit na halaga sa burst budget, na hinati sa 32768. Walang itinakdang range para sa resulta |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Placeholder sa kasalukuyang build ng laro. Raw handle na `0` ang ibinabalik agad, kaya nakakakuha ang guest ng `Player` wrapper na walang katumbas na manlalaro. Laging false ang `GetInstanceOwner() == LocalPlayer.PlayerObject`. Gamitin ang pattern na pumipili ng pinakamababang network ID sa [Networking](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Mga millisecond |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Nagbabalik ng `0` sa build na ito |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Kasalukuyang Unix time sa ms na binawasan ng oras ng pagsisimula. Sa build na ito, katumbas ito ng kasalukuyang Unix time |

Dumadaan ang mga papasok na mensahe sa guest export na `CVR_Networking_OnReceiveMessage`. Sa script mo, makikita mo ito bilang delegate na `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Parehong linker (all). C# type na `WasmScripting.WasmUtils`. Walang public na CCK stub ang `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` at `WasmUtils_fn_CrashVM_1` sa `CVR.CCK.Wasm`. Sa loob lang ng WASM module ng CCK tinatawag ang mga ito. Sa host, nakahati ang mga function na ito sa `WasmScripting.UtilBindings` at `WasmScripting.WasmUtilsBindings`.

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Saklaw ng handle ayon sa host |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Context ng may-ari ng VM na ito |
| `WasmUtils_fn_IsDestroyed_1` | runtime | none | none | True kung wala na ang object na hawak ng wrapper. Ginagawa rin ng `ProxyExtensions.IsDestroyed()` sa editor ang parehong pagsusuri sa C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | runtime | Any | Self (GameObject) | Nagdaragdag ng `WasmRuntimeBehaviour` at tinatawag ang `LateInitialize` gamit ang ID ng behaviour |
| `WasmUtils_fn_CrashVM_1` | runtime | none | none | Minamarkahan ang VM bilang nag-crash at nagti-throw ng exception |

Walang host import ang `WasmUtils.GetObjectContext()` dahil mismong guest ang sumasagot dito.

## World

World linker lang (world). C# type na `CVR.World`.

| Import | C# API | Mga detalye |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Magti-throw ng `NotImplementedException` sa build na ito |
| `World_get_Name_1` | `Name` | Magti-throw ng `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Magti-throw ng `NotImplementedException` |

## WorldSettings

World linker lang (world). C# type na `CVR.WorldSettings`. Tingnan ang [Mga Setting ng World](world-settings.md).

| Import | C# API | May-ari | Saklaw | Tinatawag |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

World linker lang (world). C# type na `WasmScripting.WorldPermissions`. Nasa `WasmScripting.WorldPermissionsBindings` ang host binding sa CCK at sa laro. Tingnan ang [Mga Pahintulot ng World](../world-permissions.md).

| Import | C# API | May-ari | Saklaw | Mga detalye |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Binabasa mula sa guest memory ang mga hinihinging pahintulot at puwedeng magbukas ng prompt para hingin ang mga iyon |

Ibinabalik ang mga ibinigay na pahintulot sa pamamagitan ng guest export na `CVR_WorldPermissions_OnWorldPermissionsChanged`. Mababasa mo ang mga ito sa `WorldPermissions.CurrentPermissions`.

## FileStorage

World linker lang (world). C# type na `WasmScripting.FileStorage`. Sinusuri ng bawat function ang `(Any, Any)`. Magti-throw ang `FileStorageManager` kung walang `FileStorageApiAllowed` ang world. Tingnan ang [Storage ng File](../file-storage.md).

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

## Mga API sa labas ng module na CVR

May ilang API ng CVR sa labas ng module na ito. Walang host function ang `CVR.CVRInput` dahil nagbabasa ito ng struct na isinusulat ng host sa guest memory (tingnan ang [CVR Input](cvr-input.md)). May mga stub ang `CVR.CVRCamera` sa CCK, pero wala itong host function sa build na ito (tingnan ang [Mga Camera ng CVR](cvr-camera.md)). Manual na binding sa import module na `UnityEngine` ang `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` at `GameObject.GetComponent*` / `AddComponent`. Nasa namespace na `WasmScripting.Bindings.Manual` sa `Assembly-CSharp.dll` ang implementasyon ng mga ito (tingnan ang [Saklaw ng mga Binding](bindings-surface.mdx)).

## Pinagmulan

| Code | Gamit |
| --- | --- |
| Namespace na `WasmScripting` sa `Assembly-CSharp.dll` | Mga kopya ng host binding sa CCK. |
| Mga CCK stub sa mga namespace na `CVR` at `WasmScripting` (`Assembly-CSharp.dll`) | C# API na ginagamit mo sa pag-compile. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Mga kopya sa laro. |
| `BindingManager` | Aling mga grupo ang nakukuha ng bawat linker. |
| `WasmNetworkManager` | Queue at mga limitasyon sa networking. |

## Kaugnay na mga page

Ipinapaliwanag sa [Reperensiya ng API](index.md) kung paano nahahati ang mga binding sa mga linker at kung paano gumagana ang pagsusuri ng access. Tingnan din ang [LocalPlayer.CharacterController](character-controller.md) at [Mga Pahintulot](../permissions.md).
