---
title: "AAS 동기화와 저장 규칙"
description: "고급 아바타 설정(AAS)의 동기화 대상, 3200비트 한도와 동기화 레이아웃, 메뉴 항목별 파라미터 이름과 프로필 저장 규칙을 설명합니다."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

고급 아바타 설정(AAS)은 커스텀 Animator 파라미터 값을 다른 플레이어에게 전달하는 기능입니다. 아바타에서 Advanced Avatar Settings를 켜면 동기화 대상 파라미터가 총 3200비트를 나눠 쓰는데, 부동 소수점과 정수는 파라미터 하나당 32비트, 불리언은 최대 8개를 묶어 8비트를 사용합니다. 한도에 들어가지 못한 파라미터는 로컬에만 남습니다. 색상과 조이스틱 메뉴 항목에서 값을 받으려면 파라미터 이름에 접미사(`-r`/`-g`/`-b`, `-x`/`-y`/`-z`)를 붙여야 하며, 프로필에는 메뉴 항목에 연결된 파라미터만 저장됩니다.

## 파라미터 동기화 조건 [#which-parameters-sync]

게임은 아바타를 불러올 때 Animator 파라미터마다 `AvatarAnimatorManager.CreateParameterDefinition`을 한 번씩 실행합니다. 동기화 레이아웃에 들어가려면 아바타의 `CVRAvatar`에서 Advanced Avatar Settings(`avatarUsesAdvancedSettings`)가 켜져 있어야 하며, 이름이 유효하고 `#`으로 시작하지 않아야 합니다. 이 조건을 충족하더라도 `Trigger`나 [핵심 파라미터](/avatars/animator-parameters/)에 해당하거나 애니메이션 커브로 제어되는 파라미터는 제외되며, 나머지도 남은 비트 한도 안에 들어야 합니다.

컨트롤러에 선언한 파라미터는 AAS 메뉴에 등록되어 있는지와 관계없이 동기화 조건을 충족하면 비트를 차지하므로, 더 이상 쓰지 않고 남겨 둔 파라미터도 한도에 포함됩니다. 아바타에서 Advanced Avatar Settings를 끄면 커스텀 파라미터는 하나도 동기화되지 않습니다.

## 동기화 비트 한도 [#bit-budget]

`AvatarDefinitions`는 동기화 비트 한도와 타입별 사용량을 다음과 같이 정의합니다.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| 파라미터 타입 | 사용량 |
| --- | --- |
| `Float` | 32비트 |
| `Int` | 32비트 |
| `Bool` | 묶음의 첫 항목에 8비트 할당, 이후 최대 7개 항목은 각각 `0`비트 |
| `Trigger` | 0비트(항상 로컬에서만 사용) |

게임은 컨트롤러에 등록된 순서대로 파라미터를 하나씩 확인하며, 추가했을 때 합계가 3200비트를 넘으면 해당 파라미터를 로컬에만 둡니다. 그 뒤의 파라미터라도 필요한 비트가 적으면 동기화할 수 있습니다. 예를 들어 불리언용으로 이미 할당한 바이트에 빈자리가 있으면 불리언을 하나 더 넣을 수 있습니다. 한도를 초과해 파라미터를 건너뛰어도 경고가 표시되지 않으므로 비트 한도에 여유를 둡니다.

## 동기화 레이아웃 [#sync-layout]

설정이 끝나면 게임은 동기화 대상 파라미터를 부동 소수점, 정수, 불리언 순으로 정렬하고, 각 파라미터에 동기화 인덱스를 부여한 뒤 기본값을 페이로드에 담습니다. 파라미터 이름과 타입으로 레이아웃 해시도 계산하므로 수신 클라이언트는 같은 아바타에서 동일한 레이아웃을 구성했는지 확인할 수 있습니다.

착용자의 클라이언트는 동기화 대상 파라미터에 값을 쓸 때마다 페이로드를 갱신하고 해당 항목에 변경 표시를 남깁니다. 전송 시에는 전체 페이로드를 레이아웃 해시와 함께 보내거나, 바뀐 항목과 각 인덱스만 담은 변경분을 보냅니다. 수신 클라이언트는 레이아웃 해시와 페이로드 크기가 로컬에서 계산한 값과 일치할 때만 전체 페이로드를 받아들이며, 변경분은 항목별로 적용합니다. 원격 아바타는 변경 사항을 다시 보내지 않습니다.

수신 클라이언트는 착용자의 첫 자세와 설정을 기다려야 할 때 원격 아바타를 비활성 상태로 유지하고 설정도 미룹니다. 대기 중에 전체 페이로드가 도착하면 보관해 두었다가 아바타를 설정하는 과정에서 검사하며, 레이아웃 해시와 크기가 일치할 때만 값을 적용합니다. 아바타를 설정하기 전에 활성화하므로 컴포넌트와 스크립트의 `Awake`와 `OnEnable`은 여전히 값 적용보다 먼저 실행됩니다. 게임은 이 검사를 마친 뒤 원격 아바타의 로드 완료를 알리며, 페이로드를 거부한 경우에도 알림을 보냅니다. 2026.4.0 이전에는 수신 클라이언트가 대기 중에 아바타를 활성화한 뒤 다시 숨겼습니다.

## AAS 메뉴 항목과 파라미터 이름 [#aas-menu-entries-and-parameter-names]

게임은 아바타를 설정할 때 모든 `CVRAdvancedSettingsEntry`를 읽고, 각 항목이 제어하는 Animator 파라미터의 이름을 해당 항목의 `machineName`을 기준으로 기록합니다.

| 메뉴 항목 타입 | Animator 파라미터 이름 |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| 그 밖의 타입(`Slider`, `Dropdown`, `Toggle` 등) | `<machineName>` |

예를 들어 색상 선택 항목의 이름이 `HairColor`라면 컨트롤러에 부동 소수점 파라미터 `HairColor-r`, `HairColor-g`, `HairColor-b`를 선언해야 합니다. `HairColor`만 선언하면 색상 선택 항목에서 값을 받을 수 없습니다.

메뉴 항목이 이름으로 참조하는 파라미터에는 `IsAAS`가 설정되며, 프로필에 저장하려면 이 표시가 있어야 합니다.

## 프로필 [#profiles]

`GetAdditionalSettingsCurrent()`는 프로필 저장 조건인 `CanSaveToProfile`을 충족하는 파라미터를 모두 수집합니다.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

프로필에는 AAS 메뉴 항목에 연결된 유효한 파라미터 중 핵심 파라미터와 애니메이션 커브로 제어되는 파라미터를 제외한 나머지만 저장됩니다. 스크립트, 드라이버 또는 OSC에서만 값을 바꾸는 파라미터는 비트 한도 안에 들면 동기화되지만 프로필에는 저장되지 않습니다.

프로필을 불러오는 `ApplyAdvancedSettingsFileProfile(values)`는 저장된 값마다 `SetParameter`를 호출한 뒤 `SendAdvancedAvatarUpdate(name, value, markChange: false)`로 메뉴에도 값을 알립니다. 아바타의 기본값도 `ApplyDefaultAASProfile()`에서 같은 방식으로 적용합니다. 게임은 로컬 플레이어의 아바타를 설정할 때만 이 메서드를 호출합니다.

## 아바타의 동기화 정보 확인 [#inspecting-an-avatar]

도구나 모드에서는 `AvatarAnimatorManager`가 제공하는 다음 두 읽기 전용 속성으로 아바타의 동기화 정보를 확인할 수 있습니다.

| 속성 | 설명 |
| --- | --- |
| `SyncedParameterCount` | 동기화 레이아웃의 전체 파라미터 수 |
| `AasLayoutHash` | 동기화 레이아웃의 해시로, 같은 아바타를 불러온 두 클라이언트에서는 이 값이 일치해야 합니다. |

이전 게임 빌드에서 제공하던 타입별 카운터(`AASBitUsage`, `AASSyncedFloatCount` 등)와 단일 변경 플래그는 현재 빌드에서 제거되었습니다.
