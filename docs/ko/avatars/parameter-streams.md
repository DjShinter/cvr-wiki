---
title: "파라미터 스트림"
description: "CVRParameterStreamEntry.Type의 전체 목록입니다. CVRParameterStream이 런타임에 Animator 파라미터, 변수 버퍼, 사용자 지정 float 또는 아바타 Animator에 전달할 수 있는 데이터 소스를 설명합니다."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

`CVRParameterStream` 컴포넌트는 시간, 헤드셋 상태, 핑, 속도, 체력 같은 게임 데이터를 콘텐츠에 전달합니다. 각 항목은 아래 데이터 소스 중 하나에서 값을 읽어 Animator 파라미터, `CVRVariableBuffer`, 소환 가능 오브젝트의 사용자 지정 float 값 또는 아바타 Animator의 파라미터에 씁니다. 표에는 `CVRParameterStreamEntry.Type` 열거형의 모든 값과 숫자 ID를 실었습니다. Unity가 이 ID를 직렬화하므로 중간에 비어 있는 번호가 있습니다.

## 스트림 항목의 동작

각 항목에는 다음 필드가 있습니다.

| 필드 | 용도 |
|-------|---------|
| `type` | 값을 읽어 올 데이터 소스입니다. 아래 표를 참고하세요. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` 또는 `CustomFloat`입니다. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` 등의 적용 방식입니다. |
| `staticValue`(최대 `staticValue4`까지) | 덧셈, 곱셈, 비교, 범위 제한, 범위 변환에 쓰는 피연산자입니다. |
| `parameterName`, `target` | 결과를 쓸 대상입니다. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)`는 Unity가 업데이트할 때마다 실행됩니다. 대상이 `VariableBuffer`이면 더 긴 주기로 실행됩니다. 소스에서 읽은 값을 지역 변수 `value`에 담고, 시드 소스의 경우 `intValue`에 담습니다. 그다음 선택한 적용 방식으로 값을 처리하고 결과를 씁니다.

대상에 따라 값을 쓰는 경로가 달라집니다. `AvatarAnimator`는 스트림이 로컬 플레이어 본인의 아바타에 있을 때만 `PlayerSetup.ChangeAnimatorParam`을 통해 씁니다. 이 경로에서는 핵심 파라미터를 건너뛰고 동기화 대상 파라미터를 다른 플레이어에게 전달합니다. 자세한 내용은 [파라미터 설정 경로](/avatars/parameter-setters/)를 참고하세요. `Animator`는 Unity의 `Animator`에 직접 쓰고, `CustomFloat`는 소환 가능 오브젝트의 `syncValues`에 값을 씁니다.

## 데이터 소스 목록

### 시간

| ID | 소스 | 설명 |
|----|--------|-------------|
| `0` | `TimeSeconds` | 현지 시각으로 자정부터 경과한 초입니다. |
| `10` | `TimeSecondsUtc` | UTC 기준 자정부터 경과한 초입니다. |
| `11` | `DateTimeSecondsUtc` | UTC 기준 1970-01-01부터 경과한 초입니다(Unix 시간 방식). |

### 헤드셋, 창 포커스, 확대

| ID | 소스 | 설명 |
|----|--------|-------------|
| `20` | `DeviceMode` | VR이면 `1`, 데스크톱 모드이면 `0`입니다. |
| `30` | `HeadsetOnHead` | 근접 센서가 착용을 감지하는 동안 `1`입니다. |
| `31` | `GameFocused` | 게임 창에 포커스가 있는 동안 `1`입니다. |
| `40` | `ZoomFactor` | 현재 조준경 배율 또는 확대 배율입니다. |
| `50` | `ZoomFactorCurve` | `ZoomFactor`에 커브를 적용한 값입니다. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`의 값입니다. 단위는 초입니다. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`의 값입니다. 단위는 초입니다. |
| `132` | `TimeSinceAFK` | 자리 비움 상태에서는 `Time.time - TimeAFKStarted`, 그 외에는 `0`입니다. |

### 눈 움직임과 비짐

| ID | 소스 | 설명 |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | 왼쪽 눈의 `EyeAngleInOut` / `EyeAngleDownUp`입니다. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | 오른쪽 눈의 같은 값입니다. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`입니다. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`입니다. |

### 아바타 측정값

| ID | 소스 | 설명 |
|----|--------|-------------|
| `400` | `AvatarHeight` | 자동 보정된 아바타 키입니다. |
| `401` | `AvatarUpright` | 아바타의 위쪽 방향 벡터와 월드 좌표계의 위쪽 방향 벡터를 내적한 값입니다. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`입니다. |

### 로컬 플레이어 상태

| ID | 소스 | 설명 |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | 월드를 불러오는 동안의 다운로드 진행률(`0..1`)입니다. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`입니다. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`입니다. |
| `180` | `LocalPlayerCount` | 본인을 포함한 플레이어 수(`NetworkPlayers.Count + 1`)입니다. |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | 이번 세션에서 첫 월드에 입장한 뒤 경과한 초와 현재 월드에 입장한 뒤 경과한 초입니다. |
| `210` | `LocalPlayerMuted` | 마이크 음소거 상태입니다. 텍스트 음성 변환 재생 여부도 반영합니다. |
| `220` | `LocalPlayerHudEnabled` | `GeneralShowHud` 설정값입니다. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`의 반환값입니다. |
| `240` | `LocalPlayerHeight` | `playerHeight`입니다. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | `eXRControllerType` 열거형 값입니다. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`입니다. |

### 트리거, 그립, 잡은 오브젝트

| ID | 소스 | 설명 |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue`입니다. 왼손 값은 VR에서만 읽습니다. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue`입니다. 왼손 값은 VR에서만 읽습니다. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | 해당 손으로 오브젝트를 잡고 있으면 `1`입니다. |

### Transform

`target`에 지정한 GameObject의 Transform을 읽습니다.

| ID | 소스 | 설명 |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | 월드 좌표계의 위치입니다. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | 월드 좌표계의 오일러 각입니다. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | 로컬 좌표계의 위치입니다. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | 로컬 좌표계의 오일러 각입니다. |

### 유체 영역

참조가 `Avatar`이면 `BetterBetterCharacterController`에서 읽고, `Spawnable`이면 연결된 `FluidInfluencer`에서 읽습니다.

| ID | 소스 | 설명 |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | 아바타가 어깨까지 잠겼거나 FluidInfluencer가 유체 안에 있으면 `1`입니다. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`의 반환값입니다. |
| `602` | `FluidVolumeTimeSinceEntered` | 진입 이벤트 이후 경과한 초입니다. |
| `603` | `FluidVolumeTimeSinceExit` | 이탈 이벤트 이후 경과한 초입니다. |

### 입력

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | 차량 조작 입력입니다. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | 가공하지 않은 `movementVector.x` / `.z` 값입니다. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | 가공하지 않은 시점 조작 축 값입니다. |
| `1120` | `InputJump` | 점프 입력을 누르고 있는 동안 `1`입니다. |

### 인스턴스

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | `InstancePrivacyType` 열거형 값입니다. |
| `1401` | `IsPrivateInstance` | 비공개 인스턴스이면 `1`입니다. |
| `1402` | `IsPublicInstance` | 비공개 인스턴스가 아니면 `1`입니다. |
| `1403` | `IsGroupInstance` | 그룹 인스턴스이면 `1`입니다. |

### Rigidbody

`stream.rigidBody`에 연결된 Rigidbody에서 값을 읽습니다.

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`입니다. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | 월드 좌표계 속도의 각 축 성분입니다. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | 로컬 좌표계의 속도(`InverseTransformDirection`)입니다. |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`입니다. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | 월드 좌표계 가속도의 각 축 성분입니다. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | 로컬 좌표계의 가속도입니다. |

### 휠 컨트롤러

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`의 반환값입니다. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`의 반환값입니다. |
| `1710` | `WheelHubControllerGrounded` | 휠이 하나라도 지면에 닿아 있으면 `1`입니다. |
| `1720` | `WheelControllerGrounded` | 휠별 지면 접촉 상태입니다. |
| `1721` | `WheelControllerRPM` | 휠별 분당 회전수입니다. |

### 전투

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1800` | `CurrentHealth` | 아바타는 `CombatSystem.currentHealth`, 소환 가능 오브젝트는 `objectHealth.currentHealth`에서 읽습니다. |
| `1801` | `CurrentArmor` | 체력과 같은 방식으로 읽는 방어력 값입니다. |
| `1802` | `CurrentShield` | 체력과 같은 방식으로 읽는 실드 값입니다. |

### NavMesh Agent

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`입니다. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`입니다. |
| `1902` | `NavMeshAgentHasPath` | `1`은 `hasPath`가 참이라는 뜻입니다. |
| `1903` | `NavMeshAgentOnOffMeshLink` | Off-Mesh Link 위에 있으면 `1`입니다. |
| `1904` | `NavMeshAgentOffMeshLinkType` | 활성 링크가 유효할 때 그 링크의 타입입니다. |

### 기타

| ID | 소스 | 설명 |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | `CVRLeg.IsFootOnGround()`로 읽는 발별 지면 접촉 상태입니다. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`입니다. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`입니다. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`입니다. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`입니다. |

### 고정 시드와 소유권

| ID | 소스 | 설명 |
|----|--------|-------------|
| `90000` | `SeedOwner` | 소유자의 사용자 ID에 대한 CRC32입니다. 원격 아바타는 `PlayerDescriptor.ownerId`, 로컬 아바타는 로컬 `ownerId`, 소환 가능 오브젝트는 해당 오브젝트의 `ownerId`를 사용합니다. `intValue`에 저장하므로 `Mod`를 적용할 때 정수로 계산합니다. |
| `90001` | `SeedInstance` | 소환 가능 오브젝트의 `instanceId`에 대한 CRC32입니다. 소환 가능 오브젝트에서만 사용합니다. |
| `90010` | `IsOwner` | 아바타나 소환 가능 오브젝트를 보는 플레이어가 그 콘텐츠의 소유자이면 `1`입니다. |

:::note[Coming in public-nightly]
빌드 27128313(2026-12-03)부터 소유자의 플레이어 색상을 읽는 소스가 9개 추가되었습니다. 각 채널 값은 `0`부터 `1`까지입니다. 기본 색상은 `OwnerPrimaryColorR`, `G`, `B`(`90100`부터 `90102`까지), 보조 색상은 `OwnerSecondaryColorR`, `G`, `B`(`90103`부터 `90105`까지), 발광 색상은 `OwnerEmissionColorR`, `G`, `B`(`90106`부터 `90108`까지)입니다. 소유자는 아바타의 `PlayerDescriptor.ownerId`로 확인하며, 이 값이 없으면 로컬 `ownerId`를 사용합니다. 소환 가능 오브젝트는 해당 오브젝트의 `ownerId`를 사용합니다. 소유자가 기본 색상을 발광에 쓰도록 설정했다면 기본 색상을, 그 외에는 보조 색상을 발광 색상으로 읽습니다. `World`를 참조하면 이 소스들은 항상 `0`입니다. 소유자가 인스턴스에 없으면 ChilloutVR 기본 색상을 읽습니다.
:::

## 값 적용 방식

| ID | 방식 | 결과 |
|----|------|--------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)`(시드에는 정수 연산 적용) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | `staticValue*` 피연산자 네 개로 범위를 제한한 뒤 값을 새 범위로 변환합니다. |
