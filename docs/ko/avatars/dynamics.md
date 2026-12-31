---
title: "동적 물리, Dynamic Bones, Magica Cloth와 바람"
description: "현재 게임에서 아바타와 프롭의 보조 움직임을 처리하는 방식과 Dynamic Bones, Magica Cloth 1과 2, 상호 충돌, 바람 영역, 중력 동기화, 텔레포트 시 초기화 및 관련 콘텐츠 필터를 설명합니다."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

보조 움직임은 머리카락, 꼬리, 귀, 치마, 천 등 자연스럽게 흔들리고 출렁이거나 펄럭이는 움직임을 말합니다. ChilloutVR에서는 Dynamic Bones, Magica Cloth 1, Magica Cloth 2의 세 시스템으로 이를 구현합니다. 아바타와 프롭을 로드한 뒤 게임이 어떤 컬링 설정을 덮어쓰는지, 다른 플레이어의 손이 동적 물리 대상과 어떻게 접촉하는지, 바람과 중력이 어떻게 적용되는지, 아바타를 보는 플레이어의 콘텐츠 필터가 무엇을 제거하는지 설명합니다.

## 지원 시스템 [#supported-systems]

세 시스템 모두 CCK에 포함되어 있지 않습니다. Unity Asset Store에서 패키지를 프로젝트로 가져와 컴포넌트를 일반적인 방법으로 사용하며 별도의 CCK 모듈은 없습니다. 게임은 각 시스템을 자체적으로 포함하고 있으며 저장된 컴포넌트를 해당 시스템으로 실행합니다.

| 시스템 | 허용 콘텐츠 | 참고 |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | 아바타, 프롭, 월드 | 게임은 자체 구현을 사용하므로 Asset Store 버전과 세부 동작이 조금 다릅니다. 루트가 여러 개인 컴포넌트에서는 모든 루트에 분포 커브를 적용합니다. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | 아바타, 프롭, 월드 | 메시 천, 본 천, 본 스프링을 모두 사용할 수 있습니다. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` 및 전용 콜라이더) | 아바타, 프롭, 월드 | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager`와 Magica Cloth 1의 바람 컴포넌트는 월드에서만 허용됩니다. |
| Unity `Cloth` | 월드만 | 아바타와 프롭에서는 제거됩니다. |

Magica Cloth 2는 따로 구매해야 하는 유료 에셋입니다. 게임은 원래 어셈블리 이름인 `MagicaClothV2`로 참조하므로 패키지를 그대로 가져오고 어셈블리 정의의 이름을 바꾸지 않습니다. 프로젝트의 Magica Cloth 2를 업데이트하기 전에 릴리스 노트에서 게임에 포함된 버전을 확인합니다.

## 게임에서 강제하는 컬링 설정 [#culling-settings-the-game-enforces]

게임은 아바타나 프롭을 로드할 때 Magica 컴포넌트의 카메라 컬링 설정을 덮어쓰므로 Inspector에 지정한 설정과 실제 동작이 다를 수 있습니다.

| 컴포넌트 | 로컬 아바타 | 그 밖의 복사본(원격 아바타와 모든 프롭) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, 메시 천 | 카메라 컬링 `Off` | 카메라 컬링 `Keep`(숨겨진 동안 일시 정지), 방식은 `ManualRenderer`, 컬링 판정에 천 자체의 소스 Renderer 사용 |
| Magica Cloth 2, 본 천과 본 스프링 | 카메라 컬링 `Off` | 기존 설정 유지 |
| Magica Cloth 1, 모든 천 | 컬링 모드 덮어쓰기 | 메시 천의 컬링 모드는 덮어쓰고 나머지 천은 기존 설정 유지 |

로컬 아바타의 천은 일시 정지하지 않으므로 시선을 돌리거나 거울을 사용할 때도 계속 시뮬레이션됩니다. Magica Cloth 2의 본 천을 기본 컬링 모드인 `AnimatorLinkage`로 두면 아바타의 `Animator`를 따릅니다. 게임은 원격 아바타를 포함한 모든 아바타의 `Animator`를 Always Animate로 설정합니다. Magica에서는 이를 컬링 `Off`로 처리하므로 원격 아바타의 본 천은 Renderer가 하나도 보이지 않아도 계속 시뮬레이션됩니다. 거리, 시야, 등급에 따른 컬링은 여전히 천을 포함한 아바타 전체를 비활성화합니다([크기 조절과 컬링](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled) 참고).

아바타의 경우 게임이 천을 직접 초기화하므로 Magica 자체의 텔레포트 처리도 끕니다. Magica Cloth 2의 `teleportMode`는 none으로 설정하고 Magica Cloth 1의 `ResetAfterTeleport`는 해제합니다. 자세한 내용은 아래 [텔레포트](#teleports)에서 설명합니다.

## 상호 충돌 [#intercollision]

상호 충돌을 이용하면 한 플레이어의 콜라이더로 다른 플레이어의 Dynamic Bones와 Magica Cloth 2를 밀어낼 수 있습니다. 콘텐츠를 보는 플레이어의 Settings > Interactions > Dynamic Bone Interaction 설정만으로 제어하므로 아바타에서 강제로 켜거나 끌 수 없습니다. Magica Cloth 1은 상호 충돌에 참여하지 않습니다.

| 설정(키) | 값 | 기본값 | 제어 범위 |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | 켜짐, 꺼짐 | 켜짐 | 전체 기능을 켜거나 끕니다. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | 로컬 플레이어의 콜라이더가 누구의 동적 물리 대상과 접촉할 수 있는지 지정합니다. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | 로컬 플레이어의 동적 물리 대상과 접촉할 수 있는 콜라이더의 소유자를 지정합니다. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | 다른 두 대상 사이의 충돌입니다. Friends에서는 두 대상 모두 로컬 플레이어의 친구여야 합니다. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | 콜라이더가 속한 휴머노이드 본을 기준으로 공유할 콜라이더를 지정합니다. |

콜라이더의 부모를 최대 20단계까지 거슬러 올라가 가장 가까운 휴머노이드 본으로 콜라이더의 위치를 판별합니다. Hands는 왼손과 오른손 본 아래의 콜라이더를 공유하고 HandAndFingers는 손가락 본 아래의 콜라이더도 포함합니다. Everything은 어느 휴머노이드 본에도 속하지 않는 콜라이더까지 모두 공유합니다.

게임에서 로컬 플레이어 또는 친구에 해당하는 대상으로 직접 취급하는 것은 플레이어의 아바타뿐입니다. 프롭은 소환한 플레이어의 친구 여부에 따라 분류하며, 로컬 플레이어가 직접 소환한 프롭은 로컬 플레이어나 친구 어느 쪽에도 해당하지 않습니다. 따라서 기본값인 Friends에서는 로컬 아바타의 손으로 직접 소환한 프롭의 천을 건드릴 수 없으며, 그러려면 Everyone으로 설정해야 합니다.

### 기본 손 콜라이더 [#default-hand-colliders]

게임은 모든 휴머노이드 아바타에서 손을 사용할 수 있도록 양손 본 아래에 Dynamic Bone 콜라이더와 Magica Cloth 2 캡슐 콜라이더가 없으면 해당 타입의 콜라이더를 추가합니다. 크기는 손 본의 길이를 측정해 정합니다. 손 본 아래에 해당 타입의 콜라이더가 하나라도 있으면 기존 콜라이더를 손 콜라이더로 표시해 사용하고 새로 추가하지 않습니다. 다른 플레이어의 동적 물리 대상이 감지하는 손의 크기를 조절하려면 손 콜라이더를 직접 배치합니다.

### 콜라이더 공유 조건 [#which-colliders-are-shared]

모든 콜라이더가 상호 충돌에 참여하는 것은 아닙니다. Dynamic Bones에서는 `Bound`가 `Inside`이거나 평면 콜라이더이거나 크기가 `0.5`를 넘는 콜라이더를 제외합니다. 크기는 월드 스케일에서 가장 큰 축의 값에 반지름, 두 번째 반지름, 높이 중 가장 큰 값을 곱해 구합니다. Magica Cloth 2의 평면 콜라이더는 공유하지 않습니다.

Dynamic Bone 콜라이더를 공유하지 않으려면 해당 GameObject 이름에 `HandCollider [NIC]`처럼 대괄호로 감싼 `NIC`를 넣습니다. 게임은 콜라이더가 시작될 때 `\[.*NIC.*\]` 패턴을 대소문자까지 구분해 검사하며, 일치하면 해당 콜라이더의 상호 충돌을 끕니다. 같은 아바타의 본에만 계속 영향을 줍니다. Magica Cloth 2 콜라이더에는 이와 같은 이름 태그가 없습니다.

### Magica Cloth 2의 전역 충돌 [#global-collisions-for-magica-cloth-2]

2026.4.0부터 Magica Cloth 2는 허용된 모든 콜라이더를 각 천에 추가하는 방식에서 공유 콜라이더 풀을 이용하는 방식으로 상호 충돌을 처리합니다. 각 천은 기준점으로부터 3m 이내에 기준점이 있는 아바타와 프롭의 콜라이더만 전달받으며, 게임은 약 1초마다 풀을 갱신합니다. 덕분에 Global Interaction을 활성화한 혼잡한 인스턴스에서도 순간적인 끊김을 방지할 수 있습니다. Dynamic Bone의 상호 충돌에는 이런 거리 제한이 없습니다.

## 바람 [#wind]

프롭이나 월드에 Unity의 `WindZone` 또는 Magica Cloth 2의 `MagicaWindZone` 중 하나를 배치하면 Unity 자체의 바람(지형의 나무와 Unity Wind Zone을 참조하는 기타 대상), Magica Cloth 1, Magica Cloth 2, Dynamic Bones에 모두 바람이 붑니다. Magica Cloth 1의 바람 컴포넌트는 월드에서만 동작합니다. 콘텐츠를 로드할 때 게임은 아래 표에 나온 설정에 따라 같은 오브젝트에 다른 시스템의 바람도 추가하므로 시스템마다 하나씩 배치할 필요가 없습니다. Magica로 바람을 만들면 오브젝트의 회전에 맞춰 Unity 바람의 방향도 바뀝니다.

바람을 일으키는 컴포넌트는 프롭과 월드에서만 허용됩니다. 아바타에서는 Unity Wind Zone과 `MagicaWindZone`을 사용할 수 없으므로 자체적으로 머리카락에 바람을 불게 할 수 없습니다. 예전에 있던 Dynamic Bone 바람 설정은 사라졌으며 이제 Dynamic Bones에는 항상 바람이 적용됩니다. 바람을 원하지 않는 플레이어는 Wind Zones 콘텐츠 필터로 프롭의 바람 영역을 제거할 수 있습니다.

| 배치한 컴포넌트 | 변환 모드 | 컴포넌트에서 복사하는 값 | 복사하지 않는 값 |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | 전역 방향성 | Main, Turbulence, Pulse Magnitude, Pulse Frequency. 방향은 오브젝트의 전방입니다. | |
| Unity `WindZone`, Spherical | 구형 방사형 | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. 영역의 반지름은 항상 `10`이며 게임은 Unity 영역 자체의 Radius도 `10`으로 설정합니다. |
| `MagicaWindZone` | 동일한 모드(global, sphere, box 또는 sphere radial) | Main, 난류, 방향 각도, 감쇠, 가산 여부 플래그, 반지름 또는 상자 크기 | 펄스 크기와 빈도 |
| Magica Cloth 1 방향성 바람 | 전역 방향성 | Main, 난류, 빈도, 방향 | 펄스 크기 |
| Magica Cloth 1 영역 바람 | 상자형 방향성 또는 구형 방향성 | Main, 난류, 빈도, 방향, 영역 반지름과 크기 | 감쇠 |

복사하지 않은 값에는 게임의 기본값을 사용합니다. 세기는 `5`(범위는 `0`부터 `30`), 난류는 `1`, 반지름은 `10`, 상자 크기는 각 축에 `10`, 방향 각도는 `0`, 펄스 크기는 `0.5`, 펄스 빈도는 `0.5`이며, 감쇠 커브는 중심의 `1`에서 가장자리의 `0`으로 완만하게 변하고 가산은 사용하지 않습니다. Dynamic Bones는 구형 영역을 반지름과 오브젝트의 X축 스케일을 곱한 크기로 계산하고 상자형 영역은 오브젝트의 로컬 좌표계에서 계산합니다. 따라서 오브젝트의 스케일을 바꾸면 영역의 크기도 바뀝니다.

| 모드 | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| 전역 방향성 | Directional | Global | 방향성 바람 |
| 구형 방향성 | Directional | Sphere | 반지름을 적용한 영역 바람 |
| 상자형 방향성 | Directional | Box | 상자 크기를 적용한 영역 바람 |
| 구형 방사형 | Spherical | Sphere radial | 반지름을 적용한 영역 바람 |

### Dynamic Bones의 바람 합산 방식 [#how-dynamic-bones-combine-zones]

Dynamic Bones는 Magica Cloth 2의 바람 합산 방식을 따릅니다. 게임은 매 프레임 본마다 바람을 샘플링하지 않고 Dynamic Bones 집합마다 한 지점, 즉 해당 아바타 또는 프롭의 본 중심에서 샘플링합니다.

1. 해당 지점에 감지할 수 있는 힘을 가하는 모든 영역을 고려합니다. 전역 영역은 크기가 무한하다고 간주합니다.
2. 가산 영역이 아닌 영역 중 부피가 가장 작은 영역에서 기본 힘을 구합니다. 따라서 월드 전체에 산들바람이 불어도 작은 돌풍 영역 안에서는 돌풍으로 대체됩니다.
3. 가산 영역은 활성화된 순서대로 최대 세 개까지 기본 힘에 힘을 더합니다. 그보다 많은 가산 영역은 무시합니다.

## 중력 [#gravity]

중력 영역이나 월드 중력의 변화도 동적 물리 대상의 변형에 영향을 줍니다. 중력 방향은 네트워크로 전달됩니다. 착용자의 클라이언트에서 플레이어에게 적용하는 중력의 방향을 이동 데이터에 담으면 다른 모든 클라이언트가 각자 로드한 해당 아바타의 Dynamic Bones, Magica Cloth 1, Magica Cloth 2에 그 방향을 적용하므로 누구에게나 머리카락이 같은 방향으로 늘어지는 모습이 보입니다. 중력 영역 자체에 관한 내용은 [Gravity Zone](/cck/components/gravity-zone)에 나와 있습니다.

## 텔레포트 [#teleports]

리스폰처럼 보간 없이 텔레포트하면 착용자와 다른 모든 플레이어의 클라이언트가 해당 아바타의 Dynamic Bones, Magica Cloth 1, Magica Cloth 2를 현재 자세를 유지한 채 초기화합니다. 머리카락이나 천이 맵을 가로질러 늘어나거나 떨리지 않고 즉시 새 위치로 이동합니다. 게임이 아바타에서 Magica 자체의 텔레포트 감지를 끄는 이유도 이 때문입니다.

## Dynamic Bones 비활성화 [#disabling-dynamic-bones]

게임에서 이미 시뮬레이션 중인 `DynamicBone`을 비활성화하면(예를 들어 애니메이션으로 컴포넌트나 해당 GameObject를 껐을 때) 게임은 본의 로컬 위치와 회전을 컴포넌트 설정 시점의 값으로 되돌립니다. 루트 본은 위치를 유지하며 자식이 여러 갈래로 나뉘지 않는 경우에만 원래 회전으로 돌아갑니다. 빌드 27541677(2026-12-20) 이전에는 본이 마지막으로 시뮬레이션한 자세를 유지했습니다.

## 콘텐츠 필터 [#content-filters]

아바타나 프롭을 보는 플레이어의 콘텐츠 필터에 따라 표시 전에 동적 물리 컴포넌트가 제거될 수 있습니다. Settings > Content Filters의 Removables 아래에 있는 각 항목은 Hide, Friends, Show로 설정할 수 있으며, 기본값은 [콘텐츠 필터링](/cck/content-filtering)에 나와 있습니다. 각 필터가 동적 물리 시스템에서 제거하는 대상은 다음과 같습니다.

| 필터 | 제거 대상 |
|--------|---------|
| Bone Dynamics | `DynamicBone`, Magica Cloth 2의 본 천과 본 스프링, Magica Cloth 1의 `MagicaBoneCloth`와 `MagicaBoneSpring` |
| Cloth Dynamics | Magica Cloth 2의 메시 천, Magica Cloth 1의 `MagicaMeshCloth` |
| Bone Dynamics와 Cloth Dynamics 모두 | Magica Cloth 1의 `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider`, Magica Cloth 1과 2의 모든 콜라이더 |
| Wind Zones (프롭만 해당) | Unity `WindZone`과 `MagicaWindZone` 및 게임이 이들을 위해 추가한 바람 |

2026.4.0 이전에는 Bone Dynamics도 필터링했을 때만 Cloth Dynamics 필터가 Magica Cloth 2의 메시 천을 제거했습니다. 이제는 각 필터가 담당하는 천 유형을 독립적으로 제거합니다.

동적 물리가 제거되어도 제대로 보이도록 아바타를 제작합니다. 천을 시뮬레이션할 때만 치마 모양으로 보인다면 해당 기능을 필터링한 플레이어에게는 형태가 깨져 보입니다. 이를 확인하려면 Filter Own Avatar를 켜 둔 상태(기본적으로 켜져 있으며 로컬 아바타에도 필터가 적용됨)에서 Bone Dynamics와 Cloth Dynamics를 Hide로 설정하고 아바타를 다시 로드한 후 거울에서 확인합니다.

## 관련 문서 [#related]

컬링된 원격 아바타의 동적 물리 동작은 [크기 조절과 컬링](/avatars/scaling-and-culling)에서 다룹니다. [CVR Avatar](/cck/components/cvr-avatar)는 루트 컴포넌트이며, Magica Cloth 아래에 포인터를 배치하지 않아야 하는 이유는 [CVR Pointer](/cck/components/cvr-pointer)에서 설명합니다.
