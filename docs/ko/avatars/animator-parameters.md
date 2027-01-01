---
title: "Animator 파라미터"
description: "ChilloutVR의 아바타 Animator 파라미터 전체를 다룹니다: 핵심 25개, 원격 전달, 로컬 접두사 #, 스크립팅."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

게임은 아바타의 Animator에서 25개 파라미터를 제어합니다. 컨트롤러에 해당 이름으로 파라미터를 선언하면 게임이 값을 쓰며, 스크립트와 OSC, Advanced Settings 메뉴에서는 이 값을 바꿀 수 없습니다. 다른 플레이어의 클라이언트는 착용자의 이동 데이터로 값을 받거나 직접 계산하며, 그 밖의 파라미터는 [고급 아바타 설정(AAS)](/avatars/aas-bookkeeping/)을 통해 동기화됩니다.

## 핵심 파라미터 [#core-parameters]

핵심 파라미터 25개는 게임 자체의 쓰기 동작을 제외한 모든 파라미터 설정 경로에서 읽기 전용입니다([파라미터 설정 경로](/avatars/parameter-setters/) 참고). 타입 열은 게임이 쓰는 값의 타입을 나타냅니다. 핵심 파라미터를 다른 타입으로 선언해도 게임은 일반적인 파라미터 쓰기와 같은 방식으로 값을 변환합니다. Int는 반올림하고, Bool은 `0.5` 이상이면 `true`로 설정하며, Trigger는 `0.5` 이상이면 설정하고 미만이면 해제합니다. CCK의 기본 `AvatarAnimator` 컨트롤러는 `Emote`와 `Toggle`을 Float로, `CancelEmote`를 Trigger로 선언합니다.

| 이름 | 타입 | 원격 클라이언트의 값 출처 | 설명 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 이동 데이터 | 좌우 이동 입력입니다. 로컬 플레이어는 입력에 달리기 배율을 곱한 값을 월드의 달리기 배율로 나누므로 걸을 때는 `1.0`보다 작고 달릴 때는 `1.0`에 도달합니다. |
| `MovementY` | `float` | 이동 데이터 | 전진 입력이며 같은 방식으로 배율을 적용합니다. |
| `Grounded` | `bool` | 이동 플래그 | 지면에 닿거나 수영, 착석, 일시 정지 상태인 동안 참입니다. |
| `Crouching` | `bool` | 이동 플래그 | 웅크린 상태 |
| `Prone` | `bool` | 이동 플래그 | 엎드린 상태 |
| `Flying` | `bool` | 이동 플래그 | 비행하거나 무중력 조작을 사용하는 동안 참입니다. |
| `Sitting` | `bool` | 이동 플래그 | 좌석에 앉아 있는 동안 참입니다. |
| `Swimming` | `bool` | 이동 플래그 | 컨트롤러에서 수영 애니메이션을 사용하는 동안 참입니다. |
| `GestureLeft` | `float` | 이동 데이터 | 왼손 동작이며, 자세한 내용은 [손동작](/avatars/hand-gestures/)에 나와 있습니다. |
| `GestureRight` | `float` | 이동 데이터 | 오른손 동작 |
| `GestureLeftIdx` | `int` | 자체 계산 | `GestureLeft`를 가장 가까운 정수로 반올림한 값으로, `GestureLeft`에 값을 쓸 때마다 함께 기록됩니다. |
| `GestureRightIdx` | `int` | 자체 계산 | 오른손에 대해 같은 방식으로 처리합니다. |
| `Toggle` | `int` | 이동 데이터(바이트) | 선택된 토글 상태, `0`부터 `7`까지 |
| `Emote` | `int` | 이동 데이터(바이트) | `0`이면 이모트가 없으며 `1`부터 `8`까지는 각각 `Emote1`부터 `Emote8`까지를 재생합니다. 로컬 플레이어에서는 0.1초 뒤 `0`으로 돌아갑니다. |
| `CancelEmote` | `bool` | 자체 계산 | 이모트 재생을 중단해야 할 때 설정됩니다. 원격 아바타에서는 아래 설명과 같이 매 프레임 계산합니다. |
| `AFK` | `bool` | 이동 플래그 | VR AFK 감지가 켜져 있고 헤드셋을 벗었거나 AFK 토글을 사용하면 참입니다. |
| `IsLocal` | `bool` | 자체 계산 | 로컬 아바타에서는 `true`, 모든 원격 아바타에서는 `false`입니다. |
| `IsFriend` | `bool` | 자체 계산 | 아바타를 보는 플레이어와 착용자가 친구인지 나타냅니다. 로컬 아바타에서는 항상 `false`입니다. |
| `DistanceTo` | `float` | 자체 계산 | 로컬 플레이어에서 해당 아바타까지의 거리(미터)입니다. 로컬 아바타에서는 `0`입니다. |
| `VisemeIdx` | `int` | 자체 계산 | 수신 측에서 자체 립싱크로 구한 현재 비짐의 인덱스(`0`부터 `14`까지) |
| `VisemeLoudness` | `float` | 자체 계산 | 비짐의 음량입니다. 비짐 립싱크 모드에서는 비짐이 `0`(무음)인 동안 `1 - peak`이므로 발화에 반응하는 커브가 필요하면 값을 반전합니다. 단일 블렌드셰이프와 턱 본 모드에서는 가중치를 그대로 사용합니다. |
| `VelocityX` | `float` | 자체 계산 | 월드 좌표계의 X축 속도입니다. 로컬 아바타에서는 컨트롤러의 속도를, 원격 아바타에서는 네트워크로 받은 루트의 속도를 사용합니다. |
| `VelocityY` | `float` | 자체 계산 | 월드 좌표계의 Y축(수직) 속도 |
| `VelocityZ` | `float` | 자체 계산 | 월드 좌표계의 Z축 속도 |
| `IsAnimatorEnabled` | `bool` | 자체 계산 | 아바타 설정 시점부터 `true`입니다. 원격 아바타에서는 게임이 시야 밖이나 거리 또는 등급을 기준으로 아바타를 컬링하는 동안 `false`입니다. |

컨트롤러에 설정한 핵심 파라미터의 기본값에 의존하지 않습니다. 게임은 아바타 설정 시, 착석 또는 사망 애니메이션을 [오버라이드 슬롯](/avatars/override-slots-and-layers/)에 교체 적용한 직후, 아바타를 보는 플레이어의 Dehumanize Remote Avatars 설정으로 휴머노이드 리그를 제거하거나 복원할 때, 숨겨진 원격 아바타를 다시 표시할 때 자체 값으로 덮어씁니다. 설정 시에는 로컬 아바타를 포함한 모든 아바타에서 `IsAnimatorEnabled`가 `true`이며, `DistanceTo`는 첫 갱신 전까지 `-1`입니다. 컨트롤러에 선언하지 않아도 Lua의 `Player.Core`에서는 `GestureLeftIdx`와 `GestureRightIdx`를 제공합니다.

### 핵심 파라미터 변경 사항 [#what-changed]

`Swimming`, `AFK`, `IsAnimatorEnabled`가 핵심 파라미터에 포함되었습니다. 이전 게임 빌드에서는 `Swimming`과 `AFK`에 값을 쓸 수 있었고 로컬에서만 사용했습니다. 이제는 읽기 전용이며 이동 플래그로 다른 플레이어에게 전달됩니다. `IsAnimatorEnabled`는 새로 추가되었습니다.

CCK 4.0.4에서는 아바타 고급 설정의 동기화 비트 수를 계산할 때 `IsAnimatorEnabled`를 제외합니다.

## 핵심 값의 전달과 계산 [#how-core-values-reach-other-players]

착용자의 이동 데이터에는 `MovementX`, `MovementY`, `GestureLeft`, `GestureRight`가 부동 소수점 값으로, `Emote`와 `Toggle`은 바이트로, `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming`, `AFK`는 플래그 비트로 담깁니다. 모든 원격 클라이언트는 매 프레임 해당 아바타에 이 값을 씁니다. 착용자의 `CancelEmote` 값은 적용하지 않고 아래 설명과 같이 직접 계산합니다.

한 가지 예외가 있습니다. 전투 사망 애니메이션이 재생되는 동안 원격 아바타에는 재생이 끝날 때까지 착용자의 이동 데이터에 담긴 `Grounded`와 `Emote`를 적용하지 않습니다.

나머지 값은 수신 클라이언트가 자체 상태를 바탕으로 계산합니다. 해당 파라미터는 `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z`, `IsAnimatorEnabled`입니다.

로컬 아바타의 `CancelEmote`는 이모트 재생 중에 이동 입력을 주면 `true`입니다. 원격 아바타에서는 매 프레임 이모트가 재생 중이고 플레이어의 이동 입력이 있을 때만 `CancelEmote`를 `true`로 설정하며, 전투 사망 애니메이션 재생 중이거나 조건에 맞지 않는 경우에는 `false`로 설정합니다. 숨겨진 원격 아바타를 다시 표시할 때와 사망 애니메이션을 시작하거나 끝낼 때 게임은 다음 정기 갱신까지 이 값을 `true`로 강제합니다. 2026.4.0 이전에는 수신 측에서 이동 데이터에 담긴 착용자의 `CancelEmote` 값을 적용했습니다.

## 로컬 전용 접두사 `#` [#local-only--prefix]

이름이 `#`으로 시작하는 파라미터는 로컬 전용입니다. 로컬 전용 파라미터와 `Trigger` 파라미터는 동기화되지 않으며 AAS의 비트 한도를 전혀 사용하지 않습니다. 메뉴의 상태나 디버그 토글처럼 로컬 클라이언트에만 남겨야 하는 값은 이름에 `#`을 붙입니다.

## 나머지 파라미터의 AAS 동기화 [#everything-else-aas-sync]

로컬 전용 파라미터, 트리거, 핵심 파라미터, 애니메이션 커브로 제어하는 파라미터를 제외한 나머지는 [CVR Avatar](/cck/components/cvr-avatar)의 Advanced Settings 체크박스가 선택되어 있고 3200비트 한도 안에 들어갈 때 AAS로 동기화됩니다. 자세한 내용은 [AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)에 나와 있습니다.

## 스크립트의 파라미터 조회 [#scripting-view]

Lua 스크립트에서는 `Player.Core`로 이 중 일부를 읽을 수 있습니다([PlayerAPI](/lua/api/player-api#core-parameters) 참고). 해당 파라미터는 `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `AFK`입니다.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled`, `VelocityX/Y/Z`는 `Player.Core`에서 제공하지 않습니다. 아바타에 해당 파라미터가 선언되어 있다면 `Avatar.GetParameterAsBool` 또는 `GetParameterAsFloat`로 값을 읽습니다.

WASM 월드 및 프롭 스크립트에서는 모든 플레이어의 아바타 루트 `Animator`에 있는 핵심 파라미터를 읽을 수 있지만 변경할 수는 없습니다. `CVR.Player`의 `GetWornAvatar()`로 아바타를 가져오고 `GetRootObject()`로 루트를 가져온 뒤 `GetComponent<Animator>()`와 `GetFloat`, `GetBool` 또는 `GetInteger`를 호출합니다. 각 단계에서 `null`인지 확인합니다. 아바타가 여전히 로드 중이거나 차단 또는 필터링되었거나 강제로 Lookalike로 표시되었거나 한동안 숨겨진 뒤 언로드되어 해당 클라이언트에 로드되어 있지 않을 수 있습니다. 거리나 아바타를 보는 플레이어의 Max Shown Avatar Limit 설정으로만 숨겨진 플레이어는 [Lookalike](/avatars/lookalikes)로 표시되지만 게임이 아바타를 언로드할 때까지(Unload Hidden Avatars After, 기본 60초) `GetWornAvatar()`로 아바타를 가져올 수 있습니다. Cull Avatars by View로 숨겨진 플레이어의 경우 시야 컬링으로는 언로드하지 않으므로 계속 아바타를 반환합니다. 두 경우 모두 루트가 비활성화되며 아바타를 다시 표시할 때까지 핵심 파라미터의 갱신이 멈춥니다([크기 조절과 컬링](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled) 참고). 플레이어가 아바타를 바꾸거나 숨겨졌던 아바타가 다시 로드되면 Animator가 교체되므로 저장해 둔 참조를 사용하지 말고 다시 조회합니다. 컨트롤러에 선언하지 않은 파라미터는 `0`으로 읽힙니다. 아바타는 스크립트 자체의 콘텐츠가 아니므로 설정자에서 예외가 발생합니다(`... requires Self scope, the target object is ExternalContent.`). 아바타 스크립트에서는 접근 검사를 거치는 모든 호출과 마찬가지로 `GetComponent`와 읽기 접근자에서도 예외가 발생합니다([파라미터 설정 경로](/avatars/parameter-setters/#wasm-scripts) 참고).

다음 월드 또는 프롭 스크립트는 로컬 플레이어가 왼손으로 가리키고 `Grounded`가 참인 동안 매 프레임 로그를 출력합니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

테스트 중 값을 관찰하려면 게임의 전송 포트에 OSC 모니터를 연결합니다. 게임은 핵심 파라미터를 포함해 선언된 모든 파라미터의 값이 바뀔 때마다 OSC로 전송합니다([OSC](/avatars/osc/) 참고).
