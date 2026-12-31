---
title: "OSC 얼굴 추적"
description: "OSC 얼굴 추적이 아바타에 적용되는 방식, /avatar/parameters의 부동 소수점 값이 Animator와 얼굴 추적에 전달되는 과정, 모듈이 인식하는 눈 추적 및 Unified Expressions 이름, v2/ 접두사, 타임아웃, OSCQuery와 얼굴 추적 바이너리 데이터의 바이트 순서를 설명합니다."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "035d3e909d4f"
---

PC의 얼굴 추적 앱은 OSC를 통해 두 가지 방식으로 아바타의 얼굴을 움직일 수 있습니다. `/avatar/parameters/<Name>`으로 부동 소수점 값을 개별 전송하거나 `/tracking/face/v1`으로 102바이트의 바이너리 데이터를 한 번에 전송합니다. 얼굴 추적 모듈로 OSC를 선택하면 게임에서 두 방식 모두 사용할 수 있으며, 아바타의 [CVR Face Tracking](/cck/components/cvr-face-tracking) 컴포넌트를 통해 얼굴 움직임이 표현됩니다. 이 페이지에서는 파라미터 이름과 바이트 순서를 다룹니다. 포트와 나머지 OSC 기능은 [OSC](/avatars/osc/)에 나와 있습니다.

## 활성화 [#turning-it-on]

Settings > Implementation > Face tracking의 Eye Tracking Module과 Mouth Tracking Module에서 OSC를 선택합니다. 두 모듈은 개별적으로 선택할 수 있으며 OSC 자체도 켜져 있어야 합니다([OSC](/avatars/osc/) 참조). OSC 모듈은 OSC 서버가 실행 중일 때만 데이터를 보고합니다. 마지막으로 인식할 수 있는 값을 받은 지 5초가 지나면 새 데이터가 올 때까지 보고를 중단합니다. Local Player Eye Tracking과 Local Player Mouth Tracking [파라미터 스트림](/avatars/parameter-streams/) 타입도 같은 상태를 읽습니다.

## Animator와 얼굴 추적에 전달되는 부동 소수점 값 [#floats-feed-the-animator-and-face-tracking]

`/avatar/parameters/<Name>`으로 전송한 모든 부동 소수점 값은 두 곳에 전달됩니다. 아바타에 이름이 정확히 일치하는 Animator 파라미터가 선언되어 있으면 일반 OSC 파라미터 설정과 같이 해당 값을 기록합니다. 활성 상태인 OSC 얼굴 추적 모듈에도 값을 전달하는데, 여기서는 이름의 마지막 `/` 뒤에 있는 부분만 비교합니다. 따라서 Animator에 두 이름 중 어느 것도 선언하지 않았더라도 `/avatar/parameters/EyeLidRight`와 `/avatar/parameters/v2/EyeLidRight` 모두 얼굴 추적의 `EyeLidRight` 값을 제어합니다.

Animator에서는 전체 이름을 사용하므로 `v2/EyeLidRight`는 이름이 정확히 `v2/EyeLidRight`인 파라미터에만 기록됩니다. 따라서 접두사가 붙은 이름으로는 접두사 없이 만든 파라미터와 충돌할 일이 없습니다. 정수와 불리언 값, 인수가 없는 메시지는 Animator 파라미터에만 기록됩니다. 얼굴 추적에서는 부동 소수점 값만 받습니다.

## 눈과 눈썹 파라미터 [#eye-and-brow-parameters]

OSC 눈 추적 모듈은 다음 이름을 인식합니다.

| 파라미터 | 효과 |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | 각 눈의 시선 방향. 범위는 `-1`부터 `1`까지입니다. 값을 합쳐 시선이 향하는 지점을 구하고, 각 값의 부호에 따라 왼쪽, 오른쪽, 위쪽, 아래쪽을 바라보는 표정에도 나누어 적용합니다. |
| `EyeLidRight`, `EyeLidLeft` | `0`은 감은 눈, `0.75`는 편안하게 뜬 눈, `1`은 크게 뜬 눈입니다. 눈을 감을수록 `0.75`에서 `0`으로 내려가고 크게 뜰수록 `0.75`에서 `1`로 올라갑니다. |
| `EyeSquintRight`, `EyeSquintLeft` | 눈을 가늘게 뜨는 표정. 값을 그대로 기록합니다. |
| `PupilDiameterRight`, `PupilDiameterLeft` | 각 눈의 동공 크기입니다. 모듈은 지금까지 받은 값의 최솟값과 최댓값을 기록합니다. 범위의 중간값보다 크면 동공 확장에, 작으면 동공 수축에 반영합니다. |
| `BrowPinchRight`, `BrowPinchLeft` | 눈썹을 찡그리는 표정. |
| `BrowLowererRight`, `BrowLowererLeft` | 눈썹 내리기. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | 눈썹 안쪽 올리기. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | 눈썹 바깥쪽 올리기. |

`PupilDiameterRight`와 `PupilDiameterLeft`는 이전 게임 빌드에서 하나로 처리하던 `PupilDilation` 파라미터를 대체합니다. 모듈이 실행 중에 받은 값으로 범위를 정하므로 시작 직후에는 값이 고르게 반영되지 않을 수 있습니다.

## 입, 턱, 혀(Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

OSC 입 추적 모듈은 Unified Expressions v2의 이름을 각각 하나의 입 표정에 대응시킵니다. 다음 이름을 인식합니다.

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight`, `NeckFlexLeft`는 현재 게임 빌드에서 새로 추가된 이름입니다.

### 부호 있는 입 파라미터 [#signed-mouth-parameters]

일부 파라미터는 부호 있는 부동 소수점 값 하나를 받아 부호에 따라 두 표정으로 나누어 적용합니다.

| 파라미터 | 양수로 설정하는 표정 | 음수로 설정하는 표정 |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | 오른쪽 볼 부풀리기 | 오른쪽 볼 빨아들이기 |
| `CheekPuffSuckLeft` | 왼쪽 볼 부풀리기 | 왼쪽 볼 빨아들이기 |
| `JawX` | 턱을 오른쪽으로 | 턱을 왼쪽으로 |
| `JawZ` | 턱을 앞으로 | 턱을 뒤로 |
| `MouthUpperX` | 윗입술을 오른쪽으로 | 윗입술을 왼쪽으로 |
| `MouthLowerX` | 아랫입술을 오른쪽으로 | 아랫입술을 왼쪽으로 |
| `TongueX` | 혀를 오른쪽으로 | 혀를 왼쪽으로 |
| `TongueY` | 혀를 위로 | 혀를 아래로 |
| `TongueArchY` | 혀를 위로 굽히기 | 혀를 아래로 굽히기 |
| `TongueShape` | 혀 모양의 양수 방향 | 혀 모양의 음수 방향 |

아바타에 이 이름으로 파라미터를 선언해 두었다면 Animator 파라미터에는 여전히 부호 있는 원래 값이 전달됩니다. 표정을 나누는 처리는 얼굴 추적에만 적용됩니다.

## OSCQuery

OSCQuery는 아바타에 선언한 모든 파라미터를 `/avatar/parameters/` 아래에 표시합니다. OSC 눈 추적 모듈이 실행 중이면 `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight`, `v2/EyeLidLeft`도 표시합니다. 아바타에 CVR Face Tracking 컴포넌트가 있으면 OSC 눈 추적 모듈이 실행 중일 때 다른 `v2/` 눈 파라미터 이름(`v2/EyeSquintRight`, `v2/PupilDiameterRight` 등)을 추가하고, OSC 입 추적 모듈이 실행 중일 때는 모든 `v2/` 입 파라미터 이름을 추가합니다. 직접 선언한 파라미터 중 해당 이름으로 끝나는 것이 이미 있으면 그 이름은 추가하지 않습니다. 따라서 OSCQuery를 지원하는 앱은 아바타에 모든 표정을 파라미터로 선언하지 않아도 각 표정에 값을 보낼 채널을 찾을 수 있습니다.

OSCQuery에는 읽기 전용 불리언 값인 `/avatar/avatarfullfacetracking`도 표시됩니다. 아바타에 CVR Face Tracking 컴포넌트가 있고, 동기화하는 파라미터 중 `v2/`로 시작하거나 `/v2/`를 포함하는 이름이 없으며, OSC 눈 추적 모듈이나 입 추적 모듈이 실행 중이면 참이 됩니다. 송신 앱은 이 플래그를 읽어 얼굴 추적 바이너리 데이터와 `/avatar/parameters/` 채널 중 어떤 방식을 사용할지 정할 수 있습니다. 게임은 아바타를 교체할 때마다 이 값도 전송합니다.

## 얼굴 추적 바이너리 데이터 [#face-blob]

게임은 `/tracking/face/v1` 주소로 OSC 메시지 하나에 담긴 얼굴 추적 데이터도 받습니다. 정확히 102바이트인 바이너리 데이터 하나만 인수로 넘기며, Unified Expressions 표정마다 1바이트를 사용하고 `0`부터 `255`까지의 값을 `0`부터 `1`까지로 변환합니다. OSC 눈 추적 모듈은 처음 26바이트를, OSC 입 추적 모듈은 나머지 76바이트를 읽습니다. 길이가 다르거나 인수가 두 개 이상인 메시지는 무시하고, 한 프레임 안에 여러 메시지가 도착하면 가장 마지막에 받은 데이터만 사용합니다. 각 눈의 시선 방향은 눈마다 네 개의 시선 표정으로 계산합니다.

| 바이트 | 표정(순서대로) |
|-------|------------------|
| `0`부터 `7`까지 | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8`부터 `9`까지 | EyeClosedRight, EyeClosedLeft |
| `10`부터 `13`까지 | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14`부터 `17`까지 | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18`부터 `25`까지 | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26`부터 `35`까지 | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36`부터 `43`까지 | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44`부터 `57`까지 | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58`부터 `65`까지 | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66`부터 `85`까지 | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86`부터 `101`까지 | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## 테스트 [#testing]

Settings > Implementation > OSC > Enable Verbose Logging을 켜고 게임 로그에서 `[Receiving] Found handler and Queued action for /tracking/face/v1` 또는 사용하는 파라미터 주소가 포함된 로그를 확인합니다([OSC](/avatars/osc/#testing-your-setup) 참조). 다른 플레이어는 가까이에서 해당 아바타를 바라보고 있을 때만 얼굴 움직임을 볼 수 있습니다. 자세한 내용은 [크기 조절과 컬링](/avatars/scaling-and-culling/#network-ik-interest)에 나와 있습니다.
