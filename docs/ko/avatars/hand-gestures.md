---
title: "손동작"
description: "게임이 GestureLeft와 GestureRight에 어떤 값을 쓰는지, VR 컨트롤러 종류에 따라 값이 어떻게 정해지고 차단된 아바타의 손에 어떻게 적용되는지 설명합니다."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

게임은 왼손과 오른손의 동작을 `-1`부터 `6`까지의 부동 소수점 값으로 각각 `GestureLeft`와 `GestureRight`에 기록합니다. `-1`은 손을 편 상태, `0`은 중립이며, 주먹을 쥔 정도는 `0`부터 `1`까지 연속적인 값으로 나타냅니다. `2`부터 `6`까지는 차례로 엄지 세우기, 손가락 권총, 검지로 가리키기, 브이, 록앤롤에 해당합니다. 각 값이 어떤 버튼 입력이나 손가락 굽힘에서 나오는지는 컨트롤러 종류에 따라 달라집니다.

## 손동작 값 [#gesture-values]

CCK는 다음 손동작의 이름을 `ABI.CCK.Scripts.CVRCommon.GestureIndex`에 정의합니다.

| 값 | 손동작 |
| --- | --- |
| `-1` | 손을 편 상태 |
| `0` | 중립 |
| `0`부터 `1`까지 | 아날로그 주먹(`1`은 완전히 쥔 상태) |
| `2` | 엄지 세우기 |
| `3` | 손가락 권총 |
| `4` | 검지로 가리키기 |
| `5` | 브이(피스 사인) |
| `6` | 록앤롤 |

`GestureLeftIdx`와 `GestureRightIdx`는 각 손의 값을 정수로 반올림한 [Animator 파라미터](/avatars/animator-parameters/)이며, Lua에서는 `Player.Core`([PlayerAPI](/lua/api/player-api#gesture-values))로 읽을 수 있습니다.

## 기기별 손동작 판정 [#per-device-behaviour]

`CVRXRModule.Update_Gestures()`는 컨트롤러 종류에 따라 다음 세 가지 손동작 판정 방식 중 하나를 사용합니다.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### 기본 판정 방식(Touch 계열 컨트롤러) [#default-touch-style-controllers]

Index, 손 추적, Vive, Mixed Reality 이외의 컨트롤러에는 기본 방식을 적용합니다. 엄지 터치(`Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch` 중 하나), 트리거 입력(`TriggerTouch` 또는 `Trigger > 0`), 그립 입력(`GripTouch` 또는 `Grip > 0`)이 각각 감지되는지를 조합해 손동작을 정합니다.

| 엄지 터치 | 트리거 | 그립 | 손동작 |
| --- | --- | --- | --- |
| 없음 | 없음 | 없음 | `-1` 손을 편 상태 |
| 있음 | 있음 | 있음 | 아날로그 주먹, 쥔 정도는 그립 값 기준 |
| 없음 | 있음 | `> 0.5` | `2` 엄지 세우기 |
| 없음 | 없음 | `> 0.5` | `3` 손가락 권총 |
| 있음 | 없음 | `> 0.5` | `4` 검지로 가리키기 |
| 있음 | 없음 | 없음 | `5` 브이 |
| 있음 | `> 0.5` | 없음 | `6` 록앤롤 |

표에 없는 조합은 `0`으로 처리됩니다. 아날로그 주먹은 세 입력이 모두 감지될 때만 적용되며, 쥔 정도는 트리거 축과 관계없이 그립 축의 값으로 정합니다.

### Vive와 Windows Mixed Reality [#vive-and-windows-mixed-reality]

게임은 트랙패드 입력(`Primary2DAxis`, 이모트 오버라이드를 누르고 있는 동안에는 해당 오버라이드 입력)을 각도로 변환해 엄지가 놓인 구간에 맞는 손동작을 선택합니다. `VrViveGestureDeadZone` 안에서는 트리거 값에 따라 아날로그 주먹을 쥔 정도가 달라지며, 트랙패드를 클릭하지 않은 상태에서 그립 값이 `0.5`를 넘으면 결과는 `-1`입니다.

| 트랙패드 각도 구간 | 왼손 | 오른손 |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` 또는 `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| 데드존 안에서 클릭하지 않은 경우 | 트리거 값 | 트리거 값 |
| 그립 `> 0.5`이고 클릭하지 않은 경우 | `-1` | `-1` |

### Index와 XR 손 추적 [#index-and-xr-hand-tracking]

`Update_Gestures_Index`는 다섯 손가락의 정규화된 굽힘 값을 두 임계값과 비교해, 각 손가락의 값이 `VrIndexLowerBound` 미만이면 낮음, `VrIndexUpperBound` 이상이면 높음으로 분류합니다.

| 엄지 | 검지 | 중지 | 약지 | 새끼손가락 | 손동작 |
| --- | --- | --- | --- | --- | --- |
| 낮음 | 낮음 | 낮음 | 낮음 | 낮음 | `-1` 손을 편 상태 |
| 하나라도 높음 | | | | | 아래 조합에 해당하지 않으면 트리거 값을 아날로그 주먹으로 사용합니다. |
| 낮음 | 높음 | 높음 | 높음 | 높음 | `2` 엄지 세우기 |
| 낮음 | 낮음 | 높음 | 높음 | 높음 | `3` 손가락 권총 |
| 높음 | 낮음 | 높음 | 높음 | 높음 | `4` 검지로 가리키기 |
| 높음 | 낮음 | 낮음 | 높음 | 높음 | `5` 브이 |
| 높음 | 높음 | 낮음 | 높음 | 높음 | `6` |
| 높음 | 상한 미만 | 하한 이상 | 높음 | 상한 미만 | `6` 록앤롤 |

게임은 판정 결과를 `GestureRaw`에 저장합니다. Index 컨트롤러에서는 스켈레탈 토글이 켜져 있거나 손가락 추적으로 손동작을 추론하도록 설정되어 있으면 이 값을 손동작에 적용합니다. XR 손 추적에서는 스켈레탈 토글이 켜져 있고 손으로 버튼을 조작하고 있지 않을 때 `GestureRaw`를 적용합니다.

## 차단된 아바타의 손동작 [#blocked-avatars]

아바타가 차단되면 `CVRBlockedAvatarController`가 블렌드셰이프 7개가 있는 손 메시를 표시합니다. 손을 움직일 때는 `GestureLeft`와 `GestureRight`의 값을 다음 표에 따라 블렌드셰이프 인덱스로 바꿔 적용합니다.

| 손동작 | 블렌드셰이프 인덱스 |
| --- | --- |
| `-1` 손을 편 상태 | `0` |
| `4` 검지로 가리키기 | `1` |
| `3` 손가락 권총 | `2` |
| `5` 브이 | `3` |
| 0을 제외한 나머지 값(아날로그 주먹 등) | `4` |
| `2` 엄지 세우기 | `5` |
| `6` 록앤롤 | `6` |
