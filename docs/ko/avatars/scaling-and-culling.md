---
title: "크기 조절과 컬링"
description: "현재 게임의 범용 아바타 크기 조절 범위와 적용 방식, 레거시 크기 조절 애니메이션, OSC 주소, 원격 아바타 컬링과 네트워크 데이터 조절 방식을 설명합니다."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

제작자가 크기 조절 메뉴를 만들지 않아도 게임에서 모든 아바타의 크기를 바꿀 수 있습니다. 원격 아바타는 보는 플레이어에게 표시할 필요가 없을 때 숨겨지거나 네트워크 데이터가 줄어들 수 있습니다. 이 두 기능에 따라 다른 플레이어의 화면에서 아바타의 루트 스케일과 Animator, 얼굴의 동작이 달라집니다.

## 범용 크기 조절 [#universal-scaling]

범용 크기 조절로 착용자는 어떤 아바타든 높이를 지정할 수 있습니다. 높이는 미터 단위의 눈높이입니다. 게임은 로드 시 [CVR Avatar](/cck/components/cvr-avatar)의 View Position에서 Y 값을 읽어 아바타의 원래 눈높이로 사용하며, 모든 크기는 이를 기준으로 계산합니다. 크기 조절 로직은 `Assembly-CSharp.dll`의 `ABI_RC.Systems.AvatarScaling.UniversalScaling`과 `ABI_RC.Core.Player.PlayerSetup`에 있습니다.

### 조절 범위 [#range]

조절할 수 있는 범위는 요청 출처에 따라 달라집니다.

| 요청 출처 | 범위 | 사용 경로 |
|--------|-------|---------|
| 사용자 | `0.2`m부터 `5`m까지 또는 월드 규칙에서 정한 더 좁은 범위 | Avatar Scale 슬라이더, 크기 조절 제스처, 높이 초기화 액션, 플레이어 페이지의 Copy Height 버튼 |
| 외부 | `0.01`m부터 `10000`m까지, 월드에서 범위를 지정했으면 해당 범위 | OSC `/avatar/eyeheight`와 모드 |
| 월드 | `0.01`m부터 `10000`m까지 | 월드 규칙 |

월드 규칙은 수동 조절을 막거나 사용자 조절 범위를 좁힐 수 있습니다. 이때 하한과 상한은 모두 `0.2`m부터 `5`m까지로 제한됩니다. 월드를 나가면 규칙이 해제되며, 월드가 높이를 지정한 경우에는 착용자가 직접 선택한 높이로 돌아갑니다. 현재 빌드에서는 모드에서만 이 규칙을 설정할 수 있으며 CCK, Lua, WASM에서는 설정할 수 없습니다. 수동 조절이 금지되면 사용자와 OSC의 요청을 모두 무시합니다. 스크립트에서는 Lua `Avatar`의 `GetHeight`나 WASM의 `GetInitialHeight`, `GetCurrentHeight`로 높이를 읽을 수 있지만 설정할 수는 없습니다. 관련 함수는 [CVR 바인딩](/wasm/api/cvr-bindings)에 나와 있습니다.

### 스케일 적용 방식 [#how-the-scale-is-applied]

로컬 클라이언트에서 게임은 매 프레임 아바타 루트의 `localScale`에 값을 씁니다.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale`은 아바타를 업로드할 때의 루트 스케일입니다. 이 값의 Y 성분만 사용하므로 축마다 달랐던 루트 스케일도 범용 크기 조절이 활성 상태인 동안 균일해집니다. 스케일을 변경한 뒤 게임은 캐릭터 콜라이더(최소 `0.05`), 플레이 공간, 휴대용 카메라, 메뉴, 컨트롤러 광선의 크기를 함께 조절합니다.

높이는 네트워크 루트 데이터에 눈높이로 담겨 전달됩니다. 다른 클라이언트도 각자 로드한 아바타 복사본의 눈높이와 루트 스케일을 기준으로 같은 방식으로 적용합니다. 플레이어 캡슐의 높이는 최소 `0.5`m, 반지름은 `height / 6`(최소 `0.05`m)으로 조절합니다. 원격 스케일은 네트워크 IK 리그를 통해 처리되므로 휴머노이드 아바타에만 적용됩니다.

| 설정 키 | 기본값 | 의미 |
|-------------|---------|---------|
| `AvatarHeight` | `0`(저장된 값 없음) | 마지막으로 선택한 높이(미터) |
| `AvatarScalingPersistHeight` | `false` | 아바타를 바꿀 때 높이를 유지합니다. 끄면 각 아바타가 원래 눈높이에서 시작합니다. |
| `AvatarScalingSmooth` | `false` | 높이를 즉시 바꾸지 않고 목표 높이까지 서서히 조절합니다. |
| `GestureAvatarScale` | `2` | VR 크기 조절 제스처를 지정합니다. `0`은 끄기, `1`은 그립, `2`는 그립과 트리거입니다. |
| `GestureAvatarScaleInvert` | `false` | 아바타 크기를 늘리거나 줄이는 손동작을 서로 바꿉니다. |
| `ControlScalingDetectLegacy` | `true` | 아래 설명과 같이 크기 조절 애니메이션을 감지합니다. |

### 레거시 크기 조절 애니메이션 [#legacy-scaling-animations]

예전 아바타에는 메뉴 토글이나 슬라이더로 루트의 `localScale`을 애니메이션해 크기를 바꾸는 경우가 있습니다. 범용 크기 조절과 충돌할 수 있으므로 게임은 이 변경을 감지합니다. 레거시 감지가 켜져 있고 마지막 범용 크기 조절 후 1초가 지난 뒤 게임에서 쓰지 않은 값으로 루트 스케일이 바뀌면 레거시 모드로 전환합니다. 이때 루트 스케일 덮어쓰기를 중단해 애니메이션이 적용되도록 하고, 저장된 높이를 `initialEyeHeight * animatedScale.y / InitialScale.y`로 맞춥니다. 이 높이가 네트워크로 전달되므로 다른 플레이어에게도 애니메이션으로 바뀐 크기가 보입니다.

다음에 슬라이더, 제스처, OSC 중 하나로 크기를 조절하면 범용 크기 조절이 다시 애니메이션을 덮어씁니다. 레거시 감지를 끄면 범용 크기 조절이 계속 적용되어 루트 스케일 애니메이션이 반영되지 않습니다. 아바타 로드 직후 1초 동안도 감지하지 않으므로 기본 상태에서 루트 스케일을 설정하면 게임이 그 값을 덮어씁니다.

### OSC 주소 [#osc-endpoints]

OSC 아바타 모듈에서 크기 조절 값을 공개하며, 읽기 전용 값은 OSCQuery에도 나옵니다. 나머지 OSC 기능은 [OSC 얼굴 추적](/avatars/osc-face-tracking)에 나와 있습니다.

| 주소 | 방향 | 타입 | 의미 |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | 수신 및 송신 | float | 현재 눈높이(미터)입니다. 부동 소수점 값 하나를 보내면 외부 요청으로 높이를 설정합니다. 게임은 높이가 바뀌거나 아바타를 교체한 뒤에 이 값을 보냅니다. |
| `/avatar/eyeheightmin` | 송신 | float | 사용자가 선택할 수 있는 최소 높이 |
| `/avatar/eyeheightmax` | 송신 | float | 사용자가 선택할 수 있는 최대 높이 |
| `/avatar/eyeheightscalingallowed` | 송신 | bool | 월드 규칙이 크기 조절을 금지하면 `false`이며, 이때 `/avatar/eyeheight` 쓰기는 무시됩니다. |

### 아바타 제작 시 설정 [#what-to-do-as-a-creator]

1. [CVR Avatar](/cck/components/cvr-avatar)의 View Position을 눈 위치에 설정합니다. 모든 크기 조절의 기준이므로 시점을 너무 높게 두면 어떤 높이를 선택해도 아바타가 의도보다 작아집니다.
2. 루트 스케일을 애니메이션하는 크기 토글과 슬라이더를 제거합니다. 모든 플레이어가 범용 크기 조절을 사용할 수 있으며, 레거시 감지를 끈 플레이어에게는 애니메이션이 적용되지 않습니다.
3. 아바타 일부분의 크기만 바꾸려면 자식 오브젝트를 애니메이션합니다. 게임은 루트 스케일만 덮어씁니다.

## 원격 아바타 컬링 [#remote-avatar-culling]

각 클라이언트는 원격 플레이어마다 아바타를 렌더링할지와 요청할 네트워크 데이터의 양을 결정합니다. 관련 코드는 `Assembly-CSharp.dll`의 `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem`과 그 안의 `CullingJob`에 있습니다.

### 컬링 판정에 사용하는 카메라 [#cameras-that-count]

게임은 플레이어의 시점(활성 오디오 리스너)과 중요 카메라 최대 8개를 기준으로 원격 플레이어를 검사합니다. 휴대용 카메라와 경로 카메라는 자신을 중요 카메라로 등록하므로 플레이어가 다른 곳을 보더라도 이 카메라로 촬영 중인 아바타는 시야 안에 있는 것으로 처리합니다. 활성 상태이고 켜져 있는 카메라만 판정에 사용하며 거울은 포함하지 않습니다.

원격 플레이어의 루트가 이 카메라 중 하나에서 `3`m 이내에 있거나 카메라의 전방 방향을 기준으로 약 101도 안쪽에 있으면(내적이 `-0.2` 이상) 시야 안에 있는 것으로 판정합니다. 카메라의 절두체가 아닌 넓은 원뿔을 기준으로 검사합니다. 아래에서 사용하는 거리는 판정 대상 중 가장 가까운 카메라까지의 거리입니다.

### 아바타 컬링 조건 [#why-an-avatar-gets-culled]

아바타를 숨기는 기능은 기본으로 꺼져 있습니다. 아래 세 조건은 콘텐츠를 보는 플레이어가 콘텐츠 필터에서 각각 설정하며, 모두 꺼져 있으면 컬링으로 숨겨지는 아바타는 없습니다.

| 조건 | 설정 키 | 기본값 | 규칙 |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, 거리 값은 `ContentFilterBlockAvatarsAtDistanceDistance` | 꺼짐, `10`m | 지정 거리를 넘으면 숨깁니다. 숨겨진 아바타는 경계보다 `0.5`m 안쪽에 들어오면 다시 표시됩니다. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | 꺼짐 | 시야에 없는 동안 숨깁니다. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, 개수는 `ContentFilterBlockAvatarsMaximumLimit` | 꺼짐, `10` | 가까운 아바타부터 지정한 수만큼 표시합니다. 이미 표시 중인 아바타에는 `1.5`m만큼 우선권을 주어 경계에서 깜빡이지 않도록 합니다. |

콘텐츠를 보는 플레이어가 `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`를 켜지 않으면 친구는 거리와 순위 컬링 대상에서 제외되며 순위 한도에도 포함되지 않습니다.

이름표는 별도로 컬링합니다. 해당 플레이어가 시야 안의 `25`m 이내에 있는 동안 이름표를 표시합니다.

### 아바타 컬링 시 동작 [#what-happens-when-an-avatar-is-culled]

1. 컬링이 시작되는 프레임에는 핵심 파라미터 `IsAnimatorEnabled`를 `false`로 설정한 뒤 Animator를 한 번 더 평가합니다. 이 값을 사용해 멈춰도 자연스러운 상태로 전환할 수 있습니다. 자세한 내용은 [Animator 파라미터](/avatars/animator-parameters)에 나와 있습니다.
2. 다음 프레임에는 아바타의 루트 GameObject를 비활성화합니다. Animator는 비활성 상태에서도 상태를 유지합니다.
3. 숨겨진 동안에는 이동 패킷의 핵심 파라미터 적용을 중단하고, 해당 플레이어의 [고급 아바타 설정](/avatars/aas-bookkeeping) 스트림 구독을 해제합니다.
4. 아바타를 다시 표시할 때 루트를 활성화하고 `IsAnimatorEnabled`를 `true`로 돌린 뒤, 버퍼에 보관한 AAS 값을 적용하고 핵심 값을 모두 다시 씁니다. `CancelEmote`는 한 프레임 동안 강제로 켭니다.

루트가 비활성 상태인 동안에는 Animator, Dynamic Bones와 Magica Cloth([동적 물리](/avatars/dynamics) 참고), Unity 제약 조건, 파티클, 오디오 소스, 조명, Lua 스크립트, Custom Render Texture 갱신을 비롯해 GameObject 활성 상태에 의존하는 아바타의 모든 동작이 멈춥니다. 아바타 바깥에서 동작하는 플레이어 음성, 플레이어 캡슐 콜라이더(네트워크로 받은 높이에 맞춰 계속 조절됨), 이름표, 루트 위치, 축소된 데이터량으로 수신하는 네트워크 데이터는 계속 처리됩니다.

아바타가 거리나 순위 기준으로 `ExperimentalDormantAvatarSeconds`(기본값 `60`)보다 오래 숨겨지면 게임은 아바타를 완전히 언로드합니다. 아바타가 범위에 다시 들어올 때 다운로드와 구성을 다시 수행합니다. 시야 컬링만으로는 언로드하지 않습니다.

표시 중인 원격 아바타에는 Unity 자체 컬링도 적용됩니다. 게임은 Animator 컬링 모드를 Cull Update Transforms로 설정하므로 화면 밖에서도 상태 머신은 계속 실행되지만 아바타의 Renderer가 하나도 보이지 않을 때는 본에 값을 쓰지 않습니다.

## 네트워크 IK 관심도 [#network-ik-interest]

아바타 표시 여부와 별개로 각 클라이언트는 원격 플레이어마다 관심도를 게임 서버에 알립니다. 관심도는 판정에 사용하는 가장 가까운 카메라까지의 거리, 아바타 렌더링 여부 및 시야 포함 여부를 기준으로 계산하며, 경계에서 값이 반복적으로 바뀌지 않도록 `0.5`m의 히스테리시스를 적용합니다. 변경된 값은 `0.15`초마다 최대 한 번 전송하며, 서버는 음성 흐름 제어와 비슷하게 관심도에 맞춰 해당 플레이어의 네트워크 IK 패킷 크기와 빈도를 낮춥니다.

얼굴 추적, 눈 추적, 손가락 데이터는 시야에 있는 플레이어에 대해서만 요청합니다. 관심도가 떨어지면 얼굴과 눈 추적, 손가락 순으로 제외하며, 가장 낮은 단계에서는 패킷에 거의 루트 정보만 담고 신체 근육 값의 갱신 빈도를 제한합니다. 숨겨진 아바타에는 별도로 낮은 관심도를 적용합니다. 정확한 거리 단계는 서버 프로토콜에 있으며 `Assembly-CSharp.dll`에 공개되지 않습니다.

관심도가 낮아져 원격 아바타의 얼굴 데이터를 더 이상 받지 않으면 게임은 입 모양 동기화와 눈 움직임 컴포넌트를 비활성화합니다. 해당 플레이어가 다시 가까운 시야 안으로 들어올 때까지 원격 복사본의 비짐, 깜빡임, 눈 움직임, [OSC 얼굴 추적](/avatars/osc-face-tracking) 값은 갱신되지 않습니다. 얼굴 추적 파라미터에 의존하는 효과는 아바타가 보는 플레이어에게서 멀리 떨어져 있거나 그 뒤에 있으면 움직임이 보이지 않는다는 점을 고려합니다.

## 관련 문서 [#related]

`IsAnimatorEnabled`를 비롯한 핵심 값은 [Animator 파라미터](/avatars/animator-parameters)에, 나머지 OSC 기능은 [OSC 얼굴 추적](/avatars/osc-face-tracking)에 나와 있습니다. View Position은 [CVR Avatar](/cck/components/cvr-avatar)에서 설정합니다.
