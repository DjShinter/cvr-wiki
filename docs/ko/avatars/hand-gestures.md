---
title: "손동작"
description: "게임이 GestureLeft와 GestureRight에 쓰는 값, VR 컨트롤러 유형별로 이 값이 결정되는 방식, 차단된 아바타에서 이 값을 사용하는 방식을 설명합니다."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

게임은 양손의 손동작을 `-1`부터 `6`까지의 float 값으로 `GestureLeft`와 `GestureRight`에 씁니다. `-1`은 손 펴기, `0`은 중립, `0`부터 `1`까지는 쥔 정도에 따라 달라지는 주먹입니다. `2`부터 `6`까지는 차례로 엄지 척, 손가락 권총, 가리키기, 브이, 록앤롤입니다. 각 값에 대응하는 버튼이나 손가락을 구부리는 방식은 컨트롤러 유형마다 다릅니다.

## 손동작 값

CCK에서는 `ABI.CCK.Scripts.CVRCommon.GestureIndex`에 손동작 이름을 정의합니다.

| 값 | 손동작 |
| --- | --- |
| `-1` | 손 펴기 |
| `0` | 중립 |
| `0`부터 `1`까지 | 주먹(아날로그 입력으로, `1`이면 완전히 쥔 상태) |
| `2` | 엄지 척 |
| `3` | 손가락 권총 |
| `4` | 가리키기 |
| `5` | 브이(피스 사인) |
| `6` | 록앤롤 |

`GestureLeftIdx`와 `GestureRightIdx`에는 같은 값을 정수로 반올림한 결과가 들어갑니다([Animator 파라미터](/avatars/animator-parameters/) 참고). Lua에서는 `Player.Core`로 이 값을 읽을 수 있습니다([PlayerAPI](/lua/api/player-api#gesture-values) 참고).

## 기기별 동작 방식

`CVRXRModule.Update_Gestures()`는 컨트롤러 유형에 따라 세 가지 방식 중 하나를 선택합니다.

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

### 기본 방식(Touch 계열 컨트롤러)

Index, 손 추적, Vive, Mixed Reality에 해당하지 않는 컨트롤러는 기본 방식을 사용합니다. 엄지가 닿았는지(`Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch` 중 하나), 트리거가 활성 상태인지(`TriggerTouch` 또는 `Trigger > 0`), 그립이 활성 상태인지(`GripTouch` 또는 `Grip > 0`)를 확인합니다.

| 엄지 터치 | 트리거 | 그립 | 손동작 |
| --- | --- | --- | --- |
| 없음 | 없음 | 없음 | `-1` 손 펴기 |
| 있음 | 있음 | 있음 | 아날로그 주먹(그립 값 사용) |
| 없음 | 있음 | `> 0.5` | `2` 엄지 척 |
| 없음 | 없음 | `> 0.5` | `3` 손가락 권총 |
| 있음 | 없음 | `> 0.5` | `4` 가리키기 |
| 있음 | 없음 | 없음 | `5` 브이 |
| 있음 | `> 0.5` | 없음 | `6` 록앤롤 |

그 밖의 조합에서는 `0`이 나옵니다. 아날로그 주먹은 세 입력이 모두 활성 상태일 때만 적용되며, 쥔 정도는 트리거 축이 아닌 그립 축을 따릅니다.

### Vive 및 Windows Mixed Reality

트랙패드 입력(`Primary2DAxis`, 이모트 오버라이드를 누르고 있을 때는 해당 입력)을 각도로 읽고, 엄지가 놓인 구간에 따라 손동작을 고릅니다. `VrViveGestureDeadZone` 범위 안에서는 트리거 값으로 아날로그 주먹의 쥔 정도를 정합니다. 트랙패드를 클릭하지 않고 그립을 `0.5`보다 세게 쥐면 `-1`이 나옵니다.

| 트랙패드 각도 구간 | 왼손 | 오른손 |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` 및 `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| 데드존 안, 클릭 없음 | 트리거 값 | 트리거 값 |
| 그립 `> 0.5`, 클릭 없음 | `-1` | `-1` |

### Index 및 XR 손 추적

`Update_Gestures_Index`는 손가락 다섯 개의 정규화된 굽힘 값을 두 임계값과 비교합니다. `VrIndexLowerBound`보다 작으면 낮음, `VrIndexUpperBound` 이상이면 높음으로 판단합니다.

| 엄지 | 검지 | 중지 | 약지 | 새끼손가락 | 손동작 |
| --- | --- | --- | --- | --- | --- |
| 낮음 | 낮음 | 낮음 | 낮음 | 낮음 | `-1` 손 펴기 |
| 하나라도 높음 | | | | | 트리거 값(아날로그 주먹). 단, 아래 행에 해당하면 그 손동작을 사용합니다. |
| 낮음 | 높음 | 높음 | 높음 | 높음 | `2` 엄지 척 |
| 낮음 | 낮음 | 높음 | 높음 | 높음 | `3` 손가락 권총 |
| 높음 | 낮음 | 높음 | 높음 | 높음 | `4` 가리키기 |
| 높음 | 낮음 | 낮음 | 높음 | 높음 | `5` 브이 |
| 높음 | 높음 | 낮음 | 높음 | 높음 | `6` |
| 높음 | 상한 미만 | 하한 이상 | 높음 | 상한 미만 | `6` 록앤롤 |

결과는 `GestureRaw`에 저장됩니다. Index 컨트롤러는 스켈레탈 토글을 켰거나 손가락 추적으로 손동작을 추론하도록 설정했을 때 이 값을 따릅니다. XR 손 추적에서는 스켈레탈 토글이 켜져 있고 손으로 버튼을 조작 중이 아닐 때 `GestureRaw`를 따릅니다.

## 차단된 아바타

아바타가 차단되면 `CVRBlockedAvatarController`가 블렌드셰이프 7개를 가진 손 메시를 표시하고 `GestureLeft`와 `GestureRight`로 움직입니다. 손동작 값은 아래 표에 따라 블렌드셰이프 인덱스로 변환됩니다.

| 손동작 | 블렌드셰이프 인덱스 |
| --- | --- |
| `-1` 손 펴기 | `0` |
| `4` 가리키기 | `1` |
| `3` 손가락 권총 | `2` |
| `5` 브이 | `3` |
| 그 밖의 0이 아닌 값(예를 들어 아날로그 주먹) | `4` |
| `2` 엄지 척 | `5` |
| `6` 록앤롤 | `6` |
