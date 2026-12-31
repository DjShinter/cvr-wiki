---
title: "PlayerAPI"
description: "전역 항목 PlayerAPI와 Player 오브젝트에서 플레이어 목록, Animator 핵심 파라미터 값, 위치를 조회하고 로컬 플레이어의 이동, 텔레포트, IK를 제어합니다."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI`는 인스턴스에 있는 플레이어 목록을 [Player](#player) 오브젝트로 제공합니다. 각 플레이어의 식별 정보, Animator 핵심 파라미터 값, 위치를 조회할 수 있습니다. 로컬 플레이어에 대해서는 이동, 텔레포트, 비행, 아바타 전환, IK 가중치도 제어할 수 있습니다. 일부 기능은 콘텐츠 소유자만 사용할 수 있으며, 이동은 플레이어 자신의 설정에도 영향을 받습니다. 각 클라이언트는 로컬 플레이어만 움직일 수 있으므로 스크립트로 다른 플레이어를 밀어낼 수는 없습니다. 입장과 퇴장 시 호출되는 콜백은 [플레이어 이벤트](./events#player-events)에 나와 있습니다.

## 정적 함수 [#static-functions]

| 이름 | 설명 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 지정한 사용자 이름과 정확하게 일치하는 플레이어를 반환합니다(대소문자 구분). 없으면 `nil`을 반환합니다. |
| `FindPlayerByUserId(string userId) : Player` | 지정한 사용자 ID에 해당하는 플레이어를 반환하며, 없으면 `nil`을 반환합니다. |
| `GetClosestPlayer(Vector3 position) : Player` | 로컬 플레이어와 원격 플레이어 중 `position`에 가장 가까운 플레이어를 반환합니다. 약 3 km 이내에 아무도 없으면 `nil`을 반환합니다. |
| `IsFriendsWith(string userId) : bool` | 로컬 플레이어가 해당 사용자와 친구인지 확인합니다. 로컬 플레이어 자신의 사용자 ID를 넘겨도 `true`를 반환합니다. |

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `LocalPlayer : Player` | 로컬 플레이어 |
| `AllPlayers : List<Player>` | 로컬 플레이어를 포함한 모든 플레이어 |
| `RemotePlayers : List<Player>` | 모든 원격 플레이어 |
| `PlayerCount : int` | 로컬 플레이어를 포함한 플레이어 수 |

## Player [#player]

`Player`는 로컬 플레이어 또는 원격 플레이어를 나타내며 이 절의 멤버는 양쪽 모두에서 동작합니다. 인스턴스를 나간 플레이어는 더 이상 유효하지 않으므로 이전에 저장해 둔 플레이어를 사용하기 전에 `IsValid(player)`로 확인합니다.

### 속성 [#properties]

| 이름 | 설명 |
| --- | --- |
| `IsLocal : bool` | 로컬 플레이어인지 여부 |
| `IsRemote : bool` | 원격 플레이어인지 여부 |
| `Username : string` | 플레이어의 사용자 이름 |
| `UserID : string` | 플레이어의 사용자 ID입니다. 플레이어를 식별할 때는 사용자 이름 대신 이 값을 사용합니다. |
| `Avatar : Avatar` | 플레이어의 [아바타](./avatar-api#avatar) |
| `Spawnables : List<Spawnable>` | 플레이어가 소환한 프롭([Spawnable](./spawnable-api#spawnable) 참고) |
| `Core` | 플레이어의 [핵심 파라미터](#core-parameters) |
| `IsNameplateActive : bool` | 해당 플레이어의 이름표 표시 여부(로컬 또는 원격 플레이어 이름표 설정에 따름) |

### 핵심 파라미터 [#core-parameters]

`Player.Core`는 아바타의 Animator 핵심 파라미터 값을 읽기 전용으로 제공합니다. 게임에서 아바타에 애니메이션을 적용하는 데 사용하는 값이므로 플레이어의 원래 입력값과 다를 수 있습니다. 각 값의 결정 방식은 [Animator 파라미터](/avatars/animator-parameters/)에 나와 있습니다.

| 이름 | 설명 |
| --- | --- |
| `Core.MovementX : float` | 좌우 이동 값, `-1.0`부터 `1.0`까지 |
| `Core.MovementY : float` | 앞뒤 이동 값, `-1.0`부터 `1.0`까지 |
| `Core.GestureLeft : float` | 왼손의 손동작 값입니다. 범위는 `-1.0`부터 `6.0`까지이며, `0.0`부터 `1.0`까지는 주먹을 쥐는 정도에 따른 아날로그 가중치입니다. [손동작 값](#gesture-values)을 참고합니다. |
| `Core.GestureLeftIdx : float` | 왼손의 손동작 값을 가장 가까운 정수로 반올림한 값 |
| `Core.GestureRight : float` | 오른손의 손동작 값으로, 범위는 왼손과 같습니다. |
| `Core.GestureRightIdx : float` | 오른손의 손동작 값을 가장 가까운 정수로 반올림한 값 |
| `Core.Crouching : bool` | 웅크린 상태 |
| `Core.Prone : bool` | 엎드린 상태 |
| `Core.Flying : bool` | 비행 중이거나 무중력 조작 상태 |
| `Core.Sitting : bool` | 앉은 상태 |
| `Core.Swimming : bool` | 수영 중인 상태 |
| `Core.Grounded : bool` | 지면에 닿아 있는 상태입니다. 수영 중이거나 앉아 있거나 일시 정지한 상태에서도 참입니다. |
| `Core.AFK : bool` | 자리 비움 상태(AFK 감지가 켜져 있을 때 VR 헤드셋을 벗었거나 AFK 토글을 켠 상태) |
| `Core.Toggle : int` | 선택한 토글 상태, `0`부터 `7`까지 |
| `Core.Emote : int` | 재생할 이모트 번호, `0`(없음)부터 `8`까지입니다. 로컬 플레이어에서는 값을 설정하고 0.1초 이내에 `0`으로 돌아갑니다. |
| `Core.CancelEmote : bool` | 플레이어가 움직일 때처럼 이모트를 중단해야 하는 동안 참입니다. |
| `Core.VisemeIdx : int` | 현재 비짐 인덱스, `0`부터 `14`까지입니다. [비짐 값](#viseme-values)을 참고합니다. |
| `Core.VisemeLoudness : float` | 비짐 음량, `0.0`부터 `1.0`까지 |
| `Core.DistanceTo : float` | 로컬 플레이어까지의 거리(미터)입니다. 로컬 플레이어에서는 항상 `0.0`입니다. |

아바타 컨트롤러에 해당 이름의 파라미터가 없어도 `Core.GestureLeftIdx`와 `Core.GestureRightIdx`에는 반올림한 손동작 값이 반영됩니다. 원격 플레이어의 `Core.CancelEmote`는 일반적으로 이모트 재생 중에 플레이어가 움직일 때만 `true`이고 그 외에는 `false`입니다. 다만 아바타가 다시 표시되거나 전투에서 사망 애니메이션이 재생되는 전후에 게임이 다음 정기 갱신까지 값을 강제로 `true`로 유지할 수 있습니다. 2026.4.0 이전에는 컨트롤러에 해당 파라미터가 선언되어 있을 때만 두 `Idx` 값이 갱신되었습니다.

#### 손동작 값 [#gesture-values]

다음 값은 `Assembly-CSharp.dll`에 있는 CCK의 `ABI.CCK.Scripts.CVRCommon.GestureIndex` 열거형과 일치합니다.

| 값 | 손동작 |
| --- | --- |
| `-1` | 손을 편 자세 |
| `0` | 기본 자세 |
| `0`부터 `1`까지 | 주먹(아날로그 가중치, `1`은 완전히 쥔 상태) |
| `2` | 엄지를 위로 든 자세 |
| `3` | 권총 모양 |
| `4` | 손가락으로 가리키는 자세 |
| `5` | 브이(피스) |
| `6` | 록앤롤 |

입력 장치별로 값이 어떻게 결정되는지는 [손동작](/avatars/hand-gestures/)에 설명되어 있습니다.

#### 비짐 값 [#viseme-values]

| 인덱스 | 비짐 | 인덱스 | 비짐 | 인덱스 | 비짐 |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### 위치와 방향 [#position-and-orientation]

| 이름 | 설명 |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | 월드 좌표계에서 플레이어의 현재 위치 |
| `GetRotation() : Quaternion` | 월드 좌표계에서 플레이어의 현재 회전 |
| `GetForward(): Vector3` | 플레이어의 전방 방향 벡터 |

### 시점과 음성 지점 [#view-and-voice-points]

| 이름 | 설명 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | 시점의 월드 위치 |
| `GetViewPointRotation() : Quaternion` | 시점의 월드 회전 |
| `GetVoicePointPosition() : Vector3` | 음성 지점의 월드 위치 |
| `GetVoicePointRotation() : Quaternion` | 음성 지점의 월드 회전 |

로컬 클라이언트에서 원격 플레이어를 Lookalike나 대체 모델로 표시하는 동안에는 이 네 메서드가 해당 모델의 시점과 음성 지점을 읽으므로 모델의 머리를 따라 값이 바뀝니다.

### 중력 [#gravity]

| 이름 | 설명 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 플레이어에게 현재 작용하는 중력 벡터 |
| `GetGravityDirection() : Vector3` | 플레이어에게 작용하는 중력 방향 |

### 프로필 이미지 [#profile-picture]

이미지를 먼저 다운로드해야 하므로 `RequestProfileImage`는 값을 반환하지 않고 요청이 끝나면 지정한 함수를 호출합니다. 전체 요청 과정은 [플레이어 프로필 및 아바타 이미지 예제](../examples/player-profile-picture)에서 확인할 수 있습니다.

| 이름 | 설명 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | 플레이어의 프로필 이미지를 요청합니다. 두 번째 인수에 `true`를 넘기면 `Texture2D` 대신 `Texture`를 받습니다(`Material.SetTexture`에 필요). |
| `callback(texture, userId)` | 텍스처(다운로드에 실패하면 `nil`)와 플레이어의 사용자 ID를 인수로 받아 호출됩니다. |

### 이름표 [#nameplate]

| 이름 | 설명 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | 플레이어 위에 있는 이름표의 월드 위치 |

## 로컬 플레이어 [#local-player]

다음 멤버는 로컬 플레이어에서만 값을 반환합니다. 원격 플레이어에서는 읽기 접근자가 `nil`을 반환하며 메서드는 아무 동작도 하지 않습니다.

### 메서드별 호출 권한 [#who-can-call-what]

[컨텍스트 규칙](./context-and-permissions)에 더해 두 가지 조건을 확인합니다.

소유자 전용 메서드(`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`)는 로컬 플레이어가 스크립트가 속한 콘텐츠를 소유할 때만 동작합니다. 모든 월드 스크립트, 아바타 착용자의 클라이언트에서 실행되는 아바타 스크립트(`IsWornByMe`), 프롭을 소환한 플레이어의 클라이언트에서 실행되는 프롭 스크립트(`IsSpawnedByMe`)가 이에 해당합니다. 그 외의 경우 호출하면 `Access to method Respawn denied in a OTHER owner context.` 오류가 발생하고 스크립트가 중단됩니다.

이동 메서드(`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`)는 모든 스크립트에서 호출할 수 있습니다. 다만 게임은 플레이어의 *사용자 입력 없이 이동* 설정에서 해당 스크립트가 속한 콘텐츠를 허용할 때만 이동을 적용합니다. 월드 스크립트와 월드에서 소환한 프롭은 항상 허용됩니다. 아바타와 프롭 스크립트는 이 설정에 따르며, 기본적으로 로컬 플레이어나 친구가 착용한 아바타 또는 소환한 프롭을 허용합니다. 이 조건에 더해 아바타나 프롭에서 `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, 대부분의 `TeleportPlayerTo` 오버로드를 사용하려면 월드가 비행을 허용해야 합니다. 아바타에서 이동 메서드를 호출해도 움직이지 않는다면 이 두 설정부터 확인합니다.

### 속성 [#properties-1]

| 이름 | 설명 |
| --- | --- |
| `IsAuthenticated : bool` | 플레이어의 인증 여부 |
| `IsUsingVR : bool` | VR 사용 여부 |
| `ImmersionDepth : float` | 플레이어가 물에 잠긴 깊이로, `0`(잠기지 않음)부터 `1`(완전히 잠김)까지입니다. |
| `IsImmobilized : bool` | 이동 잠금 여부 |
| `IsFlying : bool` | 비행 중인지 여부 |
| `IsFlyingWithNoClip : bool` | 충돌을 무시하며 비행 중인지 여부 |
| `IsFlightAllowed : bool` | 현재 월드의 비행 허용 여부 |

### 메서드 [#methods]

| 이름 | 설명 |
| --- | --- |
| `GetHeadingOffset() : float` | 플레이 공간의 전방과 플레이어의 현재 전방 사이의 각도 |
| `GetPlaySpaceScale() : float` | 플레이어의 실제 키에 대한 아바타 키의 비율 |
| `GetPlaySpaceOffset() : Vector3` | 플레이 공간 중심에서 플레이어 위치까지의 로컬 오프셋 |
| `GetControllerVelocity() : Vector3` | 플레이어 컨트롤러의 현재 속도 |

### 이동 [#movement]

| 이름 | 설명 |
| --- | --- |
| `Respawn() : void` | 플레이어를 재소환합니다. 소유자 전용입니다. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 비행과 충돌 무시 상태를 전환합니다. 소유자 전용입니다. |
| `SetImmobilized(bool isImmobilized) : void` | 플레이어의 이동을 잠그거나 해제합니다. 소유자 전용입니다. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | 플레이어에게 힘을 가합니다. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 지정한 속도로 플레이어를 발사합니다. |
| `ResetAllForces() : void` | 플레이어에게 작용하는 힘을 모두 제거합니다. |
| `PauseGroundConstraint() : void` | 플레이어가 지면에서 떨어질 수 있도록 0.1초 동안 접지 제약을 해제합니다. |
| `SetControllerVelocity(Vector3 velocity) : void` | 플레이어 컨트롤러의 속도를 설정합니다. |
| `SetPosition(Vector3 worldPosition) : void` | 보간과 접지 처리 없이 플레이어를 이동시키며 기존 속도도 유지하지 않습니다. 이동을 더 세밀하게 제어하려면 [텔레포트](#teleportation)를 사용합니다. |
| `SetRotation(Quaternion worldRotation) : void` | 같은 방식으로 플레이어를 회전시킵니다. |

### 텔레포트 [#teleportation]

| 이름 | 설명 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 지정한 위치로 텔레포트합니다. 선택적으로 회전 차이도 적용합니다. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 위치로 텔레포트하고 오일러 각으로 지정한 회전을 적용합니다. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 위치로 텔레포트하고 지정한 회전을 적용합니다. 이 오버로드는 월드의 비행 허용 여부 검사를 건너뜁니다. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 Transform의 위치와 방향에 맞춰 텔레포트합니다. |

### 아바타 관리 [#avatar-management]

| 이름 | 설명 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | 로컬 플레이어의 아바타를 불러옵니다. 아바타 전환에 공통으로 적용되는 3초의 재사용 대기시간 동안에는 `false`를 반환합니다. 소유자 전용입니다. |

### IK 제어 [#ik-control]

#### 속성 [#properties-2]

| 이름 | 설명 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 손목에서 손바닥으로 향하는 왼손 본의 로컬 축 |
| `IKLeftPalmToThumbAxis : Vector3` | 손바닥에서 엄지로 향하는 왼손 본의 로컬 축 |
| `IKRightWristToPalmAxis : Vector3` | 오른손의 손목에서 손바닥을 향하는 로컬 축 |
| `IKRightPalmToThumbAxis : Vector3` | 오른손의 손바닥에서 엄지를 향하는 로컬 축 |

#### 메서드 [#methods-1]

모든 가중치는 `0.0`부터 `1.0`까지이며 아래 메서드는 모두 소유자 전용입니다.

| 이름 | 설명 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 신체 제어 시스템의 머리 가중치를 설정합니다. |
| `SetBodyControlPelvisWeight(float value) : void` | 신체 제어 시스템의 골반 가중치를 설정합니다. |
| `SetBodyControlLeftArmWeight(float value) : void` | 신체 제어 시스템의 왼팔 가중치를 설정합니다. |
| `SetBodyControlRightArmWeight(float value) : void` | 신체 제어 시스템의 오른팔 가중치를 설정합니다. |
| `SetBodyControlLeftLegWeight(float value) : void` | 신체 제어 시스템의 왼쪽 다리 가중치를 설정합니다. |
| `SetBodyControlRightLegWeight(float value) : void` | 신체 제어 시스템의 오른쪽 다리 가중치를 설정합니다. |
| `SetBodyControlLocomotionWeight(float value) : void` | 신체 제어 시스템의 이동 가중치를 설정합니다. |
