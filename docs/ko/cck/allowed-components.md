---
title: "허용 컴포넌트"
description: "현재 게임 빌드에서 아바타, 프롭, 월드에 포함할 수 있는 Unity, 서드파티 및 CCK 컴포넌트와 허용되는 Unity Event 및 애니메이션 이벤트 호출, 그 외 항목의 처리 방식을 설명합니다."
tags: [cck, avatars, props, worlds, components, unity-events, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentProfiles (Assembly-CSharp.dll)"
sourceHash: "d5c72fa6b23c"
---

게임은 콘텐츠 유형마다 허용하는 컴포넌트 타입 목록을 관리하고 콘텐츠를 로드할 때 목록에 없는 컴포넌트를 삭제합니다. 에디터에서 작동하던 컴포넌트가 게임에서 사라졌거나 월드에서만 사용할 수 있는 컴포넌트로 프롭이나 아바타를 만들려는 경우 이 문서를 확인합니다.

목록은 2026년 12월 31일 정식 빌드 27800784를 기준으로 작성했습니다. 스크립팅 빌드에 해당한다고 표시된 행은 스크립팅 빌드(public-scripting, 빌드 27800895)를 기준으로 합니다. [컴포넌트 레퍼런스](/cck/components/)의 각 컴포넌트에 붙은 배지도 동일한 목록을 따릅니다. 아바타당 오디오 소스 100개와 같은 고정 한도는 [콘텐츠 제한](/cck/content-limits)에 나와 있습니다.

## 허용 목록의 적용 방식 [#how-the-allow-list-works]

게임에서 허용하는 각 컴포넌트 타입에는 규칙이 하나씩 있습니다. 규칙은 컴포넌트를 유지할 수 있는 콘텐츠 유형(다른 플레이어의 아바타, 로컬 아바타, 프롭, 월드, 메뉴의 아바타 미리보기), 컴포넌트를 제거할 수 있는 플레이어 필터 범주, 적용되는 개수 제한을 정합니다. 규칙이 없는 타입은 모든 클라이언트에서 콘텐츠 유형에 관계없이 로드할 때마다 제거됩니다.

게임은 각 컴포넌트의 정확한 타입을 검사합니다. 허용된 컴포넌트를 상속하는 스크립트도 자체 규칙이 있어야 허용되므로 레거시 포인터의 하위 클래스가 각각 목록에 포함되어 있습니다. 직접 작성한 C# 스크립트에는 규칙이 없으므로 커스텀 `MonoBehaviour`는 모두 제거됩니다. 스크립팅 빌드의 WASM 스크립트는 예외입니다. CCK 빌드 과정에서 각 `WasmBehaviour`를 게임에서 허용하는 컴포넌트로 변환하지만, 각 플레이어가 Scripts 필터를 사용하면 아바타와 프롭에서 해당 컴포넌트가 제거될 수 있습니다([플레이어 필터 범주](#viewer-filter-categories) 참고). 누락된 스크립트(프로젝트에 해당 클래스가 더 이상 존재하지 않는 컴포넌트)는 건너뛰며 아무 동작도 하지 않습니다.

게임이 컴포넌트를 제거할 때 같은 GameObject에서 `[RequireComponent]`를 통해 해당 컴포넌트를 필요로 하는 다른 컴포넌트도 모두 제거합니다. 허용되지 않는 트랜스폼을 제거하면 GameObject 전체와 자식 오브젝트를 삭제합니다. 특히 아바타에서는 `RectTransform`이 허용되지 않으므로 UI 오브젝트와 그 하위 오브젝트가 모두 삭제됩니다.

콘텐츠 루트 자체(아바타의 `CVRAvatar` 또는 프롭의 `CVRSpawnable`)는 제거되지 않습니다. 하위 계층에 두 번째 `CVRAvatar` 또는 `CVRSpawnable`가 있으면 다른 컴포넌트와 마찬가지로 검사한 뒤 제거합니다.

## 제거된 컴포넌트 확인 [#finding-out-what-was-removed]

컴포넌트가 제거되어도 플레이어에게 별도의 안내가 표시되지 않고 해당 컴포넌트만 사라집니다. 제거 내역을 확인하려면 Settings를 열고 Experimental의 Content Filter에서 Enable Verbose Logging을 켭니다. 콘텐츠를 로드한 뒤(아바타나 월드는 [로컬 테스트 빌드](/cck/testing-and-performance#testing-local-builds)로 충분하지만 Build & Test에서는 프롭이 소환되지 않으므로 프롭을 업로드한 뒤 소환합니다) `Player.log`에서 다음 로그 줄을 검색합니다([게임 로그](/logs) 참고).

| 로그 줄 | 의미 |
|----------|---------------|
| `Destroying <Type> on <GameObject>.` | 해당 콘텐츠 유형에 대한 규칙이 없거나 플레이어 필터나 개수 제한에 걸려 컴포넌트가 제거되었습니다. 아바타에 대상 텍스처가 없는 카메라처럼 [콘텐츠 제한](/cck/content-limits)의 규칙을 위반한 경우에도 기록됩니다. |
| `UnityEvent calls without a target are not allowed.` | 영구 호출에 대상 오브젝트가 없어 비활성화되었습니다. |
| `UnityEvent calls to <Namespace.Type> are not whitelisted.` | 대상의 타입에 허용된 호출이 전혀 없습니다. |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted.` | 타입은 유효한 대상이지만 해당 메서드나 설정자는 허용되지 않습니다. |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted for <Avatars, Props or Worlds>.` | 호출 자체는 허용되지만 이 콘텐츠 유형에서는 허용되지 않습니다. |
| `UnityEvent calls to objects outside of the content are not allowed.` | 대상이 해당 아바타, 프롭, 월드의 외부에 있습니다. |
| `Error filtering component of type <Type> on GameObject <name>. This component is now being destroyed.` | 컴포넌트 검사에 실패하여 게임이 안전을 위해 제거했습니다. 이 로그는 설정을 꺼도 기록됩니다. |

이 설정을 켜면 로드되는 모든 아바타, 프롭, 월드의 검사 소요 시간까지 로그에 기록되므로 확인을 마친 뒤에는 다시 끕니다.

## CCK 컴포넌트 [#cck-components]

링크가 있는 이름은 해당 컴포넌트 문서로 연결됩니다. 대괄호 안에는 컴포넌트를 제거할 수 있는 플레이어 필터 범주를 표시했습니다([플레이어 필터 범주](#viewer-filter-categories) 참고).

| 허용 위치 | 컴포넌트 |
|------------|------------|
| 아바타 루트만 | [CVR Avatar](/cck/components/cvr-avatar) |
| 프롭 루트 및 월드 | [CVR Spawnable](/cck/components/cvr-spawnable) |
| 아바타, 프롭, 월드 | [CVR Animator Driver](/cck/components/cvr-animator-driver), [CVR Asset Info](/cck/components/cvr-asset-info), [CVR Audio Driver](/cck/components/cvr-audio-driver), [CVR Data Store](/cck/components/data-store), [CVR Distance Constrain](/cck/components/cvr-distance-constrain), [CVR Face Tracking](/cck/components/cvr-face-tracking), [CVR Leg](/cck/components/cvr-leg), [CVR Particle Sound](/cck/components/cvr-particle-sound) [오디오], [CVR Blitter](/cck/components/cvr-blitter) [카메라], [CVR Blitter Controller](/cck/components/cvr-blitter-controller) [카메라], [CVR Camera Helper](/cck/components/cvr-camera-helper), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) [카메라], [CVR Line Renderer Helper](/cck/components/cvr-line-renderer-helper), [CVR Material Driver](/cck/components/cvr-material-driver), [CVR Material Updater](/cck/components/cvr-material-updater), [CVR Skybox Manipulator](/cck/components/cvr-skybox-manipulator), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) [카메라], [Player Material Parser](/cck/components/player-material-parser), [CVR Pointer](/cck/components/cvr-pointer), [CVR Advanced Avatar Settings Pointer](/cck/components/cvr-advanced-avatar-settings-pointer), [CVR Toggle State Pointer](/cck/components/cvr-toggle-state-pointer), [CVR Movement Parent](/cck/components/cvr-movement-parent) [이동 부모] |
| 아바타, 프롭 | [CVR Material Data Provider](/cck/components/cvr-material-data-provider) [카메라], [CVR Render Controller](/cck/components/cvr-render-controller) [카메라] |
| 로컬 아바타, 프롭, 월드 | [CVR Parameter Stream](/cck/components/cvr-parameter-stream), [CVR Snapping Point](/cck/components/cvr-snapping-point) |
| 로컬 아바타, 월드 | [CVR Haptic Area Chest](/cck/components/cvr-haptic-area-chest) |
| 로컬 아바타 전용 | [FPR Exclusion](/cck/components/fpr-exclusion), [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), [CVR Toggle State Trigger](/cck/components/cvr-toggle-state-trigger) |
| 프롭 전용 | [CVR IK Angle Limit](/cck/components/cvr-ik-angle-limit), [CVR IK Hinge Limit](/cck/components/cvr-ik-hinge-limit), [CVR Movement Driver](/cck/components/cvr-movement-driver) |
| 프롭, 월드 | [CVR Attachment](/cck/components/cvr-attachment), [CVR Canvas Wrapper](/cck/components/cvr-canvas-wrapper), [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), [Damage](/cck/components/damage), [Fluid Volume](/cck/components/fluid-volume) [유체 영역], [Force Applicator](/cck/components/force-applicator), [CVR Global Material Property Updater](/cck/components/cvr-global-material-property-updater), [Gravity Zone](/cck/components/gravity-zone) [중력 영역], [CVR Input Field Keyboard Handler](/cck/components/cvr-input-field-keyboard-handler), [CVR Interactable](/cck/components/cvr-interactable), [CVR Nav Controller](/cck/components/cvr-nav-controller), [Object Health](/cck/components/object-health), [Physics Influencer](/cck/components/physics-influencer), [CVR Pickup Object](/cck/components/cvr-pickup-object), [CVR Shared Physics Controller](/cck/components/cvr-shared-physics-controller), [CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger), [CVR Video Player](/cck/components/cvr-video-player) [동영상 플레이어], [CVR Wheel Controller](/cck/components/cvr-wheel-controller), [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| 월드 전용 | [CVR Audio Material Parser](/cck/components/cvr-audio-material-parser), [CVR Avatar Pickup Marker](/cck/components/cvr-avatar-pickup-marker), [Combat System](/cck/components/combat-system), [CVR Content Placard](/cck/components/cvr-content-placard), [Control Point](/cck/components/control-point), [CVR Distance LOD](/cck/components/cvr-distance-lod), [Game Instance Controller](/cck/components/game-instance-controller), [CVR GI Material Updater](/cck/components/cvr-gi-material-updater), [CVR Global Shader Updater](/cck/components/cvr-global-shader-updater), [Gun Controller](/cck/components/gun-controller), [CVR Haptic Zone](/cck/components/cvr-haptic-zone), [CVR LTCGI Adapter](/cck/components/cvr-ltcgi-adapter), [CVR Mirror](/cck/components/cvr-mirror), [CVR Object Sync](/cck/components/cvr-object-sync), [CVR Portal Marker](/cck/components/cvr-portal-marker), [Score Board Controller](/cck/components/score-board-controller), [Spawnable Pickup Marker](/cck/components/spawnable-pickup-marker), [CVR Variable Buffer](/cck/components/cvr-variable-buffer), [CVR World](/cck/components/cvr-world) |
| 스크립팅 빌드에서만 아바타, 프롭, 월드에 허용 | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) [스크립트], WASM 스크립트(CCK 빌드를 거친 직접 작성한 `WasmBehaviour` 컴포넌트) [스크립트] |
| 허용되지 않음 | [CVR Action](/cck/components/cvr-action), [CVR Advanced Avatar Settings Trigger Helper](/cck/components/cvr-advanced-avatar-settings-trigger-helper), [CVR Builder Spawnable](/cck/components/cvr-builder-spawnable), [CVR Object Library](/cck/components/cvr-object-library), [CVR Timeline Sync](/cck/components/cvr-timeline-sync), [CVR Translatable](/cck/components/cvr-translatable), [CVR Warp Point](/cck/components/cvr-warp-point), [CVR World Modifiers](/cck/components/cvr-world-modifiers) |
| 에디터 전용(CCK 빌드에서 제거) | [CCK Build Action](/cck/components/build-action), [CVR Description](/cck/components/cvr-description) |

정식 빌드에는 Lua와 WASM 스크립트에 대한 규칙이 없으므로 모든 아바타, 프롭, 월드에서 제거됩니다. 스크립팅 빌드(public-scripting)에서만 실행됩니다.

## Unity 컴포넌트 [#unity-components]

| 허용 위치 | 컴포넌트 |
|------------|------------|
| 아바타, 프롭, 월드 | `Transform`, `Animator`, `AimConstraint`, `LookAtConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint`, `MeshFilter`, `MeshRenderer`, `SkinnedMeshRenderer`, `LineRenderer`, `TrailRenderer`, `LightProbeProxyVolume`, `Skybox` |
| 아바타, 프롭, 월드(플레이어 필터 적용) | `Camera`와 `Projector` [카메라], `Light` [조명], `AudioSource` [오디오], `AudioChorusFilter`, `AudioDistortionFilter`, `AudioEchoFilter`, `AudioHighPassFilter`, `AudioLowPassFilter`, `AudioReverbFilter` [오디오 필터], `ParticleSystem`, `ParticleSystemRenderer`, `ParticleSystemForceField` [파티클], `BoxCollider`, `CapsuleCollider`, `MeshCollider`, `SphereCollider` [콜라이더] |
| 아바타, 프롭, 월드(물리) | `Rigidbody`, `WheelCollider`, `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `ConstantForce` |
| 프롭, 월드 | `RectTransform`, `WindZone` [바람 영역], `NavMeshAgent`, `NavMeshObstacle`, `OffMeshLink` |
| 프롭, 월드(UI) | `Canvas`, `CanvasGroup`, `CanvasRenderer`, `GraphicRaycaster`, `Button`, `Dropdown`, `Image`, `RawImage`, `InputField`, `Text`, `Toggle`, `Slider`, `Scrollbar`, `ScrollRect`, `Mask`, `RectMask2D`, `LayoutElement`, `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `ContentSizeFitter`, `TextMeshPro`, `TextMeshProUGUI`, `TMP_Dropdown`, `TMP_InputField`, `MPImage` (Modern Procedural UI Kit) |
| 월드 전용(렌더링) | `BillboardRenderer`, `FlareLayer`, `LensFlare`, `LightProbeGroup`, `LODGroup`, `OcclusionArea`, `OcclusionPortal`, `ReflectionProbe`, `SortingGroup`, `SpriteMask`, `SpriteRenderer`, `SpriteShapeRenderer`, `TextMesh`, `Grid`, `Tilemap`, `TilemapRenderer`, `PostProcessLayer`, `PostProcessVolume`, `VideoPlayer` |
| 월드 전용(오디오 및 물리) | `AudioReverbZone`, `ArticulationBody`, `CharacterController`, `Cloth`, `Terrain`, `TerrainCollider`, `Tree`, 모든 2D 물리 타입: `Rigidbody2D`, `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `CustomCollider2D`, `EdgeCollider2D`, `PolygonCollider2D`, `TilemapCollider2D`, `ConstantForce2D`, `AreaEffector2D`, `BuoyancyEffector2D`, `PlatformEffector2D`, `PointEffector2D`, `SurfaceEffector2D`, `DistanceJoint2D`, `FixedJoint2D`, `FrictionJoint2D`, `HingeJoint2D`, `RelativeJoint2D`, `SliderJoint2D`, `SpringJoint2D`, `TargetJoint2D`, `WheelJoint2D` |
| 월드 전용(내비게이션) | `NavMeshLink`, `NavMeshModifier`, `NavMeshModifierVolume`, `NavMeshSurface` |
| 월드 전용(UI) | `AspectRatioFitter`, `CanvasScaler`, `EventTrigger`, `GridLayoutGroup`, `Outline`, `Shadow`, `PositionAsUV1`, `Selectable`, `ToggleGroup`, `PhysicsRaycaster`, `Physics2DRaycaster`, `PanelEventHandler`, `PanelRaycaster`, `SVGImage`, `MPImageBasic`, `TextContainer`, `TMP_ScrollbarEventHandler`, `TMP_SelectionCaret`, `TMP_SpriteAnimator`, `TMP_SubMesh`, `TMP_SubMeshUI` |

프롭의 `Canvas`는 World Space로 설정해야 하며, 아바타와 프롭의 `Camera`에는 Target Texture가 필요합니다. 자세한 내용은 [콘텐츠 제한](/cck/content-limits)에 나와 있습니다.

## 서드파티 컴포넌트 [#third-party-components]

| 패키지 | 아바타, 프롭, 월드 | 프롭, 월드 | 월드 전용 |
|---------|------------------------|---------------|-------------|
| Dynamic Bone | `DynamicBone` [동적 본], `DynamicBoneCollider`, `DynamicBonePlaneCollider` [동적 물리 콜라이더] | | |
| Magica Cloth 1과 2 | `MagicaCloth` [천 유형에 따라 동적 본 또는 동적 메시], `MagicaBoneCloth`, `MagicaBoneSpring` [동적 본], `MagicaMeshCloth` [동적 메시], `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` [동적 본과 동적 메시 모두], `MagicaCapsuleCollider`, `MagicaPlaneCollider`, `MagicaSphereCollider` [동적 물리 콜라이더] | `MagicaWindZone` [바람 영역] | `MagicaAreaWind`, `MagicaDirectionalWind`, `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` |
| Final IK | `AimIK`, `BipedIK`, `CCDIK`, `FABRIK`, `FABRIKRoot`, `FullBodyBipedIK`, `GrounderBipedIK`, `GrounderIK`, `IKExecutionOrder`, `LimbIK`, `LookAtIK`, `RotationLimitAngle`, `RotationLimitHinge`, `RotationLimitPolygonal`, `RotationLimitSpline`, `TwistRelaxer`, `VRIK` | | `AimController`, `AimIKJ`, `AimPoser`, `Amplifier`, `ArmIK`, `BodyTilt`, `CCDIKJ`, `EditorIK`, `FBBIKArmBending`, `FBBIKHeadEffector`, `FingerRig`, `GenericPoser`, `GrounderFBBIK`, `GrounderQuadruped`, `GrounderVRIK`, `HandPoser`, `HitReaction`, `HitReactionVRIK`, `IKJBoneParams`, `Inertia`, `InteractionObject`, `InteractionSystem`, `InteractionTarget`, `InteractionTrigger`, `LegIK`, `LookAtController`, `OffsetPose`, `PenetrationAvoidance`, `RagdollUtility`, `Recoil`, `ShoulderRotator`, `TrigonometricIK`, `VRIKLODController`, `VRIKRootController` |
| Steam Audio | `SteamAudioSource` [오디오 필터] | | `SteamAudioAmbisonicSource`, `SteamAudioBakedListener`, `SteamAudioBakedSource`, `SteamAudioDynamicObject`, `SteamAudioGeometry`, `SteamAudioListener`, `SteamAudioProbeBatch`, `SteamAudioStaticMesh` |
| Realistic Car Controller | | `RCC_CarControllerV3`, `RCC_DashboardInputs`, `RCC_DashboardObjects`, `RCC_Exhaust`, `RCC_Light`, `RCC_SuspensionArm`, `RCC_TrailerAttachPoint`, `RCC_TruckTrailer`, `RCC_UIDashboardObjects`, `RCC_WheelCollider` | 목록의 나머지 모든 `RCC_` 타입(AI, 웨이포인트, 대시보드 디스플레이 및 버튼, 스키드마크, 정류장, 순간이동 장치 등) |
| Vegetation Studio Pro | | | `VegetationSystemPro`, `VegetationStudioManager`, `ColliderSystemPro`, `BiomeMaskArea`, `PersistentVegetationStorage`, `RuntimePrefabSpawner`, `RuntimeObjectInfo`, `VegetationItemInstanceInfo`, `UnityTerrain` |
| 환경 패키지 | | | Azure Sky (`Azure*` 컨트롤러와 `AzureWeatherZone`), AQUAS (`AQUAS_Camera`, `AQUAS_Caustics`, `AQUAS_Container`, `AQUAS_Reflection`, `AQUAS_ReflectNot`, `AQUAS_UnderwaterParameters`), The Vegetation Engine (`TVEManager`와 `TVEGlobal*` 타입 8종) |

2026.6.0부터 월드에서는 표에 나온 Vegetation Studio Pro, AQUAS, The Vegetation Engine 타입만 유지됩니다. `TerrainSystemPro`, `QualityManager`, `WindController`와 마스크, 접촉 반응, 메시 지형 및 베이킹 관련 타입을 포함한 나머지 Vegetation Studio Pro 타입에는 규칙이 없으므로 월드 로드 시 제거됩니다. 나머지 AQUAS 타입을 사용할 수 없게 되면서 부력, 잔물결, 물거품, 투영 그리드, 수중 효과가 더 이상 동작하지 않으며 The Vegetation Engine에서는 `TVEElement`와 `TVEPrefab`을 사용할 수 없게 되었습니다. 제외된 AQUAS 타입과 `MapMagicInfiniteTerrain`은 게임에 아예 존재하지 않으므로 기존 월드에서 계속 사용하더라도 스크립트가 누락되어 아무 동작도 하지 않습니다.

Magica Cloth 2는 천 유형에 따라 범주가 결정됩니다. Bone Cloth와 Bone Spring은 동적 본, Mesh Cloth는 동적 메시로 분류됩니다.

현재 빌드에서 Cinemachine(`GroupWeightManipulator` 포함), Gaia 및 Procedural Worlds, Beautify, Dynamic Fog and Mist, Volumetric Fog and Mist에는 규칙이 없으며, 2026.6.0부터는 Vegetation Studio Pro, AQUAS, The Vegetation Engine의 대부분도 규칙이 없어 다른 미등록 타입과 마찬가지로 월드에서 제거됩니다. 플레이어 카메라는 월드의 기준 카메라에서 Beautify 설정을 가져오지 않습니다.

## 플레이어 필터 범주 [#viewer-filter-categories]

각 플레이어는 친구와 그 외 플레이어를 구분하여 아바타와 프롭에서 제거할 범주를 정할 수 있습니다. Settings의 Content Filters 탭에 아바타용과 프롭용 목록이 각각 있습니다. 월드에는 이 방식으로 컴포넌트를 제거하지 않습니다. 플레이어가 아바타를 강제로 표시하면(Quick Menu의 플레이어 목록에서 Avatar Visibility 아래의 Force Show) 해당 아바타에는 카메라, 조명, 동적 본, 동적 메시, 동적 물리 콜라이더, 스크립트 범주가 적용되지 않습니다. 프롭을 강제로 표시할 때는 이 범주들이 모두 그대로 적용됩니다.

| 범주 | 메뉴 설정 | 제거 대상 |
|----------|--------------|-----------------|
| 오디오 | Loud Audio | 음량과 관계없이 모든 `AudioSource`와 [CVR Particle Sound](/cck/components/cvr-particle-sound)를 제거합니다. 이 범주를 필터링하면 오디오 필터도 제거됩니다. |
| 오디오 필터 | Audio Filters | Unity의 오디오 필터 6종과 `SteamAudioSource`를 제거합니다. |
| 장거리 오디오 | Long Range Audio | 제거되는 항목은 없습니다. 대신 게임의 공간화 플러그인에서 아바타와 프롭의 오디오 소스 및 파티클 사운드를 단거리 오디오로 처리하도록 표시합니다([콘텐츠 필터링](/cck/content-filtering#audio) 참고). |
| 파티클 | Particle Systems | 파티클 시스템과 관련 렌더러, 힘 필드를 제거합니다. |
| 카메라 | Cameras | `Camera`, `Projector`, 위에서 카메라 범주로 표시한 렌더 텍스처 컴포넌트를 제거합니다. |
| 조명 | Lights | `Light` 및 파티클 시스템의 Lights 모듈을 제거합니다. |
| 콜라이더 | Collider/Trigger(프롭의 경우 Prop Animator Triggers Interaction 아래에 위치) | 박스, 캡슐, 메시, 구 콜라이더를 제거하며 아바타에서는 휠 콜라이더도 제거합니다. |
| 동적 본 | Bone Dynamics | Dynamic Bone과 Magica Cloth의 Bone Cloth 및 Bone Spring을 제거합니다. |
| 동적 메시 | Cloth Dynamics | Magica Cloth의 Mesh Cloth를 제거합니다. Magica Cloth 1의 Mesh Spring, Render Deformer, Virtual Deformer는 이 범주와 동적 본을 모두 필터링할 때만 제거됩니다. |
| 동적 물리 콜라이더 | Dynamics Colliders | Dynamic Bone과 Magica Cloth의 콜라이더를 제거합니다. |
| 이동 부모 | Interactions 탭의 Enable Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent)를 제거합니다. |
| 동영상 플레이어, 바람 영역, 유체 영역, 중력 영역 | Video Players, Wind Zones, Fluid Volumes, Gravity Zones | 각 범주에 해당하는 프롭 컴포넌트를 제거합니다. 프롭에만 있는 범주입니다. |
| 스크립트 | Scripts | Lua 스크립트는 유지되지만 실행이 시작되지 않습니다. 스크립팅 빌드에서는 WASM 스크립트를 제거하므로 해당 플레이어 쪽 복사본에 아예 존재하지 않습니다. |
| 커스텀 셰이더 | Custom Shaders | 머티리얼의 셰이더를 교체하며, 제거되는 항목은 없습니다. |

기본값과 Interactions 탭의 충돌 설정은 [콘텐츠 필터링](/cck/content-filtering#filter-settings)에 나와 있습니다.

## Unity Event 호출 대상 [#unity-event-targets]

콘텐츠를 로드할 때 다음 컴포넌트의 UnityEvent에 등록된 영구 호출을 검사합니다. [CVR Attachment](/cck/components/cvr-attachment), [CVR Interactable](/cck/components/cvr-interactable)(Method Call 작업 및 좌석 이벤트), [CVR Snapping Point](/cck/components/cvr-snapping-point), [CVR Video Player](/cck/components/cvr-video-player), [Combat System](/cck/components/combat-system), [Game Instance Controller](/cck/components/game-instance-controller), [Object Health](/cck/components/object-health), uGUI 및 TextMeshPro 컨트롤, `MPImage`, `SVGImage`, `EventTrigger`, `MagicaAvatar`, `MagicaPhysicsManager`, `RCC_UIDashboardObjects`, Final IK의 `InteractionObject` 및 `VRIK`의 발걸음 이벤트, `AzureTimeController`가 해당합니다.

호출이 유지되려면 대상이 있어야 하고, 대상의 정확한 타입과 메서드가 아래 표에서 해당 콘텐츠 유형에 허용되어야 하며, 대상 오브젝트가 같은 아바타, 프롭 또는 월드 안에 있어야 합니다. 그 외의 호출은 삭제하지 않고 비활성화하며(호출 상태를 Off로 설정), 상세 로그에 이유가 기록됩니다([제거된 컴포넌트 확인](#finding-out-what-was-removed) 참고). 아래의 속성은 Unity Event 드롭다운에 표시되는 설정자를 뜻합니다. 이전 Rigidbody 이름은 로드 시 갱신되어 `drag`는 `linearDamping`으로, `angularDrag`는 `angularDamping`으로 바뀌며 GameObject의 `active` 설정자는 `SetActive`로 바뀝니다.

| 대상 | 허용 호출 |
|--------|---------------|
| `GameObject` | `SetActive`, `active`. `name`은 월드 전용 |
| `Transform`, `RectTransform` | `LookAt`, `SetAsFirstSibling`, `SetAsLastSibling`, `SetSiblingIndex`. `SetParent`는 월드 전용 |
| `Animator` | `applyRootMotion`, `enabled`, `feetPivotActive`, `playbackTime`, `speed`, `stabilizeFeet`, `Play`, `PlayInFixedTime`, `ResetTrigger`, `SetTrigger`, `StartPlayback`, `StopPlayback`, `Update`, `WriteDefaultValues` |
| `AudioSource` | `bypassEffects`, `bypassListenerEffects`, `bypassReverbZones`, `clip`, `dopplerLevel`, `enabled`, `ignoreListenerPause`, `ignoreListenerVolume`, `loop`, `maxDistance`, `minDistance`, `mute`, `panStereo`, `pitch`, `playOnAwake`, `reverbZoneMix`, `spatialBlend`, `spatializePostEffects`, `spread`, `time`, `timeSamples`, `volume`, `Pause`, `Play`, `PlayDelayed`, `PlayOneShot`, `Stop`, `UnPause`. `spatialize`는 월드 전용. `priority`는 모든 콘텐츠에서 설정 불가 |
| `ParticleSystem` | `time`, `useAutoRandomSeed`, `Clear`, `Emit`, `Pause`, `Play`, `Simulate`, `Stop`, `TriggerSubEmitter` |
| `ParticleSystemRenderer` | `allowOcclusionWhenDynamic`, `allowRoll`, `cameraVelocityScale`, `enabled`, `lengthScale`, `material`, `maxParticleSize`, `mesh`, `minParticleSize`, `normalDirection`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `shadowBias`, `sharedMaterial`, `velocityScale` |
| `ParticleSystemForceField` | `endRange`, `gravityFocus`, `length`, `multiplyDragByParticleSize`, `multiplyDragByParticleVelocity`, `startRange`, `vectorField` |
| `MeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `material`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `sharedMaterial` |
| `SkinnedMeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `rootBone`, `sharedMaterial`, `sharedMesh`, `skinnedMotionVectors`, `updateWhenOffscreen` |
| `LineRenderer` | `enabled`, `endWidth`, `loop`, `material`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `useWorldSpace`, `widthMultiplier`, `Simplify` |
| `TrailRenderer` | `allowOcclusionWhenDynamic`, `autodestruct`, `emitting`, `enabled`, `endWidth`, `material`, `minVertexDistance`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `time`, `widthMultiplier`, `Clear` |
| `MeshFilter`, `LightProbeProxyVolume`, `ConstantForce` | `mesh`, `sharedMesh`는 MeshFilter에서 허용, `enabled`는 나머지 두 컴포넌트에서 허용 |
| 박스, 구, 캡슐, 메시 콜라이더 | `enabled`, `isTrigger`, `material`, `sharedMaterial`, 추가로 `radius` (구, 캡슐), `height`, `direction` (캡슐), `convex` (메시) |
| `WheelCollider` | `brakeTorque`, `enabled`, `forceAppPointDistance`, `isTrigger`, `mass`, `material`, `motorTorque`, `radius`, `sharedMaterial`, `sprungMass`, `steerAngle`, `suspensionDistance`, `wheelDampingRate`, `ResetSprungMasses` |
| `Rigidbody` | `angularDamping`, `detectCollisions`, `linearDamping`, `freezeRotation`, `isKinematic`, `mass`, `maxAngularVelocity`, `maxDepenetrationVelocity`, `sleepThreshold`, `solverIterations`, `solverVelocityIterations`, `useGravity`, `ResetCenterOfMass`, `ResetInertiaTensor`, `SetDensity`, `Sleep`, `WakeUp` |
| Fixed, Hinge, Spring, Configurable, Character Joint | `autoConfigureConnectedAnchor`, `breakForce`, `breakTorque`, `connectedBody`, `connectedMassScale`, `enableCollision`, `enablePreprocessing`, `massScale`, 추가로 `connectedAnchor` (Fixed), `useLimits`, `useMotor`, `useSpring` (Hinge), `damper`, `maxDistance`, `minDistance`, `spring`, `tolerance` (Spring), `configuredInWorldSpace`, `projectionAngle`, `projectionDistance`, `swapBodies` (Configurable), `enableProjection`, `projectionAngle`, `projectionDistance` (Character) |
| `Cloth` | `bendingStiffness`, `collisionMassScale`, `damping`, `enableContinuousCollision`, `enabled`, `friction`, `selfCollisionDistance`, `selfCollisionStiffness`, `sleepThreshold`, `stiffnessFrequency`, `useGravity`, `useTethers`, `useVirtualParticles`, `worldAccelerationScale`, `worldVelocityScale`, `ClearTransformMotion`, `SetEnabledFading` |
| `Terrain` | 설정자 29개: `enabled`, `detailObjectDensity`, `detailObjectDistance`, `drawInstanced`, `drawTreesAndFoliage`, `treeBillboardDistance`, `treeDistance`, `terrainData`, `treeCrossFadeLength`, `treeMaximumFullLODCount`, `heightmapPixelError`, `heightmapMaximumLOD`, `basemapDistance`, `lightmapIndex`, `realtimeLightmapIndex`, `lightmapScaleOffset`, `realtimeLightmapScaleOffset`, `shadowCastingMode`, `reflectionProbeUsage`, `materialTemplate`, `drawHeightmap`, `allowAutoConnect`, `groupingID`, `patchBoundsMultiplier`, `treeLODBiasMultiplier`, `collectDetailPatches`, `editorRenderFlags`, `preserveTreePrototypeLayers`, `renderingLayerMask` |
| Constraint 6종 | `constraintActive`, `enabled`, `locked`, `weight`, `RemoveSource`, 추가로 `worldUpObject` (Aim, Look At), `roll`, `useUpObject` (Look At) |
| `NavMeshAgent` | `acceleration`, `agentTypeID`, `angularSpeed`, `areaMask`, `autoBraking`, `autoRepath`, `avoidancePriority`, `baseOffset`, `enabled`, `height`, `isStopped`, `radius`, `speed`, `stoppingDistance`, `updatePosition`, `updateRotation`, `updateUpAxis`, `ResetPath` |
| Final IK | `LookAtIK`, `CCDIK`, `LimbIK`, `FullBodyBipedIK`, `FABRIK`, `FABRIKRoot`: `enabled`, `Disable`, `UpdateSolverExternal`. `VRIK`에는 다음이 추가됩니다. `AutoDetectReferences`, `GuessHandOrientations`. `BipedIK`: `enabled`, `Disable`, `InitiateBipedIK`, `SetSpineWeight`, `SetToDefaults`, `UpdateBipedIK`, `UpdateSolverExternal`. `GrounderIK`, `GrounderBipedIK`: `enabled`, `ResetPosition`. Rotation Limit 컴포넌트: `enabled`, `Disable`,, `SetDefaultLocalRotation`(Rotation Limit Polygonal 제외). `TwistRelaxer`: `enabled` |
| `Image` | `alphaHitTestMinimumThreshold`, `enabled`, `fillAmount`, `fillCenter`, `fillClockwise`, `fillOrigin`, `isMaskingGraphic`, `maskable`, `material`, `overrideSprite`, `pixelsPerUnitMultiplier`, `preserveAspect`, `raycastTarget`, `sprite`, `useSpriteMesh`, `CalculateLayoutInputHorizontal`, `CalculateLayoutInputVertical`, `DisableSpriteOptimizations`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetLayoutDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Text` | `alignByGeometry`, `enabled`, `font`, `fontSize`, `isMaskingGraphic`, `lineSpacing`, `maskable`, `material`, `raycastTarget`, `resizeTextForBestFit`, `resizeTextMaxSize`, `resizeTextMinSize`, `supportRichText`, `text`, 그리고 `Image`와 동일한 레이아웃 및 갱신 표시 메서드(`DisableSpriteOptimizations` 제외) |
| `RawImage` | `enabled`, `isMaskingGraphic`, `maskable`, `material`, `raycastTarget`, `texture`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Canvas`, `GraphicRaycaster`, `CanvasGroup` | Canvas: `enabled`, `normalizedSortingGridSize`, `overridePixelPerfect`, `overrideSorting`, `pixelPerfect`, `planeDistance`, `referencePixelsPerUnit`, `scaleFactor`. Raycaster: `enabled`, `ignoreReversedGraphics`, `blockingObjects`, `blockingMask`. Canvas Group(프롭 및 월드 전용): `enabled`, `alpha`, `interactable`, `blocksRaycasts` |
| `Button`, `Toggle`, `Dropdown` | Button: `enabled`, `image`, `interactable`, `targetGraphic`. Toggle에는 다음이 추가됩니다. `group`, `isOn`, `SetIsOnWithoutNotify`. Dropdown: `alphaFadeSpeed`, `captionImage`, `captionText`, `enabled`, `image`, `interactable`, `itemImage`, `itemText`, `targetGraphic`, `value`, `Hide`, `RefreshShownValue`, `SetValueWithoutNotify`, `Show` |
| 레이아웃 | `ContentSizeFitter`: `enabled`, `SetLayoutHorizontal`, `SetLayoutVertical`. `HorizontalLayoutGroup`, `VerticalLayoutGroup`: `childControl`, `childForceExpand`, `childScale` 설정자 6개, `enabled`, `spacing`, 레이아웃 메서드 4개 |
| `TMP_InputField` | `enabled`, `text`, `SetTextWithoutNotify`, `ForceLabelUpdate`, `MoveTextEnd`, `MoveTextStart` |
| `enabled`만 허용되는 CCK 컴포넌트 | Animator Driver, Material Driver, Material Updater, Movement Parent, Face Tracking, Particle Sound, Distance Constrain, Haptic Area Chest, 모든 포인터 및 트리거 컴포넌트, Spawnable, Snapping Point, Global Material Property Updater, Nav Controller, Wheel Controller, Wheel Hub Controller, Combat System, Data Store, Timeline Sync |
| 기타 CCK 컴포넌트 | Camera Helper: `TakeScreenshot`. Canvas Wrapper: `interactionDistance`, `UpdateColliderForRenderMode`. Input Field Keyboard Handler: `keyboardMode`. Skybox Manipulator: `SkyboxMaterial`, `UseCustomSkyboxMaterial`, `SkyboxMesh`, `UseCustomSkyboxMesh`, `CenterOnEye`, `OriginTransform`, `AlignToWorldSpace`, `LocalPosition`, `LocalRotation`, `LocalScale`. Audio Driver: `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound`. Parameter Stream: `CheckUpdate`. Pickup Object: `Drop`, `ResetLocation`, `ResetFlungStatus`, `IsPickupable`, `SetAutoHold`, `ForceRelease`, `ForcePickup`. Attachment: `Attach`, `DeAttach`. Interactable: `CustomTrigger`, `CustomTriggerAtIndex`, `CancelAllDelays`, `CancelDelayAtIndex`. Variable Buffer: `SetValue`. Object Health: `Respawn`, `Down`, `DealDamageManually`. Game Instance Controller: `EnemyScore`, `JoinTeamAutoBalance`, `LeaveTeam`, `OwnScore`, `StartGame`, `ToggleReady`, `TryJoinTeam`. Gun Controller: `GrantMagazineAmmo`, `GrantReserveAmmo`, `Reload`, `Shoot`, `ShootDown`, `ShootUp`. Video Player: `Next`, `Pause`, `Play`, `Previous`, `SetAudioMode`, `SetNetworkSync`, `SetUrl`. Shared Physics Controller: `SetDefaultUseGravity`, `SetDefaultIsKinematic`, `SetDefaultPlayerCollisionMode`. Leg: `SetUseTargetLocation`. 위 컴포넌트 모두 `enabled`도 허용합니다. |
| 픽업 마커 및 안내판 | Avatar Pickup Marker: `ShowAvatarDetailsPage`, `ChangeAvatar`, `SetGuid`. Spawnable Pickup Marker: `ShowSpawnableDetailsPage`, `SelectSpawnableForSpawn`, `SetGuid`. Content Placard: `SetAvatar`, `SetProp`, `SetWorld`, `SetGroup`, `SetProfile`, `Clear`, `PrimaryAction`, `OpenDetails`(월드 전용). 모두 `enabled`를 허용합니다. |
| 월드 전용 | [CVR World](/cck/components/cvr-world): `ApplyMovementSettings`, `SetBaseMovementSpeed`, `SetSprintMultiplier`, `SetStrafeMultiplier`, `SetCrouchMultiplier`, `SetProneMultiplier`, `SetFlyMultiplier`, `SetInAirMovementMultiplier`, `SetJumpHeight`, `SetAirFriction`, `SetGravity`, `SetObjectGravity`, `SetPlayerGravityAlignmentMode`, `SetPlayerGravityCustomAlignmentValue`, `SetPlayerRemotePlayerVisibility`, `SetPlayerPropVisibility`. LTCGI Adapter: `SetGlobalState`, `SetVideoTexture`. `enabled`는 Audio Material Parser, Custom Render Texture Updater, Global Shader Updater에서 허용 |
| Realistic Car Controller | `RCC_CarControllerV3`: `enabled`, `CheckGrounded`, `CreateWheelColliders`, `DetachTrailer`, `GearShiftDown`, `GearShiftTo`, `GearShiftUp`, `InitGears`, `KillEngine`, `KillOrStartEngine`, `PreviewSmokeParticle`, `Repair`, `SetCanControl`, `SetExternalControl`, `StartEngine`, `SetBehavior`. `RCC_WheelCollider`: `enabled`, `ApplyBrakeTorque`, `ApplyMotorTorque`, `CreateWheelColliders`, `SetBehavior`. `RCC_Light`, `RCC_Exhaust`: `enabled`, `CreateWheelColliders`, `SetBehavior`. `RCC_TruckTrailer`: `enabled`, `AttachTrailer`, `DetachTrailer`. 대시보드 타입과 `RCC_TrailerAttachPoint`: `enabled` |
| 직접 작성한 WASM 스크립트(스크립팅 빌드 전용) | 직접 작성한 스크립트의 `public` 메서드(`WasmBehaviour`) 중 `[ExternallyVisible]`로 표시되고 매개변수가 없거나 `int`, `float`, `string`, `bool`, `UnityEngine.Object` 중 하나를 매개변수로 받는 메서드의 호출입니다. CCK 빌드 과정에서 각 호출을 게임이 허용하는 호출로 변환하며([Unity 이벤트 재연결](/wasm/unity-events-rewiring) 참고), `enabled`도 계속 설정할 수 있습니다. |

Dynamic Bone과 Magica Cloth의 컴포넌트, `CanvasRenderer`, `PlayerMaterialParser`처럼 목록에 포함되어 있지만 허용된 호출이 전혀 없는 타입도 있습니다. TextMeshPro의 텍스트 컴포넌트(`TextMeshPro`, `TextMeshProUGUI`)는 호출 대상에 포함되지 않으므로 Unity Event로 텍스트를 설정할 수 없습니다. 이렇게 설정할 수 있는 TextMeshPro 텍스트는 `TMP_InputField.text`뿐입니다.

## 애니메이션 이벤트 [#animation-events]

콘텐츠를 로드할 때 애니메이터에서 사용하는 클립의 애니메이션 이벤트를 필터링합니다. 함수 이름이 아래 목록에 포함된 이벤트만 유지되며 애니메이터의 GameObject에 있는 해당 컴포넌트에서 실행됩니다. 기타 이벤트는 모두 클립에서 제거되므로 애니메이션 이벤트로 직접 작성한 스크립트를 호출할 수 없습니다. 스크립팅 빌드의 WASM 스크립트도 마찬가지이며 Unity Event로 호출합니다.

| 컴포넌트 | 함수 이름 |
|-----------|----------------|
| [CVR Attachment](/cck/components/cvr-attachment) | `Attach`, `DeAttach` |
| [CVR Interactable](/cck/components/cvr-interactable) | `CustomTrigger` |
| [CVR Spawnable](/cck/components/cvr-spawnable) | `DestroyProp`, `DestroyThis` |
| [CVR Camera Helper](/cck/components/cvr-camera-helper) | `TakeScreenshot` |
| [CVR Audio Driver](/cck/components/cvr-audio-driver) | `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound` |

## 관련 문서 [#related]

개수 한도는 [콘텐츠 제한](/cck/content-limits), 플레이어 필터 설정과 그 외 로드 시 처리 사항은 [콘텐츠 필터링](/cck/content-filtering), 각 CCK 컴포넌트의 설명은 [컴포넌트 레퍼런스](/cck/components/)에서 확인할 수 있습니다.
