---
title: "파라미터 스트림"
description: "CVRParameterStream이 런타임에 Animator 파라미터나 변수 버퍼, 사용자 지정 부동 소수점 값, 아바타 Animator에 전달할 수 있는 데이터 소스(CVRParameterStreamEntry.Type)의 전체 목록입니다."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

콘텐츠에서 시간, 헤드셋 상태, 핑, 속도, 체력 등의 게임 데이터를 쓰려면 `CVRParameterStream` 컴포넌트로 값을 전달합니다. 스트림의 각 항목은 아래에 나오는 데이터 소스 하나에서 값을 읽어 Animator 파라미터, `CVRVariableBuffer`, 프롭의 사용자 지정 부동 소수점 값 또는 아바타 Animator의 파라미터에 씁니다. 표에는 `CVRParameterStreamEntry.Type` 열거형의 모든 값과 각 값의 숫자 ID를 정리했습니다. Unity가 직렬화에 사용하는 ID이므로 번호가 연속되지 않는 곳도 있습니다.

## 스트림 항목의 동작 [#how-a-stream-entry-works]

스트림 항목마다 아래 필드에서 값을 어디서 읽고 어떻게 처리해 어디에 쓸지 지정합니다.

| 필드 | 용도 |
|-------|---------|
| `type` | 값을 읽을 데이터 소스로, 선택할 수 있는 값은 아래의 데이터 소스 목록에 나와 있습니다. |
| `targetType` | 결과를 쓸 대상의 유형으로, `Animator`, `VariableBuffer`, `AvatarAnimator`, `CustomFloat` 중 하나입니다. |
| `applicationType` | 읽은 값을 어떻게 적용할지 지정합니다. `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` 등을 선택할 수 있습니다. |
| `staticValue`(최대 `staticValue4`까지) | 덧셈, 곱셈, 비교, 범위 제한, 범위 변환 방식에서 사용하는 피연산자입니다. |
| `parameterName`, `target` | 계산 결과를 기록할 위치를 지정합니다. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)`는 Unity 업데이트마다 실행되지만, 대상이 `VariableBuffer`이면 느린 업데이트 주기에 맞춰 실행됩니다. 소스에서 읽은 값은 지역 변수 `value`에, 시드 값은 `intValue`에 담은 뒤 선택한 적용 방식으로 처리해 결과를 씁니다.

값을 쓰는 경로는 대상 유형에 따라 다릅니다. `AvatarAnimator`를 대상으로 지정하면 스트림이 로컬 플레이어의 아바타에 속할 때만 `PlayerSetup.ChangeAnimatorParam`을 통해 값을 씁니다. 이 경로에서는 핵심 파라미터를 건너뛰고 동기화 대상 파라미터의 값은 다른 플레이어에게 전달합니다. 자세한 동작은 [파라미터 설정 경로](/avatars/parameter-setters/)에서 다룹니다. 대상 유형이 `Animator`이면 Unity의 `Animator`에 직접 쓰고, `CustomFloat`이면 프롭의 `syncValues`에 씁니다.

## 데이터 소스 목록 [#source-catalogue]

### 시간 [#time]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `0` | `TimeSeconds` | 현지 시각 기준 자정 이후 경과 시간(초) |
| `10` | `TimeSecondsUtc` | UTC 기준 자정 이후 경과 시간(초) |
| `11` | `DateTimeSecondsUtc` | UTC 기준 1970-01-01부터 센 경과 시간(초, Unix 시간 방식) |

### 헤드셋 착용, 창 포커스, 확대 배율 [#headset-focus-zoom]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `20` | `DeviceMode` | VR 모드에서는 `1`, 데스크톱 모드에서는 `0`입니다. |
| `30` | `HeadsetOnHead` | 근접 센서가 헤드셋 착용을 감지하는 동안 값이 `1`입니다. |
| `31` | `GameFocused` | 게임 창에 포커스가 있는 동안 값이 `1`입니다. |
| `40` | `ZoomFactor` | 현재 조준경 또는 화면의 확대 배율 |
| `50` | `ZoomFactorCurve` | `ZoomFactor`에 커브를 적용한 값 |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`로 구한 경과 시간(초) |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`으로 구한 경과 시간(초) |
| `132` | `TimeSinceAFK` | 자리 비움 중에는 `Time.time - TimeAFKStarted`로 경과 시간을 구하고, 그 외에는 값이 `0`입니다. |

### 눈 움직임, 깜박임, 비짐 [#vision-eye--viseme]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | 왼쪽 눈의 가로 각도 `EyeAngleInOut`과 세로 각도 `EyeAngleDownUp` |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | 오른쪽 눈에서 읽은 가로 각도와 세로 각도 |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | 왼쪽 및 오른쪽 눈의 깜박임 진행값인 `blinkProgressLeft`와 `blinkProgressRight` |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`에 담긴 비짐 강도 |

### 아바타 측정값 [#avatar-metrics]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `400` | `AvatarHeight` | 자동 보정을 거친 아바타의 키 |
| `401` | `AvatarUpright` | 아바타의 위쪽 방향 벡터와 월드의 위쪽 방향 벡터의 내적 |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`로 구한 로컬 아바타 로드 후 경과 시간 |

### 로컬 플레이어 상태 [#local-player-state]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | 월드 로드 중의 다운로드 진행률(`0..1`) |
| `160` | `LocalFPS` | `1f / Time.deltaTime`으로 구한 초당 프레임 수 |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`에서 읽은 게임의 핑 |
| `180` | `LocalPlayerCount` | 로컬 플레이어를 포함한 플레이어 수(`NetworkPlayers.Count + 1`) |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | 각각 세션에서 첫 월드에 입장한 뒤와 현재 월드에 입장한 뒤 경과한 시간(초) |
| `210` | `LocalPlayerMuted` | 텍스트 음성 변환 재생 여부까지 반영한 마이크 음소거 상태 |
| `220` | `LocalPlayerHudEnabled` | HUD를 표시할지 정하는 `GeneralShowHud` 설정값 |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`가 반환하는 원격 플레이어 이름표 표시 여부 |
| `240` | `LocalPlayerHeight` | `playerHeight`에 담긴 로컬 플레이어의 키 |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | 왼손과 오른손 컨트롤러에 해당하는 `eXRControllerType` 열거형 값 |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`에 담긴 전신 추적 활성화 상태 |

### 트리거와 그립 입력, 손에 든 오브젝트 [#trigger-grip-grabbed-object]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | 왼손과 오른손의 트리거 입력인 `interactLeftValue`와 `interactRightValue`를 읽으며, 왼손 값은 VR에서만 읽습니다. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | 왼손과 오른손의 그립 입력인 `gripLeftValue`와 `gripRightValue`를 읽으며, 왼손 값은 VR에서만 읽습니다. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | 해당 손에 잡은 오브젝트가 있으면 값이 `1`입니다. |

### Transform [#transform]

이 항목들은 `target`에 지정된 GameObject의 Transform에서 위치나 회전을 읽습니다.

| ID | 소스 | 설명 |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | 월드 좌표계에서의 X, Y, Z 위치 성분 |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | 월드 좌표계에서의 X, Y, Z 오일러 각 |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | 로컬 좌표계에서의 X, Y, Z 위치 성분 |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | 로컬 좌표계에서의 X, Y, Z 오일러 각 |

### 유체 영역 [#fluid-volume]

`Avatar`를 참조하는 경우 `BetterBetterCharacterController`에서 값을 읽으며, `Spawnable`을 참조하는 경우에는 연결된 `FluidInfluencer`에서 읽습니다.

| ID | 소스 | 설명 |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | 아바타는 어깨까지 유체에 잠겼을 때, FluidInfluencer는 유체 안에 있을 때 값이 `1`입니다. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` 또는 `GetDepth()`가 반환하는 잠긴 깊이 |
| `602` | `FluidVolumeTimeSinceEntered` | 유체 영역 진입 이벤트부터 경과한 시간(초) |
| `603` | `FluidVolumeTimeSinceExit` | 유체 영역 이탈 이벤트부터 경과한 시간(초) |

### 입력 [#input]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | 차량 조향, 가속, 브레이크, 핸드브레이크, 부스트 입력 |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | 이동 입력에서 읽은 `movementVector.x`와 `.z`의 원래 값 |
| `1110` / `1111` | `InputLookX` / `InputLookY` | 시점 조작 축의 원래 입력값 |
| `1120` | `InputJump` | 점프 입력을 누르고 있는 동안 값이 `1`입니다. |

### 인스턴스 [#instance]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | 현재 인스턴스의 공개 범위를 나타내는 `InstancePrivacyType` 열거형 값 |
| `1401` | `IsPrivateInstance` | 현재 인스턴스가 비공개이면 값이 `1`입니다. |
| `1402` | `IsPublicInstance` | 현재 인스턴스가 비공개가 아니면 값이 `1`입니다. |
| `1403` | `IsGroupInstance` | 현재 인스턴스가 그룹 인스턴스이면 값이 `1`입니다. |

### Rigidbody [#rigidbody]

Rigidbody 관련 값은 `stream.rigidBody`에 연결된 컴포넌트에서 읽습니다.

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`로 구한 속력 |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | 월드 좌표계에서의 X, Y, Z 속도 성분 |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | 로컬 좌표계로 변환한 X, Y, Z 속도 성분(`InverseTransformDirection`) |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`로 구한 속도 변화량의 크기 |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | 월드 좌표계에서의 X, Y, Z 가속도 성분 |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | 로컬 좌표계에서의 X, Y, Z 가속도 성분 |

### 휠 컨트롤러 [#wheel-controllers]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`가 반환하는 전방 속도 |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`가 반환하는 속도 계수 |
| `1710` | `WheelHubControllerGrounded` | 하나 이상의 휠이 지면에 닿아 있으면 값이 `1`입니다. |
| `1720` | `WheelControllerGrounded` | 개별 휠의 접지 상태 |
| `1721` | `WheelControllerRPM` | 개별 휠의 분당 회전수 |

### 전투 [#combat]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1800` | `CurrentHealth` | 아바타의 체력은 `CombatSystem.currentHealth`에서, 프롭의 체력은 `objectHealth.currentHealth`에서 읽습니다. |
| `1801` | `CurrentArmor` | 현재 방어력입니다. 대상에 따라 체력과 같은 경로에서 방어력 값을 읽습니다. |
| `1802` | `CurrentShield` | 현재 실드입니다. 대상에 따라 체력과 같은 경로에서 실드 값을 읽습니다. |

### NavMesh Agent [#navmesh-agent]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`로 구한 에이전트의 속력 |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`에서 읽은 남은 거리 |
| `1902` | `NavMeshAgentHasPath` | `1`이면 `hasPath`가 참이므로 에이전트에 경로가 있습니다. |
| `1903` | `NavMeshAgentOnOffMeshLink` | 에이전트가 Off-Mesh Link 위에 있으면 값이 `1`입니다. |
| `1904` | `NavMeshAgentOffMeshLinkType` | 현재 링크가 유효할 때의 링크 타입 |

### 기타 [#misc]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | `CVRLeg.IsFootOnGround()`로 확인하는 각 발의 지면 접촉 상태 |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`에서 확인하는 메뉴 열림 여부 |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`에서 확인하는 메인 메뉴 열림 여부 |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`에서 확인하는 퀵 메뉴 열림 여부 |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`에서 확인하는 채팅 입력 표시 상태 |

### 고정 시드와 소유권 [#stable-seeds--ownership]

| ID | 소스 | 설명 |
|----|--------|-------------|
| `90000` | `SeedOwner` | 소유자의 사용자 ID로 계산한 CRC32입니다. 원격 아바타는 `PlayerDescriptor.ownerId`, 로컬 아바타는 로컬 `ownerId`, 프롭은 해당 프롭의 `ownerId`를 사용합니다. 계산 결과를 `intValue`에 저장하므로 `Mod`를 적용할 때는 정수 연산을 사용합니다. |
| `90001` | `SeedInstance` | 프롭의 `instanceId`로 계산한 CRC32이며, 프롭에서만 사용합니다. |
| `90010` | `IsOwner` | 아바타나 프롭을 보는 플레이어가 해당 콘텐츠의 소유자일 때 값이 `1`입니다. |

### 소유자의 플레이어 색상 [#owner-player-colors]

이 소스 9개는 소유자의 플레이어 색상을 채널별로 `0`부터 `1`까지의 값으로 읽습니다. 아바타의 소유자는 `PlayerDescriptor.ownerId`로 확인하되 이 값이 없으면 로컬 `ownerId`를 쓰며, 프롭의 소유자는 해당 프롭의 `ownerId`로 확인합니다. `World`를 참조하면 항상 `0`이며, 소유자가 인스턴스에 없으면 ChilloutVR의 기본 색상을 읽습니다.

| ID | 소스 | 설명 |
|----|--------|-------------|
| `90100`~`90102` | `OwnerPrimaryColorR`, `G`, `B` | 주 색상 채널 |
| `90103`~`90105` | `OwnerSecondaryColorR`, `G`, `B` | 보조 색상 채널 |
| `90106`~`90108` | `OwnerEmissionColorR`, `G`, `B` | 발광 색상 채널입니다. 소유자가 발광에 주 색상을 사용하도록 설정했으면 주 색상을, 그 외에는 보조 색상을 사용합니다. |

## 값 적용 방식 [#application-modes]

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)`으로 계산하며, 시드에는 정수 연산을 적용합니다. |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | `staticValue*` 피연산자 네 개를 사용해 먼저 값을 지정된 범위로 제한한 뒤 새 범위로 변환합니다. |
