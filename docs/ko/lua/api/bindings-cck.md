---
title: "CCK 및 RCC 바인딩"
description: "ChilloutVR Lua의 CVR.CCK와 RCC 모듈에서 제공하는 CCK 컴포넌트 및 Realistic Car Controller 타입 목록입니다."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua에서 CCK 컴포넌트와 차량을 다룰 때는 두 모듈을 사용합니다. `require("CVR.CCK")`로는 CCK 컴포넌트 타입 83개와 관련 열거형 및 일부 생성자를, `require("RCC")`로는 Realistic Car Controller 타입 20개를 사용할 수 있습니다. 이전 스크립트를 포팅할 때는 현재 게임 빌드에서 더 이상 접근할 수 없는 `CVRAvatarPickupMarker`, `SpawnablePickupMarker`, 동영상 플레이어의 `ControlPermission`이 있는지 확인합니다.

래퍼가 Lua에 멤버를 제공하는 방식은 [바인딩 목록](./bindings)에, 각 컴포넌트의 용도와 동작은 [CCK 컴포넌트 문서](/cck/)에 나와 있습니다.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

모듈이 등록하는 CCK 타입 83개를 아래 표에 용도별로 정리했습니다.

### 아바타와 픽업 [#avatar--pickup]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRAvatar` | `voicePitch`, `voiceGain`, 비짐 설정, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`를 제공하는 아바타 루트 컴포넌트 |
| `CVRAvatarAdvancedTaggingEntry` | 태그 유형과 태그 마스크를 담는 아바타 고급 태그 항목 |
| `CVRPickupObject` | `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`를 제공하는 픽업 컴포넌트 |
| `CVRAttachment` | 오브젝트를 본이나 트래커에 부착하는 컴포넌트(`AttachmentType`, `BoneType`, `TrackerType`) |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | 프롭 집기 및 스냅 기능 |

### 고급 아바타 설정 [#advanced-avatar-settings]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | 고급 아바타 설정(AAS) 메뉴의 포인터 인스턴스 |
| `CVRAdvancedAvatarSettingsTrigger` | AAS 포인터가 가리키는 트리거 영역 |

### 프롭과 네트워크 상태 [#spawnable--networked-state]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRSpawnable` | `props`, `subSyncs`, 소환 메타데이터, `SpawnableType`, `PropPrivacy`를 제공하는 프롭의 루트 컴포넌트 |
| `CVRSpawnableValue` | 프롭에서 동기화하는 개별 값 |
| `CVRSpawnableMenuValue` | 프롭의 값 하나를 메뉴에 연결합니다. `CCK.NewCVRSpawnableMenuValue()`로 생성합니다. |
| `CVRSpawnableSubSync` | 프롭의 하위 트랜스폼을 동기화합니다. `CCK.NewCVRSpawnableSubSync()`로 생성합니다. |
| `CVRSpawnableTrigger` | 프롭의 트리거 영역 |
| `CVRObjectSync`, `CVRObjectSyncTask` | 오브젝트를 네트워크에서 동기화하는 범용 컴포넌트와 그 동작을 구동하는 작업(`TaskType`) |
| `CVRParameterStream`, `CVRParameterStreamEntry` | 네트워크 스트림으로 전달하는 파라미터(`ReferenceType`) |
| `CVRVariableBuffer` | 스크립트 간에 공유하는 변수 버퍼 |

### 드라이버 [#drivers]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | CCK의 데이터 소스에서 값을 받아 Animator 파라미터를 제어합니다(`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | 신체 IK의 사용 여부를 제어하는 영역(`BodyMask`) |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | 오디오 데이터를 바탕으로 머티리얼을 제어합니다(`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | 머티리얼과 셰이더를 런타임에 제어하는 컴포넌트(`Type`) |
| `CVRCustomRenderTextureUpdater` | 커스텀 렌더 텍스처를 갱신합니다. |

:::note[public-nightly 반영 예정]
빌드 27128313(2026-12-03)부터 `CVRCustomRenderTextureUpdater` 래퍼에 갱신 간격을 초 단위로 나타내는 `updatePeriod : float` 속성이 제공됩니다. 값이 `0`이면 매 프레임 갱신합니다. 아바타, 프롭, 월드 스크립트에서는 컴포넌트 소유자에 관계없이 읽을 수 있지만 이벤트 스크립트에서는 읽을 수 없습니다. 값을 설정할 수 있는 대상은 스크립트가 속한 콘텐츠 안의 컴포넌트로 한정됩니다(`SELF` 범위). 컴포넌트의 동작은 [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) 문서에 나와 있습니다.
:::

### 상호작용 [#interaction]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRInteractable` | 해당 오브젝트를 상호작용 대상으로 지정합니다. `CustomTrigger()`는 커스텀 트리거에 연결된 액션을 실행하며, `CustomTriggerAtIndex(int)`는 인덱스로 지정한 액션 하나만 실행합니다. |
| `CVRInteractableAction` | 상호작용에 연결할 수 있는 개별 액션(`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`) |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | 액션에 속한 작업의 페이로드로, 작업 타입은 `ActionType`으로 구분합니다. |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | 토글 상태를 제어하는 영역 |
| `CVRAction` | 액션 표시용 마커 컴포넌트 |
| `CVRPointer` | 메뉴 및 상호작용용 포인터 컴포넌트 |
| `Interactable` | `ABI_RC.Core.InteractionSystem.Base`의 상호작용 기본 클래스 |

### 월드와 인스턴스 [#world--instance]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRBuilderSpawnable` | 월드에서 사용할 프롭을 등록합니다. |
| `CVRDataStore` | 월드 데이터 저장소 컴포넌트 |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | 거리를 기준으로 제약과 LOD를 적용합니다. |
| `CVRMovementParent` | 플레이어가 이동할 때 기준으로 삼는 부모 트랜스폼을 지정합니다. |
| `CVRNavController` | AI가 내비게이션 메시를 따라 이동하도록 제어합니다. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | 월드 오브젝트의 카탈로그 및 라이브러리 |
| `CVRMirror` | 월드의 거울 컴포넌트 |
| `CVRPortalMarker` | 포털의 도착 지점을 지정하는 마커 |
| `CVRSkyboxManipulator` | 스카이박스의 런타임 제어 |
| `CVRCameraHelper` | 카메라 절두체를 다루는 헬퍼 |
| `CVRBlitter` | RenderTexture에 블릿하는 컴포넌트 |
| `CVRSharedPhysicsController` | 공유 물리 씬 제어 |
| `FluidVolume` | 플레이어가 수영할 수 있는 유체 영역 |
| `GravityZone` | 지정한 영역에서 중력 재정의 |
| `GameInstanceController` | 게임 인스턴스별 제어 |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | 점수판을 구성하는 UI |
| `ControlPoint` | 점령 대상으로 지정하는 지점 |

### 햅틱과 얼굴 추적 [#haptics--face-tracking]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | 햅틱 효과 영역 |
| `CVRFaceTracking` | 얼굴 추적 파라미터에 접근하는 컴포넌트 |
| `CVRParticleSound` | 파티클 충돌 시 소리를 재생합니다. |

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 `CVRFaceTracking` 래퍼에 아래 멤버가 추가됩니다. 기존 속성과 마찬가지로 아바타, 프롭, 월드 스크립트에서는 소유자에 관계없이 컴포넌트의 값을 읽을 수 있지만 이벤트 스크립트에서는 읽을 수 없습니다. 두 `PauseBuiltIn` 속성 모두 스크립트가 속한 콘텐츠 안의 컴포넌트에서만 값을 설정할 수 있으며(`SELF` 범위), 정적 헬퍼는 `CCK.CVRFaceTracking`을 통해 호출합니다. 각 멤버가 제어하는 동작은 [CVR Face Tracking](/cck/components/cvr-face-tracking) 문서에 나와 있습니다.

| 멤버 | 설명 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 읽고 쓸 수 있는 속성으로, 컴포넌트가 눈을 감은 표정을 매핑할 때 내장 눈 깜박임을 일시 정지할 수 있는지 설정합니다. |
| `PauseBuiltInGaze : bool` | 읽고 쓸 수 있는 속성으로, 컴포넌트가 시선 방향을 나타내는 표정을 매핑할 때 내장 시선 이동을 일시 정지할 수 있는지 설정합니다. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | 목록에 있는 활성 컴포넌트 중 얼굴 추적이 켜진 컴포넌트가 하나라도 마지막 로컬 갱신 때 눈이나 입 표정을 처리했다면 참을 반환하는 정적 메서드입니다. 눈 표정은 `FaceMesh`가 설정된 Unified Expressions 모드에서 눈 추적 데이터가 있을 때 처리하며, 입 표정은 두 모드 모두 입 추적 데이터가 있을 때 처리합니다. `eyes`와 `mouth`는 각각 눈과 입 표정의 처리 여부를 나타내며, 원격 복제본은 판정에 포함하지 않습니다. |

빌드 27128313(2026-12-03)에서는 빌드 27075534에 추가됐던 멤버 중 `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`와 정적 멤버 `AnyBlinkingOverride`, `AnyGazeOverride`가 제거됩니다. 이전 나이틀리 빌드용 스크립트에서 이 멤버를 사용했다면 해당 참조나 호출을 제거해야 합니다.
:::

### 전투와 피해 [#combat--damage]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CombatSystem` | 전투 규칙을 정의하는 컴포넌트(`RespawnBehavior`) |
| `Damage`, `DamageHit` | 피해를 전달하는 이벤트 |
| `Health`, `ObjectHealth` | 체력(HP) 컴포넌트 |
| `GunController` | 총기 제어 컴포넌트 |
| `ForceApplicator` | 오브젝트를 밀어내거나 넉백을 일으키는 힘을 가합니다. |
| `PhysicsInfluencer` | 개별 오브젝트에 물리 효과를 줍니다. |

### 동영상 [#video]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRVideoPlayer` | `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`(`PlayerState`)를 제공하는 동영상 플레이어 |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | 재생 목록을 통한 동영상 재생 |

### 셰이더 [#shaders]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `PlayerMaterialParser` | 셰이더 전역 값을 플레이어별로 파싱합니다. |

### 스크립팅 연동 [#scripting-bridge]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `CVRBaseLuaBehaviour` | 모든 CVR [Lua 스크립트 컴포넌트](./lua-behaviour)의 기본 클래스 |
| `CVRLuaClientBehaviour` | 프롭이나 아바타에서 클라이언트 측 Lua 스크립트를 실행하는 컴포넌트 |
| `CVRBaseLuaBehaviour.BoundObject` | `BoundObjects`의 각 행에 해당하는 구조체로, 이름과 참조를 담습니다. |
| `CVRAssetInfo` | 에셋 루트에 들어 있는 `AssetType`, GUID, 업로드 정보 |

### CCK 모듈 열거형(래퍼 인스턴스 불필요) [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule`이 열거형을 `UserData.CreateStatic`으로 등록하므로 `CCK.PropPrivacy.Private`처럼 래퍼 인스턴스 없이 바로 접근할 수 있습니다. 모듈이 등록하는 열거형은 `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type`(`CVRMaterialDriverTask.Type`)입니다.

### CCK 모듈 생성자 [#cck-module-constructors]

CCK 타입의 인스턴스는 대부분 씬에서 가져오며, 일부 타입은 아래 생성자를 호출해 Lua에서 직접 인스턴스를 만들 수 있습니다.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `RCC` | RCC의 주요 기능에 접근하는 진입점 |
| `RCC_CarControllerV3` | 가속, 제동, 조향, 기어, 오디오 설정, 바퀴 손상을 다루는 차량 컨트롤러 |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 물리 서브스텝 설정을 담는 구조체 |
| `RCC_CarControllerV3.Gear` | 각 기어의 기어비를 담는 구조체 |
| `RCC_Camera`, `RCC_CinematicCamera` | 차량에 사용하는 카메라 리그 |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | 차량 외관을 구성하는 부품 |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC의 전역 상태 및 설정 |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | 차량 기능을 지원하기 위해 월드에 배치하는 컴포넌트 |
| `RCC_Inputs` | 가속, 제동, 조향, 핸드브레이크, 클러치 입력을 담는 구조체 |

모듈이 제공하는 `AudioType`, `IndicatorsOn`, `WheelDamage`, `WheelType` 열거형은 모두 `RCC_CarControllerV3`의 중첩 타입입니다.
