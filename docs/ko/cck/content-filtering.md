---
title: "콘텐츠 필터링"
description: "아바타, 프롭, 월드 로드에 적용되는 플레이어 필터, 콘텐츠 차단과 대체 아바타, 셰이더 필터링, 비 SPI 처리, 레거시 보정과 머티리얼 인스턴스 생성을 설명합니다."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

게임은 아바타, 프롭, 월드를 씬에 불러올 때 콘텐츠 필터를 거칩니다. 필터는 허용되지 않거나 콘텐츠를 보는 플레이어가 끈 컴포넌트를 제거하고, 필요에 따라 셰이더를 교체하며 로드한 복사본에 쓸 머티리얼을 복사합니다. 에디터에서는 동작하던 요소가 게임에서 사라지는 이유를 찾거나 다른 플레이어에게도 의도한 모습으로 보이도록 콘텐츠를 구성할 때 필터 동작을 확인합니다.

## 로드 처리 순서 [#the-load-pipeline]

1. 아바타를 다운로드하기 전에 착용자의 차단 사유(개인 차단 설정, 콘텐츠 태그, 표시 설정)와 플레이어의 최대 다운로드 크기를 확인합니다. 인스턴스에서 아무도 표시하지 않을 아바타는 다운로드하지 않고 착용자에게 대체 아바타를 적용합니다.
2. 번들을 마운트합니다. 콘텐츠의 호환성 버전은 API에서, Unity 2019로 빌드했는지는 번들 헤더에서 읽습니다. 이 두 값으로 아래에 나오는 레거시 보정 항목을 결정합니다.
3. 번들마다 프리팹에 **원본 처리**를 한 번 수행합니다. 이 콘텐츠 유형에 대한 규칙이 없는 컴포넌트를 모두 제거하고, 허용되지 않는 UnityEvent 호출을 비활성화하고, 모든 GameObject의 태그를 `Untagged`로 초기화합니다. 레이어를 보정하고 읽을 수 있는 콜라이더 메시도 준비합니다. 규칙은 [허용 컴포넌트](/cck/allowed-components)에 나와 있습니다.
4. 복사본을 비활성 상태로 생성하고 **인스턴스 처리**를 수행합니다. 콘텐츠를 보는 플레이어의 필터 설정을 적용하고, 복사본별 개수 제한을 계산하고, 아바타를 플레이어 레이어로 옮기고, 머티리얼을 복사합니다. 작업을 여러 프레임으로 나누며, 진행 중인 모든 로드가 프레임당 3ms의 예산을 공유합니다.
5. 인스턴스 처리에서 예외가 발생하면 아바타를 `Error`가 표시된 대체 아바타로 교체합니다. 필터링 중에 단일 컴포넌트에서만 예외가 발생하면 해당 컴포넌트를 제거하고 나머지는 계속 처리합니다.

월드는 씬에 두 단계를 한꺼번에 적용하며 이후 생성하는 프리팹에도 같은 처리를 반복합니다. 월드에는 콘텐츠를 보는 플레이어의 필터 설정을 적용하지 않으므로 아래 설정을 바꿔도 월드에서는 아무것도 제거되지 않습니다.

## 필터 설정 [#filter-settings]

각 플레이어는 아바타와 프롭의 필터를 별도로 설정합니다. 각 필터에는 정수로 저장되는 값이 세 가지 있습니다.

| 값 | 의미 |
|-------|---------|
| `0` | 모든 플레이어의 콘텐츠에서 제거합니다. |
| `1` | 친구가 착용한 아바타나 친구가 소환한 프롭을 제외한 나머지 콘텐츠에서 제거합니다. 로컬 플레이어의 아바타와 프롭은 친구의 콘텐츠와 같이 처리합니다. |
| `2` | 제거하지 않습니다. |

표에는 필터가 제거하는 항목, 컴포넌트 규칙에 설정하는 `Removable` 플래그 및 기본값이 나와 있습니다. 별도로 표시하지 않은 아바타 설정 키는 `ContentFilter<Name>`, 프롭 설정 키는 `ContentFilterProps<Name>`입니다.

| 필터(`Name`) | `Removable` 플래그 | 제거 또는 변경 항목 | 아바타 기본값 | 프롭 기본값 |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio`(1) 및 `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound), 모든 오디오 필터 | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unity 오디오 필터(코러스, 왜곡, 에코, 하이패스, 로우패스, 리버브)와 `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Spatial Blend가 `1` 미만인 모든 `AudioSource` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`과 해당 Renderer 및 힘 필드 | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`를 제거하고 파티클 시스템의 Lights 모듈을 끕니다. | 2 | 2 |
| `Collider` | `Colliders` (64) | 상자, 캡슐, 구, 메시 콜라이더 및 아바타의 휠 콜라이더 | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | 아바타에서는 로컬 아바타의 트리거를 제외한 모든 콜라이더를 제거합니다. 프롭에서는 일반 콜라이더를 제거하며 트리거와 휠 콜라이더는 남기되 로컬 플레이어와 충돌하지 않게 합니다. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | 로컬 아바타의 일반 콜라이더 | 로컬 아바타만 | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | 파티클과 로컬 플레이어 레이어의 충돌 | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone과 Magica Cloth의 본 천 및 본 스프링 | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Magica Cloth의 메시 천 | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Dynamic Bone과 Magica Cloth의 콜라이더 | 2 | 2 |
| `InteractionMovementParentEnabled`(공통) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | 프롭만 | 1 |
| `WindZones` | `WindZone` (32768) | Unity와 Magica의 바람 영역 | 프롭만 | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | 프롭만 | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | 프롭만 | 1 |
| `CustomShaders` | `CustomShaders` (262144) | 컴포넌트는 유지하고 아래 설명과 같이 셰이더를 교체합니다. | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Lua 스크립트를 시작하지 않습니다. | 1 | 1 |

플레이어가 개인 차단 설정에서 아바타의 **Show**를 선택하면 필터에 제거하도록 설정된 카메라, 조명, 동적 본, 동적 메시, 동적 물리 콜라이더, 스크립트도 유지됩니다. 오디오, 파티클, 콜라이더, 셰이더 필터는 계속 적용됩니다.

스크립트 필터는 스크립팅 브랜치에서만 의미가 있습니다. 기본 `public` 브랜치의 허용 목록에는 Lua와 WASM 컴포넌트 규칙이 없으므로 모든 아바타, 프롭, 월드에서 두 컴포넌트가 제거됩니다.

아바타에서 유지된 콜라이더에 Rigidbody가 없으면 중력이 없는 키네마틱 `Rigidbody`를 추가합니다. 로컬 아바타의 골반 본 아래에 있는 일반 콜라이더는 로컬 플레이어를 밀어내지 않도록 항상 제거합니다. 아바타와 프롭의 파티클은 2번 레이어(`Ignore Raycast`)와 충돌하지 않으며, 콜라이더 힘은 최대 `1000000`으로 제한됩니다.

## 필터링 중 적용하는 제한 [#limits-applied-while-filtering]

일부 컴포넌트는 로드한 복사본마다 세며, 한도를 넘으면 제거됩니다. 아바타와 프롭에는 오디오 소스와 오디오 필터를 각각 100개까지 유지하며, 프롭의 동영상 플레이어는 하나만 유지합니다. 나머지 수치와 플레이어가 켤 수 있는 실험 설정 Advanced Safety의 한도는 [콘텐츠 제한](/cck/content-limits)에 나와 있습니다.

## 차단된 콘텐츠와 대체 아바타 [#blocked-content-and-the-fallback-avatar]

아바타를 로드할 수 없거나 로드하지 않아야 하면 게임은 착용자에게 대체 아바타를 적용하고 차단 사유를 아바타에 표시합니다. 사유는 플래그 열거형 `ABI_RC.Systems.ContentLoading.BlockReasons`에서 가져옵니다.

| 사유 | 값 | 대체 아바타의 표시 문구 | 원인 |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | 로그인 공간에 있는 플레이어의 아바타입니다. |
| `AvatarRemoved` | 2 | Avatar Removed | 아바타를 더 이상 사용할 수 없습니다. |
| `LoadFailed` | 4 | Failed to load Avatar | 번들에서 아바타를 생성하지 못했습니다. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | 에셋 번들을 로드하지 못했습니다. |
| `AsyncError` | 16 | Async Error | 필터링 후 설정 작업에 실패했습니다. |
| `FilterError` | 32 | Error | 콘텐츠 필터에서 예외가 발생했습니다. |
| `Incompatible` | 64 | Content Incompatible | API가 아바타를 호환되지 않는 것으로 표시했습니다(플랫폼 불일치, 미지원 버전, 유효한 키 없음). |
| `MaxSize` | 128 | Blocked by Max Size | 파일이 플레이어의 `ContentFilterMaxDLSize`보다 큽니다. 단위는 MB이며 `0`은 제한 없음을 뜻합니다. |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | 콘텐츠를 보는 플레이어가 착용자 또는 이 아바타를 차단했습니다. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | 콘텐츠를 보는 플레이어가 아바타를 강제로 숨겼습니다. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | `Explicit` 또는 `Gore` 태그가 있으며 콘텐츠를 보는 플레이어가 성인용 콘텐츠를 켜지 않았습니다. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | 콘텐츠를 보는 플레이어의 `ContentFilterVisibility`가 친구가 아닌 플레이어 또는 모든 플레이어의 아바타를 숨기도록 설정되어 있습니다. |
| `Explicit`부터 `Jumpscare`까지 | 8192부터 1048576까지 | Avatar Blocked by(태그 이름) | 아래 설명과 같이 플레이어가 필터링하는 태그가 아바타에 있습니다. |

대체 아바타에는 일반 아바타와 같은 플레이어 레이어를 적용하고 같은 인스턴스 처리를 수행합니다. 프롭에는 대체 모델이 없으므로 차단되면 생성하지 않으며, Prop Blocked by Self Moderation, Blocked by Max Size, 태그 이름 등의 사유를 HUD 메시지로 표시합니다. 프롭의 최대 크기 검사는 `ContentFilterPropsMaxDLSize`를 사용합니다. 로컬 플레이어가 소환한 프롭에는 표시 필터를 적용하지 않으며, 시스템에서 소환한 프롭은 차단하지 않습니다.

## 성인용 콘텐츠와 콘텐츠 태그 [#mature-content-and-content-tags]

태그는 업로드 시 설정한 콘텐츠 메타데이터에서 가져옵니다. `Gore`, `Horror`, `Jumpscare`, `Explicit`(노출), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects`, `LongRangeAudio`가 있으며, 게임은 다음 순서로 확인합니다.

1. 강제로 숨긴 아바타나 프롭은 `Hidden`으로 차단합니다.
2. `Explicit` 또는 `Gore` 태그가 있으면 성인용 콘텐츠로 처리합니다. 계정에서 잠금을 해제하고 설정을 켜야 표시되며, 설정이 꺼져 있으면 `MatureContent`로 차단합니다. 개인 차단 설정에서 표시를 선택해도 이 차단은 해제되지 않습니다.
3. 강제로 표시하도록 설정한 콘텐츠는 이 단계에서 표시합니다.
4. `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror`, `Jumpscare`의 각 필터를 확인해 해당 착용자나 소환자의 콘텐츠를 제거하도록 되어 있으면 차단합니다. `Explicit`과 `Gore`의 기본값은 `0`, 나머지는 `2`입니다.
5. 마지막으로 표시 필터를 적용합니다.

`LoudAudio`와 `LongRangeAudio` 태그는 아바타나 프롭 전체를 차단하지 않습니다. 위 표의 오디오 필터는 태그와 관계없이 컴포넌트에 적용됩니다.

아바타의 [고급 태그 지정](/cck/components/cvr-avatar)으로 GameObject마다 태그를 지정할 수 있습니다. 인스턴스 처리에서 플레이어의 태그 필터에 걸리는 항목은 제거하고 해당 항목의 `fallbackGameObject`를 활성화합니다. 보는 플레이어가 성인용 콘텐츠를 꺼 두면 `Explicit` 또는 `Gore`로 태그한 항목도 제거합니다. 계정에서 성인용 콘텐츠의 잠금을 해제하지 않았다면 원본 처리 단계에서 이미 제거됩니다.

## 커스텀 셰이더 필터링 [#custom-shader-filtering]

아바타나 프롭에 `CustomShaders` 필터를 적용하면 해당 복사본의 모든 머티리얼을 개별 인스턴스로 만들고, `Shader.Find`로 인스턴스의 셰이더를 이름으로 다시 찾습니다. 같은 이름의 셰이더를 찾으면 해당 셰이더를 사용하며, 찾지 못하면 Unity의 `Standard` 셰이더로 대체합니다. 애니메이션에서 머티리얼을 교체할 때만 쓰는 머티리얼도 포함하므로 교체 애니메이션으로 원래 셰이더가 다시 나타나지 않습니다. 메뉴의 아바타 미리보기에는 파티클과 커스텀 셰이더 필터만 적용합니다.

`Standard`는 이름이 같은 속성의 값을 유지합니다. 따라서 기본 텍스처를 `_MainTex`에, 색을 `_Color`에 저장하는 머티리얼은 대체 후에도 비슷한 모습으로 보입니다.

## Single Pass Instanced 미지원 셰이더 [#shaders-without-single-pass-instanced-support]

ChilloutVR은 VR에서 Single Pass Instanced(SPI) 방식으로 스테레오 렌더링을 수행합니다. 이전의 더블 와이드 스테레오 경로용 셰이더는 한쪽 눈에만 보일 수 있습니다. API는 모든 아바타, 프롭, 월드에 호환성 버전을 지정하며, `NotSpi` 콘텐츠에는 `ShaderReplacement` 보정을 적용합니다. 구체적인 동작은 현재 월드에 따라 다르며 `ABI_RC.Core.LegacyMitigation.NonSpiHelper`에서 처리합니다.

| 현재 월드 | 플레이 모드 | 처리 방식 | 효과 |
|---------------|-----------|----------|--------|
| 비 SPI | VR 또는 데스크톱 | 수동 멀티패스 | VR에서는 눈마다 별도의 카메라로 렌더링하며 전역 셰이더 키워드 `CVR_NON_SPI_HACK`을 켭니다. 비 SPI 아바타와 프롭은 셰이더를 유지합니다. 월드 자체의 셰이더는 교체하지 않습니다. |
| SPI | VR | 셰이더 교체 | 비 SPI 아바타와 프롭은 커스텀 셰이더 필터와 같은 방식으로 이름을 조회합니다. |
| SPI | 데스크톱 | 없음 | 변경 사항이 없습니다. |

데스크톱과 VR 사이를 전환하면 처리 방식을 다시 결정하고 교체 대기 중인 콘텐츠의 셰이더를 교체합니다. 서버에서 이미 처리한 경우처럼 API에서 비 SPI 번들의 레거시 호환 처리를 건너뛰도록 표시할 수도 있으며, 이때 게임은 최신 콘텐츠와 같은 방식으로 처리합니다. 데스크톱에서는 이 처리가 필요하지 않으므로 비 SPI 콘텐츠는 항상 최신 월드의 VR 모드에서 테스트합니다.

## 레거시 콘텐츠 보정 [#legacy-content-fixes]

번들을 마운트할 때마다 `ContentFixes`를 지정합니다.

| 보정 항목 | 값 | 적용 대상 | 동작 |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | 모든 번들 | `MeshCollider`의 메시를 읽을 수 없으면 읽을 수 있는 복사본을 만듭니다. 스케일이 균일하고 기본 쿠킹 옵션을 사용하면 복사하지 않습니다. |
| `ShaderReplacement` | 2 | 호환성 버전 `NotSpi` | 위에서 설명한 셰이더 교체를 허용합니다. |
| `TerrainFoliage` | 4 | Unity 2019로 빌드한 번들 | 지형이 있는 월드에서 `Legacy Shaders/Diffuse`로 로드된 풀의 셰이더를 번들의 `Hidden/TerrainEngine/Details/WavingDoublePass`로 되돌립니다. |

Unity 6 이전 버전으로 빌드한 월드는 TextMeshPro 머티리얼의 셰이더도 이름으로 다시 조회합니다.

## 머티리얼 인스턴스 생성 [#material-instancing]

아바타와 프롭의 모든 머티리얼을 항상 복사하지는 않습니다. 기본값으로 켜져 있는 실험 설정 `ExperimentalContentFilterMinimalInstancing`이 활성 상태이면, 로드한 복사본에는 렌더 텍스처를 사용한 머티리얼의 인스턴스만 개별 생성합니다. 콘텐츠에 Lua나 WASM 스크립트가 있거나, 커스텀 셰이더 필터나 비 SPI 호환 처리로 셰이더를 교체하거나, 플레이어가 해당 실험 설정을 끄면 모든 머티리얼을 복사합니다. 그 외의 머티리얼은 번들의 공유 머티리얼로 남아 같은 아바타나 프롭의 모든 복사본에서 사용합니다.

복사한 머티리얼이 쓰는 렌더 텍스처, 카메라 대상 텍스처, 동영상 플레이어 출력 텍스처도 복사합니다. 실시간 Custom Render Texture는 Unity 대신 게임에서 갱신합니다. 머티리얼을 하나라도 복사하면 Animator Controller도 복사해 머티리얼 교체 애니메이션에서 복사본을 참조하도록 합니다. 월드에서는 복사본별 머티리얼을 생성하지 않습니다.

공유 머티리얼에 값을 쓰면 인스턴스에 있는 모든 복사본에 변경 사항이 적용됩니다. [CVR Material Driver](/cck/components/cvr-material-driver)는 공유 머티리얼에 값을 씁니다. 아바타마다 다르게 표시하려면 Renderer의 머티리얼 속성을 애니메이션합니다. 이 경우 Unity는 에셋을 변경하지 않고 Renderer에 개별 적용합니다.

## 필터의 공통 처리 [#other-things-the-filter-always-does]

| 대상 | 변경 사항 |
|----|--------|
| 모든 콘텐츠 | 모든 GameObject의 태그를 `Untagged`로 바꿉니다. 대상이 없거나, 콘텐츠 유형에서 허용하지 않는 타입 또는 메서드를 호출하거나, 콘텐츠 밖의 오브젝트를 참조하는 UnityEvent 호출은 비활성화합니다. |
| 아바타와 프롭 | Renderer의 정렬 레이어는 `0`, 정렬 순서는 최대 `1`로 설정합니다. 대상 텍스처가 없는 `Camera`는 제거하며 카메라 깊이는 `1`부터 `99`까지로 제한합니다. Spatial Blend가 `1`인 오디오 소스에는 공간 음향을 적용합니다. |
| 월드 | 대상 텍스처가 없는 `Camera`는 비활성화합니다. 예약 레이어의 오브젝트는 `Default`로 옮깁니다. 자세한 규칙은 [레이어](/cck/layers)에 나와 있습니다. `CVRWorld`가 없는 씬은 모든 UnityEvent 호출을 비활성화합니다. |
| 프롭 | 프롭에서 허용하지 않는 레이어의 오브젝트를 `Default`로 옮깁니다. 자세한 규칙은 [레이어](/cck/layers)에 나와 있습니다. |
| 아바타 | 모든 오브젝트를 로컬 또는 원격 플레이어 레이어로 옮깁니다. |

## 필터를 고려한 콘텐츠 구성 [#making-your-content-survive-the-filter]

| 항목 | 구성 방법 |
|------------|---------|
| 오디오 | 어디서나 반드시 들려야 하는 소리가 아니면 Spatial Blend를 `1`로 설정하고 소스를 100개 이하로 유지합니다. 대부분의 플레이어는 친구의 오디오 필터만 허용하므로 필터에 의존하지 않도록 구성합니다. |
| 카메라와 프로젝터 | 모든 카메라에 대상 렌더 텍스처를 지정하고 필터가 카메라를 제거해도 콘텐츠가 자연스럽게 보이도록 구성합니다. |
| 커스텀 셰이더 | `Standard`로 대체된 뒤에도 자연스럽게 보이도록 `_MainTex`와 `_Color`를 지정하고 SPI를 지원하는 셰이더를 사용합니다. |
| 이전 업로드 | 최신 CCK로 다시 업로드합니다. 비 SPI로 표시된 콘텐츠나 Unity 2019로 빌드한 콘텐츠는 위에 나오는 레거시 처리를 거칩니다. |
| 태그가 지정된 부위 | 아바타의 실제 내용에 맞게 태그를 지정하고 고급 태그 항목에 `fallbackGameObject`를 추가해 필터링되는 부위에 대체 오브젝트가 표시되도록 합니다. |
| 콜라이더, 천, 조명 | 콘텐츠를 보는 플레이어가 각각 끌 수 있으므로 없어도 동작하도록 구성합니다. |
| 스크립트 | 기본 설정은 친구의 스크립트만 허용하며 정식 브랜치에서는 스크립트를 제거하므로, 실행되지 않아도 콘텐츠를 사용할 수 있도록 구성합니다. |
| 파일 크기 | 플레이어가 최대 다운로드 크기를 지정할 수 있으므로 번들 용량을 줄입니다. |
| GameObject 태그 | 모두 `Untagged`로 초기화되므로 태그에 의존하지 않도록 구성합니다. |
| UnityEvent | 같은 콘텐츠 내부에서 허용되는 대상만 호출합니다. |
| 공유 머티리얼 | 위 설명과 같이 개별 인스턴스로 생성되지 않은 머티리얼은 모든 복사본에서 변경 사항이 보이도록 공유됩니다. |

## 텍스처에 렌더링하는 카메라 [#cameras-that-render-to-a-texture]

카메라가 처음으로 `targetTexture`에 렌더링할 때 게임은 카메라의 GameObject에 `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard`(`Assembly-CSharp.dll`)를 추가합니다. GameObject를 비활성화할 때 카메라가 켜져 있으면 이 보호 컴포넌트가 카메라를 끕니다. GameObject를 다시 활성화할 때는 그사이에 스크립트나 애니메이션에서 카메라를 껐더라도 카메라를 다시 켭니다. GameObject가 비활성 상태일 때 카메라 컴포넌트를 꺼도 GameObject를 다시 활성화하면 카메라가 켜질 수 있습니다.

## 관련 문서 [#related]

콘텐츠 유형별로 유지되는 컴포넌트는 [허용 컴포넌트](/cck/allowed-components)에, 개수 한도는 [콘텐츠 제한](/cck/content-limits)에, 레이어 규칙은 [레이어](/cck/layers)에 나와 있습니다. [CCK 컴포넌트](/cck/components/)의 개별 페이지에서는 컴포넌트별 필터 범주를 확인할 수 있습니다.

## 소스 [#source]

`Assembly-CSharp.dll`의 관련 타입은 `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader`, `ABI_RC.Core.LegacyMitigation.NonSpiHelper`입니다.
