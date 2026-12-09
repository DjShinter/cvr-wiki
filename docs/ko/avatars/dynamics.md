---
title: "동적 물리, Dynamic Bones, Magica Cloth와 바람"
description: "현재 게임에서 아바타와 프롭의 보조 움직임을 처리하는 방식과 Dynamic Bones, Magica Cloth 1과 2, 상호 충돌, CVRWindZone 바람, 중력 동기화, 텔레포트 시 초기화, 관련 콘텐츠 필터를 설명합니다."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

머리카락, 꼬리, 귀, 치마, 천처럼 저절로 흔들리거나 출렁이는 움직임을 보조 움직임이라고 합니다. ChilloutVR은 Dynamic Bones, Magica Cloth 1, Magica Cloth 2를 사용합니다. 아바타나 프롭을 로드한 뒤 어떤 컬링 설정을 덮어쓰는지, 다른 플레이어의 손과 어떻게 충돌하는지, 바람과 중력이 어떻게 적용되고 콘텐츠 필터가 무엇을 제거하는지에 따라 실제 동작이 달라집니다.

## 지원 시스템 [#supported-systems]

세 시스템 모두 CCK에 포함되지 않으며 별도 CCK 모듈도 없습니다. Unity Asset Store에서 패키지를 프로젝트로 가져와 컴포넌트를 평소처럼 사용합니다. 게임은 자체 패키지로 직렬화된 컴포넌트를 실행합니다.

| 시스템 | 허용 콘텐츠 | 동작 |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | 아바타, 프롭, 월드 | 게임은 자체 작업 기반 구현인 `Zettai.DbJobsAvatarManager`로 처리합니다. 루트가 여러 개인 컴포넌트는 모든 루트에 분포 커브를 적용합니다. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | 아바타, 프롭, 월드 | CCK 모듈 없이 메시 천, 본 천, 본 스프링을 모두 사용할 수 있습니다. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` 및 전용 콜라이더) | 아바타, 프롭, 월드 | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager`와 Magica Cloth 1 바람 컴포넌트는 월드에서만 허용됩니다. |
| Unity `Cloth` | 월드만 | 아바타와 프롭에서는 제거됩니다. |

Magica Cloth 2는 별도로 구매하는 유료 에셋입니다. 게임은 기본 어셈블리 이름인 `MagicaClothV2`로 참조하므로 패키지를 그대로 가져오고 어셈블리 정의의 이름을 바꾸지 않습니다. 현재 게임 빌드에는 내장된 Magica Cloth 2 버전이 기록되지 않으므로 프로젝트의 패키지를 업데이트하기 전에 릴리스 노트를 확인합니다.

## 게임의 컬링 설정 [#culling-settings-the-game-enforces]

게임은 아바타나 프롭을 로드할 때 Magica 컴포넌트의 카메라 컬링 설정을 덮어쓰므로 Inspector 설정과 실제 동작이 다를 수 있습니다.

| 컴포넌트 | 로컬 아바타 | 그 외의 복사본(원격 아바타와 모든 프롭) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, 메시 천 | 카메라 컬링 `Off` | 카메라 컬링 `Keep`(숨겨진 동안 일시 중지), 방식은 `ManualRenderer`, 컬링 판정에는 천 자체의 소스 Renderer를 사용 |
| Magica Cloth 2, 본 천과 본 스프링 | 카메라 컬링 `Off` | 설정 유지 |
| Magica Cloth 1, 모든 천 | 컬링 모드 덮어쓰기 | 메시 천의 컬링 모드만 덮어쓰고 나머지는 설정 유지 |

로컬 아바타의 천은 시선을 돌리거나 거울을 사용할 때도 시뮬레이션을 계속합니다. Magica Cloth 2 본 천의 기본 컬링 모드인 `AnimatorLinkage`를 사용하면 아바타의 `Animator` 설정을 따릅니다. 게임이 원격 아바타의 Animator에 지정하는 Cull Update Transforms는 `Reset`에 대응하므로, 원격 아바타의 본 천은 해당 Renderer가 하나도 보이지 않을 때 초기화됩니다.

아바타의 천은 게임이 직접 초기화하므로 Magica 자체 텔레포트 처리는 끕니다. Magica Cloth 2의 `teleportMode`는 없음으로 설정하고 Magica Cloth 1의 `ResetAfterTeleport`는 해제합니다. 자세한 동작은 [텔레포트](#teleports)에 나와 있습니다.

## 상호 충돌 [#intercollision]

상호 충돌은 한 플레이어의 콜라이더가 다른 플레이어의 Dynamic Bones나 Magica Cloth 2를 밀어내도록 합니다. `CVRDynamicsManager`가 처리하며 콘텐츠를 보는 플레이어의 설정만 따르므로 아바타에서 강제로 켜거나 끌 수 없습니다. Magica Cloth 1은 상호 충돌에 참여하지 않습니다.

| 설정 키 | 값 | 설정 마이그레이션 후의 값 | 제어 범위 |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | 켜짐, 꺼짐 | 켜짐 | 전체 상호 충돌을 켜거나 끕니다. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | 로컬 플레이어의 콜라이더가 접촉할 수 있는 다른 플레이어의 동적 물리 대상입니다. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | 로컬 플레이어의 동적 물리에 접촉할 수 있는 다른 플레이어의 콜라이더를 지정합니다. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | 다른 두 대상 간의 충돌을 제어합니다. `Friends`이면 두 대상 모두 로컬 플레이어의 친구여야 합니다. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | 콜라이더가 속한 휴머노이드 본에 따라 공유할 콜라이더를 지정합니다. |

콜라이더의 부모를 최대 20단계까지 거슬러 올라가 가장 가까운 휴머노이드 본을 기준으로 위치를 판별합니다. `Hands`는 양손 본 아래의 콜라이더를 공유하며, `HandAndFingers`는 손가락 본도 포함합니다. `Everything`은 휴머노이드 본 아래에 없는 콜라이더까지 모두 공유합니다.

게임에서 로컬 플레이어 또는 친구로 판별하는 대상은 플레이어의 아바타입니다. 프롭은 소환자의 친구 여부로 분류하며, 로컬 플레이어가 소환한 프롭은 로컬 플레이어나 친구 어느 쪽에도 속하지 않습니다. 따라서 기본값인 `Friends`에서는 로컬 아바타의 손이 같은 플레이어가 소환한 프롭의 천에 닿지 않으며, 이런 충돌에는 `Everyone`이 필요합니다.

### 기본 손 콜라이더 [#default-hand-colliders]

게임은 모든 휴머노이드 아바타에서 손을 사용할 수 있도록 각 손 본 아래에 Dynamic Bone 콜라이더나 Magica Cloth 2 캡슐 콜라이더가 없으면 해당 타입을 추가합니다. 크기는 손 본의 길이를 측정해 정합니다. 손 아래에 같은 타입의 콜라이더가 이미 있으면 새로 추가하지 않고 기존 콜라이더를 손 콜라이더로 표시해 사용합니다. 다른 플레이어의 동적 물리에 닿는 손의 크기를 조절하려면 손 콜라이더를 직접 배치합니다.

### 콜라이더 공유 조건 [#which-colliders-are-shared]

Dynamic Bones에서는 `Bound`가 `Inside`이거나 평면 콜라이더이거나 크기가 `0.5`를 넘으면 공유 대상에서 제외합니다. 크기는 월드 스케일에서 가장 큰 축의 값에 반지름, 두 번째 반지름, 높이 중 최댓값을 곱해 구합니다. Magica Cloth 2에서는 평면 콜라이더를 공유하지 않습니다.

Dynamic Bone 콜라이더를 공유하지 않으려면 GameObject 이름에 `HandCollider [NIC]`처럼 대괄호로 묶은 `NIC`를 넣습니다. 게임은 콜라이더가 시작할 때 `\[.*NIC.*\]` 패턴을 대소문자를 구분해 검사하고, 일치하면 해당 콜라이더의 상호 충돌만 끕니다. 이 콜라이더는 같은 아바타의 본에 계속 영향을 줍니다. Magica Cloth 2 콜라이더에는 이런 이름 태그가 없습니다.

### Magica Cloth 2의 전역 충돌 [#global-collisions-for-magica-cloth-2]

2026.4.0부터 Magica Cloth 2의 상호 충돌은 허용된 모든 콜라이더를 천마다 추가하는 대신 공유 콜라이더 풀에서 처리합니다. 각 천은 기준점이 자신의 기준점에서 3m 이내인 아바타와 프롭의 콜라이더만 받으며, 게임은 이 풀을 약 1초마다 갱신합니다. 전역 상호 충돌을 켠 혼잡한 인스턴스에서도 이 방식으로 순간적인 끊김을 줄입니다. Dynamic Bone의 상호 충돌에는 이러한 거리 제한이 없습니다.

## 바람 [#wind]

게임의 모든 바람은 `Assembly-CSharp.dll`의 `ABI.CCK.Components.CVRWindZone` 컴포넌트를 거칩니다. CCK에는 이 컴포넌트가 없으며, 월드나 프롭을 로드할 때 게임이 Unity `WindZone`, Magica Cloth 2의 `MagicaWindZone`, Magica Cloth 1의 바람 컴포넌트가 있는 오브젝트에 `CVRWindZone`을 추가합니다. 기존 설정을 이 컴포넌트로 복사하고 같은 오브젝트에 없는 나머지 바람 컴포넌트를 생성합니다. 바람 영역 하나로 Unity 자체 바람(지형의 나무와 Unity Wind Zone을 읽는 기타 대상), Magica Cloth 1, Magica Cloth 2, Dynamic Bones를 함께 제어합니다.

바람을 일으키는 컴포넌트는 프롭과 월드에서만 허용됩니다. 아바타에서는 Unity Wind Zone과 `MagicaWindZone`, `CVRWindZone`을 모두 사용할 수 없으므로 아바타 자체에서 머리카락에 바람을 일으킬 수 없습니다. 이전 Dynamic Bone 바람 설정은 제거되어 바람이 항상 Dynamic Bones에 적용됩니다. 프롭에서 발생하는 바람을 원하지 않는 경우 바람 영역 콘텐츠 필터로 해당 영역을 제거합니다.

| `CVRWindZone` 필드 | 기본값 | 범위 | 설명 |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | 아래 표에 모드별 대응 관계가 나와 있습니다. |
| `windMain` | `5` | `0`부터 `30`까지 | 바람의 세기 |
| `windTurbulence` | `1` | `0`부터 `1`까지 | |
| `radius` | `10` | | 구형 모드에서 사용합니다. |
| `boxSize` | `(10, 10, 10)` | | 상자형 모드에서 사용합니다. |
| `directionAngleX`, `directionAngleY` | `0` | `-180`부터 `180`까지 | 방향성 모드에서 사용하는 오브젝트 기준 방향 |
| `windPulseMagnitude` | `0.5` | `0`부터 `1`까지 | Unity 바람에 전달합니다. |
| `windPulseFrequency` | `0.5` | `0`부터 `10`까지 | Unity 바람과 Magica Cloth 1에 전달합니다. |
| `attenuation` | `1`에서 `0`으로 완만하게 시작하고 끝나는 커브 | | 중심에서 가장자리로 갈수록 약해지는 정도 |
| `isAddition` | `false` | | 아래 설명에 나오는 가산 바람 영역입니다. |

| 모드 | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `radius`를 사용하는 `MagicaAreaWind` |
| `BoxDirectional` | Directional | Box | `boxSize`를 사용하는 `MagicaAreaWind` |
| `SphereRadial` | Spherical | Sphere radial | `radius`를 사용하는 `MagicaAreaWind` |

기존 컴포넌트를 변환할 때 게임은 Unity Wind Zone의 Directional을 `GlobalDirectional`로, Spherical을 `SphereRadial`로 변환하며 세기, 난류, 두 펄스 값은 유지합니다. `MagicaWindZone`의 모드, 세기, 난류, 방향, 감쇠, 크기, 가산 여부도 그대로 유지합니다. Magica Cloth 1의 방향성 바람은 `GlobalDirectional`로, 영역 바람은 `BoxDirectional` 또는 `SphereDirectional`로 변환합니다. 원본에 없는 값에는 위의 기본값을 사용합니다.

### Dynamic Bones의 바람 합산 방식 [#how-dynamic-bones-combine-zones]

Dynamic Bones는 Magica Cloth 2와 같은 방식으로 바람을 합산합니다. 게임은 매 프레임 본마다 계산하는 대신 Dynamic Bones의 집합마다 한 지점, 즉 해당 아바타나 프롭의 본 중심에서 바람을 샘플링합니다.

1. 해당 지점에 감지 가능한 힘을 가하는 모든 바람 영역을 고려합니다. 전역 영역은 크기가 무한하다고 간주합니다.
2. 가산 영역을 제외한 영역 중 부피가 가장 작은 영역에서 기본 힘을 구합니다. 따라서 월드 전체에 바람이 불어도 작은 돌풍 영역 안에서는 돌풍이 기본 힘이 됩니다.
3. 가산 영역은 활성화된 순서대로 최대 세 개까지 힘을 더합니다. 나머지 가산 영역은 무시합니다.

## 중력 [#gravity]

중력 영역이나 월드 중력의 변화도 동적 물리에 영향을 줍니다. 로컬 클라이언트는 플레이어에게 적용한 중력 방향을 이동 패킷에 담아 보냅니다. 다른 클라이언트는 각자 로드한 해당 아바타의 Dynamic Bones, Magica Cloth 1, Magica Cloth 2에 그 방향을 적용합니다. 인스턴스의 모든 아바타에 대해 각 클라이언트가 다시 중력을 샘플링할 필요가 없으며, 모든 플레이어에게 머리카락이 같은 방향으로 늘어집니다. 영역 자체는 [Gravity Zone](/cck/components/gravity-zone) 문서에 나와 있습니다.

## 텔레포트 [#teleports]

리스폰처럼 보간 없이 텔레포트하면 로컬 클라이언트가 이동 패킷에 포함되는 연속성 카운터를 증가시킵니다. 로컬 및 원격 클라이언트는 모두 현재 자세를 유지한 채 해당 아바타의 Dynamic Bones, Magica Cloth 1, Magica Cloth 2를 초기화합니다. 따라서 머리카락이나 천이 월드를 가로질러 늘어나거나 떨리지 않고 새 위치로 즉시 이동합니다. 게임이 아바타에서 Magica 자체의 텔레포트 감지를 끄는 이유도 이 때문입니다.

## 콘텐츠 필터 [#content-filters]

콘텐츠를 보는 플레이어의 필터는 아바타나 프롭을 표시하기 전에 동적 물리 컴포넌트를 제거할 수 있습니다. 필터와 기본값은 [콘텐츠 필터링](/cck/content-filtering)에 나와 있으며, 각 필터가 동적 물리 시스템에서 제거하는 대상은 다음과 같습니다.

| `Removable` 플래그 | 제거 대상 |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, Magica Cloth 2의 본 천과 본 스프링, Magica Cloth 1의 `MagicaBoneCloth`와 `MagicaBoneSpring` |
| `DynamicMesh` | Magica Cloth 2의 메시 천, Magica Cloth 1의 `MagicaMeshCloth` |
| `DynamicBones`와 `DynamicMesh` 둘 다 | Magica Cloth 1의 `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider`, Magica Cloth 1과 2의 모든 콜라이더 |
| `WindZone` | 프롭의 Unity `WindZone`, `MagicaWindZone`, `CVRWindZone` |

2026.4.0 이전에는 Dynamic Mesh 필터와 Dynamic Bones 필터를 함께 적용해야 Magica Cloth 2의 메시 천이 제거되었습니다. 이제는 각 필터가 담당하는 천 유형을 독립적으로 제거합니다.

동적 물리가 제거되어도 자연스럽게 보이도록 아바타를 제작합니다. 천을 시뮬레이션할 때만 치마 모양이 잡히면 해당 기능을 필터링한 플레이어에게는 모양이 깨져 보입니다.

## 관련 문서 [#related]

컬링된 원격 아바타의 동적 물리 동작은 [크기 조절과 컬링](/avatars/scaling-and-culling)에 나와 있습니다. [CVR Avatar](/cck/components/cvr-avatar)는 아바타의 루트 컴포넌트이며, Magica Cloth 아래에 포인터를 두면 안 되는 이유는 [CVR Pointer](/cck/components/cvr-pointer)에서 설명합니다.
