---
title: "Animator 파라미터"
description: "ChilloutVR이 아바타 Animator에서 읽거나 쓰는 파라미터를 다룹니다. 핵심 파라미터 25개의 전달 방식, 로컬 전용 접두사 #, 스크립트에서 값을 읽는 방법을 설명합니다."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

게임은 아바타의 Animator에서 `AvatarDefinitions.CoreParameter`에 나열된 파라미터 25개를 제어합니다. 이름과 유형을 맞춰 선언하면 게임이 값을 써 줍니다. 스크립트, OSC, AAS 메뉴에서는 이 값을 쓸 수 없습니다. 다른 플레이어의 클라이언트는 내 이동 패킷에서 값을 받거나 자체적으로 계산합니다. 그 밖의 파라미터는 [Advanced Avatar Settings](/avatars/aas-bookkeeping/)를 통해 동기화됩니다.

## 핵심 파라미터

핵심 파라미터 25개는 모든 외부 설정 경로에서 읽기 전용입니다. 자세한 내용은 [파라미터 설정 경로](/avatars/parameter-setters/)를 참고하세요. 게임 자체는 `AvatarAnimatorManager`에서 유형별로 정의된 속성을 통해 값을 씁니다.

| 이름 | 유형 | 다른 플레이어에게 전달되는 방식 | 설명 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 이동 패킷 | 좌우 이동 입력입니다. 로컬 플레이어에서는 입력값에 달리기 배율을 곱한 후 월드의 달리기 배율로 나눕니다. 그래서 걸을 때는 `1.0`보다 작고 달릴 때는 `1.0`에 도달합니다. |
| `MovementY` | `float` | 이동 패킷 | 앞뒤 이동 입력입니다. 같은 방식으로 배율을 적용합니다. |
| `Grounded` | `bool` | 이동 플래그 | 땅에 닿아 있거나, 수영 중이거나, 앉아 있거나, 일시 정지 상태이면 참입니다. |
| `Crouching` | `bool` | 이동 플래그 | 웅크린 상태인지 나타냅니다. |
| `Prone` | `bool` | 이동 플래그 | 엎드린 상태인지 나타냅니다. |
| `Flying` | `bool` | 이동 플래그 | 비행 중이거나 무중력 조작을 사용 중이면 참입니다. |
| `Sitting` | `bool` | 이동 플래그 | 좌석에 앉아 있으면 참입니다. |
| `Swimming` | `bool` | 이동 플래그 | 컨트롤러가 수영 애니메이션을 사용 중이면 참입니다. |
| `GestureLeft` | `float` | 이동 패킷 | 왼손 손동작입니다. [손동작](/avatars/hand-gestures/)을 참고하세요. |
| `GestureRight` | `float` | 이동 패킷 | 오른손 손동작입니다. |
| `GestureLeftIdx` | `int` | 수신 측에서 계산 | `Mathf.RoundToInt(GestureLeft)`의 결과입니다. `GestureLeft`에 값을 쓸 때마다 함께 갱신됩니다. |
| `GestureRightIdx` | `int` | 수신 측에서 계산 | 오른손에도 같은 방식으로 적용됩니다. |
| `Toggle` | `int` | 이동 패킷(바이트) | 선택된 토글 상태이며 범위는 `0`부터 `7`까지입니다. |
| `Emote` | `int` | 이동 패킷(바이트) | `0`이면 재생하지 않고, `1`부터 `8`까지는 `Emote1`부터 `Emote8`까지 재생합니다. 로컬 플레이어에서는 0.1초 뒤에 `0`으로 돌아갑니다. |
| `CancelEmote` | `bool` | 이동 플래그 | 이모트를 멈춰야 할 때 설정됩니다. 원격 아바타에서는 플레이어가 움직일 때도 설정됩니다. |
| `AFK` | `bool` | 이동 플래그 | VR AFK 감지가 켜진 상태에서 헤드셋을 벗었거나 AFK 토글을 켰으면 참입니다. |
| `IsLocal` | `bool` | 수신 측에서 계산 | 로컬 아바타에서는 `true`, 모든 원격 아바타에서는 `false`입니다. |
| `IsFriend` | `bool` | 수신 측에서 계산 | 아바타를 보는 플레이어와 사용하는 플레이어가 친구인지 나타냅니다. 로컬 아바타에서는 항상 `false`입니다. |
| `DistanceTo` | `float` | 수신 측에서 계산 | 로컬 플레이어에서 이 아바타까지의 거리입니다(미터 단위). 로컬 아바타에서는 `0`입니다. |
| `VisemeIdx` | `int` | 수신 측에서 계산 | 수신 클라이언트의 립싱크에서 계산한 현재 비짐입니다. 범위는 `0`부터 `14`까지입니다. |
| `VisemeLoudness` | `float` | 수신 측에서 계산 | 비짐의 음량입니다. 비짐 립싱크 모드에서 비짐이 `0`(무음)이면 `1 - peak`이므로, 말할 때 값이 커지는 커브가 필요하면 값을 반전하세요. 단일 블렌드셰이프 모드와 턱 본 모드에서는 가중치를 그대로 사용합니다. |
| `VelocityX` | `float` | 수신 측에서 계산 | 월드 좌표계의 X축 속도입니다. 로컬 아바타는 컨트롤러의 속도를, 원격 아바타는 네트워크로 받은 루트의 속도를 사용합니다. |
| `VelocityY` | `float` | 수신 측에서 계산 | 월드 좌표계의 Y축(수직) 속도입니다. |
| `VelocityZ` | `float` | 수신 측에서 계산 | 월드 좌표계의 Z축 속도입니다. |
| `IsAnimatorEnabled` | `bool` | 수신 측에서 계산 | 원격 아바타가 로드되면 `true`, 시야 밖에 있거나 거리 또는 등급 기준으로 컬링되는 동안에는 `false`입니다. 로컬 아바타에서는 게임이 이 값을 쓰지 않으므로 기본값을 `true`로 설정하세요. |

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 게임은 모든 핵심 값을 별도로 보관합니다. 아바타를 설정할 때, 클립 오버라이드(앉기 또는 사망 애니메이션)를 적용한 직후, 원격 아바타의 휴머노이드 아바타를 교체할 때, 숨겨진 원격 아바타가 다시 보일 때 보관한 값을 Animator에 씁니다. 이때 컨트롤러의 핵심 파라미터 기본값은 덮어씁니다. 보관되는 초기값은 `IsAnimatorEnabled`가 `true`, `DistanceTo`가 `-1`입니다. 따라서 이제 로컬 아바타도 설정할 때 `IsAnimatorEnabled`가 `true`로 기록되므로 위 표에서 권장한 컨트롤러 기본값에 의존하지 않습니다.
:::

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터는 컨트롤러에 선언하지 않아도 `GestureLeftIdx`와 `GestureRightIdx`를 추적하므로 Lua의 `Player.Core`에서 두 값을 항상 읽을 수 있습니다. 원격 아바타는 착용자가 보낸 플래그를 적용하는 대신 매 프레임 직접 `CancelEmote`를 계산합니다. 이모트가 재생 중이고 이동 입력이 있으며 전투 사망 애니메이션 재생 중이 아닐 때만 `true`, 그 외에는 `false`로 설정합니다. 숨겨진 원격 아바타가 다시 표시될 때와 사망 애니메이션이 시작되거나 끝날 때는 게임이 다음 프레임 갱신까지 이 값을 `true`로 강제합니다.
:::

### 달라진 점

`Swimming`, `AFK`, `IsAnimatorEnabled`는 이제 핵심 파라미터입니다. 이전 게임 빌드에서 `Swimming`과 `AFK`는 값을 쓸 수 있는 로컬 전용 파라미터였습니다. 이제는 읽기 전용이며 이동 플래그를 통해 다른 플레이어에게 전달됩니다. `IsAnimatorEnabled`는 새로 추가된 파라미터입니다.

## 핵심 값이 다른 플레이어에게 전달되는 방식

이동 패킷에는 `MovementX`, `MovementY`, `GestureLeft`, `GestureRight`가 float로, `Emote`와 `Toggle`이 바이트로 들어갑니다. `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming`, `AFK`는 플래그 비트로 들어갑니다. 원격 클라이언트는 매 프레임 이 값을 자신이 불러온 내 아바타에 씁니다.

나머지 값은 수신 클라이언트가 자신의 상태를 바탕으로 계산합니다. 여기에는 `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z`, `IsAnimatorEnabled`가 포함됩니다.

전투 사망 애니메이션은 예외입니다. 원격 아바타는 이 애니메이션이 끝날 때까지 패킷의 `Grounded`와 `Emote`를 적용하지 않습니다.

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터는 이동 패킷에 여전히 `CancelEmote` 비트를 넣어 보내지만 수신 클라이언트는 이를 적용하지 않습니다. 각 수신 클라이언트가 이모트 재생 여부와 이동 여부를 보고 `CancelEmote`를 직접 계산하므로, 이 값도 위에서 설명한 자체 계산 값에 해당합니다.
:::

## 로컬 전용 접두사 `#`

이름이 `#`으로 시작하는 파라미터는 로컬에서만 사용됩니다.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

로컬 파라미터와 `Trigger` 파라미터는 동기화되지 않으며 AAS 비트 한도도 사용하지 않습니다. 메뉴 상태, 디버그 토글처럼 내 클라이언트에만 남겨 둘 파라미터의 이름은 `#`으로 시작하세요.

## 그 밖의 파라미터는 AAS로 동기화

로컬 전용 파라미터, 트리거, 핵심 파라미터, 애니메이션 커브가 제어하는 파라미터를 제외하면 Advanced Avatar Settings를 통해 동기화할 수 있습니다. `CVRAvatar`에서 Advanced Avatar Settings(`avatarUsesAdvancedSettings`)를 켜야 하며, 파라미터는 3200비트 한도 안에 들어가야 합니다. 자세한 내용은 [AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)을 참고하세요.

## 스크립트에서 값 읽기

Lua 스크립트에서는 `Player.Core`로 일부 값을 읽을 수 있습니다([PlayerAPI](/lua/api/player-api#core-parameters) 참고). 해당 파라미터는 `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `AFK`입니다.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled`, `VelocityX/Y/Z`는 `Player.Core`에 없습니다. 아바타에 해당 파라미터를 선언했다면 `Avatar.GetParameterAsBool`이나 `GetParameterAsFloat`로 아바타에서 직접 읽으세요.
