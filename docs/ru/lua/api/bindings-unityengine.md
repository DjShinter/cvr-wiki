---
title: "Привязки UnityEngine"
description: "Доступ к типам Unity из скриптов Lua в ChilloutVR через модули UnityEngine, UnityEngine.AI и UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Для большинства операций со сценой скрипты используют три модуля. Вызов `require("UnityEngine")` открывает доступ к основным типам Unity, от математических структур и игровых объектов до типов для рендеринга, анимации, физики, звука и систем частиц. Вызов `require("UnityEngine.AI")` загружает типы для навигации, а `require("UnityEngine.UI")` предоставляет компоненты uGUI. Имена членов в обёртках совпадают с именами в Unity. Менять значения обычно можно только у объектов, которые входят в собственный контент скрипта.

Устройство обёрток описано в [каталоге привязок](./bindings), а правила доступа собраны на странице [«Контекст и разрешения»](./context-and-permissions). Поскольку текущая сборка игры работает на Unity 6, обёртки поддерживают и более новые элементы API Unity, в том числе `PhysicsMaterial` (вместо `PhysicMaterial`), `transformHandle`, `GetEntityId` и `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Это самый объёмный модуль, поэтому в таблицах приведены краткие описания обёрток. Если в строке назван класс-обёртка, точный и полный список его членов можно найти в этом классе в сборке игры.

### Основные математические и геометрические структуры [#core-math--geometry-structs]

Структуры доступны под именами вида `_LUASTRUCT_Scripted<Name>` и передаются по значению. Создавать их можно конструкторами модуля, например `UnityEngine.NewVector3(x, y, z)` или `UnityEngine.NewQuaternion(...)`.

| Тип с обёрткой | Члены типа |
| --- | --- |
| `Vector2` | `x`, `y`, арифметические операции, скалярное произведение, линейная интерполяция и длина. См. `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Двумерный вектор с целыми координатами. |
| `Vector3` | `x`, `y`, `z` и полный набор математических операций и свойств (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Трёхмерный вектор с целыми координатами. |
| `Vector4` | `x`, `y`, `z`, `w`, линейная интерполяция, проекция, скалярное произведение и расстояние. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Основные операции с матрицами 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Цвет с одним байтом на канал. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Прямоугольник с целочисленными координатами и размерами. |
| `RectOffset` | Отступы слева, справа, сверху и снизу. |
| `Bounds` | Ограничивающий параллелепипед, выровненный по осям. Доступны `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Ограничивающий параллелепипед с целыми координатами, выровненный по осям. |
| `BoneWeight` | Набор весов костей для деформируемого меша. |
| `BoundingSphere` | Центр и радиус. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Точка контакта при столкновении (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Структуры параметров физических сочленений. |
| `ArticulationDrive` | Параметры привода звена сочленённой системы. |
| `SphericalHarmonicsL2` | Коэффициенты светового зонда для фонового освещения. |
| `WheelHit` | Данные о контакте коллайдера колеса с поверхностью. |
| `LayerMask` | Вспомогательные методы для битовых масок слоёв. |

### Статические методы и свойства [#static-helpers]

К статическим методам и свойствам обращаются через единственный экземпляр модуля, например вызовом `UnityEngine.Mathf.Sin(x)`.

| Тип с обёрткой | Члены типа |
| --- | --- |
| `Mathf` | Все статические члены Unity `Mathf`, включая `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. См. `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Вспомогательные методы для копирования текстур и отрисовки. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Оптимизация и отмена оптимизации объектов Transform гуманоидного рига. |
| `AudioRenderer`, `AudioSettings` | Настройки воспроизведения. |
| `RenderSettings` | Скайбокс, фоновое освещение и туман. |
| `Compass` | Компас мобильного устройства. Привязка доступна и на компьютере, но там она может не работать. |

### Иерархия игровых объектов, компоненты и Transform [#gameobject-tree-components-transforms]

| Тип с обёрткой | Основные члены типа |
| --- | --- |
| `UnityEngine.Object` | Базовый тип всех объектов Unity. Доступны `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (с проверкой доступа) и сравнение на равенство. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Для поиска компонентов используются общие [вспомогательные методы](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, перебор дочерних объектов, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. См. `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Добавляет `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` и `GetLocalCorners`. См. `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Члены базовых классов, в основном `gameObject`, `transform`, `enabled` и сравнение на равенство. |

### Рендеринг и меши [#rendering--mesh]

| Тип с обёрткой | Описание |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Запись в `material` заменяет материал и доступна только в области доступа `SELF`. См. `_LUAINSTANCE_ScriptedMeshRenderer` и `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. См. `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Основные типы текстур. Доступны `width`, `height`, `format`, `filterMode`, `wrapMode`. Тип `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) появился в текущей сборке игры. У `Texture2D` также есть `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Полный список членов есть в `_LUAINSTANCE_ScriptedCamera`. Среди них `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` и многие свойства конвейера рендеринга, доступные только для чтения. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Структура параметров отсечения объектов при рендеринге. |

### Анимация [#animation]

| Тип с обёрткой | Описание |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Компонент анимации старого формата (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Состояние анимации старого формата. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Ресурсы контроллеров Animator. У контроллера переопределений есть индексатор `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Ресурс гуманоидного аватара и маска аватара. |
| `Motion` | Базовый тип движения для Blend Tree. |

Запросы к компоненту Animator возвращают значимые типы `AnimatorClipInfo`, `AnimatorStateInfo` и `AnimatorTransitionInfo`. Для этих структур тоже предусмотрены обёртки.

### Физика [#physics]

| Тип с обёрткой | Описание |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Обёртка звена сочленённой системы Physics-X. Доступны настройки привода и сочленения, `linearVelocity` и `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` и поля размеров, зависящие от типа коллайдера (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Общие члены физических сочленений. Доступны `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` и настройки привода по осям. |
| `Collision`, `Collision2D` | Данные о столкновении. Доступны `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Компонент симуляции ткани. |
| `ConstantForce`, `ConstantForce2D` | Прикладывает постоянную силу. |
| `PhysicsMaterial2D` | Физический материал для 2D. |
| `PhysicsUpdateBehaviour2D` | Базовый класс 2D-эффекторов. |

### Двумерная физика [#physics-2d]

| Тип с обёрткой | Описание |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Базовые классы 2D-сочленений. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Эффекторы для областей действия в 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Коллайдеры для 2D. Доступны `size`, `radius`, `edgeRadius`, `usedByComposite` и запросы о контактах. |

### Звук [#audio]

| Тип с обёрткой | Описание |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Предустановка реверберации для зоны. |
| `AudioBehaviour` | Базовый класс. |

### Системы частиц [#particles]

В обёртке `ParticleSystem` доступны вложенные структуры `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Через каждую структуру можно обращаться к переключателям и кривым анимации одноимённого модуля Unity. Полный список доступных членов определён в `_LUAINSTANCE_ScriptedParticleSystem`.

### Сцены, ресурсы и прочие типы [#misc--scene--assets]

| Тип с обёрткой | Описание |
| --- | --- |
| `Scene` | Структура сцены с членами `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | Трёхмерный текст старого формата. Доступны `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Плоское изображение, заменяющее дерево или другую 3D-модель. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `NavMesh` | Статические методы для запросов к навигационному мешу (`SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`) и работы со связями (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Доступны через `UnityEngineAI.NavMesh.*`. См. `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Компонент навигационного агента. Доступны `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. См. `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Ресурс запечённого навигационного меша. |
| `NavMeshHit` | Структура, которую возвращают `SamplePosition` и `Raycast`. В ней есть `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `UIBehaviour` | Базовый класс uGUI с методами `IsActive` и `IsDestroyed`. |
| `AnimationTriggers` | Набор имён триггеров для `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Базовый класс эффектов интерфейса, которые меняют меш. |
| `BaseRaycaster` | Базовый класс для проверок попадания лучом по интерфейсу. |
| `Button` | Событие `onClick`, свойство `interactable`, переход и `OnSubmit`. См. `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Структура стиля текста с полями `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Базовый класс отрисовываемых элементов интерфейса. Доступны `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Проверка попадания лучом по Canvas. Доступны `ignoreReversedGraphics` и `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Флаг `maskable` для дочерней графики. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Базовый класс элементов интерфейса, которые можно выбрать. Доступны `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
