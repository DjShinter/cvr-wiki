---
title: "콘텐츠 제한"
description: "현재 게임 빌드가 아바타, 프롭, 월드를 로드할 때 적용하는 고정 제한과 한도 초과 시 동작을 설명합니다."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

게임은 아바타, 프롭, 월드를 표시하기 전에 콘텐츠 필터로 허용되지 않는 컴포넌트를 제거하고 고정 한도를 적용합니다. 에디터에서는 동작하지만 게임에서 한도에 걸리는 구성을 피하려면 콘텐츠 유형별 제한을 확인합니다.

이 문서의 제한은 2026.4.0 정식 빌드(public, 빌드 27217636)와 같은 버전의 스크립팅 빌드(public-scripting, 빌드 27217775)를 기준으로 합니다. 콘텐츠마다 사용할 수 있는 컴포넌트 목록은 [허용 컴포넌트](/cck/allowed-components)에 나와 있습니다.

## 필터의 제한 적용 방식 [#how-the-filter-applies-limits]

필터(`ABI_RC.Core.Util.ContentFiltering.ContentFilter`)는 Unity의 `GetComponentsInChildren` 순서로 콘텐츠 루트 아래의 모든 컴포넌트를 검사합니다. 비활성 오브젝트도 포함합니다. 검사에 실패한 컴포넌트와 같은 GameObject에서 `[RequireComponent]`로 해당 컴포넌트를 요구하는 컴포넌트는 모두 제거합니다. 개수 한도에 도달하면 이 순서에서 앞에 있는 컴포넌트가 남고 뒤에 있는 컴포넌트가 제거되므로, 계층이 깊거나 순서가 늦은 자식 오브젝트의 소스가 사라집니다.

아바타와 프롭은 번들의 프리팹을 준비할 때 한 번, 복사본을 생성할 때마다 한 번 더 필터링합니다. 월드는 씬을 로드할 때 두 단계를 함께 처리합니다. 복사본마다 하는 작업인 머티리얼 인스턴스 생성과 개수 제한 검사는 여러 프레임으로 나누며, 진행 중인 모든 로드가 프레임당 3ms의 예산을 공유합니다. 실험 설정에서 콘텐츠 필터 자세한 로깅을 켜면 제거한 컴포넌트와 이유가 모두 로그에 기록되므로 게임에서 컴포넌트가 사라진 이유를 빠르게 확인할 수 있습니다.

## 아바타 제한 [#avatars]

| 제한 항목 | 값 | 초과 시 동작 |
|-------|-------|----------------------|
| 오디오 소스 | 아바타당 100개 | 101번째 `AudioSource`부터 모두 제거합니다. |
| 오디오 필터 | 아바타당 100개 | Unity 오디오 필터 컴포넌트 6종과 `SteamAudioSource`를 합산하며 초과분은 제거합니다. |
| 활성 포인터와 트리거 | 로컬 아바타 256개, 원격 아바타 64개 | 해당 아바타에서 가장 먼저 등록된 항목을 제거해 자리를 확보합니다. [포인터와 트리거](#pointers-and-triggers)에 자세한 내용이 나와 있습니다. |
| 카메라 | Target Texture 필수 | Target Texture가 없으면 카메라를 제거합니다. 카메라 깊이는 1부터 99까지로 제한합니다. |
| `RectTransform` | 허용되지 않음 | 허용되지 않는 Transform은 GameObject를 삭제해 제거하므로 자식까지 포함해 GameObject 전체가 삭제됩니다. |
| 레이어 | 게임에서 고정 | 로컬 아바타는 모든 오브젝트를 8번(PlayerLocal), 다른 플레이어의 아바타는 10번(PlayerNetwork)으로 옮깁니다. |
| 태그 | 초기화 | 모든 GameObject를 `Untagged`로 설정합니다. |
| Renderer 정렬 | 기본 정렬 레이어, 순서 최댓값 1 | `sortingLayerID`를 초기화하고 `sortingOrder`를 최대 1로 제한합니다. |
| 트리거가 아닌 콜라이더 | 로컬 아바타의 골반 본 아래 | 해당 콜라이더를 제거합니다. 남은 콜라이더에 `Rigidbody`가 없으면 키네마틱으로 추가합니다. 로컬 아바타의 트리거 콜라이더에는 이 규칙을 적용하지 않습니다. |
| 파티클 충돌 | 2번 레이어(Ignore Raycast)와 충돌하지 않음 | `collidesWith`에서 해당 레이어를 제외하고 `colliderForce`를 최대 1,000,000으로 제한합니다. |
| 스크립트 시작 | 30초 | 스크립팅 빌드에서 아바타의 Lua 스크립트는 `ContentLoadMeta.TaskTimeoutSeconds` 이내에 시작을 마쳐야 합니다. 초과하면 Async Error와 함께 아바타 로드에 실패합니다. |

[FPR Exclusion](/cck/components/fpr-exclusion)과 [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)처럼 로컬 아바타에만 허용되는 컴포넌트는 다른 플레이어가 보는 복사본에서 제거됩니다.

## 프롭 제한 [#props]

| 제한 항목 | 값 | 초과 시 동작 |
|-------|-------|----------------------|
| 오디오 소스 | 프롭당 100개 | 한도를 넘은 `AudioSource` 컴포넌트는 제거됩니다. |
| 오디오 필터 | 프롭당 100개 | 아바타와 같은 방식으로 계산합니다. |
| 동영상 플레이어 | 프롭당 1개 | 첫 번째 [CVR Video Player](/cck/components/cvr-video-player)만 유지합니다. |
| 활성 포인터와 트리거 | 프롭당 64개 | 해당 프롭에서 가장 먼저 등록한 항목을 제거합니다. |
| Canvas | World Space만 허용 | Screen Space Overlay나 Screen Space Camera 모드의 `Canvas`는 GameObject 및 모든 자식과 함께 삭제됩니다. |
| 카메라 | Target Texture 필수 | Target Texture가 없으면 카메라를 제거합니다. 카메라 깊이는 1부터 99까지로 제한합니다. |
| 레이어 | 0, 1, 2, 4, 5, 6, 7, 11, 12 | 그 외의 레이어는 0번(Default)으로 바뀝니다. |
| 태그 | 초기화 | 모든 GameObject를 `Untagged`로 설정합니다. |
| Renderer 정렬 | 기본 정렬 레이어, 순서 최댓값 1 | 아바타와 같습니다. |
| 중첩 콘텐츠 루트 | 허용되지 않음 | 루트의 [CVR Spawnable](/cck/components/cvr-spawnable)은 프롭 자체입니다. 프롭 안의 두 번째 `CVRSpawnable`이나 `CVRAvatar`는 제거됩니다. |
| [CVR Interactable](/cck/components/cvr-interactable) | 프롭 트리거만 | 프롭에서 허용하지 않는 트리거를 제거하고, 모든 액션을 Local Not Networked로 바꾸며, Spawn Object 작업을 제거합니다. |
| 로컬 전용 Lua 스크립트 | 소환자만 | Local Only가 설정된 `CVRLuaClientBehaviour`는 프롭을 소환한 플레이어를 제외한 모든 클라이언트에서 제거됩니다. |
| 파티클 충돌 | 아바타와 동일 | 2번 레이어를 제외하고 `colliderForce`를 최대 1,000,000으로 제한합니다. |
| 스크립트 시작 | 30초 | 아바타와 같으며 프롭 로드에 실패하면 Async Error가 표시됩니다. |

프롭에 허용되는 레이어는 Default(0), TransparentFX(1), Ignore Raycast(2), Water(4), UI(5), PassPlayer(6), BlockPlayer(7), MirrorReflection(11), CameraOnly(12)입니다.

## 월드 제한 [#worlds]

| 제한 항목 | 값 | 초과 시 동작 |
|-------|-------|----------------------|
| 오디오 소스, 오디오 필터, 동영상 플레이어 | 한도 없음 | 월드 프로필에는 개수 제한이 없습니다. |
| 활성 포인터와 트리거 | 4096개 중 남은 수 | 월드에는 별도의 콘텐츠별 한도가 없으며, 모든 아바타 및 프롭과 씬 전체 한도를 공유합니다. |
| 예약 레이어 | 9, 13, 14, 15 | PlayerClone(9번), CVR 예약 레이어 두 개(13번, 14번), UIInternal(15번)의 오브젝트는 0번 레이어로 이동합니다. `Terrain`의 나무 프리팹에도 같은 규칙을 적용합니다. |
| 태그 | 초기화 | 모든 GameObject를 `Untagged`로 설정합니다. |
| 카메라 | 깊이 1부터 99까지 | 깊이를 지정 범위로 제한합니다. Target Texture가 없는 카메라는 유지하되 비활성화합니다. |
| `CVRWorld` | 정확히 하나 필요 | 씬에 [CVR World](/cck/components/cvr-world)가 없으면 로드에 실패합니다. |
| LOD 바이어스 | 시야각 60도에서 2 | 월드를 로드할 때마다 활성 카메라의 시야각에 맞춰 `2 * tan(fov / 2) / tan(30)`으로 설정합니다. |

## 포인터와 트리거 [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer)와 트리거 컴포넌트는 더 이상 Unity 콜라이더를 사용하지 않습니다. 각각 `NAK.Contacts.ContactManager`의 접촉 송신기 또는 수신기로 변환되며, 시스템 용량은 `NAK.Contacts.ContactLimits`에 고정되어 있습니다.

| 제한 항목 | 값 | 초과 시 동작 |
|-------|-------|----------------------|
| 씬 전체의 접촉 요소 | 4096 | 씬 전체 한도에 도달하면 새로 활성화한 포인터와 트리거를 등록하지 않습니다. |
| 로컬 아바타 | 256 | 새 항목을 활성화하면 해당 아바타에서 가장 먼저 등록한 접촉 요소의 등록을 해제합니다. |
| 다른 플레이어의 아바타 | 각각 64개 | 같은 방식으로 가장 오래된 항목을 등록 해제합니다. |
| 프롭당 | 64 | 같은 방식으로 가장 오래된 항목을 등록 해제합니다. |
| 월드 | 별도 한도 없음 | 씬 전체 한도인 4096개만 적용됩니다. |
| 게임이 플레이어에게 추가하는 포인터 | 아바타별 한도에서 제외 | 자동 생성되는 Head, Hand, Finger, Foot, Torso, Mouth 포인터는 플레이어에 속하므로 아바타별 256개 또는 64개 한도에는 포함되지 않지만 씬 전체의 4096개에는 포함됩니다. |
| 트리거당 타입 수 | 16 | 트리거의 허용 타입 목록은 처음 16개만 사용합니다. 허용 포인터 목록을 지정한 경우에는 이 목록이 타입 목록을 대체하며 마찬가지로 처음 16개만 사용합니다. |
| 파티클 포인터 | 각각 접촉 요소 2개 | Particle System의 포인터는 구형 송신기 두 개를 풀에서 사용합니다. 트리거 이벤트마다 진입한 파티클을 최대 2개 사용하며 각 송신기는 10프레임 동안 활성 상태로 유지됩니다. |
| 새 충돌 쌍 | 프레임당 512쌍 | 512쌍을 넘는 항목은 해당 프레임에서 수집하지 않습니다. |

활성 상태의 접촉 요소만 개수에 포함합니다. 한도 때문에 등록이 해제된 포인터는 GameObject나 컴포넌트를 껐다 켤 때까지 다시 등록되지 않습니다. 태그는 소문자로 변환해 비교하므로 `Hand`와 `hand`는 일치합니다.

## 렌더링과 텍스처 [#rendering-and-textures]

| 설정 | 값 | 효과 |
|---------|-------|--------|
| 스킨 가중치 | 정점당 본 4개 | 게임에 포함된 두 품질 수준인 Low PC와 High PC 모두 네 개의 스킨 가중치를 사용하므로 다섯 번째부터는 버립니다. |
| 밉맵 스트리밍 | 기본 켜짐 | 그래픽 카드 메모리의 80%를 MB 단위의 텍스처 예산으로 사용합니다. 이 값이 2048MB보다 작으면 스트리밍을 끕니다. 플레이어는 실험 설정에서 이 기능을 끌 수 있습니다. |
| 밉맵 레벨 감소 | 최대 2단계 | 게임의 품질 설정에 따라 텍스처의 밉 레벨을 최대 두 단계까지 낮출 수 있습니다. |
| 이름표 렌더 큐 | 3010 | 이름표 텍스트, 상태 표시판, 채팅 말풍선은 큐 3010에서 렌더링합니다. 더 높은 큐의 머티리얼은 나중에 그려져 이들을 가릴 수 있습니다. |
| 카메라 깊이 | 1부터 99까지 | 모든 콘텐츠 유형의 카메라에 적용합니다. |

밉맵 스트리밍은 Streaming Mipmaps를 켜서 임포트한 텍스처에만 적용됩니다. 스킨 가중치와 밉맵 레벨 감소는 게임의 품질 설정에서 정합니다.

## 플레이어 크기 조절과 월드 경계 [#player-scaling-and-world-bounds]

| 제한 항목 | 값 | 범위를 벗어날 때의 동작 |
|-------|-------|----------------------|
| 사용자가 지정하는 아바타 높이 | 0.2m부터 5m까지 | 제스처와 메뉴로 지정하는 높이는 `UniversalScaling.UserMinHeight`와 `UserMaxHeight` 사이로 제한합니다. |
| 그 밖의 출처에서 지정하는 아바타 높이 | 0.01m부터 10,000m까지 | OSC와 게임 자체에서 설정하는 높이에 `AbsoluteMinHeight`와 `AbsoluteMaxHeight`를 적용합니다. |
| 월드 원점으로부터의 거리 | 50,000m | `CVRTools.MaxWorldBounds`를 적용합니다. 범위를 벗어나는 텔레포트나 이동은 거부하고, 범위 밖의 좌석에 앉거나 플레이어가 범위를 벗어나면 리스폰합니다. |

리스폰 높이는 별도로 검사하며, 자세한 동작은 [CVR World](/cck/components/cvr-world)에 나와 있습니다.

## 콘텐츠를 보는 플레이어가 설정하는 제한 [#limits-viewers-set]

일부 제거 동작은 콘텐츠를 보는 플레이어의 설정에 따라 달라집니다. 플레이어는 콘텐츠 필터에서 친구와 그 외의 플레이어를 구분해 아바타 및 프롭의 오디오, 오디오 필터, 장거리 오디오, 파티클, 카메라, 조명, 콜라이더, 동적 본, 스크립트, 커스텀 셰이더 등을 제거할지 정합니다. 컴포넌트가 속한 범주는 [허용 컴포넌트](/cck/allowed-components)에 나와 있습니다. 장거리 오디오는 Spatial Blend가 1 미만인 오디오 소스입니다.

플레이어는 최대 다운로드 크기도 설정할 수 있습니다. 아바타에만 적용되며 기본값은 꺼짐(0)입니다. 로컬 아바타에는 적용되지 않으며, 한도를 넘은 아바타는 Blocked by Max Size로 표시됩니다.

실험 설정인 Advanced Safety는 아바타와 프롭에 별도 한도를 추가합니다. 기본적으로 꺼져 있으며, 플레이어가 친구에게도 적용하도록 설정하지 않으면 친구의 콘텐츠는 검사하지 않습니다. 각 한도의 기본값은 다음과 같습니다.

| Advanced Safety 제한 | 기본값 |
|-----------------------|---------|
| Transform | 3000 |
| 계층 깊이 | 50 |
| 오디오 소스 | 128 |
| Rigidbody | 32 |
| 제약 조건 | 512 |
| 콜라이더 | 256 |
| Animator | 64 |
| 조명(Not Important 제외) | 2 |
| 파티클 | 1,000,000 |
| 파티클 리본 | 10,000 |
| 메시 | 100 |
| 폴리곤 | 2,000,000 |
| Projector | 20 |

Advanced Safety를 켜면 게임은 파티클 버스트를 최대 10,000개, 파티클 충돌 모양을 256개, 메시 파티클 폴리곤을 100,000개, 머티리얼을 750개, 스프링 조인트 값을 512,000으로도 제한합니다. 계층 깊이가 얕고 활성 상태인 오브젝트의 컴포넌트를 우선 유지하며 나머지는 제거합니다.

## 이전 릴리스 노트의 제한 [#limits-from-older-release-notes]

이전 릴리스에서 발표한 제한 중 일부는 현재 빌드에 없습니다. 2025r181의 아바타 및 프롭당 Renderer 1000개 제한이 사라져 로드 코드와 필터링 코드에서 Renderer 개수를 세지 않습니다. 2022r170의 프롭 RectMask2D 규칙도 사라졌습니다. 이전에는 프롭당 하나만 둘 수 있었고 그 아래 Renderer는 최대 250개였지만, 현재는 프롭과 월드에서 `RectMask2D`를 그대로 허용합니다. 2026r181에 발표한 아바타의 포인터 256개 제한은 로컬 아바타에만 적용되며, 다른 플레이어의 아바타 한도는 64개입니다.

## 관련 문서 [#related]

`Assembly-CSharp.dll`의 관련 타입은 `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling`, `ABI_RC.Core.CVRTools`입니다. 필터링 후 남는 컴포넌트는 [허용 컴포넌트](/cck/allowed-components)에, 스크립트 예산은 [WASM 제한](/wasm/limits)에 나와 있습니다.
