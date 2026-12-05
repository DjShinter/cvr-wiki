---
title: "AvatarAPI"
description: "전역 항목 AvatarAPI와 Avatar 오브젝트로 아바타의 ID, 키, 본, Animator 파라미터, 이미지를 다루는 방법을 설명합니다."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI`로 아바타 두 종류에 접근할 수 있습니다. `AvatarAPI.LocalAvatar`는 로컬 플레이어의 아바타이고, `AvatarAPI.CurrentAvatar`는 스크립트가 실행되는 아바타입니다. [Avatar](#avatar)에서 ID, 키, 휴머노이드 본, Animator 파라미터를 읽고 이미지를 요청할 수 있습니다. 아바타를 불러오거나 해제할 때의 콜백은 [아바타 이벤트](./events#avatar-events)를 참고하세요.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `LocalAvatar : Avatar` | 로컬 플레이어의 아바타입니다. |
| `CurrentAvatar : Avatar` | 이 스크립트가 실행되는 아바타입니다. 아바타 스크립트에서만 사용할 수 있으며, 다른 스크립트에서 접근하면 오류가 발생합니다. |

## Avatar

`Avatar`는 `AvatarAPI`에서 가져오거나 [Player](./player-api#player)의 `Player.Avatar`로 가져올 수 있습니다.

### 속성

| 속성 | 설명 |
| --- | --- |
| `AvatarID : string` | 아바타의 에셋 ID입니다. |
| `Wearer : Player` | 아바타를 착용한 [플레이어](./player-api#player)입니다. |
| `IsLoaded : bool` | 아바타가 로드되어 있는지 나타냅니다. |
| `IsHuman : bool` | 아바타의 Animator가 휴머노이드인지 나타냅니다. |

### 키

| 메서드 | 설명 |
| --- | --- |
| `GetHeight() : float` | 아바타의 키를 반환합니다. 아바타가 로드되지 않았으면 시점 높이를 반환합니다. |
| `GetInitialHeight() : float` | 아바타의 초기 키를 반환합니다. 아바타가 로드되지 않았으면 `1.6`을 반환합니다. |

### 본

| 메서드 | 설명 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 아바타에 지정한 휴머노이드 본이 있는지 반환합니다. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | 본의 월드 좌표계 위치를 반환합니다. 해당 본이 없으면 `nil`을 반환합니다. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | 본의 월드 좌표계 회전을 반환합니다. 해당 본이 없으면 `nil`을 반환합니다. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 위치와 회전을 모두 반환합니다. 해당 본이 없으면 `nil`을 반환합니다. |

`HumanBodyBones`는 `UnityEngine` 모듈에 있습니다. 예를 들어 머리 본은 `UnityEngine.HumanBodyBones.Head`로 지정합니다.

### Animator 파라미터 [#animator-parameters]

| 메서드 | 설명 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | 아바타의 Animator에 지정한 파라미터가 있는지 반환합니다. |
| `GetParameterAsBool(string parameterName) : bool` | 파라미터를 불리언 값으로 반환합니다. 해당 파라미터가 없으면 `nil`을 반환합니다. |
| `GetParameterAsInt(string parameterName) : int` | 파라미터를 정수로 반환합니다. 해당 파라미터가 없으면 `nil`을 반환합니다. |
| `GetParameterAsFloat(string parameterName) : float` | 파라미터를 부동 소수점 값으로 반환합니다. 해당 파라미터가 없으면 `nil`을 반환합니다. |
| `SetParameter(string parameterName, bool/int/float value) : void` | 파라미터를 설정합니다. 입력값은 해당 파라미터의 실제 타입으로 변환됩니다. |

`SetParameter`에는 다른 [파라미터 설정 경로](/avatars/parameter-setters/)와 같은 규칙이 적용됩니다. `MovementX`나 `GestureLeft` 같은 [핵심 파라미터](/avatars/animator-parameters/)는 읽기 전용이므로 설정을 시도해도 오류 없이 무시됩니다. 로컬 플레이어의 아바타에서는 `PlayerSetup.ChangeAnimatorParam`을 거쳐 호출하므로 동기화 대상 파라미터가 다른 플레이어에게 전달되고 AAS 메뉴도 갱신됩니다. 원격 플레이어의 아바타에서는 내 클라이언트에서만 값이 바뀝니다.

:::note[Coming in public-nightly]
빌드 27075534(2026-12-02)부터 float, int, bool 파라미터에 `SetParameter`를 호출할 때, 전달한 값이 게임에서 마지막으로 쓴 값과 같으면 아무 동작도 하지 않습니다. 그 사이에 Lua의 `Animator` 설정 메서드 등으로 Animator의 값을 직접 바꿔도 마찬가지입니다. 트리거 파라미터는 예외이며 호출할 때마다 발동합니다. 같은 값을 다시 써도 반영되어야 하는 파라미터에는 두 설정 방식을 섞어 쓰지 마세요. 자세한 내용은 [파라미터 설정 경로](/avatars/parameter-setters/)를 참고하세요.
:::

권한 검사에서는 스크립트 유형과 소유자를 제한하지 않습니다. 따라서 월드나 프롭의 스크립트에서도 로컬 아바타의 파라미터를 설정할 수 있습니다.

### 아바타 이미지 [#avatar-picture]

이미지를 먼저 다운로드해야 하므로 `RequestImage`는 값을 반환하지 않고, 요청이 끝나면 지정한 함수를 호출합니다. 사용법은 [플레이어 프로필과 아바타 이미지 예제](../examples/player-profile-picture)를 참고하세요.

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 아바타 이미지를 요청합니다. `true`를 전달하면 `Texture`로, 기본값을 사용하면 `Texture2D`로 받습니다. |
| `callback(texture, avatarId)` | 텍스처(다운로드에 실패한 경우 `nil`)와 아바타 ID를 인수로 받아 호출됩니다. |
