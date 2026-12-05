---
title: "OSC 얼굴 추적"
description: "OSC 파라미터가 Animator와 얼굴 추적 버퍼에 함께 전달되는 방식과 ChilloutVR의 OSC 모듈이 인식하는 눈, 눈썹, 입, 턱, 혀의 Unified Expressions 파라미터 전체 목록을 다룹니다."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

`/avatar/parameters/<Name>`으로 보낸 OSC float 값은 아바타 Animator의 파라미터 큐와 얼굴 추적의 파라미터 큐에 모두 들어갑니다. 얼굴 추적에 OSC 눈 또는 입 추적 모듈을 사용 중이라면 이 문서에 나온 이름을 Animator에 선언하지 않아도 얼굴 추적이 동작합니다. OSC의 `int`와 `bool` 값은 Animator 파라미터만 갱신합니다. OSC 눈 및 입 추적 모듈은 인식할 수 있는 파라미터를 5초 동안 받지 못하면 데이터가 없다고 보고합니다.

## 두 큐에 값을 넣는 방식

`OSCAvatarModule.HandleIncoming`은 주소와 값의 유형을 확인합니다.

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

얼굴 추적 페이로드의 해시는 경로를 `/`로 나눈 마지막 부분에서 계산합니다.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

따라서 `/avatar/parameters/EyeLidRight`와 `/avatar/parameters/v2/EyeLidRight`는 얼굴 추적에서 같은 해시로 처리됩니다. 반면 아바타 Animator 큐는 `v2/EyeLidRight` 전체를 파라미터 이름으로 사용합니다. 따라서 아바타에 `v2/Foo`라는 이름을 그대로 선언하지 않는 한, 접두사가 붙은 VRC 방식의 이름은 접두사 없는 Animator 파라미터와 충돌하지 않습니다.

Animator에 값을 쓸 때는 항상 `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`를 거칩니다. 자세한 내용은 [파라미터 설정 경로](/avatars/parameter-setters/)를 참고하세요.

## 눈과 눈썹 파라미터

OSC 눈 추적 모듈(`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`)은 다음 이름을 인식합니다.

| 파라미터 | 효과 |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | 각 눈의 시선 방향으로 범위는 `-1`부터 `1`까지입니다. 두 눈의 값을 합쳐 시선이 향하는 지점을 구하고, 값의 부호에 따라 좌우와 상하를 보는 표정에도 나눠 적용합니다. |
| `EyeLidRight`, `EyeLidLeft` | 눈 깜빡임은 `InverseLerp(0.75, 0, value)`로 계산하며 `0`에서 완전히 감깁니다. 눈을 크게 뜨는 정도는 `InverseLerp(0.75, 1, value)`로 계산합니다. |
| `EyeSquintRight`, `EyeSquintLeft` | 눈을 가늘게 뜨는 정도입니다. 받은 값을 그대로 씁니다. |
| `PupilDiameterRight`, `PupilDiameterLeft` | 각 눈의 동공 크기입니다. 모듈은 지금까지 받은 값의 최솟값과 최댓값을 기록합니다. 범위의 중간값보다 크면 동공을 확장하고, 작으면 수축합니다. |
| `BrowPinchRight`, `BrowPinchLeft` | 눈썹을 가운데로 모읍니다. |
| `BrowLowererRight`, `BrowLowererLeft` | 눈썹을 내립니다. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | 눈썹 안쪽을 올립니다. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | 눈썹 바깥쪽을 올립니다. |

`PupilDiameterRight`와 `PupilDiameterLeft`는 이전 게임 빌드의 단일 `PupilDilation` 파라미터를 대체합니다. 모듈은 런타임에 범위를 파악하므로 시작 직후에는 입력값이 확장과 수축에 고르게 반영되지 않을 수 있습니다.

## 입, 턱, 혀(Unified Expressions)

OSC 입 추적 모듈(`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`)은 Unified Expressions v2 이름을 각각 하나의 입 표정에 연결합니다. 다음 이름을 인식합니다.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight`, `NeckFlexLeft`는 현재 게임 빌드에서 추가되었습니다.

### 부호에 따라 나뉘는 입 파라미터

일부 파라미터는 양수와 음수를 모두 받는 float 하나로 들어옵니다. 모듈은 부호에 따라 두 Unified Expressions 슬롯 중 하나에 값을 씁니다.

| 파라미터 | 양수로 제어하는 표정 | 음수로 제어하는 표정 |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | 오른쪽 볼 부풀리기 | 오른쪽 볼 안으로 빨아들이기 |
| `CheekPuffSuckLeft` | 왼쪽 볼 부풀리기 | 왼쪽 볼 안으로 빨아들이기 |
| `JawX` | 턱을 오른쪽으로 움직이기 | 턱을 왼쪽으로 움직이기 |
| `JawZ` | 턱을 앞으로 내밀기 | 턱을 뒤로 당기기 |
| `MouthUpperX` | 윗입술을 오른쪽으로 움직이기 | 윗입술을 왼쪽으로 움직이기 |
| `MouthLowerX` | 아랫입술을 오른쪽으로 움직이기 | 아랫입술을 왼쪽으로 움직이기 |
| `TongueX` | 혀를 오른쪽으로 움직이기 | 혀를 왼쪽으로 움직이기 |
| `TongueY` | 혀를 위로 올리기 | 혀를 아래로 내리기 |
| `TongueArchY` | 혀를 위로 굽히기 | 혀를 아래로 굽히기 |
| `TongueShape` | 혀 모양의 양수 방향 | 혀 모양의 음수 방향 |

Animator 파라미터는 부호를 포함한 원래 float 값을 그대로 받습니다. 부호에 따른 분리는 얼굴 추적에서만 일어납니다.

## 데이터 수신 시간 초과

두 모듈은 인식할 수 있는 파라미터를 마지막으로 받은 시각을 기록합니다. 그런 파라미터가 5초 동안 들어오지 않으면 새 데이터가 도착할 때까지 `IsDataAvailable()`이 `false`를 반환합니다. OSC 서버가 실행 중이 아닐 때도 `false`를 반환합니다.

## OSCQuery에 공개되는 파라미터

OSC 서버가 바인딩되면 `OSCAvatarModule.SetupOSCQuery`가 아바타의 모든 파라미터를 `/avatar/parameters/...` 아래에 공개합니다. 현재 눈 추적 모듈이 OSC 모듈이면 `v2/`가 붙은 눈 파라미터(`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` 등)도 추가합니다. 입 추적도 같은 방식으로 처리되며, 아바타의 Animator에 해당 이름이 선언되어 있지 않아도 추가됩니다. 덕분에 아바타 제작자가 모든 표정을 미리 선언하지 않아도 원격 OSCQuery 클라이언트가 표준 `/avatar/parameters/` 채널을 통해 얼굴 추적 데이터를 보낼 수 있습니다.

:::note[public-nightly에 추가 예정]
27002562 빌드(2026-11-29)부터 게임은 `/tracking/face/v1`에서 OSC 메시지 하나로 얼굴 추적 데이터를 받을 수도 있습니다. 메시지의 유일한 인수는 정확히 102바이트인 blob입니다. Unified Expressions 표정마다 1바이트를 쓰며, 0부터 255까지의 값을 0부터 1까지의 범위에 대응시킵니다. OSC 눈 추적 모듈은 처음 26바이트를 읽고 OSC 입 추적 모듈은 나머지 76바이트를 읽습니다. 길이가 102바이트가 아닌 blob은 무시합니다. OSCQuery는 현재 아바타의 이름을 읽기 전용 문자열로 제공하는 `/avatar/name`과 읽기 전용 bool인 `/avatar/avatarfullfacetracking`도 공개합니다. 아바타가 얼굴 추적을 지원하고, 이름에 `v2/`가 붙은 동기화 파라미터가 없으며, OSC 눈 추적 모듈이나 입 추적 모듈이 실행 중이면 이 bool 값이 참입니다. 데이터를 보내는 앱은 이 값을 읽어 blob을 보낼지 `/avatar/parameters/` 채널을 사용할지 결정할 수 있습니다.
:::
