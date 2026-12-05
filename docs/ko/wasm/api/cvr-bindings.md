---
title: CVR 호스트 함수
description: CVR WASM 모듈의 모든 임포트(Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage)와 각 함수가 제공되는 링커 및 접근 검사를 설명합니다.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

스크립트에서 플레이어, 프롭, 네트워킹, 파일 저장소 같은 CVR 전용 기능을 호출하면 모두 `CVR` 임포트 모듈을 거칩니다. 이 모듈에는 `Player_fn_GetUserId_1`처럼 직접 작성한 호스트 함수가 226개 있습니다. World, WorldSettings, WorldPermissions, FileStorage는 월드 스크립트에만 바인딩되며 나머지는 월드, 프롭, 아바타에 모두 바인딩됩니다. 대부분의 접근자는 `CheckAccess`를 건너뛰고, 상태를 변경하는 함수는 소유자와 범위를 검사합니다.

아래 표는 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)과 public-scripting 2026-11-28 게임 빌드(빌드 27001621)를 기준으로 합니다. CCK 모듈은 게임 함수 226개를 모두 같은 이름으로 임포트합니다. 게임에서 정의하지 않은 `CVRClone_*` 임포트도 12개 선언합니다. 따라서 `CVR.CVRClone`은 컴파일되지만 어디서 호출하든 스텁으로 동작합니다. [노출되지 않은 API](not-exposed.md#in-the-module-but-not-callable)를 참고하세요.

## 표 읽는 법

모든 임포트는 `CVR` 모듈에 있으며 이름은 `<Type>_fn_<Method>_<n>`과 `<Type>_get_<Property>_<n>` 형식을 따릅니다. [API 레퍼런스](index.md#import-naming)를 참고하세요.

표의 C# API 열에는 스크립트에서 사용하는 멤버가 나와 있습니다. 이 멤버는 `Assembly-CSharp.dll`의 `CVR` 및 `WasmScripting` 네임스페이스에 있는 CCK 스텁에서 가져옵니다. 소유자와 범위는 `CheckAccess(owner, scope, targetScope)`에 넘기는 마스크이며, `none`은 함수가 `CheckAccess`를 호출하지 않는다는 뜻입니다. 핸들 인수에 범위 마스크를 검사할 때는 `Self (target)`처럼 표에 인수 이름을 함께 표시합니다. 각 제목 아래 링커가 “전체”이면 월드 링커와 프롭 링커(프롭 및 아바타)에 모두 제공되며, “월드 전용”이면 월드 스크립트에서만 사용할 수 있습니다. 프롭이나 아바타 스크립트에서 월드 전용 임포트를 호출하면 기본값을 반환하는 스텁이 실행됩니다.

어느 함수든 Unity 메인 스레드 밖에서 호출하면 `InvalidOperationException`이 발생합니다.

[API 레퍼런스](index.md#world-linker-versus-prop-linker)에 나오는 아바타 관련 제약도 확인하세요. 이 게임 빌드에서 아바타 스크립트의 소유자 컨텍스트는 `None`입니다. 소유자 마스크가 있는 함수는 `Any`인 경우에도 아바타에서 호출하면 `WasmAccessDeniedException`이 발생합니다. 아바타 스크립트에서는 `none`으로 표시된 함수만 실행할 수 있습니다.

## Player

링커는 전체이며 C# 타입은 `CVR.Player`입니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | 로컬 플레이어를 포함합니다 |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | 월드에서 `AccessUserIdentity` 권한을 부여하지 않으면 `Guid.Empty`를 반환합니다 |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | 월드 권한에 관계없이 호출할 수 있습니다 |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | 네트워크 메시지의 수신자를 지정하는 `short` 타입의 ID입니다 |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | `AvatarPoint`를 반환합니다 |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | `AvatarPoint`를 반환합니다 |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | `NotImplementedException`이 발생합니다 |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | `NotImplementedException`이 발생합니다 |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | `CVR.Avatar`를 반환합니다 |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | `CVR.Prop[]`를 반환합니다 |

로컬 플레이어를 움직이려면 [LocalPlayer.CharacterController](character-controller.md)의 `TeleportTo`, `SetPosition` 등을 사용하세요. 위의 `SetOrigin*` 함수는 호출하면 예외가 발생합니다.

## LocalPlayer

링커는 전체이며 C# 타입은 `CVR.LocalPlayer`입니다. 로컬 플레이어의 이동과 물리는 중첩 클래스인 `LocalPlayer.CharacterController`에서 다룹니다. 자세한 내용은 [LocalPlayer.CharacterController](character-controller.md)를 참고하세요.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | 자신의 `Player` 핸들입니다 |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | 해당 카메라에서 로컬 아바타의 머리를 숨깁니다. 카메라는 내 콘텐츠 안에 있어야 합니다 |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

이전 스크립트를 옮기는 중이라면 `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized`, `IgnoreCollision` 같은 함수가 `LocalPlayer`에서 제거됐다는 점에 유의하세요. 같은 기능은 `LocalPlayer.CharacterController`에서 사용할 수 있습니다.

## Avatar

링커는 전체이며 C# 타입은 `CVR.Avatar`입니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | 이 스크립트가 실행되는 아바타를 반환합니다. 아바타에서 실행 중이지 않으면 `null`을 반환합니다 |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | 범위 제한이 없으므로 월드나 프롭 스크립트에서 어느 아바타에든 설정할 수 있습니다 |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

링커는 전체입니다. `Player.GetViewPoint()`와 `GetVoicePoint()`가 반환하는 C# 타입은 `CVR.AvatarPoint`입니다. 아래 함수는 모두 `CheckAccess`를 호출하지 않습니다.

| 임포트 | C# API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (월드 좌표계) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (월드 좌표계) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

CCK 모듈에 선언된 시그니처와 반환값입니다.

| C# API | 반환값 | 게임에서 반환하는 값 |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | 기준 트랜스폼입니다. 아바타에 기준 트랜스폼이 없으면 `null`을 반환합니다. 자세한 내용은 아래를 참고하세요 |
| `Vector3 GetPointPosition()` | 월드 좌표계 위치 | 기준 트랜스폼의 위치입니다. 기준 트랜스폼이 없으면 대체 지점의 위치를 반환합니다 |
| `Vector3 GetLocalPointPosition()` | 로컬 좌표계 위치 | 머리 본(시점) 또는 음성 지점의 부모 본을 기준으로 한 위치입니다 |
| `Vector3 GetRelativePointPosition()` | `Vector3` | 지점의 위치에서 아바타 루트 위치를 뺀 값입니다 |
| `Quaternion GetPointRotation()` | 월드 좌표계 회전 | |
| `Quaternion GetLocalPointRotation()` | 로컬 좌표계 회전 | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | 아바타 루트 회전을 기준으로 한 지점의 회전입니다 |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | 월드 좌표계 방향 | 기준 트랜스폼의 축 방향입니다. 기준 트랜스폼이 없으면 대체 지점의 축 방향을 반환합니다 |

`Assembly-CSharp.dll`의 `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint`와 `AvatarHeadPoint`가 이 지점들을 만듭니다. 아바타가 로드되면 게임은 머리 본 아래에 시점의 기준 트랜스폼을 만듭니다. 음성 지점은 아바타의 음성 부모 설정에서 선택한 본 아래에 만듭니다. 게임은 트랜스폼을 아바타의 시점 또는 음성 지점에 배치하고, 기본 자세에서 아바타가 향하는 방향과 트랜스폼의 앞 방향을 맞춥니다. 따라서 시점은 머리 본을 따라 이동하고 회전하며, 머리 본이 위아래로 기울어지는 각도도 반영합니다. 카메라의 조준점과 정확히 맞추려면 `Camera.main`을 사용하세요. [CVR 카메라](cvr-camera.md#the-players-view-cameramain)를 참고하세요.

아바타가 휴머노이드가 아니거나 지점에 숨김 플래그가 설정되면 모든 접근자가 플레이어 오브젝트에서 1.6 m 위에 있고 회전은 오브젝트와 같은 대체 지점을 사용합니다. 현재 게임 빌드에서는 이 플래그를 설정하는 코드가 없습니다. 대체 지점의 전방 벡터는 위아래로 기울어지지 않습니다. 기준 트랜스폼과 대체 트랜스폼은 `ABI_INTERNAL_OBJECT` 태그가 붙은 게임 오브젝트입니다. 핸들의 범위는 `ExternalContent`이므로 값을 읽을 수 있지만 위치를 바꿀 수는 없습니다.

## Prop

링커는 전체입니다. C# 타입 `CVR.Prop`은 `CVRSpawnable`을 감쌉니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | 이 스크립트가 실행되는 프롭을 반환합니다. 프롭에서 실행 중이지 않으면 `null`을 반환합니다 |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | `CVRSpawnable.Delete()`를 호출합니다. 월드 스크립트에서 호출할 수 있으며, 프롭 스크립트에서는 프롭을 소환한 플레이어의 클라이언트에서 호출할 수 있습니다 |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

범위가 `None`인 핸들(프리팹 에셋)은 “Any (target)”에서도 거부됩니다.

## Portal

링커는 전체이며 C# 타입은 `CVR.Portal`입니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | 포털이 더 이상 유효하지 않으면 호출이 무시됩니다 |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

링커는 전체이며 C# 타입은 `WasmScripting.Networking`입니다. 아래 함수는 모두 `CheckAccess`를 호출하지 않습니다. 메시지 처리 방식과 전송 한도는 [네트워킹](../networking.md)을 참고하세요.

| 임포트 | C# API | 참고 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` 또는 `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | 호스트는 `(msgPtr, msgLen, idsPtr, idsLen, sendType)`를 받습니다. 루프백은 게스트가 처리하므로 호스트는 로컬 클라이언트로 보낼 메시지를 큐에 넣지 않습니다 |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | 메시지를 넣었을 때 큐가 262144바이트를 넘거나, 메시지 하나에 15바이트의 헤더를 더해 배치 한도인 8128바이트를 초과하면 참을 반환합니다 |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | 현재 버스트 사용량을 32768로 나눈 값입니다. 결과를 일정 범위로 제한하지 않습니다 |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | 현재 게임 빌드의 자리표시자입니다. 소유자를 조회하는 기능은 구현돼 있지 않으며 핸들의 원시 값인 `0`을 반환합니다. 게스트가 받는 `Player` 래퍼는 실제 플레이어를 가리키지 않으므로 `GetInstanceOwner() == LocalPlayer.PlayerObject`는 항상 거짓입니다. [네트워킹](../networking.md#authority-patterns)에 나온 가장 낮은 네트워크 ID를 기준으로 삼는 방식을 사용하세요 |
| `Networking_get_Ping_1` | `Ping` | 밀리초 단위입니다 |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | 이 게임 빌드에서는 `0`을 반환합니다 |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | 현재 Unix 시간(밀리초)에서 시작 시간을 뺍니다. 이 빌드에서는 결과가 현재 Unix 시간과 같습니다 |

받은 메시지는 게스트 익스포트 `CVR_Networking_OnReceiveMessage`를 통해 전달되며, 스크립트에서는 `Networking.OnReceiveMessage(Player sender, Span<byte> message)` 델리게이트로 받습니다.

## WasmUtils

링커는 전체이며 C# 타입은 `WasmScripting.WasmUtils`입니다. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1`, `WasmUtils_fn_CrashVM_1`의 공개 CCK 스텁은 `CVR.CCK.Wasm`에 없습니다. 이 함수들은 CCK WASM 모듈이 내부에서 호출합니다. 호스트 쪽 구현은 `WasmScripting.UtilBindings`와 `WasmScripting.WasmUtilsBindings`에 나뉘어 있습니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | 호스트에서 본 핸들의 범위입니다 |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | 이 VM의 소유자 컨텍스트입니다 |
| `WasmUtils_fn_IsDestroyed_1` | 런타임 | none | none | 래퍼가 가리키는 오브젝트가 사라졌으면 참을 반환합니다. 에디터에서는 `ProxyExtensions.IsDestroyed()`가 C#으로 같은 검사를 합니다 |
| `WasmUtils_fn_AddWasmBehaviour_1` | 런타임 | Any | Self (GameObject) | `WasmRuntimeBehaviour`를 추가하고 해당 동작의 ID를 넘겨 `LateInitialize`를 호출합니다 |
| `WasmUtils_fn_CrashVM_1` | 런타임 | none | none | VM을 충돌 상태로 표시하고 예외를 던집니다 |

`WasmUtils.GetObjectContext()`는 게스트가 직접 결과를 반환하므로 호스트 임포트가 없습니다.

## World

링커는 월드 전용이며 C# 타입은 `CVR.World`입니다.

| 임포트 | C# API | 참고 |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | 이 게임 빌드에서는 `NotImplementedException`이 발생합니다 |
| `World_get_Name_1` | `Name` | `NotImplementedException`이 발생합니다 |
| `World_get_ContentId_1` | `ContentId` | `NotImplementedException`이 발생합니다 |

## WorldSettings

링커는 월드 전용이며 C# 타입은 `CVR.WorldSettings`입니다. [월드 설정](world-settings.md)을 참고하세요.

| 임포트 | C# API | 소유자 | 범위 | 호출 대상 |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

링커는 월드 전용이며 C# 타입은 `WasmScripting.WorldPermissions`입니다. CCK와 게임 모두 호스트 바인딩으로 `WasmScripting.WorldPermissionsBindings`를 사용합니다. [월드 권한](../world-permissions.md)을 참고하세요.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | 요청한 권한 목록을 게스트 메모리에서 읽으며, 권한 요청 창을 열 수 있습니다 |

허용된 권한 목록은 게스트 익스포트 `CVR_WorldPermissions_OnWorldPermissionsChanged`를 통해 돌아오며, `WorldPermissions.CurrentPermissions`로 읽을 수 있습니다.

## FileStorage

링커는 월드 전용이며 C# 타입은 `WasmScripting.FileStorage`입니다. 모든 함수는 `(Any, Any)`를 검사합니다. 검사 후 월드에 `FileStorageApiAllowed` 권한이 없으면 `FileStorageManager`가 예외를 던집니다. [파일 저장소](../file-storage.md)를 참고하세요.

| 임포트 | C# API |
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

## CVR 모듈에 없는 API

CVR 관련 API 중 일부는 이 모듈에 들어 있지 않습니다. `CVR.CVRInput`은 호스트가 게스트 메모리에 써 둔 구조체를 읽으므로 호스트 함수가 없습니다. [CVR 입력](cvr-input.md)을 참고하세요. `CVR.CVRCamera`의 스텁은 CCK에 있지만 이 빌드에는 호스트 함수가 없습니다. [CVR 카메라](cvr-camera.md)를 참고하세요. `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` 및 `AddComponent`는 `UnityEngine` 임포트 모듈에 직접 작성된 바인딩으로, `Assembly-CSharp.dll`의 `WasmScripting.Bindings.Manual` 네임스페이스에 구현돼 있습니다. [바인딩 목록](bindings-surface.mdx)을 참고하세요.

## 구현 출처

| 코드 | 역할 |
| --- | --- |
| `WasmScripting` 네임스페이스(`Assembly-CSharp.dll`) | CCK의 호스트 바인딩 구현입니다. |
| `CVR` 및 `WasmScripting` 네임스페이스의 CCK 스텁(`Assembly-CSharp.dll`) | 컴파일에 사용하는 C# API입니다. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | 게임의 호스트 바인딩 구현입니다 |
| `BindingManager` | 링커마다 제공할 바인딩 그룹을 지정합니다 |
| `WasmNetworkManager` | 네트워크 큐와 전송 한도를 관리합니다 |

## 관련 문서

[API 레퍼런스](index.md)에서는 링커의 구분과 접근 검사 방식을 다룹니다. [LocalPlayer.CharacterController](character-controller.md)와 [권한](../permissions.md)도 참고하세요.
