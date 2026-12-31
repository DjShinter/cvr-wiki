---
title: "UnityEngine 바인딩"
description: "ChilloutVR Lua에서 UnityEngine, UnityEngine.AI, UnityEngine.UI 모듈을 통해 사용할 수 있는 Unity 타입입니다."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

스크립트에서 씬을 다룰 때는 대부분 다음 세 모듈을 사용합니다. `require("UnityEngine")`는 Unity의 핵심 타입(수학 구조체, 게임 오브젝트, 렌더링, 애니메이션, 물리, 오디오, 파티클)을, `require("UnityEngine.AI")`는 내비게이션 타입을, `require("UnityEngine.UI")`는 uGUI 컴포넌트를 제공합니다. 멤버 이름은 Unity와 같으므로 각 멤버의 동작은 Unity 공식 문서에서 확인할 수 있습니다. 접근할 수 있는 오브젝트의 멤버는 모두 읽을 수 있지만 설정자와 상태를 변경하는 대부분의 메서드는 스크립트가 속한 콘텐츠 안의 오브젝트에서만 사용할 수 있습니다. 예외는 [컨텍스트와 권한](./context-and-permissions#reading-and-changing-objects)에 나와 있습니다.

각 Unity 타입에서 제공하는 기능은 일부로 제한됩니다. 아래 표에는 대부분의 스크립트에서 필요한 멤버를 정리했으며, 지원되는 모든 오버로드를 열거하지는 않습니다. 제공되지 않는 멤버를 사용하면 오류가 발생합니다. 게임은 Unity 6을 사용하므로 Lua에서도 `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping` 등 Unity 6의 이름(이전 이름인 `velocity`, `drag`, `angularDrag`도 별칭으로 사용 가능)과 `GetEntityId`, `Time.timeAsRational` 같은 최신 멤버를 사용할 수 있습니다. 값, 연산자, 생성자의 동작은 [바인딩 목록](./bindings)에, 접근 규칙은 [컨텍스트와 권한](./context-and-permissions)에 나와 있습니다.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

세 모듈 중 가장 규모가 크므로 아래 표에서는 모든 멤버를 열거하는 대신 각 타입의 주요 기능을 설명합니다. `Mesh`, `MeshFilter`, `CharacterController`, `RenderSettings` 네 타입은 월드 스크립트 전용입니다. 아바타나 프롭 스크립트에서 사용하면 어떤 경우든 오류가 발생합니다.

### 기본 수학 및 지오메트리 구조체 [#core-math--geometry-structs]

이들은 값 타입이므로 읽으면 값의 복사본을 받습니다. `UnityEngine.Vector3(x, y, z)`처럼 타입을 호출하거나 `UnityEngine.NewVector3(x, y, z)` 및 `UnityEngine.NewQuaternion(x, y, z, w)`처럼 해당 타입에 맞는 함수를 호출해 생성합니다.

| 타입 | 멤버 |
| --- | --- |
| `Vector2` | `x`, `y` 성분과 산술 연산, 내적, 선형 보간, 크기 계산 |
| `Vector2Int` | 정수 2차원 벡터 |
| `Vector3` | `x`, `y`, `z` 성분 및 일반 수학 연산 전반(`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`) |
| `Vector3Int` | 정수 3차원 벡터 |
| `Vector4` | `x`, `y`, `z`, `w` 성분과 선형 보간, 투영, 내적, 거리 계산 |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | 4×4 행렬의 기본 연산 |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | 채널별로 1바이트를 사용하는 색상 |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | 정수로 표현한 사각형 |
| `RectOffset` | 왼쪽, 오른쪽, 위쪽, 아래쪽 여백 |
| `Bounds` | 축 정렬 바운딩 박스(`center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`) |
| `BoundsInt` | 정수로 표현한 축 정렬 바운딩 박스(AABB) |
| `BoneWeight` | 스키닝된 메시의 본 가중치 튜플 |
| `BoundingSphere` | 중심과 반지름 |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | 충돌 접촉점(`point`, `normal`, `separation`, `thisCollider`, `otherCollider`) |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | 물리 관절 설정값을 담는 구조체 |
| `ArticulationDrive` | ArticulationBody의 드라이브 설정값 |
| `SphericalHarmonicsL2` | 환경광 프로브 계수 |
| `WheelHit` | WheelCollider로 감지한 지면 접촉 정보 |
| `LayerMask` | 레이어 비트 마스크 헬퍼 |

### 정적 헬퍼 [#static-helpers]

`UnityEngine.Mathf.Sin(x)`처럼 모듈의 싱글턴을 통해 접근합니다.

| 타입 | 멤버 |
| --- | --- |
| `Mathf` | Unity `Mathf`의 모든 정적 멤버(`Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately` 등) |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision`은 월드 스크립트에서만 사용할 수 있습니다. 위치와 방향을 지정할 때 `Raycast`는 `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)`를 인수로 받아 충돌 여부 플래그와 `RaycastHit`를 반환합니다. |
| `Graphics` | 블릿 및 그리기 헬퍼 |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | 휴머노이드의 트랜스폼을 최적화하거나 최적화를 해제합니다. |
| `AudioRenderer`, `AudioSettings` | 재생 설정 |
| `RenderSettings` | 월드 스크립트 전용입니다. `skybox`, 환경광(`ambientLight`, `ambientMode` 및 관련 멤버), 안개(`fog`, `fogColor`, `fogDensity` 및 관련 멤버)를 제공합니다. |
| `Compass` | 모바일 기기용 나침반입니다. Lua에서 사용할 수 있지만 데스크톱에서는 아무 동작도 하지 않을 수 있습니다. |

### GameObject 계층 구조, 컴포넌트, 트랜스폼 [#gameobject-tree-components-transforms]

| 타입 | 주요 멤버 |
| --- | --- |
| `UnityEngine.Object` | 모든 Unity 오브젝트의 기본 타입입니다. `name`, `GetInstanceID`, `GetEntityId`, `ToString`, 동등 비교를 제공합니다. `Destroy`는 제공되지 않으므로 `SetActive(false)`로 오브젝트를 숨깁니다. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. `AddComponent`는 제공되지 않습니다. 컴포넌트 검색에는 타입 이름을 전달합니다. 자세한 내용은 [컴포넌트 헬퍼](./bindings#component-helpers)에 나와 있습니다. `UnityEngine.GameObject(name)`으로 오브젝트를 생성합니다. `Instantiate`와 `CreatePrimitive`는 월드 스크립트에서만 사용할 수 있습니다. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`가 추가됩니다. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | 기본 클래스에서 주로 `gameObject`, `transform`, `enabled` 및 동등 비교를 제공합니다. |

### 렌더링과 메시 [#rendering--mesh]

| 타입 | 설명 |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer`에는 `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone`, `bones`가 추가됩니다. 머티리얼은 스크립트가 속한 콘텐츠 안의 렌더러에서만 변경할 수 있습니다. |
| `Mesh` | 월드 스크립트 전용입니다. `vertices`, `normals`, `tangents`, `uv`부터 `uv8`까지, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. `UnityEngine.Mesh()`으로 메시를 생성합니다. [런타임 메시 생성](../examples/runtime-mesh-gen) 예제에서는 큐브를 만듭니다. |
| `MeshFilter` | 월드 스크립트 전용입니다. `mesh`를 제공합니다. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Lua에서는 머티리얼을 생성할 수 없습니다. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D`에는 `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels`, `Apply`가 추가됩니다. Lua에서 생성할 수 있는 타입은 `Cubemap`과 `CubemapArray`뿐입니다. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` 및 여러 읽기 전용 렌더링 속성을 제공합니다. `GetSkyboxMaterial`은 월드 스크립트에서만 사용할 수 있습니다. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | 컬링 파이프라인 설정값을 담는 구조체 |

### 애니메이션 [#animation]

| 타입 | 설명 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | 재생, 크로스페이드, 재생 상태 확인(IsPlaying)을 지원하는 레거시 애니메이션 컴포넌트 |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | 레거시 애니메이션 상태 |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator 컨트롤러 에셋입니다. 오버라이드 컨트롤러는 `this[clipName]` 인덱서를 제공합니다. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | 휴머노이드 아바타 에셋과 마스크 |
| `Motion` | 블렌드 트리 모션의 기본 타입 |

`AnimatorClipInfo`, `AnimatorStateInfo`, `AnimatorTransitionInfo` 구조체도 사용할 수 있습니다. Animator에서 정보를 조회할 때 반환되는 값 타입입니다.

### 물리 [#physics]

| 타입 | 설명 |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | 관절 연결 구조의 드라이브 및 관절 설정, `linearVelocity`, `AddForce` |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` 및 타입별 크기 필드(`size`, `radius`, `center`, `height`). `CharacterController`는 월드 스크립트에서만 사용할 수 있습니다. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | 일반 물리 관절의 멤버로 `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, 축별 드라이브를 제공합니다. |
| `Collision`, `Collision2D` | 충돌 시 전달되는 페이로드(`relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`) |
| `Cloth` | 천의 움직임을 시뮬레이션하는 컴포넌트 |
| `ConstantForce`, `ConstantForce2D` | 일정한 힘을 가하는 컴포넌트 |
| `PhysicsMaterial2D` | 2D 물리 머티리얼 |
| `PhysicsUpdateBehaviour2D` | 2D 이펙터의 기본 클래스 |

### 2D 물리 [#physics-2d]

| 타입 | 설명 |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D 관절의 기본 클래스 |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 영역에 물리 효과를 적용하는 2D 이펙터 |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D 콜라이더로 `size`, `radius`, `edgeRadius`, 접촉 정보 조회 기능을 제공합니다. |

### 오디오 [#audio]

| 타입 | 설명 |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | 컴포넌트 자체의 멤버(`enabled`, `velocityUpdateMode`)를 제공합니다. 리스너의 전역 볼륨에는 접근할 수 없습니다. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | 영역별 잔향 프리셋 |
| `AudioBehaviour` | 기본 클래스 |

### 파티클 [#particles]

`ParticleSystem`은 다음 모듈 타입을 제공합니다. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. 각 타입은 이름이 같은 Unity 모듈에 대응하며 해당 모듈의 토글과 커브를 제공합니다.

### 씬, 에셋 및 기타 타입 [#misc--scene--assets]

| 타입 | 설명 |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | 레거시 3D 텍스트(`text`, `font`, `fontSize`, `color`, `alignment`) |
| `BillboardAsset` | 나무 또는 임포스터용 빌보드 |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| 타입 | 주요 기능 |
| --- | --- |
| `NavMesh` | 내비게이션 메시 조회 기능으로 `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames`와 링크 헬퍼(`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`)를 제공합니다. `UnityEngineAI.NavMesh.*` 형식으로 접근합니다. |
| `NavMeshAgent` | 에이전트 컴포넌트로 `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`를 제공합니다. |
| `NavMeshData` | 베이크한 내비게이션 메시 에셋 |
| `NavMeshHit` | `SamplePosition` 또는 `Raycast`의 결과를 담는 구조체(`position`, `normal`, `distance`, `mask`, `hit`) |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| 타입 | 주요 기능 |
| --- | --- |
| `UIBehaviour` | `IsActive`와 `IsDestroyed`를 제공하는 uGUI 기본 클래스 |
| `AnimationTriggers` | `Selectable`에서 사용할 트리거 이름 묶음(`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`) |
| `BaseMeshEffect` | UI 메시를 수정하는 효과의 기본 클래스 |
| `BaseRaycaster` | UI 레이캐스터의 기본 클래스 |
| `Button` | `interactable`, 전환 기능, `OnSubmit` |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | 텍스트 스타일 구조체(`font`, `fontSize`, `fontStyle`, `alignment`) |
| `Graphic` | 렌더링할 수 있는 UI 요소의 기본 클래스(`color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`) |
| `GraphicRaycaster` | Canvas 레이캐스터(`ignoreReversedGraphics`, `blockingObjects`) |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | 하위 그래픽의 `maskable` 플래그 |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | 선택 가능한 UI 요소의 기본 클래스(`interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`) |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

uGUI 이벤트 속성(`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`)은 Lua에서 사용할 수 없습니다. 게임에서 이러한 이벤트 오브젝트의 Lua 버전을 제공하지 않으므로 읽으면 오류가 발생하며 스크립트에서 리스너를 추가할 수도 없습니다. 대신 `value`, `isOn` 또는 `text`를 `Update`에서 읽고, 플레이어가 클릭하는 대상에는 Lua Function Call 액션을 설정한 [CVR Interactable](/cck/components/cvr-interactable)을 사용합니다.
