---
title: "CCK 및 RCC 바인딩"
description: "ChilloutVR Lua에서 CVR.CCK 및 RCC 모듈을 통해 사용할 수 있는 CCK 컴포넌트와 Realistic Car Controller 타입을 정리합니다."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua에서는 두 모듈을 통해 CCK 컴포넌트와 차량을 다룰 수 있습니다. `require("CVR.CCK")`는 CCK 컴포넌트 타입 83개와 관련 열거형, 일부 생성자를 제공하며, `require("RCC")`는 Realistic Car Controller 타입 20개를 제공합니다. 예전 스크립트를 옮길 때는 현재 게임 빌드에서 `CVRAvatarPickupMarker`, `SpawnablePickupMarker`, 동영상 플레이어의 `ControlPermission`에 더 이상 접근할 수 없다는 점에 유의하세요.

래퍼의 동작 방식은 [바인딩 목록](./bindings)에서, 각 컴포넌트의 기능은 [CCK 컴포넌트 문서](/cck/)에서 확인할 수 있습니다.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

이 모듈은 CCK 타입 83개를 등록합니다. 아래 표에서는 용도별로 나눠 설명합니다.

### 아바타와 픽업

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRAvatar` | 아바타의 루트 컴포넌트입니다. `voicePitch`, `voiceGain`, 비짐 설정, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | 아바타의 고급 태그 지정 항목 하나를 나타냅니다(태그 유형과 태그 마스크). |
| `CVRPickupObject` | 픽업 컴포넌트입니다. `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`. |
| `CVRAttachment` | 오브젝트를 본이나 트래커에 부착합니다. `AttachmentType`, `BoneType`, `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | 프롭을 집거나 스냅하는 데 사용합니다. |

### 고급 아바타 설정

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | 메뉴 포인터 인스턴스입니다. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS 트리거 영역이자 포인터의 대상입니다. |

### 소환 가능 오브젝트와 네트워크 상태

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRSpawnable` | 프롭의 루트 컴포넌트입니다. `props`, `subSyncs`, 소환 메타데이터, `SpawnableType`, `PropPrivacy`. |
| `CVRSpawnableValue` | 소환 가능 오브젝트의 동기화 값 하나를 나타냅니다. |
| `CVRSpawnableMenuValue` | 메뉴에 연결된 소환 가능 오브젝트 값입니다(`CCK.NewCVRSpawnableMenuValue()`로 생성). |
| `CVRSpawnableSubSync` | 소환 가능 오브젝트의 하위 Transform을 동기화합니다(`CCK.NewCVRSpawnableSubSync()`로 생성). |
| `CVRSpawnableTrigger` | 소환 가능 오브젝트의 트리거 영역입니다. |
| `CVRObjectSync`, `CVRObjectSyncTask` | 범용 오브젝트 네트워크 동기화 컴포넌트와 그 동기화를 실행하는 작업입니다(`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | 네트워크 스트림으로 전달되는 파라미터입니다. `ReferenceType`. |
| `CVRVariableBuffer` | 여러 스크립트에서 공유하는 변수 버퍼입니다. |

### 드라이버

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | CCK 소스의 값으로 Animator 파라미터를 제어합니다(`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | 신체 IK를 켜거나 끄는 영역입니다(`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | 오디오 데이터로 머티리얼을 제어합니다(`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | 런타임에 머티리얼과 셰이더를 제어합니다(`Type`). |
| `CVRCustomRenderTextureUpdater` | CRT를 갱신합니다. |

:::note[Coming in public-nightly]
빌드 27128313(2026-12-03)부터 `CVRCustomRenderTextureUpdater` 래퍼에 `updatePeriod : float` 속성이 있습니다. 갱신 간격을 초 단위로 지정하며, `0`이면 매 프레임 갱신합니다. 아바타, 프롭, 월드 스크립트는 컴포넌트의 소유자와 관계없이 이 속성을 읽을 수 있습니다. 이벤트 스크립트에서는 읽을 수 없으며, 값을 설정하려면 컴포넌트가 스크립트가 속한 콘텐츠 안에 있어야 합니다(`SELF` 범위). [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)를 참고하세요.
:::

### 상호작용

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRInteractable` | 오브젝트를 상호작용할 수 있게 합니다. `CustomTrigger()`는 커스텀 트리거에 연결된 액션을 실행하고, `CustomTriggerAtIndex(int)`는 지정한 인덱스의 액션 하나를 실행합니다. |
| `CVRInteractableAction` | 연결할 수 있는 액션 하나를 나타냅니다(`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | 타입이 지정된 액션의 작업 페이로드입니다(`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | 토글 상태를 다루는 영역입니다. |
| `CVRAction` | 액션을 표시하는 마커 컴포넌트입니다. |
| `CVRPointer` | 메뉴나 상호작용에 쓰는 포인터 컴포넌트입니다. |
| `Interactable` | `ABI_RC.Core.InteractionSystem.Base`에 있는 상호작용 기본 클래스입니다. |

### 월드와 인스턴스

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRBuilderSpawnable` | 월드에서 소환 가능 오브젝트를 등록합니다. |
| `CVRDataStore` | 월드의 데이터 저장소 컴포넌트입니다. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | 거리에 따라 제약과 LOD를 적용합니다. |
| `CVRMovementParent` | Transform을 플레이어 이동의 부모로 지정합니다. |
| `CVRNavController` | AI의 내비게이션 메시 이동을 제어합니다. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | 월드 오브젝트 카탈로그와 라이브러리입니다. |
| `CVRMirror` | 거울 컴포넌트입니다. |
| `CVRPortalMarker` | 포털 목적지를 표시하는 마커입니다. |
| `CVRSkyboxManipulator` | 런타임에 스카이박스를 제어합니다. |
| `CVRCameraHelper` | 카메라의 시야 절두체를 다루는 헬퍼입니다. |
| `CVRBlitter` | RenderTexture에 블릿을 수행합니다. |
| `CVRSharedPhysicsController` | 공유 물리 씬을 제어합니다. |
| `FluidVolume` | 수영할 수 있는 유체 영역입니다. |
| `GravityZone` | 영역 안에서 중력을 별도로 지정합니다. |
| `GameInstanceController` | 인스턴스별 컨트롤러입니다. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | 점수판 UI입니다. |
| `ControlPoint` | 점령 목표 지점입니다. |

### 햅틱과 얼굴 추적

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | 햅틱 영역입니다. |
| `CVRFaceTracking` | 얼굴 추적 파라미터에 접근합니다. |
| `CVRParticleSound` | 파티클이 충돌하면 소리를 재생합니다. |

:::note[Coming in public-nightly]
빌드 27075534(2026-12-02)부터 `CVRFaceTracking` 래퍼에 아래 멤버가 추가됩니다. 기존 속성과 마찬가지로 아바타, 프롭, 월드 스크립트는 컴포넌트의 소유자와 관계없이 읽을 수 있지만, 이벤트 스크립트는 읽을 수 없습니다. 두 `PauseBuiltIn` 속성을 설정하려면 컴포넌트가 스크립트가 속한 콘텐츠 안에 있어야 합니다(`SELF` 범위). 정적 헬퍼는 `CCK.CVRFaceTracking`을 통해 호출합니다. 각 멤버의 용도는 [CVR Face Tracking](/cck/components/cvr-face-tracking)을 참고하세요.

| 멤버 | 설명 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 읽고 쓸 수 있습니다. 이 컴포넌트가 눈을 감는 표정을 매핑할 때 내장 눈 깜박임을 일시 정지할 수 있는지 지정합니다. |
| `PauseBuiltInGaze : bool` | 읽고 쓸 수 있습니다. 이 컴포넌트가 시선 방향 표정을 매핑할 때 내장 눈 움직임을 일시 정지할 수 있는지 지정합니다. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | 정적 메서드입니다. 목록에서 얼굴 추적이 켜진 활성 컴포넌트가 마지막 로컬 갱신 때 다음 중 한 가지라도 수행했으면 참을 반환합니다. 눈 추적 데이터가 있을 때 눈 표정을 처리했거나(`FaceMesh`가 설정된 Unified Expressions 모드), 입 추적 데이터가 있을 때 입 표정을 처리한 경우입니다(두 모드 모두 해당). `eyes`와 `mouth`는 각각 어느 쪽을 처리했는지 나타냅니다. 원격 복제본은 집계에서 제외합니다. |

빌드 27128313(2026-12-03)에서는 빌드 27075534에서 추가된 나머지 멤버가 제거됩니다. 해당 멤버는 `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`와 정적 멤버 `AnyBlinkingOverride`, `AnyGazeOverride`입니다. 이전 나이틀리 빌드에서 이 멤버를 사용한 스크립트는 해당 호출이나 참조를 제거해야 합니다.
:::

### 전투와 피해

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CombatSystem` | 전투 규칙입니다(`RespawnBehavior`). |
| `Damage`, `DamageHit` | 피해 이벤트입니다. |
| `Health`, `ObjectHealth` | 체력을 관리하는 컴포넌트입니다. |
| `GunController` | 총기 컨트롤러입니다. |
| `ForceApplicator` | 밀어내거나 넉백을 일으키는 힘의 원천입니다. |
| `PhysicsInfluencer` | 오브젝트별로 물리 효과를 적용합니다. |

### 동영상

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRVideoPlayer` | 동영상 플레이어입니다. `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`(`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | 재생 목록을 재생합니다. |

### 셰이더

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `PlayerMaterialParser` | 플레이어별 셰이더 전역 값을 파싱합니다. |

### 스크립팅 연동

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `CVRBaseLuaBehaviour` | 모든 CVR Lua Behaviour의 기본 클래스입니다. [Lua Behaviour](./lua-behaviour)를 참고하세요. |
| `CVRLuaClientBehaviour` | 프롭이나 아바타에서 클라이언트 측으로 실행되는 Lua Behaviour입니다. |
| `CVRBaseLuaBehaviour.BoundObject` | `BoundObjects`의 한 행을 나타내는 구조체입니다(이름과 레퍼런스). |
| `CVRAssetInfo` | 에셋 루트의 `AssetType`, GUID, 업로드 정보입니다. |

### CCK 모듈 열거형(래퍼 인스턴스 없이 접근)

`CVR_CCKLuaModule`은 `UserData.CreateStatic`으로 열거형을 등록하므로 `CCK.PropPrivacy.Private`처럼 바로 쓸 수 있습니다. 등록되는 열거형은 다음과 같습니다. `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### CCK 모듈 생성자

대부분의 CCK 타입은 씬에서 가져오지만, 다음 타입은 Lua에서 직접 생성할 수 있습니다.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller)

```lua
RCC = require("RCC")
```

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `RCC` | RCC의 주요 기능을 한곳에서 제공하는 진입점입니다. |
| `RCC_CarControllerV3` | 차량 컨트롤러입니다. 가속 페달, 브레이크, 조향, 기어, 오디오 설정, 바퀴 손상을 다룹니다. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 물리 하위 스텝을 설정하는 구조체입니다. |
| `RCC_CarControllerV3.Gear` | 기어별 기어비를 담는 구조체입니다. |
| `RCC_Camera`, `RCC_CinematicCamera` | 차량 카메라 리그입니다. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | 차량 외형 부품입니다. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC 전역 상태와 설정입니다. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | 월드에 배치해 차량을 지원하는 컴포넌트입니다. |
| `RCC_Inputs` | 입력 구조체입니다(가속 페달, 브레이크, 조향, 핸드브레이크, 클러치). |

이 모듈의 열거형은 `AudioType`, `IndicatorsOn`, `WheelDamage`, `WheelType`이며 모두 `RCC_CarControllerV3`에 중첩되어 있습니다.
