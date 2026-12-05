---
title: "UnityEngine 바인딩"
description: "ChilloutVR Lua에서 UnityEngine, UnityEngine.AI, UnityEngine.UI 모듈을 통해 사용할 수 있는 Unity 타입을 정리합니다."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

스크립트에서 씬을 다룰 때는 주로 이 세 모듈을 사용합니다. `require("UnityEngine")`은 수학 구조체, GameObject, 렌더링, 애니메이션, 물리, 오디오, 파티클 등 Unity의 핵심 타입을 제공합니다. `require("UnityEngine.AI")`는 내비게이션 타입을, `require("UnityEngine.UI")`는 uGUI 컴포넌트를 제공합니다. 래퍼는 Unity 멤버의 이름을 그대로 사용하며, 보통 스크립트가 속한 콘텐츠 안의 오브젝트에만 값을 쓸 수 있습니다.

래퍼의 동작 방식은 [바인딩 목록](./bindings), 접근 규칙은 [실행 환경과 권한](./context-and-permissions)을 참고하세요. 현재 게임 빌드는 Unity 6을 사용하므로 래퍼에 `PhysicsMaterial`(기존 `PhysicMaterial`), `transformHandle`, `GetEntityId`, `Time.timeAsRational` 같은 최신 Unity 멤버가 포함되어 있습니다.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

가장 큰 모듈이므로 표에서는 각 래퍼의 주요 멤버만 소개합니다. 래퍼 클래스 이름이 나와 있다면, 현재 게임 빌드에서 제공하는 멤버의 전체 목록은 해당 클래스에서 확인하세요.

### 기본 수학 및 지오메트리(구조체)

이 구조체는 `_LUASTRUCT_Scripted<Name>` 형태로 제공되며 값으로 전달됩니다. 모듈은 `UnityEngine.NewVector3(x, y, z)`, `UnityEngine.NewQuaternion(...)` 같은 생성자도 제공합니다.

| 래퍼가 제공하는 타입 | 멤버 |
| --- | --- |
| `Vector2` | `x`, `y`, 산술 연산, 내적, 선형 보간, 벡터의 크기. `_LUASTRUCT_ScriptedVector2`를 참고하세요. |
| `Vector2Int` | 정수 성분으로 이루어진 2D 벡터입니다. |
| `Vector3` | `x`, `y`, `z`와 각종 수학 연산을 제공합니다(`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 정수 성분으로 이루어진 3D 벡터입니다. |
| `Vector4` | `x`, `y`, `z`, `w`, 선형 보간, 투영, 내적, 거리 계산. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | 4×4 행렬의 기본 연산을 제공합니다. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | 채널당 1바이트를 쓰는 색상입니다. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | 정수 좌표와 크기를 쓰는 사각형입니다. |
| `RectOffset` | 왼쪽, 오른쪽, 위쪽, 아래쪽 여백입니다. |
| `Bounds` | 축에 정렬된 바운딩 박스입니다. `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | 정수 좌표로 표현한 축 정렬 바운딩 박스(AABB)입니다. |
| `BoneWeight` | 스키닝된 메시의 본 가중치 묶음입니다. |
| `BoundingSphere` | 중심과 반지름으로 표현합니다. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | 충돌 접촉점입니다(`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | 물리 관절 파라미터를 담는 구조체입니다. |
| `ArticulationDrive` | ArticulationBody의 드라이브 파라미터입니다. |
| `SphericalHarmonicsL2` | 주변광 프로브의 계수입니다. |
| `WheelHit` | WheelCollider가 감지한 접지 정보입니다. |
| `LayerMask` | 레이어 비트마스크를 다루는 헬퍼입니다. |

### 정적 헬퍼

`UnityEngine.Mathf.Sin(x)`처럼 모듈의 싱글턴을 통해 접근합니다.

| 래퍼가 제공하는 타입 | 멤버 |
| --- | --- |
| `Mathf` | Unity `Mathf`의 모든 정적 멤버를 제공합니다. `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately` 등입니다. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. `_LUAINSTANCE_ScriptedPhysics`를 참고하세요. |
| `Graphics` | 블릿과 그리기에 쓰는 헬퍼입니다. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | 휴머노이드의 Transform을 최적화하거나 최적화를 해제합니다. |
| `AudioRenderer`, `AudioSettings` | 오디오 재생 설정입니다. |
| `RenderSettings` | 스카이박스, 주변광, 안개 설정입니다. |
| `Compass` | 모바일 기기의 나침반입니다. Lua에서 접근할 수 있지만 데스크톱에서는 동작하지 않을 수 있습니다. |

### GameObject 계층, 컴포넌트, Transform

| 래퍼가 제공하는 타입 | 주요 멤버 |
| --- | --- |
| `UnityEngine.Object` | 모든 Unity 오브젝트의 기본 타입입니다. `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate`(접근 제한 적용), 동등 비교 기능. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. 컴포넌트를 찾을 때는 공통 [컴포넌트 헬퍼](./bindings#component-helpers)를 사용합니다. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, 하위 오브젝트 순회, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. `_LUAINSTANCE_ScriptedTransform`을 참고하세요. |
| `RectTransform` | `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`가 추가됩니다. `_LUAINSTANCE_ScriptedRectTransform`을 참고하세요. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | 기본 클래스의 멤버를 제공합니다. 주로 `gameObject`, `transform`, `enabled`와 동등 비교 기능입니다. |

### 렌더링과 메시

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `material`을 설정하면 머티리얼을 교체하며, `SELF` 범위 안에서만 설정할 수 있습니다. `_LUAINSTANCE_ScriptedMeshRenderer`와 `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`를 참고하세요. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. `_LUAINSTANCE_ScriptedMesh`를 참고하세요. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | 기본 텍스처 타입입니다. `width`, `height`, `format`, `filterMode`, `wrapMode`. `GraphicsTexture`(`UnityEngine.Rendering.GraphicsTexture`)는 현재 게임 빌드에서 추가됐습니다. `Texture2D`에는 다음 멤버가 더 있습니다. `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | 전체 멤버는 `_LUAINSTANCE_ScriptedCamera`에서 확인할 수 있습니다. 주요 멤버는 `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` 등이며, 렌더링 파이프라인의 읽기 전용 속성도 다수 포함됩니다. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | 컬링 파이프라인의 파라미터를 담는 구조체입니다. |

### 애니메이션

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | 레거시 애니메이션 컴포넌트입니다(재생, 크로스페이드, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | 레거시 애니메이션 상태입니다. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator 컨트롤러 에셋입니다. AnimatorOverrideController에는 `this[clipName]` 인덱서가 있습니다. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | 휴머노이드 아바타 에셋과 마스크입니다. |
| `Motion` | 블렌드 트리에서 쓰는 모션의 기본 타입입니다. |

`AnimatorClipInfo`, `AnimatorStateInfo`, `AnimatorTransitionInfo` 구조체에도 래퍼가 있습니다. Animator에서 정보를 조회할 때 이 값 타입들이 반환됩니다.

### 물리

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | PhysX 연결 구조를 다루는 래퍼입니다. 드라이브 및 관절 설정, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, 타입별 크기 필드 (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | 표준 물리 관절의 멤버입니다. `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, 축별 드라이브. |
| `Collision`, `Collision2D` | 충돌 페이로드입니다. `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | 천을 시뮬레이션하는 컴포넌트입니다. |
| `ConstantForce`, `ConstantForce2D` | 일정한 힘을 가하는 컴포넌트입니다. |
| `PhysicsMaterial2D` | 2D 물리 머티리얼입니다. |
| `PhysicsUpdateBehaviour2D` | 2D 이펙터의 기본 클래스입니다. |

### 2D 물리

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D 관절의 기본 클래스입니다. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 2D 물리 영역에 효과를 적용하는 이펙터입니다. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D 콜라이더입니다. `size`, `radius`, `edgeRadius`, `usedByComposite`, 접촉 정보 조회 기능. |

### 오디오

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | 영역에 적용할 잔향 프리셋입니다. |
| `AudioBehaviour` | 기본 클래스입니다. |

### 파티클

`ParticleSystem` 래퍼에는 다음 중첩 구조체가 있습니다. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. 각 구조체는 같은 이름의 Unity 모듈에 대응하며, 해당 모듈의 토글과 애니메이션 커브를 제공합니다. 전체 멤버는 `_LUAINSTANCE_ScriptedParticleSystem`을 참고하세요.

### 기타 타입, 씬, 에셋

| 래퍼가 제공하는 타입 | 설명 |
| --- | --- |
| `Scene` | 씬 구조체입니다. `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | 레거시 3D 텍스트입니다. `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | 나무나 임포스터를 표시하는 빌보드입니다. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `NavMesh` | 내비게이션 메시를 조회하는 전역 정적 헬퍼입니다. `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`와 링크 헬퍼(`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`)를 제공합니다. `UnityEngineAI.NavMesh.*` 형태로 접근합니다. `_LUASTATIC_ScriptedNavMesh`를 참고하세요. |
| `NavMeshAgent` | 내비게이션 에이전트 컴포넌트입니다. `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. `_LUAINSTANCE_ScriptedNavMeshAgent`를 참고하세요. |
| `NavMeshData` | 베이크한 내비게이션 메시 에셋입니다. |
| `NavMeshHit` | `SamplePosition`이나 `Raycast`의 결과를 담는 구조체입니다. `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| 래퍼가 제공하는 타입 | 개요 |
| --- | --- |
| `UIBehaviour` | `IsActive`와 `IsDestroyed`를 제공하는 uGUI 기본 클래스입니다. |
| `AnimationTriggers` | `Selectable`의 트리거 이름을 묶어 둔 타입입니다(`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | 메시를 변경하는 UI 효과의 기본 클래스입니다. |
| `BaseRaycaster` | UI 레이캐스터의 기본 클래스입니다. |
| `Button` | `onClick` 이벤트, `interactable`, 전환, `OnSubmit`. `_LUAINSTANCE_ScriptedButton`을 참고하세요. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | 텍스트 스타일을 담는 구조체입니다. `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | 렌더링할 수 있는 UI 요소의 기본 클래스입니다. `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Canvas용 레이캐스터입니다. `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | 하위 그래픽의 `maskable` 플래그를 제공합니다. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | 선택할 수 있는 UI 위젯의 기본 클래스입니다. `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
