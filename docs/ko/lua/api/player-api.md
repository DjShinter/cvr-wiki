---
title: "PlayerAPI"
description: "전역 항목 PlayerAPI와 Player 오브젝트로 플레이어 목록, Animator 핵심 파라미터 값, 위치를 조회하고 로컬 플레이어의 이동, 텔레포트, IK를 제어합니다."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI`는 인스턴스에 있는 플레이어를 [Player](#player) 오브젝트로 제공하며, 각 오브젝트에서 식별 정보, Animator 핵심 파라미터 값, 위치를 조회할 수 있습니다. 로컬 플레이어의 이동, 텔레포트, 비행, 아바타 전환, IK 가중치도 제어할 수 있지만, 대부분의 기능은 소유권과 로컬 플레이어의 이동 설정에 따라 제한됩니다. 입장과 퇴장 시 호출되는 콜백은 [플레이어 이벤트](./events#player-events)에 정리되어 있습니다.

## 정적 함수 [#static-functions]

| 이름 | 설명 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 지정한 사용자 이름과 일치하는 플레이어를 반환하며, 없으면 `nil`을 반환합니다. |
| `FindPlayerByUserId(string userId) : Player` | 지정한 사용자 ID와 일치하는 플레이어를 반환하며, 없으면 `nil`을 반환합니다. |
| `GetClosestPlayer(Vector3 position) : Player` | 로컬 플레이어와 원격 플레이어 중 `position`에서 가장 가까운 플레이어를 반환합니다. |
| `IsFriendsWith(string userId) : bool` | 지정한 사용자가 로컬 플레이어의 친구인지 반환합니다. |

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `LocalPlayer : Player` | 로컬 플레이어 |
| `AllPlayers : List<Player>` | 로컬 플레이어를 포함한 전체 플레이어 목록 |
| `RemotePlayers : List<Player>` | 원격 플레이어 전체 목록 |
| `PlayerCount : int` | 로컬 플레이어를 포함한 전체 인원 |

## Player [#player]

이 절의 `Player` 멤버는 로컬 플레이어와 원격 플레이어 모두에 사용할 수 있습니다. 플레이어가 인스턴스를 나가면 해당 오브젝트는 더 이상 유효하지 않으므로, 저장해 둔 오브젝트를 사용하기 전에 `IsValid(player)`로 확인합니다.

### 속성 [#properties]

| 이름 | 설명 |
| --- | --- |
| `IsLocal : bool` | 로컬 플레이어 여부 |
| `IsRemote : bool` | 원격 플레이어 여부 |
| `Username : string` | 플레이어의 사용자 이름 |
| `UserID : string` | 플레이어를 식별할 때는 사용자 이름 대신 이 속성의 사용자 ID를 사용합니다. |
| `Avatar : Avatar` | 플레이어가 착용한 [아바타](./avatar-api#avatar) |
| `Spawnables : List<Spawnable>` | 플레이어가 소환한 [프롭](./spawnable-api#spawnable) 목록 |
| `Core` | 플레이어의 [Animator 핵심 파라미터](#core-parameters) |
| `IsNameplateActive : bool` | 해당 플레이어의 이름표 표시 여부입니다. 로컬 플레이어인지 원격 플레이어인지에 따라 각각의 이름표 설정을 따릅니다. |

### 핵심 파라미터 [#core-parameters]

`Player.Core`에서는 아바타의 Animator 핵심 파라미터 값을 읽기 전용으로 조회할 수 있습니다. 게임이 아바타에 애니메이션을 적용하기 위해 정한 값이므로 플레이어가 직접 입력한 값과 다를 수 있습니다. 각 값이 정해지는 방식은 [Animator 파라미터](/avatars/animator-parameters/)에 나와 있습니다.

| 이름 | 설명 |
| --- | --- |
| `Core.MovementX : float` | 좌우 이동 값(`-1.0`~`1.0`) |
| `Core.MovementY : float` | 앞뒤 이동 값(`-1.0`~`1.0`) |
| `Core.GestureLeft : float` | 왼손의 손동작 값은 `-1.0`부터 `6.0`까지이며, 그중 `0.0`부터 `1.0`까지는 주먹을 쥔 정도를 나타내는 아날로그 가중치입니다. 각 값에 해당하는 자세는 [손동작 값](#gesture-values)에 나와 있습니다. |
| `Core.GestureLeftIdx : float` | 왼손의 손동작 값을 정수로 반올림한 값 |
| `Core.GestureRight : float` | 오른손의 손동작 값이며, 범위는 왼손과 같습니다. |
| `Core.GestureRightIdx : float` | 오른손의 손동작 값을 정수로 반올림한 값 |
| `Core.Crouching : bool` | 웅크린 상태인지 여부 |
| `Core.Prone : bool` | 엎드린 상태인지 여부 |
| `Core.Flying : bool` | 비행 중이거나 무중력 조작 상태인지 여부 |
| `Core.Sitting : bool` | 앉아 있는지 여부 |
| `Core.Swimming : bool` | 수영 중인지 여부 |
| `Core.Grounded : bool` | 지면에 닿아 있거나 수영 중이거나 앉아 있거나 일시 정지한 상태이면 참입니다. |
| `Core.AFK : bool` | 플레이어가 자리 비움 상태인지 나타냅니다. AFK 감지를 켠 상태에서 VR 헤드셋을 벗었거나 AFK 토글이 켜져 있으면 참입니다. |
| `Core.Toggle : int` | 선택한 토글 상태(`0`~`7`) |
| `Core.Emote : int` | 재생할 이모트 번호로, `0`(재생 안 함)부터 `8`까지의 값을 사용합니다. 로컬 플레이어의 경우 값을 설정한 뒤 0.1초 이내에 `0`으로 돌아갑니다. |
| `Core.CancelEmote : bool` | 플레이어가 움직이는 경우처럼 이모트를 중단해야 할 때 참입니다. |
| `Core.VisemeIdx : int` | 현재 비짐 인덱스의 범위는 `0`부터 `14`까지이며, 각 인덱스에 해당하는 비짐은 [비짐 값](#viseme-values)에 나와 있습니다. |
| `Core.VisemeLoudness : float` | 비짐 음량(`0.0`~`1.0`) |
| `Core.DistanceTo : float` | 로컬 플레이어까지의 거리를 미터 단위로 나타내며, 로컬 플레이어의 값은 항상 `0.0`입니다. |

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 `Core.GestureLeftIdx`와 `Core.GestureRightIdx`에는 아바타의 Animator 컨트롤러에 같은 이름의 파라미터가 없어도 반올림한 손동작 값이 반영됩니다. 이전에는 해당 파라미터가 있어야 값을 갱신했습니다. 원격 플레이어의 `Core.CancelEmote`는 일반적으로 이모트가 재생되는 동안 플레이어가 움직일 때만 `true`이며, 그 밖의 경우에는 `false`입니다. 다만 아바타가 다시 표시되거나 전투 중 사망 애니메이션 전후에는 게임이 다음 정기 갱신까지 이 값을 강제로 `true`로 둘 수 있습니다.
:::

#### 손동작 값 [#gesture-values]

아래 값은 `Assembly-CSharp.dll`에 정의된 CCK의 `ABI.CCK.Scripts.CVRCommon.GestureIndex` 열거형과 일치합니다.

| 값 | 손동작 |
| --- | --- |
| `-1` | 편 손 |
| `0` | 기본 자세 |
| `0`부터 `1`까지 | 주먹(쥔 정도를 나타내는 아날로그 가중치, `1`은 완전히 쥔 상태) |
| `2` | 엄지를 위로 든 자세 |
| `3` | 권총 모양 |
| `4` | 손가락으로 가리키는 자세 |
| `5` | 브이(피스) |
| `6` | 록앤롤 |

입력 장치마다 이 값을 정하는 방식은 [손동작](/avatars/hand-gestures/)에 나와 있습니다.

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
| `GetPosition() : Vector3` | 플레이어의 현재 위치를 월드 좌표계 기준으로 반환합니다. |
| `GetRotation() : Quaternion` | 플레이어의 현재 회전을 월드 좌표계 기준으로 반환합니다. |
| `GetForward(): Vector3` | 플레이어의 전방 벡터를 반환합니다. |

### 시점과 음성 지점 [#view-and-voice-points]

| 이름 | 설명 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | 시점의 월드 위치 |
| `GetViewPointRotation() : Quaternion` | 시점의 월드 회전 |
| `GetVoicePointPosition() : Vector3` | 음성 지점의 월드 위치 |
| `GetVoicePointRotation() : Quaternion` | 음성 지점의 월드 회전 |

### 중력 [#gravity]

| 이름 | 설명 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 현재 플레이어에게 작용하는 중력 벡터 |
| `GetGravityDirection() : Vector3` | 플레이어에게 작용하는 중력의 방향 |

### 프로필 이미지 [#profile-picture]

이미지 다운로드가 필요하므로 `RequestProfileImage`는 값을 반환하지 않으며, 요청이 끝나면 지정한 콜백을 호출합니다. [플레이어 프로필 및 아바타 이미지 예제](../examples/player-profile-picture)에 요청부터 콜백 처리까지의 흐름이 나와 있습니다.

| 이름 | 설명 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | 플레이어의 프로필 이미지를 요청합니다. 두 번째 인수로 `true`를 넘기면 `Texture2D` 대신 `Texture`를 받으며, `Material.SetTexture`에 전달하려면 이 옵션이 필요합니다. |
| `callback(texture, userId)` | 콜백은 다운로드한 텍스처(실패하면 `nil`)와 플레이어의 사용자 ID를 인수로 받습니다. |

### 이름표 [#nameplate]

| 이름 | 설명 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | 플레이어 위에 이름표가 표시되는 위치를 월드 좌표로 반환합니다. |

## 로컬 플레이어 [#local-player]

아래 멤버는 로컬 플레이어를 대상으로 동작합니다. 원격 플레이어를 대상으로 하면 읽기 접근자는 `nil`을 반환하고 메서드는 아무 동작도 하지 않습니다.

### 메서드별 호출 권한 [#who-can-call-what]

[컨텍스트 규칙](./context-and-permissions) 외에도 소유자와 이동에 관한 두 가지 검사가 적용됩니다.

소유자 전용 메서드(`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`)를 호출하려면 스크립트의 소유자 컨텍스트가 로컬이어야 합니다. 모든 월드 스크립트와 로컬 플레이어가 착용한 아바타의 스크립트(`IsWornByMe`), 로컬 플레이어가 소환한 프롭의 스크립트(`IsSpawnedByMe`)가 이 조건을 충족하며, 그 밖의 스크립트에서 호출하면 접근 오류가 발생합니다.

이동 메서드(`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`)는 어느 스크립트에서든 호출할 수 있지만, 게임은 플레이어의 *사용자 입력 없이 이동* 설정에서 해당 스크립트를 허용할 때만 동작을 적용합니다. 월드 스크립트와 월드가 소환한 프롭의 스크립트는 항상 허용됩니다. 나머지 아바타와 프롭 스크립트는 설정에 따르며, 기본값으로는 로컬 플레이어나 친구가 착용한 아바타 또는 소환한 프롭의 스크립트가 허용됩니다. 아바타나 프롭에서 `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` 및 대부분의 `TeleportPlayerTo` 오버로드를 쓰려면 월드에서도 비행을 허용해야 합니다. 아바타 스크립트에서 이동 메서드를 호출해도 반응이 없다면, 스크립트를 통한 이동이 허용되는지와 월드에서 비행이 허용되는지부터 확인합니다.

### 속성 [#properties-1]

| 이름 | 설명 |
| --- | --- |
| `IsAuthenticated : bool` | 플레이어 인증 여부 |
| `IsUsingVR : bool` | VR 사용 여부 |
| `ImmersionDepth : float` | 플레이어의 몸이 물에 잠긴 정도입니다. `0`은 전혀 잠기지 않은 상태, `1`은 완전히 잠긴 상태입니다. |
| `IsImmobilized : bool` | 플레이어의 이동 잠금 여부 |
| `IsFlying : bool` | 플레이어의 비행 여부 |
| `IsFlyingWithNoClip : bool` | 충돌을 무시하는 상태로 비행 중인지 여부 |
| `IsFlightAllowed : bool` | 현재 월드의 비행 허용 여부 |

### 메서드 [#methods]

| 이름 | 설명 |
| --- | --- |
| `GetHeadingOffset() : float` | 플레이 공간의 전방과 플레이어가 현재 향하는 방향이 이루는 각도 |
| `GetPlaySpaceScale() : float` | 플레이어의 실제 키를 기준으로 한 아바타 키의 비율 |
| `GetPlaySpaceOffset() : Vector3` | 플레이 공간의 중심을 기준으로 한 플레이어 위치의 로컬 오프셋 |
| `GetControllerVelocity() : Vector3` | 플레이어 컨트롤러의 현재 속도 |

### 이동 [#movement]

| 이름 | 설명 |
| --- | --- |
| `Respawn() : void` | 플레이어를 재소환하는 소유자 전용 메서드입니다. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 비행과 충돌 무시 여부를 설정하는 소유자 전용 메서드입니다. |
| `SetImmobilized(bool isImmobilized) : void` | 플레이어의 이동을 잠그거나 잠금을 해제하는 소유자 전용 메서드입니다. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | 플레이어에 힘을 가합니다. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 지정한 속도로 플레이어를 발사합니다. |
| `ResetAllForces() : void` | 플레이어에게 적용된 힘을 모두 제거합니다. |
| `PauseGroundConstraint() : void` | 플레이어가 지면을 벗어날 수 있도록 접지 제약을 0.1초 동안 해제합니다. |
| `SetControllerVelocity(Vector3 velocity) : void` | 플레이어 컨트롤러에 지정한 속도를 적용합니다. |
| `SetPosition(Vector3 worldPosition) : void` | 플레이어를 옮길 때 보간과 접지 처리를 생략하며, 기존 속도도 유지하지 않습니다. 이동 방식을 더 세밀하게 설정하려면 [텔레포트](#teleportation) 메서드를 사용합니다. |
| `SetRotation(Quaternion worldRotation) : void` | 위치를 바꿀 때와 같은 방식으로 플레이어를 회전시킵니다. |

### 텔레포트 [#teleportation]

| 이름 | 설명 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 지정한 위치로 텔레포트하며, 필요에 따라 회전 차이도 함께 적용할 수 있습니다. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 위치로 텔레포트하면서 오일러 각으로 지정한 회전을 적용합니다. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 위치로 텔레포트하면서 지정한 회전을 적용합니다. 이 오버로드에서는 월드의 비행 허용 여부를 검사하지 않습니다. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 지정한 Transform의 위치로 텔레포트하며, 같은 방향을 향하도록 회전을 맞춥니다. |

### 아바타 관리 [#avatar-management]

| 이름 | 설명 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | 로컬 플레이어에게 지정한 아바타를 불러오는 소유자 전용 메서드입니다. 아바타 전환에 공통으로 적용되는 3초의 재사용 대기시간이 지나기 전에는 `false`를 반환합니다. |

### IK 제어 [#ik-control]

#### 속성 [#properties-2]

| 이름 | 설명 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 손목에서 손바닥으로 향하는 왼손 본의 로컬 축 |
| `IKLeftPalmToThumbAxis : Vector3` | 손바닥에서 엄지로 향하는 왼손 본의 로컬 축 |
| `IKRightWristToPalmAxis : Vector3` | 손목에서 손바닥으로 향하는 오른손 본의 로컬 축 |
| `IKRightPalmToThumbAxis : Vector3` | 손바닥에서 엄지로 향하는 오른손 본의 로컬 축 |

#### 메서드 [#methods-1]

아래 메서드는 모두 소유자 전용이며, 가중치는 `0.0`부터 `1.0`까지 설정할 수 있습니다.

| 이름 | 설명 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 신체 제어 시스템에서 머리 가중치를 설정합니다. |
| `SetBodyControlPelvisWeight(float value) : void` | 신체 제어 시스템에서 골반 가중치를 설정합니다. |
| `SetBodyControlLeftArmWeight(float value) : void` | 신체 제어 시스템에서 왼팔 가중치를 설정합니다. |
| `SetBodyControlRightArmWeight(float value) : void` | 신체 제어 시스템에서 오른팔 가중치를 설정합니다. |
| `SetBodyControlLeftLegWeight(float value) : void` | 신체 제어 시스템에서 왼쪽 다리 가중치를 설정합니다. |
| `SetBodyControlRightLegWeight(float value) : void` | 신체 제어 시스템에서 오른쪽 다리 가중치를 설정합니다. |
| `SetBodyControlLocomotionWeight(float value) : void` | 신체 제어 시스템에서 이동 가중치를 설정합니다. |
