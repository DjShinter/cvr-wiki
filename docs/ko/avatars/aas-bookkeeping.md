---
title: "AAS 동기화와 저장 규칙"
description: "Advanced Avatar Settings에서 동기화하는 아바타 Animator 파라미터, 3200비트 한도와 데이터 배치, AAS 메뉴에서 사용하는 파라미터 이름, 프로필에 저장되는 값을 설명합니다."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings(AAS)를 사용하면 직접 만든 Animator 파라미터의 값을 다른 플레이어에게 보낼 수 있습니다. 커스텀 파라미터는 아바타에서 Advanced Avatar Settings를 켰을 때만 동기화되며, 총 3200비트를 나눠 씁니다. 동기화되는 float와 int는 각각 32비트, bool은 최대 8개를 묶어 8비트를 사용합니다. 한도에 들어가지 않는 파라미터는 로컬에만 남습니다. 색상과 조이스틱 메뉴 항목에는 접미사(`-r`/`-g`/`-b`, `-x`/`-y`/`-z`)가 붙은 파라미터 이름이 필요하며, 메뉴 항목에 연결된 파라미터만 프로필에 저장됩니다.

## 동기화되는 파라미터

아바타를 불러오면 Animator 파라미터마다 `AvatarAnimatorManager.CreateParameterDefinition`이 한 번씩 실행됩니다. 동기화 레이아웃에 포함되려면 다음 조건을 모두 충족해야 합니다. 아바타의 `CVRAvatar`에서 Advanced Avatar Settings(`avatarUsesAdvancedSettings`)가 켜져 있고, 파라미터 이름이 유효하며 `#`으로 시작하지 않아야 합니다. 또 `Trigger`나 [핵심 파라미터](/avatars/animator-parameters/)가 아니어야 하고, 애니메이션 커브의 제어를 받지 않으며 남은 비트 한도에 들어가야 합니다.

컨트롤러에 있는 파라미터는 조건을 충족하면 AAS 메뉴에 없어도 동기화됩니다. 쓰지 않고 남겨 둔 파라미터도 그만큼 비트를 차지합니다. 아바타에서 Advanced Avatar Settings를 끄면 커스텀 파라미터는 하나도 동기화되지 않습니다.

## 비트 한도

한도와 유형별 사용량은 `AvatarDefinitions`에 정의되어 있습니다.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| 파라미터 유형 | 사용량 |
| --- | --- |
| `Float` | 32비트 |
| `Int` | 32비트 |
| `Bool` | 8개씩 묶어서 첫 번째 bool은 8비트, 다음 7개는 `0`비트 |
| `Trigger` | 0비트(항상 로컬 전용) |

게임은 컨트롤러에 나온 순서대로 파라미터를 하나씩 확인합니다. 추가했을 때 합계가 3200비트를 넘는 파라미터는 건너뛰고 로컬에만 둡니다. 그 뒤에 나오는 파라미터라도 필요한 비트가 적으면 들어갈 수 있습니다. 예를 들어 이미 할당된 바이트에 빈자리가 있으면 bool을 더 넣을 수 있습니다. 파라미터를 건너뛰어도 경고가 나오지 않으니 한도에 여유를 두세요.

## 동기화 레이아웃

설정이 끝나면 게임은 동기화 대상 파라미터를 float, int, bool 순으로 정렬하고 각각에 동기화 인덱스를 부여한 뒤 기본값을 페이로드에 담습니다. 이름과 유형으로 구성된 레이아웃의 해시도 계산합니다. 수신 클라이언트는 이 해시로 같은 아바타에서 동일한 레이아웃을 만들었는지 확인할 수 있습니다.

아바타를 사용하는 플레이어의 클라이언트에서 동기화 대상 파라미터에 값을 쓸 때마다 페이로드가 갱신되고 해당 항목에 변경 표시가 붙습니다. 전송할 때는 레이아웃 해시와 전체 페이로드를 보내거나, 변경된 항목만 인덱스와 함께 보내는 델타를 사용합니다. 수신 클라이언트는 레이아웃 해시와 크기가 자신의 것과 일치할 때만 전체 페이로드를 받아들이며, 델타는 항목별로 적용합니다. 원격 아바타에서 발생한 변경 사항은 다시 전송되지 않습니다.

:::note[public-nightly 반영 예정]
빌드 27128313(2026-12-03)부터는 원격 아바타를 사용하는 플레이어의 첫 자세와 설정을 기다려야 할 때, 수신 클라이언트가 아바타를 활성화했다가 다시 숨기는 대신 비활성 상태로 두고 설정도 미룹니다. 기다리는 동안 도착한 전체 페이로드는 보관해 두었다가 원격 아바타의 로드 완료 알림을 보내기 전에 설정 과정에서 검사합니다. 레이아웃 해시와 크기가 일치할 때만 값을 적용합니다. 아바타는 설정 전에 활성화되므로 컴포넌트와 스크립트의 `Awake`와 `OnEnable`은 여전히 값이 적용되기 전에 실행됩니다. 페이로드가 거부되어도 로드 완료 알림은 전송됩니다.
:::

## AAS 메뉴 항목과 파라미터 이름

아바타를 설정할 때 게임은 `CVRAdvancedSettingsEntry`를 하나씩 읽고, 각 항목의 `machineName`을 기준으로 제어할 Animator 파라미터 이름을 기록합니다.

| 항목 유형 | Animator 파라미터 |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| 그 밖의 유형(`Slider`, `Dropdown`, `Toggle` 등) | `<machineName>` |

예를 들어 색상 선택 항목의 이름이 `HairColor`라면 컨트롤러에 float 파라미터 `HairColor-r`, `HairColor-g`, `HairColor-b`가 필요합니다. `HairColor` 하나만 만들면 색상 선택 항목에서 값을 받아올 수 없습니다.

메뉴 항목에서 사용하는 파라미터에는 `IsAAS`가 설정되어 프로필에 저장할 수 있게 됩니다.

## 프로필

`GetAdditionalSettingsCurrent()`는 `CanSaveToProfile`이 참인 파라미터를 모두 모읍니다.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

유효한 파라미터 중 AAS 메뉴 항목에 연결되어 있고, 핵심 파라미터가 아니며, 애니메이션 커브의 제어를 받지 않는 파라미터만 저장됩니다. 스크립트, 드라이버 또는 OSC에서만 제어하는 파라미터는 비트 한도에 들어가면 동기화되지만 프로필에는 저장되지 않습니다.

프로필을 불러올 때 `ApplyAdvancedSettingsFileProfile(values)`는 저장된 값마다 `SetParameter`를 호출하고 `SendAdvancedAvatarUpdate(name, value, markChange: false)`로 메뉴에도 변경을 알립니다. `ApplyDefaultAASProfile()`은 같은 방식으로 아바타의 기본값을 적용합니다.

## 아바타의 동기화 정보 확인

도구나 모드를 만들 때는 `AvatarAnimatorManager`에서 다음 두 읽기 전용 값을 확인할 수 있습니다.

| 속성 | 의미 |
| --- | --- |
| `SyncedParameterCount` | 동기화 레이아웃에 포함된 파라미터 수입니다. |
| `AasLayoutHash` | 동기화 레이아웃의 해시입니다. 두 클라이언트가 같은 아바타를 불러오면 이 값도 같아야 합니다. |

이전 게임 빌드에서 제공하던 유형별 카운터(`AASBitUsage`, `AASSyncedFloatCount` 등)와 단일 변경 플래그는 이제 사라졌습니다.
