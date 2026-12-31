---
title: "오버라이드 슬롯과 레이어"
description: "게임에서 이모트, 토글, 착석 애니메이션, 전투 중 사망 애니메이션을 교체하는 클립 이름(Emote1부터 Emote8, ToggleDefault부터 ToggleState7, LocSitting), 퀵 메뉴의 표시 이름과 게임에서 사용하는 Animator 레이어 네 개를 설명합니다."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "b9ef3ab8401c"
---

이모트, 토글 상태 여덟 개, 착석 애니메이션, 전투 중 사망 애니메이션은 모두 [CVR Avatar](/cck/components/cvr-avatar)의 Animation Overrides에 지정한 컨트롤러에서 클립을 교체하는 방식으로 동작합니다. 게임은 오버라이드 컨트롤러의 기반이 되는 컨트롤러에서 클립 이름으로 슬롯을 찾으므로 기본 컨트롤러에 이름이 정확히 일치하는 클립이 있어야 해당 슬롯을 사용할 수 있습니다. CCK의 기본 `AvatarAnimator` 컨트롤러에는 이 클립이 모두 들어 있습니다.

## 컨트롤러 설정 방식 [#how-the-game-sets-up-your-controller]

아바타를 불러오면 게임은 CVR Avatar의 Animation Overrides에 지정한 컨트롤러를 아바타 루트의 `Animator`에 적용합니다. 비워 둔 슬롯에 해당하는 이름의 게임 기본 클립이 있으면 그 클립을 채워 넣습니다. 오버라이드 컨트롤러가 없고 `Animator`에 일반 Animator Controller를 지정했다면 게임이 이를 기본 아바타 컨트롤러로 교체하므로 직접 구성한 레이어가 사라집니다.

루트의 `Animator`에 있는 몇 가지 옵션도 저장한 설정과 관계없이 다음과 같이 설정합니다.

| 옵션 | 값 |
|--------|-------|
| Apply Root Motion | 꺼짐. 클립의 루트 모션으로 플레이어를 이동시킬 수 없습니다. |
| Update Mode | Normal(CCK는 다른 모드로 빌드할 수 없습니다.) |
| Keep Animator State On Disable | 켜짐. 아바타가 숨겨져도 상태와 파라미터가 유지됩니다. |
| Culling Mode | Always Animate. 로컬 아바타와 다른 플레이어의 클라이언트에 있는 복사본에 모두 적용됩니다. |

애니메이션으로 루트 오브젝트 자체(CVR Avatar와 `Animator`가 붙은 GameObject)를 이동하거나 회전시킬 수 없습니다. 로컬 클라이언트에서 게임은 `Animator`가 실행되기 직전에 루트의 로컬 위치와 회전을 저장하고 실행 직후 복원합니다. 게임이 직접 `Animator` 갱신을 강제할 때도 마찬가지입니다. 다른 플레이어의 클라이언트에서는 아바타 루트를 매 프레임 플레이어의 위치와 회전에 맞춥니다. 따라서 루트의 위치나 회전을 애니메이션하는 클립은 화면에 변화가 나타나지 않으므로 아마추어 같은 자식 오브젝트에 애니메이션을 적용합니다. 루트 스케일은 초기화되지 않아 레거시 크기 조절 애니메이션은 계속 감지됩니다([크기 조절과 컬링](/avatars/scaling-and-culling#legacy-scaling-animations) 참조). 2026.6.0 이전에는 게임이 루트를 복원하지 않았습니다.

## 이모트 슬롯 [#emote-slots]

| 슬롯 | 기본 클립 |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, 전투 중 사망 애니메이션에도 사용됩니다(아래 참조). |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

퀵 메뉴의 아바타 액션 페이지에는 버튼 여덟 개가 있는 Emotes 카테고리가 있습니다. 각 버튼에는 해당 슬롯에 넣은 클립 이름이 표시되며, 비워 둔 슬롯에는 위 표의 기본 이름이 표시됩니다. 따라서 클립에 붙인 이름이 그대로 플레이어에게 보입니다. 버튼 이름이 기본 이름 중 하나와 같으면 해당 이모트의 아이콘을 유지하고, 다른 이름이면 커스텀 이모트 아이콘을 표시합니다. 버튼을 누르면 핵심 파라미터 `Emote`에 슬롯 번호가 0.1초 동안 설정되므로 컨트롤러에서 해당 값을 조건으로 상태를 전환해야 합니다([Animator 파라미터](/avatars/animator-parameters/) 참조). 이모트 재생 중에 움직이면 `CancelEmote`가 설정되며 기본 컨트롤러에서는 이 값으로 이모트 재생 상태를 벗어납니다. 데스크톱에서는 숫자 키 1부터 8까지로 같은 이모트 여덟 개를 재생합니다.

## 토글 슬롯 [#toggle-slots]

| 슬롯 | 기본 버튼 이름 | `Toggle` 값 |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

같은 퀵 메뉴 페이지에 버튼 여덟 개가 있는 Toggles 카테고리도 있습니다. 클립을 교체한 토글 슬롯은 해당 클립 이름으로, 나머지는 기본 이름으로 표시됩니다. 버튼을 누르면 핵심 파라미터 `Toggle`에 해당 값이 설정되며 이동 데이터를 통해 다른 플레이어에게도 전달됩니다. 토글 상태는 고급 아바타 설정(AAS)과 별개이며 AAS 동기화 한도를 사용하지 않습니다. 데스크톱에서는 Ctrl 키와 숫자 키 1부터 8까지를 함께 눌러 토글 상태 `0`부터 `7`까지 선택합니다.

## 착석 애니메이션: `LocSitting` [#seat-animations-locsitting]

월드나 프롭의 [CVR Interactable](/cck/components/cvr-interactable)에서 Sit At Position 액션에 Overwrite Sit Animation을 지정하면 게임은 착석 중에 해당 클립을 아바타의 `LocSitting` 슬롯에 넣고, 자리에서 일어나면 아바타에 원래 지정되어 있던 `LocSitting` 클립을 복원합니다. 이 동작은 모든 클라이언트의 아바타 복사본에 적용됩니다. 다른 클라이언트도 플레이어의 착석 상태와 연결된 좌석 정보를 바탕으로 어느 좌석에 앉았는지 알아냅니다. 착석한 상태에서 아바타를 불러오거나 교체해도 좌석의 클립을 다시 적용합니다. 2026.4.0 이전에는 로컬 아바타에만 좌석 애니메이션을 적용했습니다.

## 전투 중 사망 애니메이션: `Emote3` [#combat-death-animation-emote3]

[Combat System](/cck/components/combat-system)이 있는 월드에서 플레이어가 쓰러지면 다른 플레이어에게는 해당 아바타의 사망 애니메이션이 보입니다. 다른 플레이어의 클라이언트는 아바타의 `Emote3` 슬롯을 게임 기본 사망 클립으로 교체해 슬롯 3을 재생하고, Combat System의 Respawn Time이 지나면 원래 `Emote3` 클립을 복원합니다. 재생할 클립은 게임에서 정하며 월드나 아바타에서 지정할 수 없습니다. 로컬 아바타에서는 해당 클립을 재생하지 않습니다. 재생 중에는 다른 클라이언트의 아바타 복사본이 이동 데이터에 담긴 `Grounded`와 `Emote` 값을 무시합니다.

## 게임에서 사용하는 레이어 [#layers-the-game-uses]

| 레이어 이름 | 게임의 동작 |
|------------|----------------------------|
| `Locomotion/Emotes` | 이 레이어에서 재생 중인 클립을 확인해 이모트 재생 여부를 판단합니다. |
| `LeftHand` | 이모트 재생 중에는 가중치를 `0`으로, 재생이 끝나면 `1`로 설정합니다. |
| `RightHand` | `LeftHand`와 동일합니다. |
| `Toggles` | 별도 동작 없음. 기본 컨트롤러에서만 사용하는 이름입니다. |

`Locomotion/Emotes` 레이어에서는 이름에 `Emote`가 들어 있거나 이모트 이름 여덟 개 중 하나와 일치하는 클립을 이모트로 간주합니다. 이모트 이름에는 직접 지정한 오버라이드 클립의 이름과 비워 둔 슬롯의 기본 이름(`Wave`, `Bow` 등)이 포함됩니다. 커스텀 클립도 이 조건을 만족하면 재생 중에 양손 레이어를 꺼서 손동작이 이모트에 영향을 주지 않도록 합니다. 컨트롤러에서 다른 초기 가중치를 지정했더라도 첫 이모트 재생이 끝나면 게임은 양손 레이어의 가중치를 `1`로 유지합니다.

다른 플레이어의 클라이언트에서는 클립을 검사하지 않습니다. 로컬 클라이언트가 이동 데이터에 이모트 재생 여부를 담아 보내면, 수신 측의 아바타 복사본도 같은 방식으로 손 레이어를 전환합니다. 이모트가 끝날 때까지 추적된 포즈를 따라가는 동작을 멈추고 자체 `Animator`에서 이모트를 재생합니다.

`Locomotion/Emotes` 레이어에서 손 레이어를 끄지 않고 클립을 재생하려면 이름에 `Emote`가 들어가지 않고 이모트 이름과도 겹치지 않도록 정합니다. 클립 이름을 바꾸는 과정에서 이 조건을 놓치기 쉬우므로 별도 레이어에 클립을 두는 편이 안전합니다.
