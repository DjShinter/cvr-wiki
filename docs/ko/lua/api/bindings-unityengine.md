---
title: "UnityEngine 바인딩"
description: "ChilloutVR Lua의 UnityEngine, UnityEngine.AI, UnityEngine.UI 모듈에서 사용할 수 있는 Unity 타입 목록입니다."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Lua 스크립트에서 씬을 다룰 때는 주로 이 세 모듈을 사용합니다. `require("UnityEngine")`으로 수학 구조체, GameObject, 렌더링, 애니메이션, 물리, 오디오, 파티클 등 Unity의 핵심 타입을 불러오며, `require("UnityEngine.AI")`로는 내비게이션 타입을, `require("UnityEngine.UI")`로는 uGUI 컴포넌트를 불러옵니다. 래퍼의 멤버 이름은 Unity와 같으며, 값을 쓰려면 대개 대상 오브젝트가 스크립트가 속한 콘텐츠 안에 있어야 합니다.

래퍼의 동작은 [바인딩 목록](./bindings)에, 멤버에 접근할 때 적용되는 규칙은 [컨텍스트와 권한](./context-and-permissions)에 나와 있습니다. 현재 게임 빌드는 Unity 6을 사용하므로 래퍼에서도 `PhysicsMaterial`(이전 이름은 `PhysicMaterial`), `transformHandle`, `GetEntityId`, `Time.timeAsRational` 등 Unity의 새 멤버를 제공합니다.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

세 모듈 중 타입이 가장 많은 모듈이므로, 아래 표에서는 모든 멤버를 하나씩 열거하지 않고 래퍼별 주요 기능을 설명합니다. 래퍼 클래스 이름을 표에 명시한 경우 해당 클래스에서 현재 게임 빌드의 전체 멤버 목록을 확인할 수 있습니다.

### 기본 수학 및 지오메트리 구조체 [#core-math--geometry-structs]

이 구조체는 `_LUASTRUCT_Scripted<Name>` 형태의 래퍼로 제공되며, 함수에 넘길 때는 값으로 전달됩니다. `UnityEngine.NewVector3(x, y, z)`나 `UnityEngine.NewQuaternion(...)`처럼 구조체를 직접 만들 수 있는 생성자도 모듈에서 제공합니다.

| 래퍼가 제공하는 타입 | 멤버 |
| --- | --- |
| `Vector2` | `x`, `y` 성분과 산술 연산, 내적, 선형 보간, 크기 계산을 제공합니다. 전체 멤버는 `_LUASTRUCT_ScriptedVector2`에서 확인할 수 있습니다. |
| `Vector2Int` | 두 성분이 모두 정수인 2차원 벡터 |
| `Vector3` | `x`, `y`, `z` 성분과 벡터의 일반 수학 연산을 두루 제공합니다(`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 세 성분이 모두 정수인 3차원 벡터 |
| `Vector4` | `x`, `y`, `z`, `w` 성분과 선형 보간, 투영, 내적, 거리 계산 |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | 4×4 행렬의 기본 연산 |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | 각 채널을 1바이트로 저장하는 색상 |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | 위치와 크기를 정수로 나타낸 사각형 |
| `RectOffset` | 사각형의 왼쪽, 오른쪽, 위쪽, 아래쪽 여백 |
| `Bounds` | 축 정렬 바운딩 박스로, `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`를 제공합니다. |
| `BoundsInt` | 정수로 표현하는 축 정렬 바운딩 박스(AABB) |
| `BoneWeight` | 스키닝된 메시에 적용할 본 가중치 묶음 |
| `BoundingSphere` | 중심과 반지름으로 정의한 경계 구 |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | 충돌이 일어난 접촉점(`point`, `normal`, `separation`, `thisCollider`, `otherCollider`) |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | 물리 관절 설정값을 담는 구조체 |
| `ArticulationDrive` | ArticulationBody의 드라이브 설정값 |
| `SphericalHarmonicsL2` | 환경광 프로브 계수 |
| `WheelHit` | WheelCollider로 감지한 바퀴의 접지 정보 |
| `LayerMask` | 레이어 비트 마스크를 다루는 헬퍼 |

### 정적 헬퍼 [#static-helpers]

정적 헬퍼에는 `UnityEngine.Mathf.Sin(x)`처럼 모듈의 싱글턴을 통해 접근합니다.

| 래퍼가 제공하는 타입 | 멤버 |
| --- | --- |
| `Mathf` | Unity `Mathf`의 정적 멤버를 모두 제공합니다. `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`가 여기에 포함됩니다. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`를 제공하며, 전체 목록은 `_LUAINSTANCE_ScriptedPhysics`에서 확인할 수 있습니다. |
| `Graphics` | 블릿 및 그리기용 헬퍼 |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | 휴머노이드의 트랜스폼 계층을 최적화하거나 원래대로 되돌립니다. |
| `AudioRenderer`, `AudioSettings` | 오디오 재생 관련 설정 |
| `RenderSettings` | 스카이박스, 환경광, 안개 설정 |
| `Compass` | 모바일 기기의 나침반 기능으로, Lua에서 접근할 수 있으나 데스크톱에서는 동작하지 않을 수 있습니다. |

### GameObject 계층 구조, 컴포넌트, 트랜스폼 [#gameobject-tree-components-transforms]

| 래퍼가 제공하는 타입 | 주요 멤버 |
| --- | --- |
| `UnityEngine.Object` | 모든 Unity 오브젝트의 기본 타입으로, `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate`(접근 제한), 동등 비교 기능을 제공합니다. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`를 제공합니다. 컴포넌트 검색에는 공통 [컴포넌트 헬퍼](./bindings#component-helpers)를 사용합니다. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, 자식 오브젝트 순회, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`을 제공합니다. 전체 멤버는 `_LUAINSTANCE_ScriptedTransform`에 나와 있습니다. |
| `RectTransform` | `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`가 추가되며, 전체 멤버는 `_LUAINSTANCE_ScriptedRectTransform`에서 확인할 수 있습니다. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | 기본 클래스의 주요 기능인 `gameObject`, `transform`, `enabled`, 동등 비교 등을 제공합니다. |

### 렌더링과 메시 [#rendering--mesh]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`를 제공합니다. `material`에 값을 쓰면 머티리얼이 교체되며, 이 작업은 `SELF` 범위에서만 허용됩니다. 전체 멤버는 `_LUAINSTANCE_ScriptedMeshRenderer`와 `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`에 나와 있습니다. |
| `Mesh` | 주요 멤버는 `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`이며, 전체 목록은 `_LUAINSTANCE_ScriptedMesh`에 나와 있습니다. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | 기본 텍스처 타입으로 `width`, `height`, `format`, `filterMode`, `wrapMode` 등을 제공합니다. 이 중 `GraphicsTexture`(`UnityEngine.Rendering.GraphicsTexture`)는 현재 게임 빌드에서 추가됐으며, `Texture2D`에는 `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`가 더 있습니다. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | 전체 멤버 목록은 `_LUAINSTANCE_ScriptedCamera`에 나와 있습니다. `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` 외에 렌더링 파이프라인의 읽기 전용 속성도 여럿 제공합니다. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | 컬링 파이프라인 설정값을 담는 구조체 |

### 애니메이션 [#animation]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | 재생, 크로스페이드, 재생 상태 확인(IsPlaying)을 지원하는 레거시 애니메이션 컴포넌트 |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | 레거시 애니메이션의 상태 |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator 컨트롤러 에셋이며, 오버라이드 컨트롤러에는 `this[clipName]` 인덱서가 있습니다. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | 휴머노이드 아바타 에셋 및 아바타 마스크 |
| `Motion` | 블렌드 트리 모션의 기본 타입 |

`AnimatorClipInfo`, `AnimatorStateInfo`, `AnimatorTransitionInfo`에도 래퍼가 제공되며, Animator에서 정보를 조회하면 이러한 구조체가 값 타입으로 반환됩니다.

### 물리 [#physics]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | PhysX 연결 구조를 감싸며 드라이브와 관절 설정, `linearVelocity`, `AddForce`를 제공합니다. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`와 타입에 따라 달라지는 크기 필드(`size`, `radius`, `center`, `height`) |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | 일반 물리 관절에서 사용하는 `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, 축별 드라이브 |
| `Collision`, `Collision2D` | 충돌 시 전달되는 페이로드로, `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`를 담습니다. |
| `Cloth` | 천의 움직임을 시뮬레이션하는 컴포넌트 |
| `ConstantForce`, `ConstantForce2D` | 오브젝트에 일정한 힘을 가하는 컴포넌트 |
| `PhysicsMaterial2D` | 2D 물리에 사용하는 머티리얼 |
| `PhysicsUpdateBehaviour2D` | 2D 이펙터가 상속하는 기본 클래스 |

### 2D 물리 [#physics-2d]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D 관절이 상속하는 기본 클래스 |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 영역에 물리 효과를 적용하는 2D 이펙터 |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | `size`, `radius`, `edgeRadius`, `usedByComposite`, 접촉 정보 조회 기능을 제공하는 2D 콜라이더 |

### 오디오 [#audio]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | 영역별 잔향 프리셋 |
| `AudioBehaviour` | 오디오 컴포넌트의 기본 클래스 |

### 파티클 [#particles]

`ParticleSystem` 래퍼는 다음 중첩 구조체를 제공합니다. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. 각 구조체는 이름이 같은 Unity 모듈에 대응하므로 해당 모듈의 토글과 애니메이션 커브에 접근할 수 있습니다. 래퍼가 제공하는 전체 멤버는 `_LUAINSTANCE_ScriptedParticleSystem`에 나와 있습니다.

### 씬, 에셋 및 기타 타입 [#misc--scene--assets]

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`로 씬 정보를 제공하는 구조체 |
| `TextMesh` | `text`, `font`, `fontSize`, `color`, `alignment`를 제공하는 레거시 3D 텍스트 컴포넌트 |
| `BillboardAsset` | 나무 또는 임포스터에 사용하는 빌보드 |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `NavMesh` | 내비게이션 메시를 전역에서 조회할 수 있는 정적 헬퍼입니다. `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`와 링크 헬퍼(`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`)를 제공합니다. `UnityEngineAI.NavMesh.*` 형식으로 접근하며, 전체 멤버는 `_LUASTATIC_ScriptedNavMesh`에 나와 있습니다. |
| `NavMeshAgent` | `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`를 제공하는 내비게이션 에이전트 컴포넌트입니다. 전체 멤버는 `_LUAINSTANCE_ScriptedNavMeshAgent`에서 확인할 수 있습니다. |
| `NavMeshData` | 베이크한 내비게이션 메시를 담는 에셋 |
| `NavMeshHit` | `SamplePosition` 또는 `Raycast`의 결과인 `position`, `normal`, `distance`, `mask`, `hit`를 담는 구조체 |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `UIBehaviour` | `IsActive`, `IsDestroyed`를 제공하는 uGUI의 기본 클래스 |
| `AnimationTriggers` | `Selectable`에서 쓸 트리거 이름을 모아 둔 타입(`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`) |
| `BaseMeshEffect` | UI 메시를 수정하는 효과의 기본 클래스 |
| `BaseRaycaster` | UI 레이캐스터가 상속하는 기본 클래스 |
| `Button` | `onClick` 이벤트와 `interactable`, 전환 기능, `OnSubmit`을 제공합니다. 전체 멤버는 `_LUAINSTANCE_ScriptedButton`에 나와 있습니다. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | 텍스트 스타일을 설정하는 `font`, `fontSize`, `fontStyle`, `alignment`를 담는 구조체 |
| `Graphic` | 화면에 그릴 수 있는 UI 요소의 기본 클래스로 `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`를 제공합니다. |
| `GraphicRaycaster` | `ignoreReversedGraphics`, `blockingObjects`를 제공하는 Canvas 레이캐스터 |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | 하위 그래픽에 적용하는 `maskable` 플래그 |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | 선택할 수 있는 UI 요소의 기본 클래스로, `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`를 제공합니다. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
