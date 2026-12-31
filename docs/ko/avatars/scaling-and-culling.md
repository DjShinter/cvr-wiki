---
title: "크기 조절과 컬링"
description: "현재 게임의 범용 아바타 크기 조절 범위와 적용 방식, Generic 아바타, 레거시 크기 조절 애니메이션, 관련 설정과 OSC, 원격 아바타의 컬링과 Lookalike 표시, 언로드 및 네트워크 데이터 전송량 제한을 설명합니다."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "9139927e76e3"
---

제작자가 크기 조절 메뉴를 만들었는지와 관계없이 게임에서 모든 아바타의 크기를 바꿀 수 있습니다. 원격 아바타는 보는 플레이어에게 표시할 필요가 없을 때 숨겨지거나 Lookalike로 대체될 수 있으며, 전송되는 네트워크 데이터도 줄어들 수 있습니다. 다른 플레이어의 화면에서 아바타의 루트 스케일, Animator, 얼굴이 실제로 어떻게 동작하는지는 이 두 기능에 따라 달라집니다.

## 범용 크기 조절 [#universal-scaling]

범용 크기 조절을 사용하면 어떤 아바타를 착용하든 높이를 지정할 수 있습니다. 높이는 미터 단위의 눈높이를 뜻합니다. 업로드한 아바타를 로드할 때 게임은 [CVR Avatar](/cck/components/cvr-avatar)의 View Position에서 Y 값을 읽어 아바타의 원래 눈높이로 사용하며, 모든 크기는 이 값을 기준으로 계산합니다.

### 조절 범위 [#range]

요청 출처에 따라 조절할 수 있는 범위가 달라집니다.

| 요청 출처 | 범위 | 사용 경로 |
|--------|-------|---------|
| 플레이어 | `0.2` m부터 `5` m까지 | Main Menu의 Avatar Height 슬라이더(시작값 `0.25` m), 해당 슬라이더의 초기화 버튼, 크기 조절 손동작, 플레이어 페이지의 Copy Height 버튼 |
| OSC | `0.01` m부터 `10000` m까지 | `/avatar/eyeheight`, [OSC](/avatars/osc/) 참고 |

현재 빌드에서는 월드가 크기 조절을 제한할 수 없습니다. 게임에는 월드별 높이 범위와 수동 크기 조절 허용 여부를 설정할 수 있는 기능이 있으며 OSC에서 각각 `/avatar/eyeheightmin`, `/avatar/eyeheightmax`, `/avatar/eyeheightscalingallowed`로 확인할 수 있습니다. 그러나 CCK, Lua, WASM에서 이 값들을 설정할 방법이 없어 항상 `0.2`, `5`, `true`를 반환합니다. 스크립트에서는 높이를 읽을 수만 있습니다. Lua에서는 `Avatar`의 `GetHeight`를 사용합니다. WASM에서는 `GetInitialHeight()`와 `GetCurrentHeight()`를 사용하며, 두 메서드는 `CVR.Player`에 있습니다. 예를 들어 `LocalPlayer.PlayerObject.GetCurrentHeight()`로 현재 높이를 읽을 수 있습니다([CVR 바인딩](/wasm/api/cvr-bindings) 참고).

VR에서는 양손의 그립을 누른 채(주먹을 쥔 상태로) 양손을 모으거나 벌려 크기를 조절합니다. Invert Scale Gesture가 꺼져 있으면 양손을 모을수록 높이가 커지고 벌릴수록 작아집니다. 메뉴의 해당 설정 도움말에는 반대로 설명되어 있습니다. Avatar Scale Gesture를 Grip + Trigger로 설정했다면 양손의 트리거도 함께 누릅니다. 손동작을 유지하는 동안 양손 사이에 높이가 표시되며, 조절 중 아바타의 원래 높이를 지나면 해당 높이에 맞춰집니다.

### 스케일 적용 방식 [#how-the-scale-is-applied]

로컬 클라이언트에서 게임은 매 프레임 아바타 루트의 스케일을 설정합니다. 업로드한 루트 스케일의 Y 값에 지정한 높이를 원래 눈높이로 나눈 비율을 곱해 세 축에 모두 적용합니다. 루트 스케일의 Y 값만 사용하므로 축마다 스케일이 다르더라도 범용 크기 조절이 활성 상태인 동안은 균일해집니다. 스케일이 바뀌면 게임은 캐릭터 콜라이더(최소 `0.05`), 플레이 공간, 휴대용 카메라, 메뉴, 컨트롤러 광선의 크기를 함께 조절합니다.

다른 플레이어에게는 눈높이가 전달됩니다. 각 클라이언트는 로드한 아바타 복사본의 눈높이와 루트 스케일을 기준으로 같은 방식으로 크기를 조절하며, 플레이어 캡슐의 높이는 최소 `0.5` m로, 반지름은 `height / 6`(최소 `0.05` m)으로 조절합니다.

Generic 아바타도 크기를 조절할 수 있습니다. 다른 플레이어의 클라이언트는 전달받은 눈높이와 아바타의 View Position 높이를 기준으로 Generic 아바타의 루트 스케일을 조절하며, 이는 View Position 높이가 0보다 클 때만 적용됩니다. 네트워크 IK로 자세를 적용하려면 여전히 휴머노이드 아바타가 필요합니다. 로컬 클라이언트에서 아바타의 IK를 구성할 수 없으면(실제로는 `Animator`에 휴머노이드 Avatar가 없는 경우) 해당 클라이언트는 다른 플레이어에게 Generic 아바타로 전달합니다. 다른 클라이언트에서 로드한 복사본에는 네트워크 IK가 적용되지 않으며, 휴머노이드 Lookalike나 대체 모델을 표시할 상황에서는 게임의 Generic 대체 모델이 표시됩니다([Lookalike](/avatars/lookalikes) 참고).

다음 플레이어 설정은 Settings > Interactions > Avatar Scaling에 있습니다.

| 설정(키) | 기본값 | 의미 |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | 켜짐 | 아바타 자체의 크기 조절 애니메이션을 적용할 수 있도록 합니다. 자세한 내용은 아래에 나와 있습니다. |
| Persistent Height (`AvatarScalingPersistHeight`) | 꺼짐 | 아바타를 바꾸거나 게임을 다시 실행해도 지정한 높이를 유지합니다. 끄면 각 아바타가 원래 눈높이에서 시작합니다. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | 꺼짐 | 조절 방향을 반대로 바꾸어 양손을 벌릴 때 높이가 커지도록 합니다. |
| Smooth Scaling (`AvatarScalingSmooth`) | 꺼짐 | 높이를 즉시 바꾸지 않고 목표 높이까지 부드럽게 조절합니다. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip, Grip + Trigger 중에서 선택합니다. |

마지막으로 지정한 높이는 `AvatarHeight`에 저장됩니다(저장된 높이가 없으면 `0`).

### 레거시 크기 조절 애니메이션 [#legacy-scaling-animations]

예전 아바타는 메뉴의 토글이나 슬라이더로 루트 스케일을 애니메이션해 크기를 바꿉니다. 범용 크기 조절과 충돌할 수 있으므로 게임은 루트 스케일의 변화를 감지합니다. Detect Legacy Scaling이 켜져 있고 마지막 범용 크기 조절 후 1초가 넘은 시점에 루트 스케일이 게임에서 쓰지 않은 값으로 바뀌면 레거시 모드로 전환합니다. 이때 루트 스케일 덮어쓰기를 중단해 애니메이션이 적용되도록 하고, 저장된 높이도 애니메이션으로 바뀐 크기에 맞춥니다. 다른 플레이어에게는 이 높이가 전달되므로 애니메이션으로 바뀐 크기가 그대로 보입니다.

다음에 슬라이더, 손동작, OSC 중 하나로 크기를 조절하면 범용 크기 조절이 다시 애니메이션을 덮어씁니다. Detect Legacy Scaling을 끄면 범용 크기 조절이 계속 적용되어 루트 스케일 애니메이션은 아무 효과가 없습니다. 아바타를 로드한 직후 1초 동안도 변화를 감지하지 않으므로 기본 상태에서 루트 스케일을 설정하면 게임이 그 값을 덮어씁니다.

### OSC 주소 [#osc-endpoints]

크기 조절 값은 OSC로 접근할 수 있으며, 읽기 전용 값은 OSCQuery에도 표시됩니다. 나머지 OSC 기능은 [OSC](/avatars/osc/)에 나와 있습니다.

| 주소 | 방향 | 타입 | 의미 |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | 수신 및 송신 | float | 현재 눈높이(미터)입니다. 부동 소수점 값 하나를 보내면 높이가 설정됩니다. 게임은 높이가 바뀔 때마다, 그리고 아바타를 바꾼 직후에 이 값을 보냅니다. |
| `/avatar/eyeheightmin` | 송신 | float | 플레이어가 선택할 수 있는 최소 높이 |
| `/avatar/eyeheightmax` | 송신 | float | 플레이어가 선택할 수 있는 최대 높이 |
| `/avatar/eyeheightscalingallowed` | 송신 | bool | 수동 크기 조절 허용 여부입니다. 현재 빌드에서는 항상 `true`입니다. [조절 범위](#range)를 참고합니다. |

### 아바타 제작 시 설정 [#what-to-do-as-a-creator]

1. [CVR Avatar](/cck/components/cvr-avatar)의 View Position을 눈 위치에 설정합니다. 모든 크기 조절의 기준이므로 시점을 너무 높게 두면 어떤 높이를 선택해도 아바타가 지나치게 작아집니다. Generic 아바타의 경우에도 중요합니다. 다른 플레이어의 클라이언트는 View Position 높이가 0보다 큰 Generic 아바타만 크기를 조절합니다.
2. 루트 스케일을 애니메이션하는 크기 조절 토글과 슬라이더를 제거합니다. 모든 플레이어가 범용 크기 조절을 사용할 수 있으며, Detect Legacy Scaling을 끈 플레이어의 화면에는 이 애니메이션이 반영되지 않습니다.
3. 아바타 일부분에 크기가 변하는 효과를 적용하려면 자식 오브젝트를 애니메이션합니다. 게임은 루트 스케일만 덮어씁니다. 위치와 회전도 마찬가지입니다. 로컬 클라이언트와 다른 모든 플레이어의 클라이언트에서 게임은 `Animator`를 실행한 뒤 루트의 로컬 위치와 회전을 원래대로 되돌리므로, 아마추어 같은 자식 오브젝트만 애니메이션으로 움직일 수 있습니다([오버라이드 슬롯과 레이어](/avatars/override-slots-and-layers) 참고).

테스트할 때는 Avatar Height 슬라이더를 움직이며 거울로 아바타를 확인한 뒤, 두 번째 클라이언트에서 다른 플레이어에게도 같은 크기로 보이는지 확인합니다.

## 원격 아바타 컬링 [#remote-avatar-culling]

각 클라이언트는 원격 플레이어마다 아바타를 렌더링할지, 네트워크 데이터를 얼마나 요청할지 결정합니다.

### 컬링 판정에 사용하는 카메라 [#cameras-that-count]

게임은 모든 원격 플레이어를 로컬 플레이어의 시점과 활성 상태인 휴대용 카메라 및 경로 모드 카메라를 기준으로 검사합니다. 따라서 다른 곳을 보고 있어도 이 카메라에 촬영되는 플레이어는 화면 안에 있는 것으로 처리합니다. 거울이나 월드 및 프롭에 배치된 카메라 등은 판정에 포함되지 않습니다. Cull Avatars by View가 켜져 있으면 시야 밖의 플레이어(아래 시야 판정 기준 참고)는 거울이나 월드 카메라의 화면으로 보더라도 숨겨집니다.

플레이어의 루트가 판정 대상 카메라 중 하나에서 `3` m 이내에 있거나 카메라의 전방 방향으로부터 약 101도 미만의 각도에 있으면(내적이 `-0.2` 이상) 시야 안에 있는 것으로 판정합니다. 카메라의 절두체 대신 넓은 원뿔을 기준으로 검사합니다. 아래에서 사용하는 거리는 판정 대상 중 가장 가까운 카메라까지의 거리입니다.

### 아바타 컬링 조건 [#why-an-avatar-gets-culled]

아래 조건은 아바타를 보는 플레이어가 Settings > Content Filters > Avatar Distance Disabling에서 각각 설정합니다. 세 조건을 모두 끄면 컬링으로 숨겨지는 아바타가 없습니다. 거리 컬링은 기본으로 켜져 있으므로 설정 파일을 새로 만들거나 초기화하면 Disable Avatars at Distance는 켜진 상태로 거리가 `25` m이며 Filter Friends도 켜져 있습니다. 게임은 기본값을 포함해 모든 설정을 저장하므로 2026.6.0 이전부터 설정 파일이 있던 플레이어는 기존 값을 유지합니다. 해당 설정을 한 번도 바꾸지 않은 경우에도 거리 컬링이 꺼져 있고 거리는 `10` m이며 친구는 제외되는 이전 기본값이 유지됩니다. 아래 표에는 현재 게임 빌드의 기본값이 나와 있습니다.

| 조건 | 설정(키) | 기본값 | 규칙 |
|--------|---------------|---------|------|
| 거리 | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), 거리는 Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5`~`50` m)에서 설정 | 켜짐, `25` m | 지정 거리를 넘으면 숨깁니다. 숨겨진 아바타는 경계보다 `0.5` m 안쪽에 들어오면 다시 표시됩니다. |
| 시야 | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | 꺼짐 | 시야에 없는 동안 숨깁니다. |
| 순위 | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), 개수는 Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5`~`50`)에서 설정 | 꺼짐, `10` | 가까운 아바타부터 지정한 개수까지만 표시합니다. 이미 표시 중인 아바타에는 `1.5` m만큼 우선권을 주어 경계에서 깜빡이지 않도록 합니다. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`)는 기본으로 켜져 있으므로 친구도 다른 플레이어와 동일하게 거리와 순위에 따라 숨겨집니다. 아바타를 보는 플레이어가 이 설정을 끄면 친구는 거리와 순위 컬링 대상에서 제외되며, 순위 한도에도 포함되지 않습니다. 예전에 거리 기준으로 임시 아바타를 표시하던 설정은 사라졌으며, 숨겨진 아바타는 Lookalike로 표시됩니다.

이름표는 별도로 컬링합니다. 해당 플레이어가 시야 안에 있고 `25` m 이내에 있는 동안 표시됩니다.

### 아바타 컬링 시 동작 [#what-happens-when-an-avatar-is-culled]

거리나 순위에 따라 아바타가 숨겨진 동안에는 보는 플레이어의 클라이언트가 해당 아바타 대신 [Lookalike](/avatars/lookalikes)나 대체 모델을 표시하고 네트워크 IK로 자세를 적용합니다. 이는 해당 플레이어가 시야 안에 있거나 Cull Avatars by View가 꺼져 있는 동안 적용됩니다. Cull Avatars by View로 숨겨진 플레이어는 아무것도 렌더링되지 않습니다.

1. 아바타가 컬링되는 프레임에서 게임은 핵심 파라미터 `IsAnimatorEnabled`를 `false`로 설정하고 Animator를 이 값으로 한 번 더 평가합니다. 이 파라미터를 사용해 아바타가 멈춰도 자연스러운 상태로 전환할 수 있습니다([Animator 파라미터](/avatars/animator-parameters) 참고).
2. 다음 프레임에서는 아바타의 루트 GameObject가 비활성화되며 그 자리에 Lookalike가 표시됩니다. Animator는 비활성 상태에서도 기존 상태를 유지합니다.
3. 아바타가 숨겨진 동안 클라이언트는 플레이어의 이동 데이터에서 얻은 핵심 파라미터를 적용하지 않으며, 해당 플레이어의 [고급 아바타 설정(AAS)](/avatars/aas-bookkeeping) 값도 더 이상 받지 않습니다.
4. 아바타를 다시 표시할 때는 그 프레임의 네트워크 자세를 적용한 뒤 프레임 끝에서 아바타가 나타나며, Lookalike도 동시에 사라집니다. 루트가 다시 활성화되고 `IsAnimatorEnabled`가 `true`로 돌아오며 최신 AAS 값이 적용됩니다. 모든 핵심 값도 다시 쓰고 `CancelEmote`는 한 프레임 동안 강제로 켭니다.

루트가 비활성 상태이므로 아바타의 Animator, Dynamic Bones와 Magica Cloth([동적 물리](/avatars/dynamics) 참고), Unity 제약 조건, 파티클, 오디오 소스, 조명, Lua 스크립트, Custom Render Texture 갱신을 비롯해 게임 오브젝트가 활성 상태일 때만 실행되는 모든 동작이 멈춥니다. 아바타 외부에서 처리하는 플레이어 음성, 플레이어 캡슐 콜라이더(높이에 맞춰 계속 조절됨), 이름표, 루트 위치, 아바타 대신 표시하는 Lookalike, 네트워크 데이터는 계속 처리됩니다([네트워크 IK 관심도](#network-ik-interest) 참고).

아바타가 거리나 순위에 따라 Unload Hidden Avatars After(Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, 기본값 `60`, `0`이면 로드 상태 유지)에 설정된 시간보다 오래 숨겨지면 게임은 아바타를 완전히 언로드합니다. 아바타가 다시 범위에 들어오면 다운로드하고 새로 구성합니다. 시야 컬링으로는 언로드하지 않습니다. 아바타가 언로드된 동안에도 Lookalike는 계속 표시되며 플레이어가 다시 범위에 들어오면 아바타가 나타날 때까지 이름표에 Queued, Downloading N%, Loading 상태가 표시됩니다. 다시 로드한 아바타는 컴포넌트 구성부터 새로 시작합니다. 세 가지 조건 중 하나라도 충족해 플레이어가 숨겨진 동안에는 아바타 다운로드도 대기하므로 멀리서 접속한 플레이어는 범위에 들어올 때까지 Lookalike로 표시됩니다.

표시 상태인 원격 아바타는 화면에 렌더러가 하나도 보이지 않아도 계속 애니메이션됩니다. 게임은 로컬 아바타와 다른 플레이어의 복사본을 포함해 모든 아바타의 `Animator`를 Always Animate로 설정하므로 상태 머신이 계속 실행되고 본의 값도 계속 갱신됩니다. 게임 자체의 거리, 시야, 순위 컬링으로 아바타 전체가 비활성화될 때만 멈춥니다.

Dehumanize Remote Avatars(같은 설정 메뉴, 기본값 꺼짐)를 켜면 보는 플레이어의 클라이언트는 레이어가 256개 이하, 파라미터가 1024개 이하인 다른 플레이어의 아바타를 네트워크 IK로 움직이는 동안 휴머노이드 리그를 제거합니다. 이모트를 재생하는 동안에는 Animator 상태를 유지한 채 휴머노이드 리그를 복원합니다. 메뉴에는 이모트 재생이 순간적으로 끊기거나 진행 중인 전환이 초기화될 수 있다는 경고가 나옵니다.

## 네트워크 IK 관심도 [#network-ik-interest]

아바타를 숨기는 기능과 별개로, 각 클라이언트는 원격 플레이어가 컬링 판정 대상 카메라에서 멀어질수록 해당 플레이어의 추적 데이터를 적게 받습니다. 아바타가 숨겨져 있거나 시야 밖에 있으면 수신하는 데이터는 더 줄어듭니다. 거리별 정확한 단계는 서버에서 정합니다.

얼굴 추적, 눈 추적, 손가락 데이터는 시야에 있는 플레이어에 대해서만 요청합니다. 관심도가 낮아질수록 얼굴과 눈 추적, 손가락 순으로 데이터를 제외하며, 가장 낮은 단계에서는 거의 루트 정보만 전송하고 신체 데이터의 갱신 빈도를 제한합니다. 숨겨진 플레이어를 Lookalike로 표시하는 경우에는 거리에 따른 일반적인 갱신 빈도로 신체 데이터를 계속 받으며 얼굴, 눈, 손가락 데이터는 받지 않습니다. 숨겨진 아바타에 대한 낮은 관심도는 아무것도 렌더링하지 않는 플레이어(Cull Avatars by View가 켜져 있고 시야 밖에 있는 경우)에게만 적용됩니다.

관심도가 낮아져 원격 아바타의 얼굴 데이터를 더 이상 받지 않으면 게임은 립싱크와 시선 이동을 비활성화합니다. 해당 플레이어가 다시 가까운 시야 안으로 들어올 때까지 원격 아바타 복사본의 비짐, 눈 깜빡임, 시선 이동, [OSC 얼굴 추적](/avatars/osc-face-tracking) 값이 갱신되지 않습니다. 얼굴 추적 파라미터에 의존하는 효과를 만들 때는 아바타가 보는 플레이어에게서 멀리 떨어져 있거나 그 뒤에 있으면 효과의 움직임이 보이지 않는다는 점을 고려합니다.

## 관련 문서 [#related]

[Animator 파라미터](/avatars/animator-parameters)에는 `IsAnimatorEnabled`를 비롯한 핵심 파라미터 목록이 나와 있습니다. 숨겨진 아바타 대신 표시되는 모델은 [Lookalike](/avatars/lookalikes)에, 나머지 OSC 기능은 [OSC](/avatars/osc)에 설명되어 있습니다. View Position은 [CVR Avatar](/cck/components/cvr-avatar)에서 설정합니다.
