---
title: "Animator 파라미터"
description: "ChilloutVR이 아바타의 Animator에서 읽고 쓰는 파라미터 전체를 다룹니다. 핵심 파라미터 25개의 전달 방식과 로컬 전용 접두사 #, 스크립트에서 값을 읽는 방법을 설명합니다."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

게임이 아바타의 Animator에서 제어하는 핵심 파라미터 25개는 `AvatarDefinitions.CoreParameter`에 정의되어 있습니다. Animator에서 이름과 타입을 맞춰 선언하면 게임이 값을 쓰며, 스크립트나 OSC, AAS 메뉴에서는 이 값을 바꿀 수 없습니다. 다른 플레이어의 클라이언트는 핵심 값을 착용자의 이동 패킷에서 받거나 직접 계산하며, 그 밖의 파라미터는 [고급 아바타 설정(AAS)](/avatars/aas-bookkeeping/)을 통해 동기화됩니다.

## 핵심 파라미터 [#core-parameters]

핵심 파라미터 25개는 모든 외부 [파라미터 설정 경로](/avatars/parameter-setters/)에서 읽기 전용이며, 게임 자체는 `AvatarAnimatorManager`에 타입별로 정의된 속성을 통해 값을 씁니다.

| 이름 | 타입 | 원격 클라이언트의 값 출처 | 설명 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 이동 패킷 | 좌우 이동 입력입니다. 로컬 플레이어의 입력값에 달리기 배율을 곱해 월드의 달리기 배율로 나누므로, 걸을 때는 값이 `1.0`보다 작고 달릴 때는 `1.0`에 도달합니다. |
| `MovementY` | `float` | 이동 패킷 | 전후 이동 입력으로, 좌우 이동과 같은 방식으로 배율을 적용합니다. |
| `Grounded` | `bool` | 이동 플래그 | 지면에 닿아 있거나 수영, 착석, 일시 정지 상태일 때 참입니다. |
| `Crouching` | `bool` | 이동 플래그 | 웅크렸을 때 참입니다. |
| `Prone` | `bool` | 이동 플래그 | 엎드렸을 때 참입니다. |
| `Flying` | `bool` | 이동 플래그 | 비행 중이거나 무중력 조작을 사용할 때 참입니다. |
| `Sitting` | `bool` | 이동 플래그 | 좌석에 앉아 있는 동안 참입니다. |
| `Swimming` | `bool` | 이동 플래그 | 컨트롤러가 수영 애니메이션을 사용하는 동안 참입니다. |
| `GestureLeft` | `float` | 이동 패킷 | 왼손 동작을 나타내며, 값의 의미는 [손동작](/avatars/hand-gestures/)에 나와 있습니다. |
| `GestureRight` | `float` | 이동 패킷 | 오른손 동작을 나타냅니다. |
| `GestureLeftIdx` | `int` | 수신 측에서 계산 | `Mathf.RoundToInt(GestureLeft)`의 결과로, `GestureLeft`에 값을 쓸 때마다 함께 갱신됩니다. |
| `GestureRightIdx` | `int` | 수신 측에서 계산 | 왼손과 같은 방식으로 오른손 값을 반올림합니다. |
| `Toggle` | `int` | 이동 패킷(바이트) | 선택된 토글 상태를 `0`부터 `7`까지의 값으로 나타냅니다. |
| `Emote` | `int` | 이동 패킷(바이트) | `0`은 재생할 이모트가 없음을 뜻하며, `1`부터 `8`까지는 각각 `Emote1`부터 `Emote8`까지를 재생합니다. 로컬 플레이어의 값은 0.1초 뒤 `0`으로 돌아갑니다. |
| `CancelEmote` | `bool` | 이동 플래그 | 이모트를 중단해야 할 때 설정되며, 원격 아바타에서는 착용자가 움직일 때마다 설정됩니다. |
| `AFK` | `bool` | 이동 플래그 | VR AFK 감지가 켜진 상태에서 헤드셋을 벗었거나, AFK 토글을 켰으면 참입니다. |
| `IsLocal` | `bool` | 수신 측에서 계산 | 아바타가 로컬이면 `true`, 원격이면 항상 `false`입니다. |
| `IsFriend` | `bool` | 수신 측에서 계산 | 아바타를 보는 플레이어와 착용자가 친구인지 나타내며, 로컬 아바타에서는 항상 `false`입니다. |
| `DistanceTo` | `float` | 수신 측에서 계산 | 로컬 플레이어와 해당 아바타 사이의 거리를 미터 단위로 나타내며, 로컬 아바타의 값은 `0`입니다. |
| `VisemeIdx` | `int` | 수신 측에서 계산 | 수신 클라이언트가 자체 립싱크로 구한 현재 비짐의 인덱스로, 범위는 `0`부터 `14`까지입니다. |
| `VisemeLoudness` | `float` | 수신 측에서 계산 | 비짐의 음량입니다. 비짐 립싱크 모드에서는 비짐이 `0`(무음)일 때 값이 `1 - peak`이므로, 발화에 따라 값이 커지는 커브가 필요하면 값을 반전합니다. 단일 블렌드셰이프와 턱 본 모드에서는 가중치를 그대로 사용합니다. |
| `VelocityX` | `float` | 수신 측에서 계산 | 월드 좌표계의 X축 속도로, 로컬 아바타에서는 컨트롤러의 속도를, 원격 아바타에서는 네트워크로 받은 루트의 속도를 사용합니다. |
| `VelocityY` | `float` | 수신 측에서 계산 | 월드 좌표계에서 수직 방향인 Y축의 속도 |
| `VelocityZ` | `float` | 수신 측에서 계산 | 월드 좌표계에서 Z축 방향의 속도 |
| `IsAnimatorEnabled` | `bool` | 수신 측에서 계산 | 원격 아바타가 로드되면 `true`이며, 시야를 벗어나거나 거리 또는 등급 기준으로 컬링되는 동안에는 `false`입니다. 로컬 아바타에는 게임이 이 값을 쓰지 않으므로 기본값을 `true`로 설정합니다. |

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 게임은 모든 핵심 값을 별도로 보관하고, 아바타를 설정할 때나 클립 오버라이드(착석 또는 사망 애니메이션)를 적용한 직후에 이 값으로 Animator 컨트롤러의 기본값을 덮어씁니다. 원격 아바타의 휴머노이드 아바타를 교체하거나 숨겨진 원격 아바타를 다시 표시할 때도 저장해 둔 값을 씁니다. 게임이 처음 보관하는 값은 `IsAnimatorEnabled`가 `true`, `DistanceTo`가 `-1`이므로, 이제 로컬 아바타도 설정할 때 `IsAnimatorEnabled`가 `true`로 기록되며 위 표에서 권장한 컨트롤러 기본값에 의존하지 않습니다.
:::

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 게임은 컨트롤러에 선언하지 않은 `GestureLeftIdx`와 `GestureRightIdx`도 추적하므로 Lua의 `Player.Core`에서 두 값을 항상 읽을 수 있습니다. 원격 아바타의 `CancelEmote`에는 착용자의 플래그를 적용하지 않고, 수신 클라이언트가 매 프레임 값을 계산합니다. 이모트가 재생 중인 상태에서 이동 입력이 있을 때만 `true`를 쓰며, 전투 사망 애니메이션이 재생 중이거나 이 조건을 충족하지 않으면 `false`를 씁니다. 숨겼던 원격 아바타를 다시 표시하거나 사망 애니메이션을 시작 또는 종료할 때는 프레임 갱신이 다시 실행될 때까지 게임이 이 값을 `true`로 강제합니다.
:::

### 핵심 파라미터 변경 사항 [#what-changed]

`Swimming`, `AFK`, `IsAnimatorEnabled`가 핵심 파라미터에 포함되었습니다. 이전 빌드에서는 `Swimming`과 `AFK`에 값을 쓸 수 있었고 로컬에만 적용됐지만, 이제는 읽기 전용이며 이동 플래그로 다른 플레이어에게 전달됩니다. `IsAnimatorEnabled`는 새로 추가된 파라미터입니다.

## 핵심 값의 전달과 계산 [#how-core-values-reach-other-players]

이동 패킷은 `MovementX`, `MovementY`, `GestureLeft`, `GestureRight`를 부동 소수점 값으로, `Emote`와 `Toggle`을 바이트로, `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming`, `AFK`를 플래그 비트로 전달합니다. 패킷을 받는 클라이언트는 매 프레임 자신이 로드한 착용자의 아바타에 이 값을 씁니다.

나머지 값인 `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z`, `IsAnimatorEnabled`는 수신 클라이언트가 자체 상태를 바탕으로 계산합니다.

원격 아바타에서 전투 사망 애니메이션이 재생 중이면, 재생이 끝날 때까지 이동 패킷의 `Grounded`와 `Emote`를 적용하지 않습니다.

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 이동 패킷에 `CancelEmote` 비트가 계속 포함되더라도 수신 클라이언트는 그 비트를 적용하지 않습니다. 수신 클라이언트마다 이모트 재생 여부와 착용자의 이동 여부에 따라 `CancelEmote`를 계산하므로 이 값도 수신 측 계산에 해당합니다.
:::

## 로컬 전용 접두사 `#` [#local-only--prefix]

파라미터 이름의 첫 글자가 `#`이면 해당 파라미터는 로컬 전용입니다.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

로컬 전용 파라미터와 `Trigger`는 동기화 대상에서 빠지므로 AAS의 동기화 비트 한도를 차지하지 않습니다. 메뉴 상태나 디버그 토글처럼 로컬 클라이언트에만 둘 값은 파라미터 이름 앞에 `#`을 붙입니다.

## 나머지 파라미터의 AAS 동기화 [#everything-else-aas-sync]

로컬 전용 파라미터, 트리거, 핵심 파라미터, 애니메이션 커브로 제어되는 파라미터를 제외한 나머지는 `CVRAvatar`에서 Advanced Avatar Settings(`avatarUsesAdvancedSettings`)를 켰고 3200비트 한도 안에 들어갈 때 동기화됩니다. 한도가 적용되는 방식은 [AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)에 나와 있습니다.

## 스크립트의 파라미터 조회 [#scripting-view]

Lua 스크립트에서 `Player.Core`로 읽을 수 있는 값은 [PlayerAPI](/lua/api/player-api#core-parameters)에 나와 있습니다. 해당 파라미터는 `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `AFK`입니다.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled`, `VelocityX/Y/Z`는 `Player.Core`에서 제공하지 않으므로, 아바타에 해당 파라미터를 선언한 경우에는 `Avatar.GetParameterAsBool` 또는 `GetParameterAsFloat`로 아바타에서 직접 읽습니다.
