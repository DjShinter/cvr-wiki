---
title: CVR API
description: "타입별 시그니처·범위:Player/LocalPlayer/Avatar/Prop/Portal/Networking/World/FileStorage 등"
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "f0fec2f7b4db"
---

ChilloutVR 스크립트에서 플레이어, 프롭, 아바타, 포털을 찾거나 로컬 플레이어를 이동시키고, 네트워크 메시지를 보내거나 파일을 저장할 때 사용하는 타입입니다. 각 멤버의 C# 시그니처, 반환값과 동작, 사용 가능한 콘텐츠 유형, 호출할 때 알아 둘 사항을 정리했습니다.

아래 표는 CCK 4.0.3-Preview.2-WASM(CCK WASM 모듈 0.0.86)과 게임의 2027-01-01 public-scripting 빌드(27823568)를 기준으로 합니다.

## 표 읽는 법 [#reading-the-tables]

사용 범위 열은 호출이 실제로 동작하는 콘텐츠 유형을 나타냅니다. '전체'는 월드, 프롭, 아바타 스크립트를 뜻합니다. '월드, 프롭'으로 표시된 멤버는 접근 검사를 거칩니다. 현재 게임 빌드에서는 아바타 스크립트에 소유자가 지정되지 않고 모든 접근 검사에는 소유자가 필요하므로, 월드와 프롭에서만 동작하고 아바타에서 호출하면 예외가 발생합니다([스크립트가 속한 콘텐츠](index.md#your-own-content) 참조). '월드'는 월드 스크립트 전용입니다. 프롭이나 아바타에서 호출해도 컴파일은 되지만 아무 동작도 하지 않고 기본값을 반환합니다.

각 호출은 로컬 클라이언트에서 동작합니다. 표에 별도로 명시된 경우에만 다른 플레이어에게 전송됩니다. 다만 월드 스크립트는 인스턴스의 모든 클라이언트에서, 프롭 스크립트는 실행을 허용한 모든 클라이언트에서 실행됩니다. 따라서 로컬 플레이어를 변경하는 코드(재소환, 텔레포트, 이동 속도)는 해당 코드를 실행하는 클라이언트의 플레이어마다 적용됩니다. 한 플레이어에게만 적용해야 한다면 먼저 조건을 검사합니다. 예를 들어 트리거 이벤트에서는 `player == LocalPlayer.PlayerObject`를, 프롭에서는 `WasmUtils.GetOwnerContext()`를 사용합니다.

`Player`, `Prop`, `Avatar` 등의 오브젝트는 게임 내 대상을 가리키는 참조입니다. 같은 플레이어를 가리키는 두 참조를 `==`로 비교하면 참이고, 인스턴스를 떠난 플레이어나 삭제된 프롭처럼 사라진 대상을 가리키는 참조는 `null`과 같습니다. 오류가 발생하면 게임의 메시지가 담긴 예외가 스크립트에 전달됩니다. [호출이 해당 콘텐츠에서 동작하지 않을 때](index.md#when-a-call-does-not-work-where-you-are)를 참조합니다.

스크립트 상단에 `using CVR;`과 `using WasmScripting;`을 모두 넣습니다. `Networking`과 `SendType`은 Unity에서 스크립트를 컴파일할 때는 `WasmScripting`에, CCK로 빌드할 때는 `CVR`에 속하므로 네임스페이스까지 지정하면 둘 중 한쪽에서 컴파일에 실패합니다.

## Player [#player]

`CVR.Player`는 로컬 플레이어를 포함해 인스턴스 내 플레이어 한 명을 나타냅니다.

| 멤버 | 반환값 또는 동작 | 사용 범위 | 참고 |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | 인스턴스의 모든 플레이어 | 전체 | 원격 플레이어가 먼저 나오고 로컬 플레이어는 마지막 항목에 들어갑니다. |
| `static Player[] GetRemotePlayers()` | 로컬 플레이어를 제외한 모든 플레이어 | 전체 | |
| `string GetUserId()` | 플레이어의 사용자 ID | 월드, 프롭 | 해당 플레이어가 현재 월드에 권한을 부여하지 않았다면 `00000000-0000-0000-0000-000000000000`을 반환합니다. 실제 ID를 받으려면 `AccessUserIdentity` 권한이 필요합니다. 아래 설명을 참조합니다. |
| `string GetUsername()` | 플레이어의 표시 이름 | 월드, 프롭 | 별도의 권한이 필요하지 않습니다. |
| `short GetNetworkId()` | 네트워크 메시지의 수신자를 지정할 때 쓰는 ID | 전체 | 다른 클라이언트에 특정 플레이어를 알려 줄 때는 `Player` 오브젝트 대신 이 ID를 전송합니다. |
| `GameObject GetGameObject()` | 플레이어의 루트 오브젝트 | 전체 | 스크립트가 속한 콘텐츠 밖에 있으므로 읽기 전용입니다. |
| `AvatarPoint GetViewPoint()` | 아바타의 시점 | 전체 | [AvatarPoint](#avatarpoint) 참조 |
| `AvatarPoint GetVoicePoint()` | 플레이어의 음성이 들려오는 지점 | 전체 | 아바타의 Voice Parent 설정에 따라 머리, 손 또는 골반에 위치합니다. |
| `float GetInitialHeight()` | 업로드 당시 아바타의 눈높이(m) | 전체 | 아바타가 로드되지 않은 원격 플레이어는 1.8 |
| `float GetCurrentHeight()` | 현재 플레이어의 발에서 눈까지의 높이(m) | 전체 | 웅크리거나 엎드릴 때, 아바타 크기를 조절할 때 달라집니다. |
| `Vector3 GetGravity()` | 플레이어에게 작용하는 중력 | 전체 | 중력 영역의 영향도 포함됩니다. |
| `Avatar GetWornAvatar()` | 플레이어가 착용한 아바타 | 전체 | 로컬 클라이언트에 해당 플레이어의 아바타가 로드되지 않았다면 `null`을 반환합니다. 다운로드, 처리 또는 착용 준비 중이거나, 필터나 개인 차단 설정으로 차단되거나 Lookalike로 강제 표시된 경우, 로드에 실패한 경우, 거리나 표시할 아바타 수 제한으로 60초(기본값) 동안 숨겨져 언로드된 경우가 해당합니다. 그동안 해당 플레이어는 Lookalike, 대체 모델 또는 Generic 아바타의 경우 Generic 대체 모델로 보입니다. 로컬 플레이어에서는 아바타 로드 중, 로드 실패 또는 차단 후, Lookalike 미리보기 중에 `null`을 반환합니다. 2026.6.0 이전에는 아바타가 차단되거나 로드에 실패하면 게임의 대체 아바타를 반환했습니다. |
| `Prop[] GetSpawnedProps()` | 로컬 플레이어가 소환한 프롭 | 전체 | 어느 플레이어를 대상으로 호출하더라도 로컬 플레이어가 소환한 프롭을 반환합니다. 아직 로드 중인 프롭의 항목은 `null`입니다. |
| `void SetOriginPosition(Vector3 targetPos)` | 반환값 없음 | 월드, 프롭 | 현재 게임 빌드에서 구현되지 않았습니다. 호출하면 "The method or operation is not implemented."라는 메시지가 담긴 `WasmRemoteException`이 스크립트에 전달됩니다. `LocalPlayer.CharacterController.SetPosition`을 사용합니다. |
| `void SetOriginRotation(Quaternion targetRot)` | 반환값 없음 | 월드, 프롭 | 현재 게임 빌드에서 구현되지 않았습니다. 호출하면 "The method or operation is not implemented."라는 메시지가 담긴 `WasmRemoteException`이 스크립트에 전달됩니다. `LocalPlayer.CharacterController.SetRotation`을 사용합니다. |

`GetUserId()`는 프롭 스크립트에서도 플레이어가 현재 월드에 대해 지정한 권한 설정을 따릅니다. 플레이어가 권한 요청을 수락한 직후 `OnWorldPermissionsChanged` 안에서 호출하면 여전히 빈 ID를 반환합니다. 게임이 스크립트를 호출한 뒤에 새 설정을 적용하기 때문입니다. 다음 `Update` 등 이후 시점에 읽습니다. [월드 권한](../world-permissions.md)을 참조합니다.

## LocalPlayer [#localplayer]

`CVR.LocalPlayer`는 현재 컴퓨터의 플레이어를 다루는 정적 클래스입니다. 이동과 물리 동작을 제어하는 `LocalPlayer.CharacterController`의 멤버는 [LocalPlayer.CharacterController](character-controller.md) 문서에 따로 정리되어 있습니다.

| 멤버 | 반환값 또는 동작 | 사용 범위 | 참고 |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | 로컬 플레이어에 해당하는 `Player` | 전체 | 이벤트나 목록에서 로컬 플레이어를 찾을 때 `==`로 비교합니다. |
| `static float GetPlaySpaceScale()` | 아바타의 키를 VR에서는 실제 신장으로, 데스크톱에서는 1.6m로 나눈 값 | 전체 | |
| `static Vector3 GetPlaySpaceOffset()` | VR 플레이 공간의 중심에서 헤드셋까지 바닥을 기준으로 한 오프셋 | 전체 | 데스크톱에서는 `Vector3.zero` |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | `camera`가 렌더링하는 화면에서 로컬 아바타의 머리를 숨깁니다. | 월드, 프롭 | 카메라는 스크립트와 같은 콘텐츠에 속해야 합니다. 머리를 다시 표시하려면 `false`를 넘깁니다. |
| `static void Respawn()` | 로컬 플레이어를 월드의 소환 지점 중 하나로 이동시킵니다. | 월드, 프롭 | 월드의 소환 규칙과 소환 반경을 따르며, 좌석에 앉아 있으면 일으켜 세우고 열려 있는 메뉴는 그대로 둔 채 `OnPlayerRespawned`를 발생시킵니다. |

`Respawn()`과 모든 `CharacterController` 설정자는 해당 코드를 실행하는 클라이언트의 플레이어에게 적용됩니다. 프롭에서는 스크립트를 실행하는 모든 클라이언트의 플레이어(기본값은 소환한 플레이어와 그 친구들)가 해당하므로, `LocalPlayer.Respawn()`을 `Start`에서 호출하는 프롭은 이들을 모두 재소환합니다. 기존 스크립트가 `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized`, `IgnoreCollision`을 호출한다면 `LocalPlayer.CharacterController`에 있는 해당 멤버를 사용해야 합니다.

## Avatar [#avatar]

`CVR.Avatar`는 인스턴스에 로드된 아바타를 나타냅니다. Unity에도 `Avatar` 클래스가 있으므로 `using CVR;`과 `using UnityEngine;`을 함께 쓰는 스크립트에서는 `CVR.Avatar`로 지정해야 합니다. 그렇지 않으면 빌드 시 CS0104 오류가 발생합니다.

| 멤버 | 반환값 또는 동작 | 사용 범위 | 참고 |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | 로컬 아바타를 포함해 로드된 모든 아바타 | 전체 | |
| `static Avatar GetCurrentAvatar()` | 아바타 스크립트에서 호출하면 스크립트가 실행 중인 아바타 | 전체 | 월드와 프롭 스크립트에서는 `null` |
| `Player GetWearer()` | 아바타를 착용한 플레이어 | 전체 | 착용한 플레이어가 없으면 `null` |
| `string GetName()` | 게시된 아바타 이름 | 전체 | |
| `string GetContentId()` | 아바타의 콘텐츠 ID | 전체 | |
| `GameObject GetRootObject()` | 아바타의 루트 오브젝트 | 전체 | 읽기 전용 |
| `Transform GetRootTransform()` | 아바타의 루트 트랜스폼 | 전체 | 읽기 전용 |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | 아바타의 모든 콜라이더가 지정한 레이어와의 충돌을 무시하게 합니다. | 월드, 프롭 | 로컬 클라이언트에서 모든 아바타를 대상으로 사용할 수 있습니다. 비활성 콜라이더를 포함해 각 콜라이더에 지정된 충돌 제외 레이어를 교체합니다. |
| `LayerMask GetCollisionExcludeLayers()` | 이 API로 마지막에 설정한 마스크 | 전체 | 값을 설정하기 전까지는 `0`입니다. 콜라이더의 실제 설정값을 읽지는 않습니다. |
| `void ResetCollisionExcludeLayers()` | 아바타의 모든 콜라이더에서 충돌 제외 레이어를 해제합니다. | 월드, 프롭 | 업로드 당시 설정값으로 복원하는 대신 충돌 제외 레이어를 모두 비웁니다. |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint`는 플레이어의 아바타에서 위치와 회전을 추적하는 지점입니다. `Player.GetViewPoint()` 또는 `Player.GetVoicePoint()`로 가져옵니다. 아래 멤버는 접근 검사를 거치지 않으므로 월드, 프롭, 아바타 스크립트에서 모두 동작합니다.

| 멤버 | 반환값 |
| --- | --- |
| `Transform GetPointTransform()` | 아바타에서 해당 지점의 트랜스폼. 로드된 아바타가 없으면 `null`(아래 설명 참조) |
| `Vector3 GetPointPosition()` | 월드 좌표계의 위치 |
| `Vector3 GetLocalPointPosition()` | 지점이 연결된 오브젝트 기준 위치(시점은 머리 본, 음성 지점은 Voice Parent에 지정된 본, 비휴머노이드 아바타는 아바타 루트) |
| `Vector3 GetRelativePointPosition()` | 월드 좌표계의 위치에서 아바타 루트의 위치(로드된 아바타가 없으면 플레이어 오브젝트의 위치)를 뺀 값. 회전은 적용하지 않습니다. |
| `Quaternion GetPointRotation()` | 월드 좌표계의 회전 |
| `Quaternion GetLocalPointRotation()` | 지점이 연결된 오브젝트 기준 회전 |
| `Quaternion GetRelativePointRotation()` | 아바타 루트의 회전(로드된 아바타가 없으면 플레이어 오브젝트의 회전)을 기준으로 한 상대 회전 |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | 월드 좌표계에서 해당 지점의 각 축 방향 |

아바타가 로드되면 게임은 아바타의 머리 본에 시점을 연결하고 아바타의 View Position에 배치합니다. 이때 시점의 정면 방향은 기본 자세에서 아바타의 정면 방향과 일치하도록 맞춥니다. 음성 지점은 Voice Parent에 지정된 본에 연결하고 Voice Position에 배치합니다. 두 지점 모두 본을 따라 움직이므로 시점의 상하 각도도 아바타 머리 본의 상하 회전에 맞춰 바뀝니다. 실제 카메라와는 별개의 지점이므로 조준 방향이 데스크톱 조준점과 일치해야 할 때는 `Camera.main`을 사용합니다([CVR 카메라](cvr-camera.md#the-players-view-cameramain) 참조).

비휴머노이드 아바타에는 머리 본이 없으므로 게임은 두 지점을 아바타의 루트 오브젝트에 연결하고 각각 View Position과 Voice Position에 배치합니다. `GetPointTransform()`은 이 경우에도 트랜스폼을 반환하지만 지점은 아바타 루트와 함께 회전할 뿐이므로 정면 벡터의 상하 각도는 바뀌지 않습니다.

로컬 클라이언트에서 아바타 로드 중이거나 거리 때문에 숨겨졌거나 차단되었거나 로드에 실패한 원격 플레이어를 [Lookalike](/avatars/lookalikes) 또는 대체 모델로 표시하는 동안에는 `GetPointTransform()`을 제외한 모든 읽기 접근자가 해당 모델의 머리를 따라 움직이는 시점이나 음성 지점을 읽습니다. 이때 로컬 값은 대체 모델의 머리를 기준으로 합니다. `GetPointTransform()`은 계속 실제 아바타의 지점을 반환합니다. 숨겨진 아바타가 아직 로드되어 있으면 그 지점을, 로드된 아바타가 없으면 `null`을 반환합니다.

아바타가 Generic 유형으로 네트워크에 전달된 플레이어는 다른 플레이어의 화면에 휴머노이드 Lookalike나 대체 모델 대신 게임의 Generic 대체 모델로 표시됩니다. 다만 아바타 로드에 실패했다면 빨간색 대체 모델이 표시됩니다. Generic 대체 모델에는 시점이나 음성 지점이 없으므로, 숨겨진 아바타가 아직 로드되어 있으면 읽기 접근자는 그 아바타의 지점을 읽고, 그렇지 않으면 플레이어 오브젝트보다 1.6m 위에 있고 플레이어 오브젝트와 회전이 같은 지점을 읽습니다. 로드된 아바타도 Lookalike나 대체 모델도 없는 원격 플레이어에게도 같은 1.6m 지점을 사용합니다.

로컬 플레이어의 아바타가 로드 중이거나 로드에 실패했거나 차단되어 착용하게 되는 대체 모델과 미리보기 중의 Lookalike는 일반 아바타와 같은 방식으로 설정됩니다. 따라서 시점과 음성 지점, `GetPointTransform()`의 반환값도 해당 모델을 따라갑니다. 지점의 트랜스폼은 스크립트가 속한 콘텐츠 밖에 있으므로 읽을 수만 있고 이동시킬 수는 없습니다.

## Prop [#prop]

`CVR.Prop`은 인스턴스에 소환된 프롭을 나타냅니다.

| 멤버 | 반환값 또는 동작 | 사용 범위 | 참고 |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | 인스턴스의 모든 프롭 | 전체 | 다운로드 중이거나 플레이어가 숨긴 경우처럼 로컬 클라이언트에 로드된 오브젝트가 없는 프롭의 항목은 `null`입니다. |
| `static Prop GetCurrentProp()` | 프롭 스크립트에서 호출하면 스크립트가 실행 중인 프롭 | 전체 | 월드와 아바타 스크립트에서는 `null` |
| `Player GetSpawner()` | 프롭을 소환한 플레이어 | 전체 | 해당 플레이어가 인스턴스에 없으면 `null` |
| `string GetName()` | 게시된 프롭 이름 | 전체 | |
| `string GetContentId()` | 프롭의 콘텐츠 ID | 전체 | |
| `GameObject GetRootObject()` | 프롭의 루트 오브젝트 | 전체 | 스크립트가 속한 프롭에서만 변경할 수 있습니다. |
| `Transform GetRootTransform()` | 프롭의 루트 트랜스폼 | 전체 | 스크립트가 속한 프롭에서만 변경할 수 있습니다. |
| `void Destroy()` | 프롭을 제거합니다. | 월드, 프롭 | 프롭 스크립트에서는 소환한 플레이어의 클라이언트에서만 호출할 수 있고, 다른 클라이언트에서 호출하면 예외가 발생합니다. 아래 설명을 참조합니다. |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | 프롭의 모든 콜라이더가 지정한 레이어와의 충돌을 무시하게 합니다. | 월드, 프롭 | 로컬 클라이언트에서 모든 프롭을 대상으로 사용할 수 있습니다. 각 콜라이더에 지정된 충돌 제외 레이어를 교체합니다. |
| `LayerMask GetCollisionExcludeLayers()` | 이 API로 마지막에 설정한 마스크 | 전체 | 값을 설정하기 전까지는 `0` |
| `void ResetCollisionExcludeLayers()` | 프롭의 모든 콜라이더에서 충돌 제외 레이어를 해제합니다. | 월드, 프롭 | 충돌 제외 레이어를 모두 비웁니다. |

`Destroy()`의 동작은 프롭을 소환한 플레이어에 따라 달라집니다. 로컬 플레이어가 소환한 프롭은 모든 플레이어에게서 삭제됩니다. 다른 플레이어가 소환한 프롭은 메뉴에서 Hide를 선택했을 때와 마찬가지로 로컬 클라이언트에서만 숨겨집니다. 월드의 일부인 프롭이나 게임이 소환한 프롭에는 아무런 변화가 없습니다. 월드 스크립트는 모든 클라이언트에서 실행되므로 각 클라이언트에서 `Destroy()`를 호출하면 소환한 플레이어의 클라이언트가 프롭을 모두에게서 제거합니다.

이 프롭 스크립트는 1분 뒤 스크립트가 속한 프롭을 제거합니다. `Destroy()`를 호출할 수 있는 클라이언트는 프롭을 소환한 플레이어의 클라이언트뿐이므로 해당 클라이언트의 스크립트에서만 제거를 처리합니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal`은 인스턴스 내 포털을 나타냅니다. 스크립트는 `OnPortalCreated(Portal portal)`과 `OnPortalDestroyed(Portal portal)` 이벤트에서 포털을 받습니다. [이벤트](../events.md)를 참조합니다.

| 멤버 | 반환값 또는 동작 | 사용 범위 | 참고 |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | 포털을 설치한 플레이어 | 전체 | 포털이 사라졌거나 해당 플레이어가 인스턴스에 없으면 `null` |
| `GameObject RootObject { get; }` | 포털의 루트 오브젝트 | 전체 | 포털이 사라지면 `null` |
| `Transform RootTransform { get; }` | 포털의 루트 트랜스폼 | 전체 | 포털이 사라지면 `null` |
| `Vector3 GetPosition()` | 포털의 위치 | 전체 | 포털이 사라지면 `Vector3.zero` |
| `Quaternion GetRotation()` | 포털의 회전 | 전체 | 포털이 사라지면 `Quaternion.identity` |
| `void SetPosition(Vector3 position)` | 포털을 이동시킵니다. | 월드, 프롭 | 로컬 클라이언트에서 모든 포털을 대상으로 사용할 수 있습니다. 포털이 사라지면 아무 동작도 하지 않습니다. |
| `void SetRotation(Quaternion rotation)` | 포털을 회전시킵니다. | 월드, 프롭 | `SetPosition`과 동일 |
| `bool IsAnchored()` | 포털이 부모 오브젝트에 연결되어 있는지 여부 | 전체 | 일반적으로 CCK로 월드에 배치한 포털에 대해서만 참을 반환합니다. |

다른 타입과 달리 `Portal`은 포털이 닫힌 뒤에도 `null`과 비교하면 항상 거짓입니다. 대신 `portal.RootObject == null`을 검사합니다.

## Networking [#networking]

`Networking`은 서로 다른 클라이언트에서 실행되는 같은 스크립트 사이에 바이트 데이터를 전송합니다. 전달 방식, 전송 한도, 처리 권한을 정하는 방법은 [네트워킹](../networking.md)에서 다룹니다.

| 멤버 | 반환값 또는 동작 | 사용 범위 | 참고 |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | 다른 클라이언트의 같은 콘텐츠로 보낼 메시지를 전송 대기열에 추가합니다. | 전체 | `playerIds`가 `null`이거나 빈 배열이면 로컬 플레이어를 제외한 모두에게 전송합니다. ID 목록을 넘기면 로컬 플레이어와 인스턴스에 없는 플레이어의 ID는 건너뛰고, 남은 ID가 없으면 아무 메시지도 보내지 않습니다. |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | 위와 같은 방식으로 `writer.Span`을 전송합니다. | 전체 | [BufferReader 및 BufferWriter](buffer-reader-writer.md) 참조 |
| `static OnReceiveMessageEvent OnReceiveMessage` | 메시지 수신 핸들러(`void (Player sender, Span<byte> message)`) | 전체 | 일반 델리게이트 필드입니다. `+=`로 핸들러를 등록합니다. `=`로 대입하면 다른 비헤이비어에서 추가한 핸들러를 덮어씁니다. 스팬은 호출 중에만 유효하므로 보관할 데이터는 복사합니다. |
| `static bool WillMessageBeDropped(int messageSize)` | 현재 지정한 크기의 메시지를 보내면 폐기되는지 여부 | 전체 | |
| `static float NetworkCloggedPercentage()` | 순간 전송 한도 중 사용 중인 비율 | 전체 | 백분율이 아닌 0에서 1까지의 값 |
| `static int Ping { get; }` | 게임 서버와의 왕복 시간(ms) | 전체 | |
| `static Player GetInstanceOwner()` | 실제 플레이어를 가리키지 않는 값 | 전체 | 현재 빌드의 자리표시자로, 어느 플레이어와 비교해도 같지 않습니다. [네트워킹](../networking.md)에 나오는 가장 낮은 네트워크 ID를 기준으로 처리 권한을 정하는 방식을 사용합니다. |
| `static long GetServerStartTime()` | `0` | 전체 | 현재 빌드의 자리표시자 |
| `static long GetServerUptime()` | 현재 Unix 시간(ms) | 전체 | 서버 시작 시간이 `0`이기 때문입니다. |

메시지 크기가 8113바이트를 넘거나 메시지를 추가했을 때 전송 대기열이 262144바이트를 넘으면 오류 없이 메시지가 폐기됩니다. 클라이언트의 연결이 끊긴 동안 보낸 메시지도 모두 폐기됩니다. `SendType`에는 `Unreliable`, `UnreliableSequenced`, `Reliable`이 있으며, 현재 게임 빌드에서는 `UnreliableSequenced`도 `Unreliable`과 같은 방식으로 전송됩니다. `loopback: true`를 넘기면 네트워크를 거치지 않고 로컬 플레이어를 송신자로 하여 로컬 스크립트의 `OnReceiveMessage`도 즉시 실행됩니다.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils`는 스크립트 자체와 오브젝트에 관한 정보를 제공합니다. 모든 멤버에서 접근 검사 없이 읽을 수 있습니다.

| 멤버 | 반환값 | 참고 |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | 빌드 대상 콘텐츠 유형(`World`, `Prop` 또는 `Avatar`) | 빌드할 때 결정되므로 런타임 비용이 없습니다. |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | 스크립트와 같은 콘텐츠에 속하면 `Self`, 그 외의 콘텐츠에 속하면 `ExternalContent`, 프리팹 에셋이면 `None` | 스크립트에서 직접 생성하지 않은 오브젝트를 변경하기 전에 검사합니다. 삭제된 오브젝트에도 기존 값이 남으므로 먼저 `== null`로 검사합니다. |
| `static CVRScriptOwnerContext GetOwnerContext()` | 프롭은 소환한 플레이어의 클라이언트에서 `Self`, 다른 클라이언트에서 `Other`를 반환합니다. 월드는 `Any`, 아바타는 현재 빌드에서 `None`을 반환합니다. | 월드는 `Any`를 반환합니다. CCK 주석에 나온 값인 `Self`와 다릅니다. 월드와 프롭에서 함께 쓰는 코드에서는 `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0`을 검사합니다. |

각 값은 `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4이며, `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3, 그리고 `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3입니다.

`WasmScripting.ProxyExtensions`가 제공하는 `bool IsDestroyed(this object obj)`는 오브젝트가 더 이상 존재하지 않으면 참을 반환합니다. `obj == null`과 같은 검사입니다. 직접 작성한 `WasmBehaviour` 클래스를 `GameObject.AddComponent<T>()`로 추가하는 기능은 사용 가능한 것처럼 보이지만 현재 게임 빌드에서는 예외가 발생합니다([노출되지 않은 API](not-exposed.md#in-the-module-but-not-callable) 참조). `CVR.CVRUtils.CrashVM()`은 게임에서 실제로 동작합니다. 로컬 클라이언트에서 해당 월드나 프롭, 아바타의 모든 스크립트를 콘텐츠가 다시 로드될 때까지 중지합니다. 빌드용 API에만 있으므로 호출을 `#if CVR_SCRIPTING_ENVIRONMENT` 안에 넣어야 Unity 컴파일에 실패하지 않습니다([제한](../limits.md#what-a-call-that-runs-over-does) 참조).

## World [#world]

`CVR.World`는 현재 월드의 정보를 제공하기 위한 타입입니다. 세 멤버는 모두 월드 스크립트에만 바인딩되어 있으며 현재 게임 빌드에서는 아직 구현되지 않았습니다. 호출하면 "The method or operation is not implemented."라는 메시지가 담긴 `WasmRemoteException`이 스크립트에 전달됩니다. `catch (NotImplementedException)`으로는 처리할 수 없으므로 `Exception`을 처리합니다.

| 멤버 | 반환하도록 설계된 값 |
| --- | --- |
| `static World GetCurrentWorld()` | 현재 월드 |
| `string Name { get; }` | 월드 이름 |
| `string ContentId { get; }` | 월드의 콘텐츠 ID |

## WorldSettings [#worldsettings]

`CVR.WorldSettings`는 로컬 플레이어에게 프롭이나 다른 플레이어가 보이지 않게 하는 기능을 제공합니다. 두 멤버 모두 월드 스크립트에서만 동작하며 프롭이나 아바타에서는 아무 동작도 하지 않습니다. 플레이어에게 어떻게 보이는지는 [월드 설정](world-settings.md)에 나와 있습니다.

| 멤버 | 동작 |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false`를 넘기면 로컬 플레이어가 소환한 프롭을 제거하고 다른 플레이어의 프롭을 숨기며, 로컬 클라이언트에서 프롭 소환을 차단합니다. |
| `static void SetPlayerVisibility(bool visibility)` | `false`를 넘기면 로컬 클라이언트에서 다른 모든 플레이어를 숨깁니다. |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions`는 사용자 ID와 파일 저장소에 접근할 수 있도록 플레이어에게 권한을 요청합니다. 권한 요청은 월드 스크립트에서만 동작합니다. 권한 요청 창과 선택한 설정의 저장 위치는 [월드 권한](../world-permissions.md)에 나와 있습니다.

| 멤버 | 타입과 기본값 | 의미 |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()`가 실제 ID를 반환합니다. |
| `FileStorageApiAllowed` | `bool`, `false` | `FileStorage`의 호출이 동작합니다. |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage`가 플레이어가 직접 월드의 저장소 폴더에 넣은 파일을 읽을 수 있습니다. 현재 게임 빌드에서는 새 파일을 만들 때도 이 권한이 필요합니다. [FileStorage](#filestorage)를 참조합니다. |
| `FileStorageStorageLimit` | `long`, `4194304` | 저장소 할당량(바이트, 4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | 예약된 항목입니다. 현재 게임 빌드에는 HTTP API가 없습니다. |
| `HttpAllowedDomains` | `string[]`, `null` | 예약된 항목입니다. 모든 항목이 `https://`로 시작해야 하며, 그렇지 않으면 `Request` 호출 시 예외가 발생합니다. |
| `static WorldPermissions CurrentPermissions { get; }` | | 플레이어가 부여한 권한입니다. `OnWorldPermissionsChanged`가 실행되기 전에 갱신됩니다. |
| `static void Request(WorldPermissions permissions)` | | 권한 요청 창을 표시합니다. 월드를 로드할 때마다 최대 한 번, 요청하는 권한이 플레이어의 기존 선택과 다를 때만 표시합니다. |

플레이어가 선택한 권한은 월드의 모든 비헤이비어에서 활성화 여부와 관계없이 실행되는 `void OnWorldPermissionsChanged(WorldPermissions permissions)`로 전달됩니다. 인수가 필요 없으면 `void OnWorldPermissionsChanged()`를 사용해도 됩니다.

## FileStorage [#filestorage]

`WasmScripting.FileStorage`는 플레이어의 컴퓨터에서 현재 월드에 속한 파일을 읽고 씁니다. 월드 스크립트에서만 동작하며 플레이어가 파일 저장소 권한을 부여하기 전에는 `GetTotalCapacity()`를 제외한 모든 호출에서 `File Storage API is currently not permitted.`라는 메시지와 함께 예외가 발생합니다. 파일 이름, 할당량, 오류는 [파일 저장소](../file-storage.md)에서 다룹니다.

| 멤버 | 반환값 또는 동작 |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | 파일 전체를 반환합니다. 파일이 없으면 예외가 발생하므로 먼저 `FileExists`로 확인합니다. |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length`바이트 분량을 `offset` 위치부터 읽어 반환합니다. 범위가 파일 끝을 넘어가면 빈 파일을 반환합니다. |
| `static void WriteFile(string fileName, Span<byte> bytes)` | 파일의 내용을 `bytes`로 교체하거나 파일을 새로 만듭니다(아래 설명 참조). |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | 기존 파일에 `bytes`를 쓰되 `offset`으로 쓰기 위치를 지정하도록 설계된 멤버입니다. 현재 게임 빌드에서는 `offset`이 0이면 파일의 앞부분을 덮어쓰고 나머지 내용을 유지합니다. 0보다 큰 `offset`을 넘기면 위치와 관계없이 `bytes`를 파일 맨 끝에 추가합니다. 지정한 이름의 파일이 아직 없으면 예외가 발생합니다. 파일 중간의 데이터를 변경하려면 파일을 읽고 해당 바이트를 수정한 뒤 `WriteFile(string, Span<byte>)`로 전체 내용을 다시 씁니다([파일 저장소](../file-storage.md#differences-in-the-current-game-build) 참조). |
| `static void DeleteFile(string fileName)` | 파일을 삭제합니다. |
| `static void RenameFile(string oldFileName, string newFileName)` | 파일 이름을 변경합니다. 기존 파일이 없으면 아무 동작도 하지 않고 새 이름의 파일이 이미 있으면 예외가 발생합니다. |
| `static bool FileExists(string fileName)` | 파일 존재 여부 |
| `static string[] GetFiles()` | 월드의 파일 이름 목록 |
| `static int GetFileSize(string fileName)` | 디스크에서 차지하는 파일 크기입니다. 월드에서 작성한 파일에는 작은 헤더도 포함되므로 실제 데이터보다 큽니다. |
| `static long GetTotalSize()` | 월드의 파일이 디스크에서 차지하는 크기(바이트) |
| `static long GetTotalCapacity()` | 플레이어가 허용한 할당량(바이트) |

현재 게임 빌드에서는 플레이어가 `FileStorageReadRawFiles` 권한까지 부여해야 아직 파일이 없는 이름을 인식합니다. 이 권한 없이 새 이름에 `WriteFile`을 호출하거나 `RenameFile`로 새 이름을 지정하거나 존재하지 않는 이름에 `ReadFile`, `GetFileSize`, `DeleteFile`을 호출하면 `ArgumentNullException`이 발생합니다. 따라서 `FileStorageReadRawFiles`와 `FileStorageApiAllowed` 권한을 함께 요청하고 파일을 읽기 전에 `FileExists`로 확인합니다. 모든 차이점은 [파일 저장소](../file-storage.md)에 정리되어 있습니다.

`CVRFile`에는 `int Length`와 `Bytes`가 있습니다. `Bytes`는 빌드에서는 `Span<byte>`, Unity에서는 `byte[]`이므로 스팬으로 사용하면 두 환경에서 모두 컴파일됩니다(`new BufferReader(file.Bytes)`, `file.Bytes.Length`).

## CVRInput과 기타 API [#cvrinput-and-the-rest]

`CVR.CVRInput`은 로컬 플레이어의 이동, 시선, 버튼 입력을 읽고 월드 스크립트에서 해당 입력을 오버라이드할 수 있게 합니다. 자세한 사용법은 [CVR 입력](cvr-input.md)에 나와 있습니다. `CVR.CVRClone`과 `CVR.CVRCamera`는 일부 버전의 API에 나타나지만 현재 빌드에서는 사용할 수 없습니다. [노출되지 않은 API](not-exposed.md#in-the-module-but-not-callable)와 [CVR 카메라](cvr-camera.md)를 참조합니다.

## 관련 문서 [#related]

[API 레퍼런스](index.md)에서는 스크립트가 속한 콘텐츠의 접근 규칙과 호출 실패 시의 동작을 설명합니다. [타입 레퍼런스](/wasm/api/types/)에는 타입별 페이지와 사용 범위를 나타내는 배지가 있으며, [권한](../permissions.md)에서는 접근 검사를 자세히 다룹니다.
