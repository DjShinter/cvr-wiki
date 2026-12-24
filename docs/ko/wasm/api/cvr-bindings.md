---
title: CVR 호스트 함수
description: CVR WASM 모듈의 전체 임포트(Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage)를 정리하고, 함수별로 사용할 수 있는 링커와 접근 검사 조건을 설명합니다.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

WASM 스크립트가 플레이어나 프롭을 다루거나 네트워킹과 파일 저장소를 이용할 때 호출하는 CVR 전용 기능은 모두 `CVR` 모듈에서 임포트합니다. 이 모듈은 `Player_fn_GetUserId_1`과 같이 직접 작성한 호스트 함수 226개를 제공합니다. World, WorldSettings, WorldPermissions, FileStorage는 월드 스크립트에만 바인딩되고, 나머지는 월드, 프롭, 아바타 스크립트에 모두 바인딩됩니다. 읽기 접근자는 대부분 `CheckAccess`를 호출하지 않으며, 상태를 바꾸는 함수는 소유자와 범위를 검사합니다.

아래 표는 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)과 게임의 2026-12-08 public-scripting 빌드(27217775, 스크립팅을 지원하는 2026.4.0 정식 릴리스)를 기준으로 합니다. CCK 모듈은 게임 함수 226개를 모두 게임에서 쓰는 이름 그대로 임포트하며, 게임에 정의가 없는 `CVRClone_*` 임포트도 12개 선언합니다. 따라서 `CVR.CVRClone`을 사용하는 코드는 컴파일되지만 어느 스크립트에서 호출해도 스텁만 실행됩니다. 자세한 동작은 [노출되지 않은 API](not-exposed.md#in-the-module-but-not-callable)에 나와 있습니다.

## 표기와 접근 규칙 [#conventions]

임포트는 모두 `CVR` 모듈에 속하며, 이름에는 `<Type>_fn_<Method>_<n>` 또는 `<Type>_get_<Property>_<n>` 형식을 씁니다. 이름을 구성하는 규칙은 [API 레퍼런스](index.md#import-naming)에 나와 있습니다.

표의 C# API 열에는 스크립트에 작성할 멤버가 나와 있습니다. 이 멤버는 `Assembly-CSharp.dll`의 `CVR` 및 `WasmScripting` 네임스페이스에 있는 CCK 스텁에 선언되어 있습니다. 소유자와 범위 열은 `CheckAccess(owner, scope, targetScope)`에 넘기는 마스크를 나타내며, `none`은 해당 함수가 `CheckAccess`를 호출하지 않는다는 뜻입니다. 핸들 인수의 범위를 마스크와 대조하는 경우에는 `Self (target)`처럼 검사할 인수의 이름도 표시합니다. 각 절에서 ‘전체’는 월드 링커와 프롭 링커(프롭과 아바타)에 모두 바인딩된다는 뜻이고, ‘월드 전용’은 월드 스크립트에서만 사용할 수 있다는 뜻입니다. 프롭이나 아바타 스크립트에서 월드 전용 임포트를 호출하면 스텁이 실행되어 기본값을 반환합니다.

아래 함수는 모두 Unity 메인 스레드에서 호출해야 하며, 다른 스레드에서 호출하면 `InvalidOperationException`이 발생합니다.

[API 레퍼런스](index.md#world-linker-versus-prop-linker)에 설명된 아바타 접근 제약은 아래 표 전체에 적용됩니다. 현재 게임 빌드에서는 아바타 스크립트의 소유자 컨텍스트가 `None`이므로, 소유자 마스크가 있는 함수는 마스크가 `Any`인 경우에도 아바타에서 호출하면 `WasmAccessDeniedException`이 발생합니다. 따라서 아바타 스크립트에서 실행할 수 있는 함수는 `none`으로 표시된 항목뿐입니다.

## Player [#player]

전체 링커에서 사용할 수 있으며, C# 타입은 `CVR.Player`입니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | 결과에 로컬 플레이어도 포함됩니다. |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | 월드가 `AccessUserIdentity` 권한을 부여한 경우에만 사용자 ID를 반환하며, 그 외에는 `Guid.Empty`를 반환합니다. |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | 호출에 별도의 월드 권한이 필요하지 않습니다. |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | 네트워크 메시지 수신자 지정에 쓰는 `short` 타입의 ID |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | 반환 타입은 `AvatarPoint`입니다. |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | 반환 타입은 `AvatarPoint`입니다. |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | 호출하면 `NotImplementedException`이 발생합니다. |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | 호출하면 `NotImplementedException`이 발생합니다. |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | 반환 타입은 `CVR.Avatar`입니다. |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | 반환 타입은 `CVR.Prop[]`입니다. |

로컬 플레이어를 이동시킬 때는 [LocalPlayer.CharacterController](character-controller.md)의 `TeleportTo`나 `SetPosition` 등을 사용합니다. 위 표의 `SetOrigin*` 함수는 호출하면 예외가 발생합니다.

## LocalPlayer [#localplayer]

전체 링커에서 사용할 수 있으며, C# 타입은 `CVR.LocalPlayer`입니다. 로컬 플레이어의 이동과 물리 동작을 제어하는 기능은 중첩 클래스인 `LocalPlayer.CharacterController`에 있으며, [LocalPlayer.CharacterController](character-controller.md) 문서에서 따로 설명합니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | 로컬 플레이어의 `Player` 핸들 |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | 지정한 카메라에서 로컬 아바타의 머리가 보이지 않게 합니다. 카메라는 호출한 스크립트와 같은 콘텐츠에 속해야 합니다. |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

이전 스크립트를 포팅할 때는 `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized`, `IgnoreCollision` 등의 호출을 바꿔야 합니다. 이 함수들은 `LocalPlayer`에서 제거되었으며, 대응하는 함수는 `LocalPlayer.CharacterController`에 있습니다.

## Avatar [#avatar]

전체 링커에서 사용할 수 있으며, C# 타입은 `CVR.Avatar`입니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | 스크립트가 실행 중인 아바타를 반환하며, 아바타 밖에서 호출하면 `null`을 반환합니다. |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | 범위 제한이 없어 월드나 프롭 스크립트에서 어느 아바타의 충돌 제외 레이어든 설정할 수 있습니다. |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

전체 링커에서 사용할 수 있습니다. `Player.GetViewPoint()`와 `GetVoicePoint()`의 반환 타입은 C#의 `CVR.AvatarPoint`이며, 아래 함수는 모두 `CheckAccess`를 호출하지 않습니다.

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

다음 표에는 CCK 모듈에 선언된 시그니처와 게임이 반환하는 값을 정리했습니다.

| C# API | 반환값 | 게임에서 반환하는 값 |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | 기준 트랜스폼을 반환하며, 아바타에 기준 트랜스폼이 없으면 `null`을 반환합니다. 기준 트랜스폼이 만들어지는 방식은 표 아래에 나와 있습니다. |
| `Vector3 GetPointPosition()` | 월드 좌표계 위치 | 기준 트랜스폼의 위치를 반환하며, 기준 트랜스폼이 없으면 대체 지점의 위치를 사용합니다. |
| `Vector3 GetLocalPointPosition()` | 로컬 좌표계 위치 | 시점은 머리 본, 음성 지점은 해당 부모 본을 기준으로 위치를 반환합니다. |
| `Vector3 GetRelativePointPosition()` | `Vector3` | 지점의 위치에서 아바타 루트의 위치를 뺀 값 |
| `Quaternion GetPointRotation()` | 월드 좌표계 회전 | |
| `Quaternion GetLocalPointRotation()` | 로컬 좌표계 회전 | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | 아바타 루트의 회전에 대한 지점의 상대 회전 |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | 월드 좌표계 방향 | 기준 트랜스폼의 축 방향을 반환하며, 기준 트랜스폼이 없으면 대체 지점의 축을 사용합니다. |

`Assembly-CSharp.dll`의 `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint`와 `AvatarHeadPoint`가 시점과 음성 지점을 만듭니다. 아바타가 로드되면 게임은 시점의 기준 트랜스폼을 머리 본의 자식으로, 음성 지점의 기준 트랜스폼을 Voice Parent에서 선택한 본의 자식으로 만듭니다. 두 트랜스폼을 각각 View Position과 Voice Position에 지정된 위치에 배치하고, 기준 자세에서 트랜스폼의 전방이 아바타의 전방과 일치하도록 회전을 맞춥니다. 따라서 시점은 머리 본을 따라 이동하고 회전하며, 머리 본이 위아래로 기울어지는 만큼 시점도 기울어집니다. 이 시점은 카메라와 별개이므로 조준 방향을 조준점에 정확히 맞춰야 할 때는 `Camera.main`을 사용합니다. 카메라를 가져오는 방법은 [CVR 카메라](cvr-camera.md#the-players-view-cameramain)에 나와 있습니다.

아바타가 휴머노이드가 아니거나 지점에 숨김 플래그가 설정되어 있으면 모든 읽기 접근자가 대체 지점을 사용합니다. 현재 게임 빌드에서 이 플래그를 설정하는 코드는 없습니다. 대체 지점은 플레이어 오브젝트보다 1.6 m 위에 있고 회전은 플레이어 오브젝트와 같으므로, 전방 벡터가 위아래로 기울어지지 않습니다. 기준 트랜스폼과 대체 트랜스폼은 모두 `ABI_INTERNAL_OBJECT` 태그가 붙은 게임 오브젝트이며, 핸들의 범위가 `ExternalContent`이므로 값을 읽을 수는 있어도 위치를 바꿀 수는 없습니다.

## Prop [#prop]

전체 링커에서 사용할 수 있습니다. C# 타입 `CVR.Prop`은 `CVRSpawnable`의 래퍼입니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | 스크립트가 실행 중인 프롭을 반환하며, 프롭 밖에서 호출하면 `null`을 반환합니다. |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | 내부적으로 `CVRSpawnable.Delete()`를 호출합니다. 월드 스크립트에서 사용할 수 있고, 프롭 스크립트에서는 해당 프롭을 소환한 플레이어의 클라이언트에서만 사용할 수 있습니다. |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

프리팹 에셋처럼 범위가 `None`인 핸들은 대상 범위가 ‘Any (target)’인 검사도 통과하지 못합니다.

## Portal [#portal]

전체 링커에서 사용할 수 있으며, C# 타입은 `CVR.Portal`입니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | 포털이 더 이상 유효하지 않으면 이 함수는 아무 동작도 하지 않습니다. |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking [#networking]

전체 링커에서 사용할 수 있으며, C# 타입은 `WasmScripting.Networking`입니다. 어느 함수도 `CheckAccess`를 호출하지 않으며, 메시지 처리 방식과 전송 한도는 [네트워킹](../networking.md)에 나와 있습니다.

| 임포트 | C# API | 참고 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` 또는 `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | 호스트에 전달되는 인수는 `(msgPtr, msgLen, idsPtr, idsLen, sendType)`입니다. 루프백은 게스트에서 처리하므로 호스트는 로컬 클라이언트로 보낼 메시지를 전송 대기열에 넣지 않습니다. |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | 메시지를 추가하면 전송 대기열이 262144바이트를 넘거나, 메시지 한 건의 크기에 15바이트의 헤더를 더한 값이 메시지 묶음 한도인 8128바이트를 넘으면 참을 반환합니다. |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | 현재 순간 전송량을 32768로 나눈 값을 별도의 범위 제한 없이 반환합니다. |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | 현재 게임 빌드에서 이 함수는 자리표시자로, 소유자를 조회하는 대신 원시 핸들 값 `0`을 반환합니다. 게스트가 받는 `Player` 래퍼가 실제 플레이어를 가리키지 않으므로 `GetInstanceOwner() == LocalPlayer.PlayerObject`는 항상 거짓입니다. 가장 낮은 네트워크 ID를 기준으로 처리 권한을 정하는 방법은 [네트워킹](../networking.md#authority-patterns)에 나와 있습니다. |
| `Networking_get_Ping_1` | `Ping` | 단위는 밀리초입니다. |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | 현재 게임 빌드의 반환값은 `0`입니다. |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | 현재 Unix 시간에서 서버 시작 시간을 뺀 값을 밀리초 단위로 반환하므로, 현재 빌드에서는 사실상 현재 Unix 시간과 같습니다. |

메시지가 도착하면 게스트 익스포트 `CVR_Networking_OnReceiveMessage`를 거쳐 스크립트의 `Networking.OnReceiveMessage(Player sender, Span<byte> message)` 델리게이트에 전달됩니다.

## WasmUtils [#wasmutils]

전체 링커에서 사용할 수 있으며, C# 타입은 `WasmScripting.WasmUtils`입니다. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1`, `WasmUtils_fn_CrashVM_1`은 `CVR.CCK.Wasm`에 공개 CCK 스텁이 없어 스크립트에서 직접 호출할 수 없으며, CCK WASM 모듈이 내부에서 호출합니다. 호스트는 이 함수들을 `WasmScripting.UtilBindings`와 `WasmScripting.WasmUtilsBindings`에 나누어 구현합니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | 호스트가 해당 핸들에 적용하는 범위 |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | 현재 VM의 소유자 컨텍스트 |
| `WasmUtils_fn_IsDestroyed_1` | 런타임 | none | none | 래퍼가 가리키는 오브젝트가 더 이상 존재하지 않으면 참을 반환합니다. 에디터에서는 `ProxyExtensions.IsDestroyed()`가 C#으로 같은 검사를 수행합니다. |
| `WasmUtils_fn_AddWasmBehaviour_1` | 런타임 | Any | Self (GameObject) | `WasmRuntimeBehaviour`를 추가한 뒤 비헤이비어 ID를 인수로 넘겨 `LateInitialize`를 호출합니다. |
| `WasmUtils_fn_CrashVM_1` | 런타임 | none | none | VM을 비정상 종료 상태로 표시한 뒤 예외를 발생시킵니다. |

`WasmUtils.GetObjectContext()`의 반환값은 게스트가 직접 구하므로 호스트에서 임포트할 함수가 없습니다.

## World [#world]

월드 전용 바인딩이며, C# 타입은 `CVR.World`입니다.

| 임포트 | C# API | 참고 |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | 현재 게임 빌드에서 호출하면 `NotImplementedException`이 발생합니다. |
| `World_get_Name_1` | `Name` | 값을 읽으면 `NotImplementedException`이 발생합니다. |
| `World_get_ContentId_1` | `ContentId` | 값을 읽으면 `NotImplementedException`이 발생합니다. |

## WorldSettings [#worldsettings]

월드 전용 바인딩이며, C# 타입은 `CVR.WorldSettings`입니다. 설정이 적용되는 방식은 [월드 설정](world-settings.md)에 나와 있습니다.

| 임포트 | C# API | 소유자 | 범위 | 호출 대상 |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

월드 전용 바인딩이며, C# 타입은 `WasmScripting.WorldPermissions`입니다. CCK와 게임은 모두 `WasmScripting.WorldPermissionsBindings`에서 호스트 바인딩을 제공하며, 권한을 요청하는 방법은 [월드 권한](../world-permissions.md)에 나와 있습니다.

| 임포트 | C# API | 소유자 | 범위 | 참고 |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | 호스트가 게스트 메모리에서 요청한 권한 세트를 읽고, 경우에 따라 권한 요청 창을 엽니다. |

부여된 권한 세트는 게스트 익스포트 `CVR_WorldPermissions_OnWorldPermissionsChanged`로 전달되며, 스크립트에서는 `WorldPermissions.CurrentPermissions`로 확인할 수 있습니다.

## FileStorage [#filestorage]

월드 전용 바인딩이며, C# 타입은 `WasmScripting.FileStorage`입니다. 모든 함수가 소유자와 범위를 `(Any, Any)`로 검사하며, 이 검사를 통과해도 월드에 `FileStorageApiAllowed` 권한이 없으면 `FileStorageManager`에서 예외가 발생합니다. 저장소를 사용하는 방법은 [파일 저장소](../file-storage.md)에 나와 있습니다.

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

## CVR 모듈에 없는 API [#not-in-the-cvr-module]

일부 CVR 관련 API는 이 모듈을 거치지 않습니다. `CVR.CVRInput`은 호스트가 게스트 메모리에 기록한 구조체를 직접 읽으므로 별도의 호스트 함수가 필요하지 않습니다. 입력을 읽는 방식은 [CVR 입력](cvr-input.md)에 나와 있습니다. `CVR.CVRCamera`는 CCK에 스텁이 있으나 현재 빌드에 호스트 함수가 없으며, 지원 상태는 [CVR 카메라](cvr-camera.md)에서 설명합니다. `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*`와 `AddComponent`는 `UnityEngine` 임포트 모듈에 직접 작성한 바인딩입니다. 구현은 `Assembly-CSharp.dll`의 `WasmScripting.Bindings.Manual` 네임스페이스에 있으며, 각 바인딩은 [바인딩 목록](bindings-surface.mdx)에서 확인할 수 있습니다.

## 소스 [#source]

| 코드 | 역할 |
| --- | --- |
| `WasmScripting` 네임스페이스(`Assembly-CSharp.dll`) | CCK 쪽 호스트 바인딩 구현 |
| `CVR` 및 `WasmScripting` 네임스페이스의 CCK 스텁(`Assembly-CSharp.dll`) | 스크립트 컴파일에 쓰는 C# API |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | 게임 쪽 호스트 바인딩 구현 |
| `BindingManager` | 각 링커에 어떤 바인딩 그룹을 제공할지 정합니다. |
| `WasmNetworkManager` | 네트워크 전송 대기열과 한도를 관리합니다. |

## 관련 문서 [#related]

월드 링커와 프롭 링커의 차이, 접근 검사 방식은 [API 레퍼런스](index.md)에 나와 있습니다. 로컬 플레이어의 이동 제어는 [LocalPlayer.CharacterController](character-controller.md)에서, 접근 조건은 [권한](../permissions.md)에서 다룹니다.
