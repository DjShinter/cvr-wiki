---
title: "AvatarAPI"
description: "전역 항목 AvatarAPI와 Avatar 오브젝트에서 아바타 식별 정보, 키, 본, Animator 파라미터, 아바타 이미지를 다루는 방법입니다."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI`의 `AvatarAPI.LocalAvatar` 속성으로 로컬 플레이어의 아바타를, `AvatarAPI.CurrentAvatar` 속성으로 스크립트가 실행되는 아바타를 가져옵니다. [Avatar](#avatar)에서 ID, 키, 휴머노이드 본, Animator 파라미터를 읽고 아바타 이미지를 요청할 수 있습니다. 아바타 로드 및 해제 시 호출되는 콜백은 [아바타 이벤트](./events#avatar-events)에 나와 있습니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `LocalAvatar : Avatar` | 로컬 플레이어의 아바타 |
| `CurrentAvatar : Avatar` | 스크립트가 실행되는 아바타입니다. 아바타 스크립트에서만 사용할 수 있습니다. 프롭이나 월드 스크립트에서 읽으면 `Access to property CurrentAvatar (get) denied in a PROP object context.`(또는 `WORLD`) 오류가 발생하고 스크립트가 중단됩니다. |

## Avatar [#avatar]

`Avatar`는 `AvatarAPI`에서 가져오거나 [Player](./player-api#player)의 `Player.Avatar` 속성에서 가져옵니다.

### 속성 [#properties]

| 속성 | 설명 |
| --- | --- |
| `AvatarID : string` | 아바타 에셋 ID입니다. 로드된 아바타가 없으면 빈 문자열을 반환합니다. |
| `Wearer : Player` | 아바타를 착용한 [플레이어](./player-api#player) |
| `IsLoaded : bool` | 로컬 클라이언트에 해당 플레이어의 아바타가 로드되었는지를 나타냅니다. 로드 중이거나 차단 또는 로드 실패로 Lookalike나 대체 모델이 표시될 때, 그리고 숨겨진 아바타의 로드가 해제된 후에는 `false`입니다([아바타 이벤트](./events#avatar-events) 참조). |
| `IsHuman : bool` | 아바타의 Animator가 휴머노이드인지 나타내는 값 |

### 키 [#height]

| 메서드 | 설명 |
| --- | --- |
| `GetHeight() : float` | 아바타의 키를 반환합니다. 로드된 아바타가 없으면 시점 높이를 반환합니다. |
| `GetInitialHeight() : float` | 아바타의 초기 키를 반환합니다. 로드된 아바타가 없으면 `1.6`을 반환합니다. |

### 본 [#bones]

| 메서드 | 설명 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 아바타에 지정한 휴머노이드 본이 있는지를 나타냅니다. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | 본의 월드 좌표계 위치를 반환합니다. 본이 없으면 `nil`을 반환합니다. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | 본의 월드 좌표계 회전을 반환합니다. 본이 없으면 `nil`을 반환합니다. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 위치와 회전을 함께 반환합니다. 본이 없으면 `nil`을 반환합니다. |

`HumanBodyBones`는 `UnityEngine` 모듈에서 제공하며, 예를 들어 머리 본은 `UnityEngine.HumanBodyBones.Head`로 지정합니다.

### Animator 파라미터 [#animator-parameters]

| 메서드 | 설명 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | 아바타의 Animator에 지정한 파라미터가 있는지를 나타냅니다. |
| `GetParameterAsBool(string parameterName) : bool` | 파라미터의 값을 불리언으로 반환합니다. 파라미터가 없으면 `nil`을 반환합니다. |
| `GetParameterAsInt(string parameterName) : int` | 파라미터의 값을 정수로 반환합니다. 파라미터가 없으면 `nil`을 반환합니다. |
| `GetParameterAsFloat(string parameterName) : float` | 파라미터의 값을 부동 소수점 값으로 반환합니다. 파라미터가 없으면 `nil`을 반환합니다. |
| `SetParameter(string parameterName, bool/int/float value) : void` | 파라미터를 설정합니다. 전달한 값은 해당 파라미터의 실제 타입으로 변환됩니다. |

`SetParameter`에는 다른 [파라미터 설정 경로](/avatars/parameter-setters/)와 동일한 규칙이 적용됩니다. `MovementX`나 `GestureLeft` 같은 [핵심 파라미터](/avatars/animator-parameters/)는 읽기 전용이므로 설정 요청을 별도 알림 없이 무시합니다. 로컬 플레이어의 아바타에서는 메뉴에서 값을 바꿀 때와 동일하게 동작합니다. 동기화 대상 파라미터는 다른 플레이어에게 전달되며 퀵 메뉴와 메인 메뉴의 고급 아바타 설정(AAS)에도 새 값이 표시됩니다. 원격 플레이어의 아바타는 로컬 클라이언트에서만 값이 바뀝니다.

부동 소수점, 정수 또는 불리언 파라미터에 `SetParameter`로 전달한 값이 게임에서 마지막으로 기록한 값과 같으면 아무 동작도 하지 않습니다. 그사이에 Lua의 `Animator` 설정자 등으로 Animator를 직접 변경해도 마찬가지입니다. 트리거 파라미터는 예외로 호출할 때마다 다시 발동합니다. 같은 값을 다시 설정해도 반영되어야 한다면 하나의 파라미터에 두 설정 방식을 섞어 쓰지 않습니다. 자세한 내용은 [파라미터 설정 경로](/avatars/parameter-setters/)에 나와 있습니다.

`SetParameter`는 스크립트가 속한 콘텐츠나 소유자에 관계없이 어떤 스크립트에서든 호출할 수 있으므로 월드나 프롭 스크립트에서도 로컬 아바타의 파라미터를 설정할 수 있습니다. 실행 토글을 켜면 아바타 스크립트는 착용자의 클라이언트에서만 실행됩니다. 따라서 `AvatarAPI.CurrentAvatar.SetParameter(...)`는 착용자 자신의 아바타를 변경하며 동기화 대상 파라미터는 다른 플레이어에게 전달됩니다.

### 아바타 이미지 [#avatar-picture]

이미지를 먼저 다운로드해야 하므로 `RequestImage`는 값을 반환하지 않고 요청이 끝나면 전달한 함수를 호출합니다. 사용 방법은 [플레이어 프로필과 아바타 이미지 예제](../examples/player-profile-picture)에 나와 있습니다.

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 아바타 이미지를 요청합니다. `true`를 넘기면 `Texture`를, 기본값을 사용하면 `Texture2D`를 받습니다. |
| `callback(texture, avatarId)` | 텍스처(다운로드 실패 시 `nil`)와 아바타 ID를 인수로 받아 호출됩니다. |
