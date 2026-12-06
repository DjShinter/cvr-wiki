---
title: "AvatarAPI"
description: "전역 항목 AvatarAPI와 Avatar 오브젝트를 통해 아바타 식별 정보, 키, 본, Animator 파라미터, 아바타 이미지를 다루는 방법입니다."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI`에서는 `AvatarAPI.LocalAvatar`로 로컬 플레이어의 아바타를, `AvatarAPI.CurrentAvatar`로 스크립트가 실행되는 아바타를 가져옵니다. 두 속성이 반환하는 [Avatar](#avatar) 오브젝트에서 ID, 키, 휴머노이드 본, Animator 파라미터를 읽을 수 있고 아바타 이미지도 요청할 수 있습니다. 아바타가 로드되거나 해제될 때 호출되는 함수는 [아바타 이벤트](./events#avatar-events)에 나와 있습니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `LocalAvatar : Avatar` | 로컬 플레이어의 아바타 |
| `CurrentAvatar : Avatar` | 현재 스크립트가 실행되는 아바타입니다. 아바타 스크립트 전용 속성이므로 그 밖의 스크립트에서 접근하면 오류가 발생합니다. |

## Avatar [#avatar]

`Avatar` 오브젝트는 `AvatarAPI`에서 가져올 수 있으며, 특정 [Player](./player-api#player)의 아바타는 해당 플레이어의 `Player.Avatar` 속성으로 가져옵니다.

### 속성 [#properties]

| 속성 | 설명 |
| --- | --- |
| `AvatarID : string` | 아바타의 에셋 ID |
| `Wearer : Player` | 해당 아바타를 착용한 [플레이어](./player-api#player) |
| `IsLoaded : bool` | 아바타 로드 여부 |
| `IsHuman : bool` | 아바타의 Animator가 휴머노이드인지 나타내는 값 |

### 키 [#height]

| 메서드 | 설명 |
| --- | --- |
| `GetHeight() : float` | 아바타의 키를 반환하며, 로드된 아바타가 없으면 시점의 높이를 반환합니다. |
| `GetInitialHeight() : float` | 아바타의 초기 키를 반환하며, 로드된 아바타가 없으면 `1.6`을 반환합니다. |

### 본 [#bones]

| 메서드 | 설명 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 아바타에 지정한 휴머노이드 본이 있으면 참을 반환합니다. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | 지정한 본의 월드 좌표계 위치를 반환하며, 본이 없으면 `nil`을 반환합니다. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | 지정한 본의 월드 좌표계 회전을 반환하며, 본이 없으면 `nil`을 반환합니다. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 지정한 본의 월드 좌표계 위치와 회전을 함께 반환하며, 본이 없으면 `nil`을 반환합니다. |

`HumanBodyBones`는 `UnityEngine` 모듈에서 제공하며, 머리 본은 `UnityEngine.HumanBodyBones.Head`로 지정합니다.

### Animator 파라미터 [#animator-parameters]

| 메서드 | 설명 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | 아바타의 Animator에 해당 이름의 파라미터가 있으면 참을 반환합니다. |
| `GetParameterAsBool(string parameterName) : bool` | 지정한 파라미터의 값을 불리언으로 반환하며, 파라미터가 없으면 `nil`을 반환합니다. |
| `GetParameterAsInt(string parameterName) : int` | 지정한 파라미터의 값을 정수로 반환하며, 파라미터가 없으면 `nil`을 반환합니다. |
| `GetParameterAsFloat(string parameterName) : float` | 지정한 파라미터를 읽어 부동 소수점 값으로 반환하며, 파라미터가 없으면 `nil`을 반환합니다. |
| `SetParameter(string parameterName, bool/int/float value) : void` | 전달받은 값을 대상 파라미터의 실제 타입으로 변환해 설정합니다. |

`SetParameter`에도 다른 [파라미터 설정 경로](/avatars/parameter-setters/)와 같은 규칙이 적용됩니다. 따라서 `MovementX`나 `GestureLeft` 같은 읽기 전용 [핵심 파라미터](/avatars/animator-parameters/)에 값을 쓰려 해도 게임은 별도 알림 없이 요청을 무시합니다. 로컬 플레이어의 아바타에 값을 설정할 때는 `PlayerSetup.ChangeAnimatorParam`을 거치므로, 동기화 대상 파라미터는 다른 플레이어에게 전달되고 고급 아바타 설정(AAS) 메뉴도 갱신됩니다. 원격 플레이어의 아바타에 값을 설정하면 스크립트를 실행한 클라이언트에서만 값이 바뀝니다.

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 부동 소수점, 정수, 불리언 파라미터에 `SetParameter`로 넘긴 값이 게임에서 마지막으로 기록한 값과 같으면 게임은 아무 동작도 하지 않습니다. 그사이에 Lua의 `Animator` 설정자 등으로 Animator 값을 직접 바꾼 경우에도 마찬가지지만, 트리거 파라미터는 예외로 호출할 때마다 발동합니다. 같은 값을 다시 설정할 때도 반영되어야 한다면 하나의 파라미터에 두 설정 방식을 섞어 쓰지 않습니다. 자세한 동작은 [파라미터 설정 경로](/avatars/parameter-setters/)에 나와 있습니다.
:::

권한 검사는 스크립트 유형이나 소유자를 제한하지 않으므로, 월드나 프롭 스크립트에서도 로컬 아바타의 파라미터를 설정할 수 있습니다.

### 아바타 이미지 [#avatar-picture]

이미지를 먼저 다운로드해야 하므로 `RequestImage`는 값을 반환하지 않으며, 요청이 끝나면 인수로 받은 콜백을 호출합니다. 호출 방법은 [플레이어 프로필과 아바타 이미지 예제](../examples/player-profile-picture)에서 확인할 수 있습니다.

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 아바타 이미지를 요청합니다. `true`를 넘기면 콜백이 `Texture`를 받으며, 기본값을 쓰면 `Texture2D`를 받습니다. |
| `callback(texture, avatarId)` | 다운로드한 텍스처와 아바타 ID를 인수로 받아 호출되며, 다운로드에 실패하면 텍스처 자리에 `nil`이 전달됩니다. |
