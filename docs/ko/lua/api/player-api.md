---
title: "PlayerAPI"
description: "전역 항목 PlayerAPI와 Player 오브젝트로 플레이어 목록, Animator 핵심 파라미터, 위치를 확인하고 로컬 플레이어의 이동, 텔레포트, IK를 제어합니다."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI`로 인스턴스에 있는 플레이어의 목록을 [Player](#player) 오브젝트로 가져올 수 있습니다. 각 플레이어의 식별 정보, Animator 핵심 파라미터 값, 위치를 확인할 수 있습니다. 로컬 플레이어의 이동, 텔레포트, 비행, 아바타 전환, IK 가중치도 제어할 수 있으며, 대부분의 동작에는 소유권이나 플레이어 본인의 이동 설정에 따른 제한이 있습니다. 입장 및 퇴장 콜백은 [플레이어 이벤트](./events#player-events)를 참고하세요.

## 정적 함수 [#static-functions]

| 이름 | 설명 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 지정한 사용자 이름의 플레이어를 반환합니다. 없으면 `nil`을 반환합니다. |
| `FindPlayerByUserId(string userId) : Player` | 지정한 사용자 ID의 플레이어를 반환합니다. 없으면 `nil`을 반환합니다. |
| `GetClosestPlayer(Vector3 position) : Player` | 로컬과 원격 플레이어 중 `position`에 가장 가까운 플레이어를 반환합니다. |
| `IsFriendsWith(string userId) : bool` | 로컬 플레이어가 해당 사용자와 친구인지 반환합니다. |

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `LocalPlayer : Player` | 로컬 플레이어입니다. |
| `AllPlayers : List<Player>` | 로컬 플레이어를 포함한 모든 플레이어입니다. |
| `RemotePlayers : List<Player>` | 모든 원격 플레이어입니다. |
| `PlayerCount : int` | 로컬 플레이어를 포함한 플레이어 수입니다. |

## Player

`Player`는 로컬 또는 원격 플레이어를 나타냅니다. 이 절의 멤버는 양쪽 모두에서 동작합니다. 이전에 저장한 플레이어를 사용하기 전에 `IsValid(player)`로 확인하세요. 인스턴스를 나간 플레이어는 더 이상 유효하지 않습니다.

### 속성 [#properties]

| 이름 | 설명 |
| --- | --- |
| `IsLocal : bool` | 로컬 플레이어인지 나타냅니다. |
| `IsRemote : bool` | 원격 플레이어인지 나타냅니다. |
| `Username : string` | 플레이어의 사용자 이름입니다. |
| `UserID : string` | 플레이어의 사용자 ID입니다. 플레이어를 식별할 때는 사용자 이름 대신 이 값을 사용하세요. |
| `Avatar : Avatar` | 플레이어의 [Avatar](./avatar-api#avatar)입니다. |
| `Spawnables : List<Spawnable>` | 플레이어가 소환한 프롭입니다. [Spawnable](./spawnable-api#spawnable)을 참고하세요. |
| `Core` | 플레이어의 [핵심 파라미터](#core-parameters)입니다. |
| `IsNameplateActive : bool` | 이 플레이어의 이름표를 표시하는지 나타냅니다. 로컬 또는 원격 이름표 설정을 따릅니다. |

### 핵심 파라미터 [#core-parameters]

`Player.Core`는 아바타의 Animator 핵심 파라미터 값을 읽기 전용으로 제공합니다. 게임이 아바타를 움직이기 위해 이 값을 설정하므로 플레이어의 원시 입력값과 다를 수 있습니다. 각 값이 어떻게 정해지는지는 [Animator 파라미터](/avatars/animator-parameters/)를 참고하세요.

| 이름 | 설명 |
| --- | --- |
| `Core.MovementX : float` | 좌우 이동 값입니다. 범위는 `-1.0`부터 `1.0`까지입니다. |
| `Core.MovementY : float` | 앞뒤 이동 값입니다. 범위는 `-1.0`부터 `1.0`까지입니다. |
| `Core.GestureLeft : float` | 왼손 손동작 값입니다. 범위는 `-1.0`부터 `6.0`까지이며, `0.0`부터 `1.0`까지는 주먹을 쥐는 정도를 나타내는 아날로그 가중치입니다. [손동작 값](#gesture-values)을 참고하세요. |
| `Core.GestureLeftIdx : float` | 왼손 손동작 값을 가장 가까운 정수로 반올림한 값입니다. |
| `Core.GestureRight : float` | 오른손 손동작 값입니다. 범위는 왼손과 같습니다. |
| `Core.GestureRightIdx : float` | 오른손 손동작 값을 가장 가까운 정수로 반올림한 값입니다. |
| `Core.Crouching : bool` | 플레이어가 웅크리고 있는지 나타냅니다. |
| `Core.Prone : bool` | 플레이어가 엎드려 있는지 나타냅니다. |
| `Core.Flying : bool` | 플레이어가 비행 중이거나 무중력 조작 상태인지 나타냅니다. |
| `Core.Sitting : bool` | 플레이어가 앉아 있는지 나타냅니다. |
| `Core.Swimming : bool` | 플레이어가 수영 중인지 나타냅니다. |
| `Core.Grounded : bool` | 플레이어가 지면에 닿아 있는지 나타냅니다. 수영 중이거나 앉아 있거나 일시 정지한 상태에서도 참입니다. |
| `Core.AFK : bool` | 플레이어가 자리 비움 상태인지 나타냅니다. AFK 감지를 켠 상태에서 VR 헤드셋을 벗거나 AFK 토글을 켜면 자리 비움 상태가 됩니다. |
| `Core.Toggle : int` | 선택한 토글 상태입니다. 범위는 `0`부터 `7`까지입니다. |
| `Core.Emote : int` | 재생할 이모트입니다. 범위는 `0`(없음)부터 `8`까지입니다. 로컬 플레이어에서는 값을 설정한 뒤 0.1초 이내에 `0`으로 돌아갑니다. |
| `Core.CancelEmote : bool` | 이모트를 중단해야 할 때 참입니다. 예를 들어 플레이어가 움직일 때 참이 됩니다. |
| `Core.VisemeIdx : int` | 현재 비짐 인덱스입니다. 범위는 `0`부터 `14`까지입니다. [비짐 값](#viseme-values)을 참고하세요. |
| `Core.VisemeLoudness : float` | 비짐의 음량입니다. 범위는 `0.0`부터 `1.0`까지입니다. |
| `Core.DistanceTo : float` | 로컬 플레이어까지의 거리입니다. 단위는 미터이며, 로컬 플레이어 자신의 값은 항상 `0.0`입니다. |

:::note[Coming in public-nightly]
빌드 27075534(2026-12-02)부터 `Core.GestureLeftIdx`와 `Core.GestureRightIdx`는 아바타 컨트롤러에 같은 이름의 파라미터가 없어도 반올림한 손동작 값을 따릅니다. 이전에는 해당 파라미터가 있을 때만 갱신됐습니다. 원격 플레이어의 `Core.CancelEmote`는 일반적으로 이모트를 재생하는 중에 플레이어가 움직일 때만 `true`이고, 그 외에는 `false`입니다. 아바타가 다시 표시되거나 전투 중 사망 애니메이션 전후에는 게임이 다음 정기 갱신까지 이 값을 강제로 `true`로 유지할 수 있습니다.
:::

#### 손동작 값 [#gesture-values]

이 값은 `Assembly-CSharp.dll`에 있는 CCK 열거형 `ABI.CCK.Scripts.CVRCommon.GestureIndex`와 일치합니다.

| 값 | 손동작 |
| --- | --- |
| `-1` | 손 펴기 |
| `0` | 기본 자세 |
| `0`부터 `1`까지 | 주먹 (아날로그 가중치이며, `1`은 꽉 쥔 주먹) |
| `2` | 엄지 올리기 |
| `3` | 손가락 권총 |
| `4` | 손가락으로 가리키기 |
| `5` | 브이 (피스) |
| `6` | 록앤롤 |

입력 장치별로 이 값이 어떻게 정해지는지는 [손동작](/avatars/hand-gestures/)을 참고하세요.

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
| `GetPosition() : Vector3` | 월드 좌표계에서 플레이어의 현재 위치입니다. |
| `GetRotation() : Quaternion` | 월드 좌표계에서 플레이어의 현재 회전입니다. |
| `GetForward(): Vector3` | 플레이어의 전방 방향 벡터입니다. |

### 시점과 음성 지점 [#view-and-voice-points]

| 이름 | 설명 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | 월드 좌표계에서 시점의 위치입니다. |
| `GetViewPointRotation() : Quaternion` | 월드 좌표계에서 시점의 회전입니다. |
| `GetVoicePointPosition() : Vector3` | 월드 좌표계에서 음성 지점의 위치입니다. |
| `GetVoicePointRotation() : Quaternion` | 월드 좌표계에서 음성 지점의 회전입니다. |

### 중력 [#gravity]

| 이름 | 설명 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 현재 플레이어에 작용하는 중력 벡터입니다. |
| `GetGravityDirection() : Vector3` | 플레이어에 작용하는 중력의 방향입니다. |

### 프로필 이미지 [#profile-picture]

이미지를 먼저 다운로드해야 하므로 `RequestProfileImage`는 값을 반환하지 않고, 요청이 끝나면 지정한 함수를 호출합니다. 전체 흐름은 [플레이어 프로필과 아바타 이미지 예제](../examples/player-profile-picture)를 참고하세요.

| 이름 | 설명 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | 플레이어의 프로필 이미지를 요청합니다. 두 번째 인수로 `true`를 전달하면 `Texture2D` 대신 `Texture`로 받습니다. `Material.SetTexture`에는 이 옵션이 필요합니다. |
| `callback(texture, userId)` | 텍스처(다운로드에 실패한 경우 `nil`)와 플레이어의 사용자 ID를 인수로 받아 호출됩니다. |

### 이름표 [#nameplate]

| 이름 | 설명 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | 플레이어 위에 이름표가 표시되는 월드 좌표입니다. |

## 로컬 플레이어 [#local-player]

아래 멤버는 로컬 플레이어에서만 값을 반환합니다. 원격 플레이어에서 값을 조회하면 `nil`이 반환되며, 동작을 요청하는 메서드는 아무 일도 하지 않습니다.

### 호출 권한 [#who-can-call-what]

[컨텍스트 규칙](./context-and-permissions)에 더해 두 가지 검사가 적용됩니다.

소유자 전용 메서드(`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`)는 스크립트의 소유자 컨텍스트가 로컬일 때만 호출할 수 있습니다. 모든 월드 스크립트, 로컬 플레이어가 착용한 아바타의 스크립트(`IsWornByMe`), 로컬 플레이어가 소환한 프롭의 스크립트(`IsSpawnedByMe`)가 이에 해당합니다. 그 외 스크립트에서 호출하면 접근 오류가 발생합니다.

이동 메서드(`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`)는 어느 스크립트에서든 호출할 수 있습니다. 실제 이동은 플레이어의 *사용자 입력 없는 이동* 설정에서 해당 스크립트의 출처를 허용할 때만 적용됩니다. 월드 스크립트와 월드가 소환한 프롭은 항상 허용됩니다. 아바타와 프롭 스크립트는 설정을 따르며, 기본적으로 로컬 플레이어나 친구가 착용하거나 소환한 콘텐츠를 허용합니다. 또한 아바타나 프롭에서 `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, 그리고 대부분의 `TeleportPlayerTo` 오버로드를 호출할 때는 월드에서도 비행을 허용해야 합니다. 아바타에서 이동 메서드를 호출했는데 아무 반응이 없다면 이 두 설정부터 확인하세요.

### 속성 [#properties-1]

| 이름 | 설명 |
| --- | --- |
| `IsAuthenticated : bool` | 플레이어가 인증됐는지 나타냅니다. |
| `IsUsingVR : bool` | 플레이어가 VR을 사용 중인지 나타냅니다. |
| `ImmersionDepth : float` | 플레이어가 물에 잠긴 정도입니다. `0`은 물에 잠기지 않은 상태, `1`은 완전히 잠긴 상태입니다. |
| `IsImmobilized : bool` | 플레이어의 이동이 잠겨 있는지 나타냅니다. |
| `IsFlying : bool` | 플레이어가 비행 중인지 나타냅니다. |
| `IsFlyingWithNoClip : bool` | 플레이어가 충돌을 무시하는 비행 모드로 비행 중인지 나타냅니다. |
| `IsFlightAllowed : bool` | 현재 월드에서 비행을 허용하는지 나타냅니다. |

### 메서드 [#methods]

| 이름 | 설명 |
| --- | --- |
| `GetHeadingOffset() : float` | 플레이 공간의 전방과 플레이어가 현재 바라보는 전방 사이의 각도입니다. |
| `GetPlaySpaceScale() : float` | 플레이어의 실제 키에 대한 아바타 키의 비율입니다. |
| `GetPlaySpaceOffset() : Vector3` | 플레이 공간의 중심에서 플레이어 위치까지의 로컬 오프셋입니다. |
| `GetControllerVelocity() : Vector3` | 플레이어 컨트롤러의 현재 속도입니다. |

### 이동 [#movement]

| 이름 | 설명 |
| --- | --- |
| `Respawn() : void` | 플레이어를 재소환합니다. 소유자 전용입니다. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 비행과 충돌 무시를 각각 켜거나 끕니다. 소유자 전용입니다. |
| `SetImmobilized(bool isImmobilized) : void` | 플레이어의 이동을 잠그거나 풉니다. 소유자 전용입니다. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | 플레이어에게 힘을 가합니다. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 지정한 속도로 플레이어를 날려 보냅니다. |
| `ResetAllForces() : void` | 플레이어에게 작용하는 힘을 모두 초기화합니다. |
| `PauseGroundConstraint() : void` | 플레이어가 지면에서 떨어질 수 있도록 지면 제약을 0.1초 동안 풉니다. |
| `SetControllerVelocity(Vector3 velocity) : void` | 플레이어 컨트롤러의 속도를 설정합니다. |
| `SetPosition(Vector3 worldPosition) : void` | 보간이나 접지 처리 없이 플레이어를 이동시키며 기존 속도는 유지하지 않습니다. 더 세밀하게 제어하려면 [텔레포트](#teleportation)를 사용하세요. |
| `SetRotation(Quaternion worldRotation) : void` | 같은 방식으로 플레이어를 회전시킵니다. |

### 텔레포트 [#teleportation]

| 이름 | 설명 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 지정한 위치로 텔레포트합니다. 회전 차이를 함께 적용할 수 있습니다. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 위치와 오일러 각으로 텔레포트합니다. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 위치와 회전으로 텔레포트합니다. 이 오버로드는 월드의 비행 허용 여부를 검사하지 않습니다. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Transform의 위치와 방향으로 텔레포트합니다. |

### 아바타 관리 [#avatar-management]

| 이름 | 설명 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | 로컬 플레이어의 아바타를 불러옵니다. 아바타 전환에 공통으로 적용되는 3초 재사용 대기시간 중에는 `false`를 반환합니다. 소유자 전용입니다. |

### IK 제어 [#ik-control]

#### 속성 [#properties-2]

| 이름 | 설명 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 왼손 본의 로컬 축입니다. 손목에서 손바닥을 향합니다. |
| `IKLeftPalmToThumbAxis : Vector3` | 왼손 본의 로컬 축입니다. 손바닥에서 엄지를 향합니다. |
| `IKRightWristToPalmAxis : Vector3` | 오른손 본에서 손목부터 손바닥을 향하는 로컬 축입니다. |
| `IKRightPalmToThumbAxis : Vector3` | 오른손 본에서 손바닥부터 엄지를 향하는 로컬 축입니다. |

#### 메서드 [#methods-1]

모든 가중치의 범위는 `0.0`부터 `1.0`까지입니다. 아래 메서드는 모두 소유자 전용입니다.

| 이름 | 설명 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 신체 제어 시스템의 머리 가중치입니다. |
| `SetBodyControlPelvisWeight(float value) : void` | 신체 제어 시스템의 골반 가중치입니다. |
| `SetBodyControlLeftArmWeight(float value) : void` | 신체 제어 시스템의 왼팔 가중치입니다. |
| `SetBodyControlRightArmWeight(float value) : void` | 신체 제어 시스템의 오른팔 가중치입니다. |
| `SetBodyControlLeftLegWeight(float value) : void` | 신체 제어 시스템의 왼다리 가중치입니다. |
| `SetBodyControlRightLegWeight(float value) : void` | 신체 제어 시스템의 오른다리 가중치입니다. |
| `SetBodyControlLocomotionWeight(float value) : void` | 신체 제어 시스템의 이동 가중치입니다. |
