---
title: "허용 컴포넌트"
description: "현재 게임 빌드에서 아바타, 프롭, 월드에 허용되는 Unity, 서드파티, CCK 컴포넌트와 Unity Event 및 애니메이션 이벤트 호출, 그 외 항목의 처리 방식을 설명합니다."
tags: [cck, avatars, props, worlds, components, unity-events, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentProfiles (Assembly-CSharp.dll)"
sourceHash: "0fd1e760b046"
---

게임은 콘텐츠 유형별로 허용된 컴포넌트 목록을 관리하며, 목록에 없는 컴포넌트는 콘텐츠를 로드할 때 삭제합니다. 에디터에서는 동작하는 컴포넌트가 게임에서 사라지거나 월드 전용 컴포넌트를 프롭이나 아바타에 사용하려는 경우 이 목록을 확인합니다.

목록은 2026.4.0 정식 빌드(public, 빌드 27217636)와 스크립팅 빌드(public-scripting, 빌드 27217775)를 기준으로 합니다. [컴포넌트 레퍼런스](/cck/components/)의 컴포넌트별 배지도 같은 목록을 따릅니다. 아바타당 오디오 소스 100개와 같은 고정 한도는 [콘텐츠 제한](/cck/content-limits)에 나와 있습니다.

## 허용 목록의 적용 방식 [#how-the-allow-list-works]

`ABI_RC.Core.Util.ContentFiltering.ContentProfiles`는 타입마다 `ComponentRule` 하나를 저장합니다. 규칙에는 허용 위치(`AllowedIn`의 `Avatars`, `LocalAvatar`, `Props`, `Worlds` 및 메뉴의 아바타 미리보기용 `AvatarPreview`), 컴포넌트를 제거할 수 있는 필터 범주(`Removable`), 적용할 개수 제한(`Limited`)이 들어 있습니다. 게임은 이 규칙으로 원격 아바타, 로컬 아바타(아바타 공통 규칙과 `LocalAvatar` 규칙), 아바타 미리보기, 프롭, 월드의 다섯 프로필을 구성합니다.

게임은 컴포넌트의 정확한 런타임 타입을 조회합니다. 허용 타입을 상속하더라도 하위 클래스 자체에 규칙이 있어야 허용되므로 레거시 포인터 하위 클래스도 별도로 나열됩니다. 직접 만든 스크립트는 목록에 포함되지 않으므로 커스텀 `MonoBehaviour`는 모두 제거됩니다. 누락된 스크립트는 건너뛰며 실행되지 않습니다.

필터가 컴포넌트를 제거하면 같은 GameObject에서 `[RequireComponent]`로 그 컴포넌트를 요구하는 컴포넌트도 제거합니다. Transform을 제거할 때는 GameObject와 자식 전체를 삭제합니다. 아바타에는 `RectTransform`을 허용하지 않으므로 아바타에 있는 UI 오브젝트는 하위 오브젝트와 함께 삭제됩니다.

필터는 콘텐츠 루트인 아바타의 `CVRAvatar`나 프롭의 `CVRSpawnable` 자체는 건너뜁니다. 하위 계층에 두 번째 `CVRAvatar` 또는 `CVRSpawnable`가 있으면 다른 컴포넌트와 같은 방식으로 검사해 제거합니다.

## CCK 컴포넌트 [#cck-components]

링크가 있는 이름을 누르면 컴포넌트 문서가 열립니다. 대괄호에는 해당 컴포넌트를 제거할 수 있는 [플레이어 필터 범주](#viewer-filter-categories)를 표시했습니다.

| 허용 콘텐츠 | 컴포넌트 |
|------------|------------|
| 아바타 루트만 | [CVR Avatar](/cck/components/cvr-avatar) |
| 프롭 루트 및 월드 | [CVR Spawnable](/cck/components/cvr-spawnable) |
| 아바타, 프롭, 월드 | [CVR Animator Driver](/cck/components/cvr-animator-driver), [CVR Asset Info](/cck/components/cvr-asset-info), [CVR Audio Driver](/cck/components/cvr-audio-driver), [CVR Data Store](/cck/components/data-store), [CVR Distance Constrain](/cck/components/cvr-distance-constrain), [CVR Face Tracking](/cck/components/cvr-face-tracking), [CVR Leg](/cck/components/cvr-leg), [CVR Particle Sound](/cck/components/cvr-particle-sound) [오디오], [CVR Blitter](/cck/components/cvr-blitter) [카메라], [CVR Blitter Controller](/cck/components/cvr-blitter-controller) [카메라], [CVR Camera Helper](/cck/components/cvr-camera-helper), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) [카메라], [CVR Line Renderer Helper](/cck/components/cvr-line-renderer-helper), [CVR Material Driver](/cck/components/cvr-material-driver), [CVR Material Updater](/cck/components/cvr-material-updater), [CVR Skybox Manipulator](/cck/components/cvr-skybox-manipulator), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) [카메라], [Player Material Parser](/cck/components/player-material-parser), [CVR Pointer](/cck/components/cvr-pointer), [CVR Advanced Avatar Settings Pointer](/cck/components/cvr-advanced-avatar-settings-pointer), [CVR Toggle State Pointer](/cck/components/cvr-toggle-state-pointer), [CVR Movement Parent](/cck/components/cvr-movement-parent) [이동 부모] |
| 아바타, 프롭 | [CVR Material Data Provider](/cck/components/cvr-material-data-provider) [카메라], [CVR Render Controller](/cck/components/cvr-render-controller) [카메라] |
| 로컬 아바타, 프롭, 월드 | [CVR Parameter Stream](/cck/components/cvr-parameter-stream), [CVR Snapping Point](/cck/components/cvr-snapping-point) |
| 로컬 아바타, 월드 | [CVR Haptic Area Chest](/cck/components/cvr-haptic-area-chest) |
| 로컬 아바타만 | [FPR Exclusion](/cck/components/fpr-exclusion), [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), [CVR Toggle State Trigger](/cck/components/cvr-toggle-state-trigger) |
| 프롭만 | [CVR IK Angle Limit](/cck/components/cvr-ik-angle-limit), [CVR IK Hinge Limit](/cck/components/cvr-ik-hinge-limit), [CVR Movement Driver](/cck/components/cvr-movement-driver) |
| 프롭, 월드 | [CVR Attachment](/cck/components/cvr-attachment), [CVR Canvas Wrapper](/cck/components/cvr-canvas-wrapper), [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), [Damage](/cck/components/damage), [Fluid Volume](/cck/components/fluid-volume) [유체 영역], [Force Applicator](/cck/components/force-applicator), [CVR Global Material Property Updater](/cck/components/cvr-global-material-property-updater), [Gravity Zone](/cck/components/gravity-zone) [중력 영역], [CVR Input Field Keyboard Handler](/cck/components/cvr-input-field-keyboard-handler), [CVR Interactable](/cck/components/cvr-interactable), [CVR Nav Controller](/cck/components/cvr-nav-controller), [Object Health](/cck/components/object-health), [Physics Influencer](/cck/components/physics-influencer), [CVR Pickup Object](/cck/components/cvr-pickup-object), [CVR Shared Physics Controller](/cck/components/cvr-shared-physics-controller), [CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger), [CVR Video Player](/cck/components/cvr-video-player) [동영상 플레이어], [CVR Wheel Controller](/cck/components/cvr-wheel-controller), [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| 월드만 | [CVR Audio Material Parser](/cck/components/cvr-audio-material-parser), [CVR Avatar Pickup Marker](/cck/components/cvr-avatar-pickup-marker), [Combat System](/cck/components/combat-system), [CVR Content Placard](/cck/components/cvr-content-placard), [Control Point](/cck/components/control-point), [CVR Distance LOD](/cck/components/cvr-distance-lod), [Game Instance Controller](/cck/components/game-instance-controller), [CVR GI Material Updater](/cck/components/cvr-gi-material-updater), [CVR Global Shader Updater](/cck/components/cvr-global-shader-updater), [Gun Controller](/cck/components/gun-controller), [CVR Haptic Zone](/cck/components/cvr-haptic-zone), [CVR LTCGI Adapter](/cck/components/cvr-ltcgi-adapter), [CVR Mirror](/cck/components/cvr-mirror), [CVR Object Sync](/cck/components/cvr-object-sync), [CVR Portal Marker](/cck/components/cvr-portal-marker), [Score Board Controller](/cck/components/score-board-controller), [Spawnable Pickup Marker](/cck/components/spawnable-pickup-marker), [CVR Variable Buffer](/cck/components/cvr-variable-buffer), [CVR World](/cck/components/cvr-world) |
| 스크립팅 빌드의 아바타, 프롭, 월드 | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) [스크립트], WASM 런타임 타입 `WasmScripting.WasmRuntimeBehaviour`와 `WasmScripting.WasmVMAnchor` |
| 허용되지 않음 | [CVR Action](/cck/components/cvr-action), [CVR Advanced Avatar Settings Trigger Helper](/cck/components/cvr-advanced-avatar-settings-trigger-helper), [CVR Builder Spawnable](/cck/components/cvr-builder-spawnable), [CVR Object Library](/cck/components/cvr-object-library), [CVR Timeline Sync](/cck/components/cvr-timeline-sync), [CVR Translatable](/cck/components/cvr-translatable), [CVR Warp Point](/cck/components/cvr-warp-point), [CVR World Modifiers](/cck/components/cvr-world-modifiers) |
| 에디터 전용(CCK 빌드 시 제거) | [CCK Build Action](/cck/components/build-action), [CVR Description](/cck/components/cvr-description) |

정식 빌드에는 `CVRLuaClientBehaviour` 규칙이 없으므로 모든 아바타, 프롭, 월드에서 Lua 스크립트를 제거합니다. Lua 스크립트는 스크립팅 빌드에서만 실행됩니다.

목록에는 게임이 로드 시 직접 추가하는 타입의 규칙도 있습니다. 포인터와 트리거로부터 만들어지는 `NAK.Contacts.ContactSender`, `ContactReceiver`, `ContactAnimator`, 모든 콘텐츠의 `Koneko.Sensors.Sensor`, 프롭과 월드의 `CVRWindZone`이 이에 해당합니다. 제작자가 직접 추가할 필요는 없습니다.

## Unity 컴포넌트 [#unity-components]

| 허용 콘텐츠 | 컴포넌트 |
|------------|------------|
| 아바타, 프롭, 월드 | `Transform`, `Animator`, `AimConstraint`, `LookAtConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint`, `MeshFilter`, `MeshRenderer`, `SkinnedMeshRenderer`, `LineRenderer`, `TrailRenderer`, `LightProbeProxyVolume`, `Skybox` |
| 아바타, 프롭, 월드(플레이어 필터 적용) | `Camera`와 `Projector` [카메라], `Light` [조명], `AudioSource` [오디오], `AudioChorusFilter`, `AudioDistortionFilter`, `AudioEchoFilter`, `AudioHighPassFilter`, `AudioLowPassFilter`, `AudioReverbFilter` [오디오 필터], `ParticleSystem`, `ParticleSystemRenderer`, `ParticleSystemForceField` [파티클], `BoxCollider`, `CapsuleCollider`, `MeshCollider`, `SphereCollider` [콜라이더] |
| 아바타, 프롭, 월드(물리) | `Rigidbody`, `WheelCollider`, `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `ConstantForce` |
| 프롭, 월드 | `RectTransform`, `WindZone` [바람 영역], `NavMeshAgent`, `NavMeshObstacle`, `OffMeshLink` |
| 프롭, 월드(UI) | `Canvas`, `CanvasGroup`, `CanvasRenderer`, `GraphicRaycaster`, `Button`, `Dropdown`, `Image`, `RawImage`, `InputField`, `Text`, `Toggle`, `Slider`, `Scrollbar`, `ScrollRect`, `Mask`, `RectMask2D`, `LayoutElement`, `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `ContentSizeFitter`, `TextMeshPro`, `TextMeshProUGUI`, `TMP_Dropdown`, `TMP_InputField`, `MPImage` (Modern Procedural UI Kit) |
| 월드만(렌더링) | `BillboardRenderer`, `FlareLayer`, `LensFlare`, `LightProbeGroup`, `LODGroup`, `OcclusionArea`, `OcclusionPortal`, `ReflectionProbe`, `SortingGroup`, `SpriteMask`, `SpriteRenderer`, `SpriteShapeRenderer`, `TextMesh`, `Grid`, `Tilemap`, `TilemapRenderer`, `PostProcessLayer`, `PostProcessVolume`, `VideoPlayer` |
| 월드만(오디오와 물리) | `AudioReverbZone`, `ArticulationBody`, `CharacterController`, `Cloth`, `Terrain`, `TerrainCollider`, `Tree` 및 모든 2D 물리 타입(`Rigidbody2D`, `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `CustomCollider2D`, `EdgeCollider2D`, `PolygonCollider2D`, `TilemapCollider2D`, `ConstantForce2D`, `AreaEffector2D`, `BuoyancyEffector2D`, `PlatformEffector2D`, `PointEffector2D`, `SurfaceEffector2D`, `DistanceJoint2D`, `FixedJoint2D`, `FrictionJoint2D`, `HingeJoint2D`, `RelativeJoint2D`, `SliderJoint2D`, `SpringJoint2D`, `TargetJoint2D`, `WheelJoint2D`) |
| 월드만(내비게이션) | `NavMeshLink`, `NavMeshModifier`, `NavMeshModifierVolume`, `NavMeshSurface` |
| 월드만(UI) | `AspectRatioFitter`, `CanvasScaler`, `EventTrigger`, `GridLayoutGroup`, `Outline`, `Shadow`, `PositionAsUV1`, `Selectable`, `ToggleGroup`, `PhysicsRaycaster`, `Physics2DRaycaster`, `PanelEventHandler`, `PanelRaycaster`, `SVGImage`, `MPImageBasic`, `TextContainer`, `TMP_ScrollbarEventHandler`, `TMP_SelectionCaret`, `TMP_SpriteAnimator`, `TMP_SubMesh`, `TMP_SubMeshUI`, 게임의 `ABI_RC.Core.InteractionSystem.OnPointerEventHandler` |

프롭의 `Canvas`는 World Space여야 하고, 아바타와 프롭의 `Camera`에는 Target Texture가 필요합니다. 자세한 조건은 [콘텐츠 제한](/cck/content-limits)에 나와 있습니다.

## 서드파티 컴포넌트 [#third-party-components]

| 패키지 | 아바타, 프롭, 월드 | 프롭, 월드 | 월드만 |
|---------|------------------------|---------------|-------------|
| Dynamic Bone | `DynamicBone` [동적 본], `DynamicBoneCollider`, `DynamicBonePlaneCollider` [동적 물리 콜라이더] | | |
| Magica Cloth 1과 2 | `MagicaCloth`, `MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` [동적 본 또는 동적 메시], `MagicaCapsuleCollider`, `MagicaPlaneCollider`, `MagicaSphereCollider` [동적 물리 콜라이더] | `MagicaWindZone` [바람 영역] | `MagicaAreaWind`, `MagicaDirectionalWind`, `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` |
| Final IK | `AimIK`, `BipedIK`, `CCDIK`, `FABRIK`, `FABRIKRoot`, `FullBodyBipedIK`, `GrounderBipedIK`, `GrounderIK`, `IKExecutionOrder`, `LimbIK`, `LookAtIK`, `RotationLimitAngle`, `RotationLimitHinge`, `RotationLimitPolygonal`, `RotationLimitSpline`, `TwistRelaxer`, `VRIK` | | `AimController`, `AimIKJ`, `AimPoser`, `Amplifier`, `ArmIK`, `BodyTilt`, `CCDIKJ`, `EditorIK`, `FBBIKArmBending`, `FBBIKHeadEffector`, `FingerRig`, `GenericPoser`, `GrounderFBBIK`, `GrounderQuadruped`, `GrounderVRIK`, `HandPoser`, `HitReaction`, `HitReactionVRIK`, `IKJBoneParams`, `Inertia`, `InteractionObject`, `InteractionSystem`, `InteractionTarget`, `InteractionTrigger`, `LegIK`, `LookAtController`, `OffsetPose`, `PenetrationAvoidance`, `RagdollUtility`, `Recoil`, `ShoulderRotator`, `TrigonometricIK`, `VRIKLODController`, `VRIKRootController` |
| Steam Audio | `SteamAudioSource` [오디오 필터] | | `SteamAudioAmbisonicSource`, `SteamAudioBakedListener`, `SteamAudioBakedSource`, `SteamAudioDynamicObject`, `SteamAudioGeometry`, `SteamAudioListener`, `SteamAudioProbeBatch`, `SteamAudioStaticMesh` |
| Realistic Car Controller | | `RCC_CarControllerV3`, `RCC_DashboardInputs`, `RCC_DashboardObjects`, `RCC_Exhaust`, `RCC_Light`, `RCC_SuspensionArm`, `RCC_TrailerAttachPoint`, `RCC_TruckTrailer`, `RCC_UIDashboardObjects`, `RCC_WheelCollider` | 목록에 있는 그 외의 모든 `RCC_` 타입(AI, 웨이포인트, 대시보드 표시와 버튼, 타이어 자국, 스테이션, 텔레포터 등) |
| Cinemachine | | | 목록에 있는 `Cinemachine` 타입 40개와 `GroupWeightManipulator` |
| Gaia | | | Gaia와 Procedural Worlds의 타입으로, `GaiaGlobal`, `GaiaSceneLighting`, `GaiaSceneWater`, `GaiaUnderwaterEffects`, `PWSkyPostProcessingManager`, `Spawner`, `Stamper`, `WorldMap`, Kronnect의 `VolumetricFog` 포함 |
| Vegetation Studio Pro | | | `VegetationSystemPro`, `VegetationStudioManager`, `TerrainSystemPro`, `ColliderSystemPro`, 마스크, 접촉 반응, 메시 지형 및 베이크 타입, `MapMagicInfiniteTerrain` |
| 환경 패키지 | | | Beautify(`Beautify`), Dynamic Fog and Mist, Volumetric Fog and Mist, Azure Sky(`Azure*` 컨트롤러와 `AzureWeatherZone`), AQUAS(`AQUAS_` 타입 23개), The Vegetation Engine(`TVEManager`, `TVEElement`, `TVEPrefab`, `TVEGlobal*` 타입) |

Magica Cloth 2에서는 천 유형으로 필터 범주를 정합니다. Bone Cloth와 Bone Spring은 동적 본, Mesh Cloth는 동적 메시로 분류합니다.

## 플레이어 필터 범주 [#viewer-filter-categories]

각 플레이어는 친구와 그 외의 플레이어를 구분해 아바타와 프롭에서 제거할 범주를 정합니다. 월드에는 이 필터를 적용하지 않습니다. 아바타를 강제로 표시하면 카메라, 조명, 동적 본, 동적 메시, 동적 물리 콜라이더, 스크립트 범주의 필터가 해당 아바타에는 적용되지 않습니다.

| 범주 | 제거 항목 |
|----------|-----------------|
| 오디오 | `AudioSource`와 [CVR Particle Sound](/cck/components/cvr-particle-sound)를 제거합니다. 이 범주를 필터링하면 오디오 필터도 제거합니다. |
| 오디오 필터 | Unity 오디오 필터 6종과 `SteamAudioSource` |
| 장거리 오디오 | Spatial Blend가 1 미만인 모든 `AudioSource` |
| 파티클 | 파티클 시스템, 해당 Renderer와 힘 필드 |
| 카메라 | `Camera`, `Projector`, 위에서 카메라 범주로 표시한 렌더 텍스처 컴포넌트 |
| 조명 | `Light`와 파티클 시스템의 Lights 모듈 |
| 콜라이더 | 상자, 캡슐, 메시, 구 콜라이더와 아바타의 휠 콜라이더 |
| 동적 본, 동적 메시, 동적 물리 콜라이더 | 위에서 해당 범주로 표시한 Dynamic Bone과 Magica Cloth 컴포넌트 |
| 이동 부모 | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| 동영상 플레이어, 바람 영역, 유체 영역, 중력 영역 | 해당하는 프롭 컴포넌트입니다. 이 범주는 프롭에만 있습니다. |
| 스크립트 | Lua 스크립트는 유지하되 시작하지 않습니다. |
| 커스텀 셰이더 | 컴포넌트는 유지하고 머티리얼의 셰이더를 교체합니다. |

## Unity Event 호출 대상 [#unity-event-targets]

게임은 콘텐츠를 로드할 때 다음 컴포넌트의 UnityEvent에 저장된 영구 호출을 검사합니다. [CVR Attachment](/cck/components/cvr-attachment), [CVR Interactable](/cck/components/cvr-interactable)의 Method Call 작업과 좌석 이벤트, [CVR Snapping Point](/cck/components/cvr-snapping-point), [CVR Video Player](/cck/components/cvr-video-player), [Combat System](/cck/components/combat-system), [Game Instance Controller](/cck/components/game-instance-controller), [Object Health](/cck/components/object-health), uGUI 및 TextMeshPro 컨트롤, `MPImage`, `SVGImage`, `EventTrigger`, `MagicaAvatar`, `MagicaPhysicsManager`, `RCC_UIDashboardObjects`, Final IK의 `InteractionObject`와 `VRIK` 발걸음 이벤트, Cinemachine 카메라 이벤트, `AzureTimeController`가 검사 대상입니다.

호출에 대상이 있고, 대상의 정확한 타입과 메서드가 `ABI_RC.Core.Util.UnityEventsHelper.AllowedEventFunctions`에서 해당 콘텐츠 유형에 허용되며, 대상 오브젝트가 같은 아바타나 프롭 또는 월드 안에 있어야 호출이 유지됩니다. 그 외의 호출은 삭제하지 않고 호출 상태를 Off로 설정합니다. 아래 표에서 속성은 Unity Event 드롭다운에 표시되는 설정자를 가리킵니다. 로드 시 이전 Rigidbody 이름을 변환해 `drag`는 `linearDamping`, `angularDrag`는 `angularDamping`으로 바꾸며, GameObject의 `active` 설정자는 `SetActive`로 바꿉니다.

| 대상 | 허용 호출 |
|--------|---------------|
| `GameObject` | `SetActive`, `active`, 월드에서만 `name` |
| `Transform`, `RectTransform` | `LookAt`, `SetAsFirstSibling`, `SetAsLastSibling`, `SetSiblingIndex`, 월드에서만 `SetParent` |
| `Animator` | `applyRootMotion`, `enabled`, `feetPivotActive`, `playbackTime`, `speed`, `stabilizeFeet`, `Play`, `PlayInFixedTime`, `ResetTrigger`, `SetTrigger`, `StartPlayback`, `StopPlayback`, `Update`, `WriteDefaultValues` |
| `AudioSource` | `bypassEffects`, `bypassListenerEffects`, `bypassReverbZones`, `clip`, `dopplerLevel`, `enabled`, `ignoreListenerPause`, `ignoreListenerVolume`, `loop`, `maxDistance`, `minDistance`, `mute`, `panStereo`, `pitch`, `playOnAwake`, `priority`, `reverbZoneMix`, `spatialBlend`, `spatialize`, `spatializePostEffects`, `spread`, `time`, `timeSamples`, `volume`, `Pause`, `Play`, `PlayDelayed`, `PlayOneShot`, `Stop`, `UnPause` |
| `ParticleSystem` | `time`, `useAutoRandomSeed`, `Clear`, `Emit`, `Pause`, `Play`, `Simulate`, `Stop`, `TriggerSubEmitter` |
| `ParticleSystemRenderer` | `allowOcclusionWhenDynamic`, `allowRoll`, `cameraVelocityScale`, `enabled`, `lengthScale`, `material`, `maxParticleSize`, `mesh`, `minParticleSize`, `normalDirection`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `shadowBias`, `sharedMaterial`, `velocityScale` |
| `ParticleSystemForceField` | `endRange`, `gravityFocus`, `length`, `multiplyDragByParticleSize`, `multiplyDragByParticleVelocity`, `startRange`, `vectorField` |
| `MeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `material`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `sharedMaterial` |
| `SkinnedMeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `rootBone`, `sharedMaterial`, `sharedMesh`, `skinnedMotionVectors`, `updateWhenOffscreen` |
| `LineRenderer` | `enabled`, `endWidth`, `loop`, `material`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `useWorldSpace`, `widthMultiplier`, `Simplify` |
| `TrailRenderer` | `allowOcclusionWhenDynamic`, `autodestruct`, `emitting`, `enabled`, `endWidth`, `material`, `minVertexDistance`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `time`, `widthMultiplier`, `Clear` |
| `MeshFilter`, `LightProbeProxyVolume`, `ConstantForce` | `mesh`, `sharedMesh`는 MeshFilter에서, `enabled`는 나머지 두 타입에서 호출할 수 있습니다. |
| 상자, 구, 캡슐, 메시 콜라이더 | 공통으로 `enabled`, `isTrigger`, `material`, `sharedMaterial`을 허용합니다. 구와 캡슐은 `radius`, 캡슐은 `height`와 `direction`, 메시는 `convex`도 허용합니다. |
| `WheelCollider` | `brakeTorque`, `enabled`, `forceAppPointDistance`, `isTrigger`, `mass`, `material`, `motorTorque`, `radius`, `sharedMaterial`, `sprungMass`, `steerAngle`, `suspensionDistance`, `wheelDampingRate`, `ResetSprungMasses` |
| `Rigidbody` | `angularDamping`, `detectCollisions`, `linearDamping`, `freezeRotation`, `isKinematic`, `mass`, `maxAngularVelocity`, `maxDepenetrationVelocity`, `sleepThreshold`, `solverIterations`, `solverVelocityIterations`, `useGravity`, `ResetCenterOfMass`, `ResetInertiaTensor`, `SetDensity`, `Sleep`, `WakeUp` |
| Fixed Joint, Hinge Joint, Spring Joint, Configurable Joint, Character Joint | 공통으로 `autoConfigureConnectedAnchor`, `breakForce`, `breakTorque`, `connectedBody`, `connectedMassScale`, `enableCollision`, `enablePreprocessing`, `massScale`을 허용합니다. Fixed Joint는 `connectedAnchor`, Hinge Joint는 `useLimits`, `useMotor`, `useSpring`, Spring Joint는 `damper`, `maxDistance`, `minDistance`, `spring`, `tolerance`, Configurable Joint는 `configuredInWorldSpace`, `projectionAngle`, `projectionDistance`, `swapBodies`, Character Joint는 `enableProjection`, `projectionAngle`, `projectionDistance`도 허용합니다. |
| `Cloth` | `bendingStiffness`, `collisionMassScale`, `damping`, `enableContinuousCollision`, `enabled`, `friction`, `selfCollisionDistance`, `selfCollisionStiffness`, `sleepThreshold`, `stiffnessFrequency`, `useGravity`, `useTethers`, `useVirtualParticles`, `worldAccelerationScale`, `worldVelocityScale`, `ClearTransformMotion`, `SetEnabledFading` |
| `Terrain` | 설정자 29개 `enabled`, `detailObjectDensity`, `detailObjectDistance`, `drawInstanced`, `drawTreesAndFoliage`, `treeBillboardDistance`, `treeDistance`, `terrainData`, `treeCrossFadeLength`, `treeMaximumFullLODCount`, `heightmapPixelError`, `heightmapMaximumLOD`, `basemapDistance`, `lightmapIndex`, `realtimeLightmapIndex`, `lightmapScaleOffset`, `realtimeLightmapScaleOffset`, `shadowCastingMode`, `reflectionProbeUsage`, `materialTemplate`, `drawHeightmap`, `allowAutoConnect`, `groupingID`, `patchBoundsMultiplier`, `treeLODBiasMultiplier`, `collectDetailPatches`, `editorRenderFlags`, `preserveTreePrototypeLayers`, `renderingLayerMask` |
| 제약 조건 컴포넌트 6종 | 공통으로 `constraintActive`, `enabled`, `locked`, `weight`, `RemoveSource`를 허용합니다. Aim Constraint와 Look At Constraint는 `worldUpObject`, Look At Constraint는 `roll`, `useUpObject`도 허용합니다. |
| `NavMeshAgent` | `acceleration`, `agentTypeID`, `angularSpeed`, `areaMask`, `autoBraking`, `autoRepath`, `avoidancePriority`, `baseOffset`, `enabled`, `height`, `isStopped`, `radius`, `speed`, `stoppingDistance`, `updatePosition`, `updateRotation`, `updateUpAxis`, `ResetPath` |
| Final IK | `LookAtIK`, `CCDIK`, `LimbIK`, `FullBodyBipedIK`, `FABRIK`, `FABRIKRoot`는 `enabled`, `Disable`, `UpdateSolverExternal`을 허용합니다. `VRIK`는 `AutoDetectReferences`, `GuessHandOrientations`도 허용합니다. `BipedIK`는 `enabled`, `Disable`, `InitiateBipedIK`, `SetSpineWeight`, `SetToDefaults`, `UpdateBipedIK`, `UpdateSolverExternal`을, `GrounderIK`와 `GrounderBipedIK`는 `enabled`, `ResetPosition`을 허용합니다. 회전 제한은 `enabled`, `Disable`을 허용하며 다각형 제한을 제외하면 `SetDefaultLocalRotation`도 허용합니다. `TwistRelaxer`는 `enabled`만 허용합니다. |
| `Image` | `alphaHitTestMinimumThreshold`, `enabled`, `fillAmount`, `fillCenter`, `fillClockwise`, `fillOrigin`, `isMaskingGraphic`, `maskable`, `material`, `overrideSprite`, `pixelsPerUnitMultiplier`, `preserveAspect`, `raycastTarget`, `sprite`, `useSpriteMesh`, `CalculateLayoutInputHorizontal`, `CalculateLayoutInputVertical`, `DisableSpriteOptimizations`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetLayoutDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Text` | `alignByGeometry`, `enabled`, `font`, `fontSize`, `isMaskingGraphic`, `lineSpacing`, `maskable`, `material`, `raycastTarget`, `resizeTextForBestFit`, `resizeTextMaxSize`, `resizeTextMinSize`, `supportRichText`, `text` 및 `Image`와 같은 레이아웃과 갱신 표시 메서드를 허용합니다. `DisableSpriteOptimizations`는 제외됩니다. |
| `RawImage` | `enabled`, `isMaskingGraphic`, `maskable`, `material`, `raycastTarget`, `texture`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Canvas`, `GraphicRaycaster`, `CanvasGroup` | Canvas에서 `enabled`, `normalizedSortingGridSize`, `overridePixelPerfect`, `overrideSorting`, `pixelPerfect`, `planeDistance`, `referencePixelsPerUnit`, `scaleFactor`를 허용합니다. GraphicRaycaster는 `enabled`, `ignoreReversedGraphics`, `blockingObjects`, `blockingMask`를, CanvasGroup(프롭과 월드만)은 `enabled`, `alpha`, `interactable`, `blocksRaycasts`를 허용합니다. |
| `Button`, `Toggle`, `Dropdown` | Button은 `enabled`, `image`, `interactable`, `targetGraphic`을 허용합니다. Toggle은 이에 더해 `group`, `isOn`, `SetIsOnWithoutNotify`를 허용합니다. Dropdown은 `alphaFadeSpeed`, `captionImage`, `captionText`, `enabled`, `image`, `interactable`, `itemImage`, `itemText`, `targetGraphic`, `value`, `Hide`, `RefreshShownValue`, `SetValueWithoutNotify`, `Show`를 허용합니다. |
| 레이아웃 | `ContentSizeFitter`는 `enabled`, `SetLayoutHorizontal`, `SetLayoutVertical`을 허용합니다. `HorizontalLayoutGroup`과 `VerticalLayoutGroup`은 `childControl`, `childForceExpand`, `childScale` 설정자 6개와 `enabled`, `spacing`, 레이아웃 메서드 4개를 허용합니다. |
| `TMP_InputField` | `enabled`, `text`, `SetTextWithoutNotify`, `ForceLabelUpdate`, `MoveTextEnd`, `MoveTextStart` |
| `enabled`만 허용하는 CCK 컴포넌트 | Animator Driver, Material Driver, Material Updater, Movement Parent, Face Tracking, Particle Sound, Distance Constrain, Haptic Area Chest, 모든 포인터와 트리거 컴포넌트, Spawnable, Snapping Point, Global Material Property Updater, Nav Controller, Wheel Controller, Wheel Hub Controller, Combat System, Data Store, Timeline Sync |
| 그 외의 CCK 컴포넌트 | Camera Helper에서 `TakeScreenshot` 호출을 허용합니다. Canvas Wrapper에서 `interactionDistance`, `UpdateColliderForRenderMode` 호출을 허용합니다. Input Field Keyboard Handler에서 `keyboardMode` 호출을 허용합니다. Skybox Manipulator에서 `SkyboxMaterial`, `UseCustomSkyboxMaterial`, `SkyboxMesh`, `UseCustomSkyboxMesh`, `CenterOnEye`, `OriginTransform`, `AlignToWorldSpace`, `LocalPosition`, `LocalRotation`, `LocalScale` 호출을 허용합니다. Audio Driver에서 `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound` 호출을 허용합니다. Parameter Stream에서 `CheckUpdate` 호출을 허용합니다. Pickup Object에서 `Drop`, `ResetLocation`, `ResetFlungStatus`, `IsPickupable`, `SetAutoHold`, `ForceRelease`, `ForcePickup` 호출을 허용합니다. Attachment에서 `Attach`, `DeAttach` 호출을 허용합니다. Interactable에서 `CustomTrigger`, `CustomTriggerAtIndex`, `CancelAllDelays`, `CancelDelayAtIndex` 호출을 허용합니다. Variable Buffer에서 `SetValue` 호출을 허용합니다. Object Health에서 `Respawn`, `Down`, `DealDamageManually` 호출을 허용합니다. Game Instance Controller에서 `EnemyScore`, `JoinTeamAutoBalance`, `LeaveTeam`, `OwnScore`, `StartGame`, `ToggleReady`, `TryJoinTeam` 호출을 허용합니다. Gun Controller에서 `GrantMagazineAmmo`, `GrantReserveAmmo`, `Reload`, `Shoot`, `ShootDown`, `ShootUp` 호출을 허용합니다. Video Player에서 `Next`, `Pause`, `Play`, `Previous`, `SetAudioMode`, `SetNetworkSync`, `SetUrl` 호출을 허용합니다. Shared Physics Controller에서 `SetDefaultUseGravity`, `SetDefaultIsKinematic`, `SetDefaultPlayerCollisionMode` 호출을 허용합니다. Leg에서 `SetUseTargetLocation` | 호출을 허용합니다. 나열된 모든 컴포넌트에는 `enabled`도 허용됩니다. |
| 픽업 마커와 콘텐츠 표지판 | Avatar Pickup Marker에서는 `ShowAvatarDetailsPage`, `ChangeAvatar`, `SetGuid`를, Spawnable Pickup Marker에서는 `ShowSpawnableDetailsPage`, `SelectSpawnableForSpawn`, `SetGuid`를 허용합니다. Content Placard에서는 `SetAvatar`, `SetProp`, `SetWorld`, `SetGroup`, `SetProfile`, `Clear`를 허용하며, 월드에서는 `PrimaryAction`과 `OpenDetails`도 허용합니다. 나열된 모든 컴포넌트에는 `enabled`도 허용됩니다. |
| 월드만 | [CVR World](/cck/components/cvr-world)에서 `ApplyMovementSettings`, `SetBaseMovementSpeed`, `SetSprintMultiplier`, `SetStrafeMultiplier`, `SetCrouchMultiplier`, `SetProneMultiplier`, `SetFlyMultiplier`, `SetInAirMovementMultiplier`, `SetJumpHeight`, `SetAirFriction`, `SetGravity`, `SetObjectGravity`, `SetPlayerGravityAlignmentMode`, `SetPlayerGravityCustomAlignmentValue`, `SetPlayerRemotePlayerVisibility`, `SetPlayerPropVisibility`를 허용합니다. LTCGI Adapter에서는 `SetGlobalState`, `SetVideoTexture`를 허용합니다. Audio Material Parser, Custom Render Texture Updater, Global Shader Updater에는 `enabled`를 허용합니다. |
| Realistic Car Controller | `RCC_CarControllerV3`에서 `enabled`, `CheckGrounded`, `CreateWheelColliders`, `DetachTrailer`, `GearShiftDown`, `GearShiftTo`, `GearShiftUp`, `InitGears`, `KillEngine`, `KillOrStartEngine`, `PreviewSmokeParticle`, `Repair`, `SetCanControl`, `SetExternalControl`, `StartEngine`, `SetBehavior` 호출을 허용합니다. `RCC_WheelCollider`에서 `enabled`, `ApplyBrakeTorque`, `ApplyMotorTorque`, `CreateWheelColliders`, `SetBehavior` 호출을 허용합니다. `RCC_Light`, `RCC_Exhaust`에서 `enabled`, `CreateWheelColliders`, `SetBehavior` 호출을 허용합니다. `RCC_TruckTrailer`에서 `enabled`, `AttachTrailer`, `DetachTrailer` 호출을 허용합니다. 대시보드 타입과 `RCC_TrailerAttachPoint`에서는 `enabled`를 허용합니다. |
| WASM(스크립팅 빌드만) | `WasmRuntimeBehaviour`는 `enabled`, `TriggerScriptEvent`, 타입이 지정된 `TriggerScriptEvent` 변형 5개, `_InternalEvent*Arg` 설정자 5개를 허용합니다. 자세한 내용은 [Unity Events 연결 변경](/wasm/unity-events-rewiring)에 나와 있습니다. |

Dynamic Bone 및 Magica Cloth 컴포넌트, `CanvasRenderer`, `PlayerMaterialParser` 등 일부 타입은 목록에 있어도 허용되는 호출이 없습니다. TextMeshPro의 텍스트 컴포넌트(`TextMeshPro`, `TextMeshProUGUI`)는 Unity Event 대상에 없으므로 이 방식으로 텍스트를 설정할 수 없습니다. Unity Event로 설정할 수 있는 TextMeshPro 텍스트는 `TMP_InputField.text`뿐입니다.

## 애니메이션 이벤트 [#animation-events]

Animator가 사용하는 클립의 애니메이션 이벤트도 같은 방식으로 필터링합니다. 함수 이름이 아래 목록에 있을 때만 이벤트가 유지되며, 게임은 Animator와 같은 GameObject에서 해당 컴포넌트를 찾아 이벤트를 전달합니다.

| 컴포넌트 | 함수 이름 |
|-----------|----------------|
| [CVR Attachment](/cck/components/cvr-attachment) | `Attach`, `DeAttach` |
| [CVR Interactable](/cck/components/cvr-interactable) | `CustomTrigger` |
| [CVR Spawnable](/cck/components/cvr-spawnable) | `DestroyProp`, `DestroyThis` |
| [CVR Camera Helper](/cck/components/cvr-camera-helper) | `TakeScreenshot` |
| [CVR Audio Driver](/cck/components/cvr-audio-driver) | `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound` |

## 관련 문서 [#related]

`Assembly-CSharp.dll`의 관련 타입은 `ABI_RC.Core.Util.ContentFiltering` 네임스페이스의 `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ComponentRule`, `AllowedIn`, `Removable`, `Limited`, `ContentPermissions`, `ContentFilter`와 `ABI_RC.Core.Util.UnityEventsHelper`, `ABI_RC.Core.Util.AnimationEventsHelper`입니다. 개수 제한은 [콘텐츠 제한](/cck/content-limits)에, CCK 컴포넌트별 설명은 [컴포넌트 레퍼런스](/cck/components/)에 나와 있습니다.
