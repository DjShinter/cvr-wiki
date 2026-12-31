---
title: "CCK 및 RCC 바인딩"
description: "ChilloutVR Lua에서 CVR.CCK와 RCC 모듈을 통해 사용할 수 있는 CCK 컴포넌트 및 Realistic Car Controller 타입입니다."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Lua에서 CCK 컴포넌트와 차량에 접근할 수 있는 모듈은 두 가지입니다. `require("CVR.CCK")`는 CCK 컴포넌트 타입 83개와 관련 열거형, 일부 생성자를 제공하며 `require("RCC")`는 Realistic Car Controller 타입 20개를 제공합니다. 이전 스크립트를 포팅할 때는 현재 게임 빌드에서 `CVRAvatarPickupMarker`, `SpawnablePickupMarker`, 동영상 플레이어의 `ControlPermission`에 더 이상 접근할 수 없다는 점에 유의합니다.

아래 표는 각 타입의 주요 기능을 정리한 것입니다. Lua에서 Unity와 CCK 타입이 동작하는 방식은 [바인딩 목록](./bindings)에, 각 컴포넌트의 용도는 [CCK 컴포넌트 문서](/cck/)에 나와 있습니다. 접근할 수 있는 컴포넌트는 모두 읽을 수 있습니다. 필드에 값을 설정하거나 대부분의 메서드를 호출하려면 대상 컴포넌트가 스크립트가 속한 콘텐츠 안에 있어야 합니다. 일부 메서드는 컴포넌트 소유자에 관계없이 호출할 수 있습니다. 예를 들면 `CVRSpawnable.SetValue`, `CVRPickupObject`의 대부분의 메서드(`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, 리스폰 설정자, `UseDown`과 `UseUp`), `CVRAttachment.DeAttach`, `Health`, `ObjectHealth`, `CombatSystem`의 피해 관련 메서드, `CVRAudioDriver.PlaySound`, `CallGlobalFunction`, `Crash`, `Destroy`(모두 `CVRLuaClientBehaviour`의 메서드)가 있습니다. 다른 콘텐츠의 스크립트에서도 프롭의 이러한 메서드를 호출할 수 있으므로 외부에서 호출해도 프롭에 문제가 생기지 않도록 제작합니다.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

모듈에서 제공하는 CCK 타입 83개를 아래 표에 용도별로 정리했습니다. 이 중 `CVRVideoPlayer`와 관련 재생 목록, `CVRVariableBuffer`는 월드 스크립트 전용입니다.

### 아바타와 픽업 [#avatar--pickup]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRAvatar` | 아바타 루트 컴포넌트입니다. `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, 눈 깜박임과 시선 이동 설정, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`을 제공합니다. |
| `CVRAvatarAdvancedTaggingEntry` | 아바타의 개별 고급 태그 항목(태그 유형과 태그 마스크) |
| `CVRPickupObject` | 픽업 컴포넌트입니다. `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`를 제공합니다. |
| `CVRAttachment` | 오브젝트를 본이나 트래커에 부착합니다. `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`를 제공합니다. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | 프롭 집기 및 스냅 지원 |

### 고급 아바타 설정 [#advanced-avatar-settings]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | 메뉴 포인터 인스턴스 |
| `CVRAdvancedAvatarSettingsTrigger` | AAS 트리거 영역 및 포인터 대상 |

### 프롭과 네트워크 상태 [#spawnable--networked-state]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRSpawnable` | 프롭의 루트 컴포넌트입니다. `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`를 제공합니다. 소유한 프롭에 대해 소환한 플레이어의 클라이언트에서 `Delete()`를 호출하면 모든 플레이어에게서 제거되며, 다른 클라이언트에서 호출하면 해당 클라이언트에서만 숨겨집니다. `ForceUpdate`와 `SetSyncTickRate`는 이전 스크립트를 로드할 수 있도록 남아 있지만 아무 동작도 하지 않습니다. |
| `CVRSpawnableValue` | 프롭에서 동기화하는 개별 값 |
| `CVRSpawnableMenuValue` | 메뉴에 연결된 프롭 값(`CCK.NewCVRSpawnableMenuValue()`로 생성) |
| `CVRSpawnableSubSync` | 프롭의 하위 트랜스폼 동기화(`CCK.NewCVRSpawnableSubSync()`로 생성) |
| `CVRSpawnableTrigger` | 프롭의 트리거 영역 |
| `CVRObjectSync`, `CVRObjectSyncTask` | 월드 오브젝트의 위치, 회전, 활성 상태, 들고 있는 플레이어를 인스턴스의 모든 플레이어에게 동기화합니다. [CVR Object Sync](/cck/components/cvr-object-sync)를 참조합니다. |
| `CVRParameterStream`, `CVRParameterStreamEntry` | 시간, 입력, 추적 등 게임에서 얻은 값을 Animator 파라미터, 변수 버퍼 또는 동기화 값에 전달합니다. [CVR Parameter Stream](/cck/components/cvr-parameter-stream)을 참조합니다. |
| `CVRVariableBuffer` | 다른 CCK 컴포넌트에서 읽고 제어할 수 있는 부동 소수점 값입니다. `value`, `defaultValue`, `SetValue`를 제공합니다. 월드 스크립트 전용입니다. |

### 드라이버 [#drivers]

| 타입 | 주요 기능 |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver`는 상태에 진입하거나 벗어날 때 Animator 파라미터를 설정하는 상태 비헤이비어이며, `CVRAnimatorDriver`는 애니메이션으로 변경된 슬롯 값을 다른 Animator의 파라미터로 복사합니다. [Animator Driver](/cck/state-behaviours/animator-driver)와 [CVR Animator Driver](/cck/components/cvr-animator-driver)를 참조합니다. |
| `BodyControl`, `BodyControlTask` | 로컬 플레이어의 특정 신체 부위에 대한 IK를 켜거나 끄는 상태 비헤이비어입니다. [BodyControl](/cck/state-behaviours/body-control)을 참조합니다. |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver`는 AudioSource에서 재생할 클립을 전환하고(`PlaySound`, `PlayNext`, `PlayPrev`), `CVRAudioMaterialParser`는 오디오 데이터를 셰이더 파라미터에 복사합니다. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | 애니메이션으로 변경된 슬롯 값, 오브젝트의 속도 또는 전역 값을 바탕으로 머티리얼과 셰이더 속성을 설정합니다. |
| `CVRCustomRenderTextureUpdater` | 커스텀 렌더 텍스처(CRT)를 갱신합니다. |

`CVRCustomRenderTextureUpdater`는 갱신 간격을 초 단위로 나타내는 `updatePeriod : float` 속성을 제공합니다(`0`이면 매 프레임 갱신). 모든 스크립트에서 읽을 수 있지만 스크립트가 속한 콘텐츠 안의 컴포넌트에서만 값을 설정할 수 있습니다. [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)를 참조합니다.

### 상호작용 [#interaction]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRInteractable` | 오브젝트를 상호작용 대상으로 지정합니다. `CustomTrigger()`는 커스텀 트리거에 연결된 액션을 실행하며, `CustomTriggerAtIndex(int)`는 인덱스로 지정한 액션 하나를 실행합니다. |
| `CVRInteractableAction` | 연결할 수 있는 개별 액션(`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`) |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | 액션의 작업 타입별 페이로드(`ActionType`) |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | 토글 상태를 제어하는 영역 |
| `CVRAction` | 액션 마커 컴포넌트 |
| `CVRPointer` | 메뉴 및 상호작용용 포인터 컴포넌트 |
| `Interactable` | `CVRInteractable`의 기본 타입이며, `CVRInteractable`에서도 다음 읽기 전용 멤버를 사용할 수 있습니다. `IsHovering`과 `IsInteracting`은 로컬 플레이어가 대상을 가리키거나 상호작용 입력을 유지하고 있는지를 나타냅니다. `HoveringController`와 `InteractingController`는 해당 동작에 사용 중인 로컬 플레이어의 [`ControllerRay`](./bindings#cvr)를 반환합니다(해당하는 대상이 없으면 빈 오브젝트가 반환되므로 먼저 `IsHovering`이나 `IsInteracting`을 확인합니다). `HoveringControllers`와 `InteractingControllers`는 그에 해당하는 모든 레이의 목록을 반환합니다. `IsInteractable`은 상호작용 버튼을 사용할 수 있는 대상인지를, `CanInteract`는 지금 상호작용할 수 있는지를, `AllowMultipleInteractions`는 여러 레이로 동시에 상호작용할 수 있는지를(`CVRInteractable`에서는 항상 불가), `IsInteractableWithinRange(position)`은 `position`이 상호작용할 수 있는 거리 안에 있는지를 나타냅니다. |

### 월드와 인스턴스 [#world--instance]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRBuilderSpawnable` | 월드에서 사용할 프롭 등록 |
| `CVRDataStore` | 월드 데이터 저장소 컴포넌트 |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | 거리를 기준으로 한 제약 및 LOD |
| `CVRMovementParent` | 트랜스폼을 플레이어 이동의 부모 트랜스폼으로 지정합니다. |
| `CVRNavController` | AI의 내비게이션 메시 이동 제어 |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | 월드 오브젝트 카탈로그 및 라이브러리 |
| `CVRMirror` | 거울 컴포넌트 |
| `CVRPortalMarker` | 포털 도착 지점 마커 |
| `CVRSkyboxManipulator` | 런타임 스카이박스 제어 |
| `CVRCameraHelper` | 카메라 절두체 헬퍼 |
| `CVRBlitter` | RenderTexture 블리터 |
| `CVRSharedPhysicsController` | 공유 물리 씬 컨트롤러 |
| `FluidVolume` | 수영할 수 있는 영역 |
| `GravityZone` | 영역 내 중력 재정의 |
| `GameInstanceController` | 인스턴스별 컨트롤러 |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | 점수판 UI |
| `ControlPoint` | 점령 목표 지점 |

### 햅틱과 얼굴 추적 [#haptics--face-tracking]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | 햅틱 효과 영역 |
| `CVRFaceTracking` | 얼굴 추적 파라미터 접근 |
| `CVRParticleSound` | 파티클이 충돌하면 소리를 재생합니다. |

`CVRFaceTracking`에는 컴포넌트의 일반 필드 외에도 다음 멤버가 있습니다. 모든 스크립트에서 읽을 수 있으며 두 `PauseBuiltIn` 속성은 스크립트가 속한 콘텐츠 안의 컴포넌트에서만 설정할 수 있습니다. 제어하는 동작은 [CVR Face Tracking](/cck/components/cvr-face-tracking)에 나와 있습니다.

| 멤버 | 설명 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 읽고 쓸 수 있습니다. 컴포넌트가 눈을 감은 표정을 매핑할 때 내장 눈 깜박임을 일시 정지할 수 있는지를 나타냅니다. |
| `PauseBuiltInGaze : bool` | 읽고 쓸 수 있습니다. 컴포넌트가 시선 방향을 나타내는 표정을 매핑할 때 내장 시선 이동을 일시 정지할 수 있는지를 나타냅니다. |
| `AnySyncExpressions(components) : bool, bool, bool` | `CCK.CVRFaceTracking.AnySyncExpressions`로 접근하는 정적 메서드입니다. 얼굴 추적 컴포넌트의 C# 리스트가 필요하지만 Lua에서는 이러한 리스트를 만들 수 없습니다. `GetComponent`로 가져온 컴포넌트를 테이블에 담아 전달하면 오류가 발생합니다. 현재 게임 빌드에서는 Lua로 이 헬퍼를 사용할 수 없습니다. |

2026.4.0 이전 나이틀리 빌드용 스크립트를 작성했다면 `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride`, `AnyGazeOverride` 참조를 제거합니다. 이 멤버는 정식 릴리스 전에 다시 제거되었습니다.

### 전투와 피해 [#combat--damage]

| 타입 | 주요 기능 |
| --- | --- |
| `CombatSystem` | 월드의 전투 규칙으로, 로컬 플레이어의 체력, 방어력, 실드 및 리스폰을 제어합니다. [Combat System](/cck/components/combat-system)을 참조합니다. |
| `Damage`, `DamageHit` | 피해 이벤트 |
| `Health`, `ObjectHealth` | 체력(HP) 컴포넌트 |
| `GunController` | 총기 컨트롤러 |
| `ForceApplicator` | 밀어내기 또는 넉백을 일으키는 힘을 가하는 컴포넌트 |
| `PhysicsInfluencer` | 오브젝트별 물리 효과 |

### 동영상 [#video]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRVideoPlayer` | 월드 스크립트 전용입니다. 동영상 플레이어로 `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`를 제공합니다. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | 월드 스크립트 전용입니다. 재생 목록과 개별 항목을 제공합니다. |

### 셰이더 [#shaders]

| 타입 | 주요 기능 |
| --- | --- |
| `PlayerMaterialParser` | 플레이어별 셰이더 전역 값을 파싱합니다. |

### 스크립팅 연동 [#scripting-bridge]

| 타입 | 주요 기능 |
| --- | --- |
| `CVRBaseLuaBehaviour` | 모든 CVR Lua 스크립트 컴포넌트의 기본 클래스입니다. [Lua 스크립트 컴포넌트](./lua-behaviour)를 참조합니다. |
| `CVRLuaClientBehaviour` | 프롭이나 아바타의 클라이언트 측 Lua 스크립트 컴포넌트 |
| `CVRBaseLuaBehaviour.BoundObject` | Bound Objects의 개별 항목(이름과 참조) |
| `CVRAssetInfo` | 에셋 루트에 들어 있는 `AssetType`, GUID, 업로드 정보 |

### CCK 열거형 [#cck-enums]

모듈은 CCK 열거형도 제공하므로 `CCK.PropPrivacy.owner`처럼 바로 사용할 수 있습니다(다른 값은 `CCK.PropPrivacy.everyone`입니다). 열거형은 `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type`(`CVRMaterialDriverTask.Type`)입니다.

### CCK 오브젝트 생성 [#creating-cck-objects]

대부분의 CCK 타입은 씬에서 가져오지만 일부는 Lua에서 직접 생성할 수 있습니다.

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

| 타입 | 주요 기능 |
| --- | --- |
| `RCC` | RCC의 주요 기능에 접근하는 진입점입니다. 인스턴스 생성과 정적 멤버 사용은 월드 스크립트에서만 가능합니다. |
| `RCC_CarControllerV3` | 가속, 제동, 조향, 기어, 오디오 설정, 바퀴 손상을 다루는 차량 컨트롤러 |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 물리 서브스텝 설정 구조체 |
| `RCC_CarControllerV3.Gear` | 각 기어의 기어비 구조체 |
| `RCC_Camera`, `RCC_CinematicCamera` | 차량 카메라 리그 |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | 차량 외관 부품 |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC 전역 상태 및 설정 |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | 차량 기능을 지원하기 위해 월드에 배치하는 컴포넌트 |
| `RCC_Inputs` | 입력 구조체(가속, 제동, 조향, 핸드브레이크, 클러치) |

모듈의 열거형 `AudioType`, `IndicatorsOn`, `WheelDamage`, `WheelType`은 모두 `RCC_CarControllerV3`의 중첩 타입입니다.
