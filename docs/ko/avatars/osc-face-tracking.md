---
title: "OSC 얼굴 추적"
description: "OSC 파라미터를 Animator와 얼굴 추적 버퍼에 동시에 전달하는 방식과 ChilloutVR의 OSC 모듈이 인식하는 눈, 눈썹, 입, 턱, 혀의 Unified Expressions 파라미터 전체 목록을 설명합니다."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "f8059cb3d950"
---

`/avatar/parameters/<Name>`으로 보낸 OSC 부동 소수점 값은 아바타의 Animator 파라미터 큐와 얼굴 추적 파라미터 큐에 모두 들어갑니다. 따라서 OSC 눈 추적이나 입 추적 모듈을 사용 중이면 Animator에 파라미터를 선언하지 않아도 이 문서에 나온 이름으로 보낸 값이 얼굴 추적에 반영됩니다. OSC의 `int`와 `bool` 값은 Animator 파라미터에만 반영되며, 두 OSC 추적 모듈은 인식할 수 있는 파라미터가 5초 동안 들어오지 않으면 데이터가 없다고 보고합니다.

## Animator와 얼굴 추적의 큐 처리 [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming`은 수신 메시지의 주소와 값의 타입을 확인해 값이 들어갈 큐를 정합니다.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

얼굴 추적 페이로드의 해시는 경로를 `/`로 구분한 마지막 부분만 사용해 계산합니다.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

이 규칙에 따라 `/avatar/parameters/EyeLidRight`와 `/avatar/parameters/v2/EyeLidRight`는 얼굴 추적에서 같은 해시로 해석됩니다. 아바타의 Animator 큐에서는 `v2/EyeLidRight` 전체가 파라미터 이름이므로, 접두사가 붙은 VRC 방식의 이름은 접두사 없는 파라미터와 별개로 처리되며 `v2/Foo`처럼 접두사까지 포함해 선언한 이름과만 일치할 수 있습니다.

Animator에 값을 적용할 때는 항상 `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`를 거치며, 이 메서드의 동작은 [파라미터 설정 경로](/avatars/parameter-setters/)에 나와 있습니다.

## 눈과 눈썹 파라미터 [#eye-and-brow-parameters]

OSC 눈 추적 모듈(`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`)이 인식하는 파라미터와 각 값의 용도는 다음과 같습니다.

| 파라미터 | 표정과 동작 |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | 각 눈의 시선 방향이며 범위는 `-1`부터 `1`까지입니다. 두 눈의 값으로 시선이 향하는 지점을 구하고, 각 값의 부호에 따라 왼쪽, 오른쪽, 위쪽, 아래쪽을 보는 표정에도 나눠 적용합니다. |
| `EyeLidRight`, `EyeLidLeft` | 눈 깜빡임 값은 `InverseLerp(0.75, 0, value)`로 계산하며, 입력값이 `0`이면 눈이 완전히 감깁니다. 눈을 크게 뜨는 정도는 `InverseLerp(0.75, 1, value)`로 계산합니다. |
| `EyeSquintRight`, `EyeSquintLeft` | 받은 값을 눈을 가늘게 뜨는 표정에 그대로 적용합니다. |
| `PupilDiameterRight`, `PupilDiameterLeft` | 각 눈의 동공 크기를 나타냅니다. 모듈은 지금까지 받은 값의 최솟값과 최댓값을 기록하고, 그 중간보다 큰 값은 동공 확장에, 작은 값은 동공 수축에 적용합니다. |
| `BrowPinchRight`, `BrowPinchLeft` | 눈썹을 안쪽으로 모으는 표정 |
| `BrowLowererRight`, `BrowLowererLeft` | 눈썹을 아래로 내리는 표정 |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | 눈썹 안쪽을 들어 올리는 표정 |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | 눈썹 바깥쪽을 들어 올리는 표정 |

`PupilDiameterRight`와 `PupilDiameterLeft`는 이전 빌드에서 파라미터 하나로 처리하던 `PupilDilation`을 대체합니다. 모듈이 실행 중에 받은 값으로 범위를 정하므로, 시작 직후에는 입력값이 동공 확장과 수축에 고르게 반영되지 않을 수 있습니다.

## 입, 턱, 혀의 Unified Expressions 파라미터 [#mouth-jaw-tongue-unified-expressions]

OSC 입 추적 모듈(`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`)은 아래 Unified Expressions v2 파라미터를 인식하며, 각 이름을 입 추적에서 사용하는 표정 하나에 연결합니다.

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

현재 게임 빌드에는 `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight`, `NeckFlexLeft`가 새로 추가되었습니다.

### 입 파라미터의 부호별 매핑 [#bipolar-mouth-parameters]

일부 파라미터는 부호가 있는 부동 소수점 값 하나로 두 표정을 제어합니다. 모듈은 값이 양수인지 음수인지에 따라 두 Unified Expressions 슬롯 중 하나를 골라 값을 씁니다.

| 파라미터 | 양수로 제어하는 표정 | 음수로 제어하는 표정 |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | 오른쪽 볼 부풀리기 | 오른쪽 볼을 안으로 빨아들이기 |
| `CheekPuffSuckLeft` | 왼쪽 볼 부풀리기 | 왼쪽 볼을 안으로 빨아들이기 |
| `JawX` | 턱을 오른쪽으로 밀기 | 턱을 왼쪽으로 밀기 |
| `JawZ` | 턱을 앞으로 내밀기 | 턱을 뒤로 당기기 |
| `MouthUpperX` | 윗입술을 오른쪽으로 옮기기 | 윗입술을 왼쪽으로 옮기기 |
| `MouthLowerX` | 아랫입술을 오른쪽으로 옮기기 | 아랫입술을 왼쪽으로 옮기기 |
| `TongueX` | 혀를 오른쪽으로 옮기기 | 혀를 왼쪽으로 옮기기 |
| `TongueY` | 혀를 위로 올리기 | 혀를 아래로 내리기 |
| `TongueArchY` | 혀를 위로 굽히기 | 혀를 아래로 굽히기 |
| `TongueShape` | 양수에 대응하는 혀 모양 | 음수에 대응하는 혀 모양 |

값을 부호에 따라 나누는 처리는 얼굴 추적에만 적용되므로, Animator 파라미터에는 부호를 포함한 원래 값이 그대로 들어갑니다.

## `/tracking/face/v1` 얼굴 데이터 블롭 [#face-blob-at-trackingfacev1]

추적 앱은 표정마다 메시지를 따로 보내는 대신 `/tracking/face/v1` 주소로 얼굴 데이터 전체를 OSC 메시지 하나에 담아 보낼 수 있습니다. 메시지의 유일한 인수는 정확히 102바이트인 블롭입니다. Unified Expressions 표정마다 1바이트를 쓰며, `0`부터 `255`까지의 값을 `0`부터 `1`까지의 값으로 변환합니다. OSC 눈 추적 모듈은 처음 26바이트를 읽고 OSC 입 추적 모듈은 나머지 76바이트를 읽습니다. 인수의 개수나 타입, 블롭 길이가 다르면 메시지를 무시합니다. 블롭도 아래 시간 초과 판정에서 인식된 데이터로 취급합니다. 블롭은 `/avatar/parameters/` 경로를 거치지 않으므로 메시지에서 이름으로 Animator 파라미터를 쓰지는 않지만, 블롭으로 채운 표정 값은 [CVR Face Tracking](/cck/components/cvr-face-tracking)을 통해 아바타에 반영되며 그 컴포넌트에 연결한 로컬 파라미터에도 기록됩니다.

## 데이터 수신 시간 초과 [#timeout]

두 모듈은 인식할 수 있는 파라미터나 블롭을 마지막으로 받은 시각을 기록합니다. 인식할 수 있는 파라미터나 블롭이 5초 동안 들어오지 않으면 새 데이터가 도착할 때까지 `IsDataAvailable()`이 `false`를 반환하며, OSC 서버가 실행 중이 아닐 때도 반환값은 `false`입니다.

## OSCQuery의 공개 파라미터 [#oscquery-surface]

OSC 서버가 바인딩되면 `OSCAvatarModule.SetupOSCQuery`가 아바타의 모든 파라미터를 `/avatar/parameters/...` 아래에 공개합니다. 눈 추적에 OSC 모듈을 사용 중이면 `v2/` 접두사가 붙은 눈 파라미터(`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` 등)까지 공개하며, OSC 입 추적을 사용 중일 때도 같은 방식으로 이름을 추가합니다. 해당 이름이 아바타의 Animator에 없어도 공개되므로, 제작자가 표정마다 파라미터를 선언할 필요 없이 원격 OSCQuery 클라이언트가 표준 `/avatar/parameters/` 채널로 얼굴 추적 데이터를 보낼 수 있습니다.

OSCQuery는 현재 아바타 이름을 읽기 전용 문자열인 `/avatar/name`으로, 얼굴 추적 상태를 읽기 전용 불리언 값인 `/avatar/avatarfullfacetracking`으로도 공개합니다. 아바타가 얼굴 추적을 지원하고, OSC 눈 또는 입 추적 모듈이 실행 중이며, Animator에 이름이 `v2/`로 시작하거나 `/v2/`를 포함하면서 동기화될 수 있는 파라미터가 없을 때 이 값이 참입니다. 여기서 동기화될 수 있다는 것은 이름이 `#`으로 시작하지 않고, 트리거가 아니며, 코어 파라미터도 아니고, 애니메이션 커브로 제어되지도 않는다는 뜻일 뿐입니다. 이 판정은 Advanced Avatar Settings가 켜져 있는지, 파라미터가 AAS 예산 안에 들어가는지는 보지 않으므로, AAS가 꺼진 아바타나 예산을 넘은 파라미터라도 이런 이름이 있으면 값이 거짓이 됩니다. 아바타를 바꾸면 게임은 `/avatar/change` 바로 다음에 `/avatar/avatarfullfacetracking`도 OSC 메시지로 보냅니다. 송신 앱은 이 값을 읽어 블롭으로 보낼지 `/avatar/parameters/` 채널로 보낼지 결정할 수 있습니다.
