---
title: "Привязки UnityEngine"
description: "Доступ к типам Unity из Lua в ChilloutVR через модули UnityEngine, UnityEngine.AI и UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Большинство операций со сценой скрипты выполняют через три модуля. Вызов `require("UnityEngine")` предоставляет основные типы Unity (математические структуры, игровые объекты, рендеринг, анимация, физика, звук и системы частиц), `require("UnityEngine.AI")` предоставляет типы для навигации, а `require("UnityEngine.UI")` открывает доступ к компонентам uGUI. Имена членов совпадают с именами в Unity, поэтому их назначение можно узнать из документации Unity. Скрипт может читать члены любого доступного ему объекта, но методы записи свойств и большинство методов, которые что-либо меняют, работают только на объектах внутри собственного контента скрипта (исключения перечислены в разделе [«Контекст и разрешения»](./context-and-permissions#reading-and-changing-objects)).

Каждый тип Unity доступен лишь частично. В таблицах перечислены члены, которые чаще всего нужны скриптам, без полного списка перегрузок. При обращении к недоступному члену возникает ошибка. Игра работает на Unity 6, поэтому в Lua доступны имена из Unity 6, например `Rigidbody.linearVelocity`, `linearDamping` и `angularDamping` (старые имена `velocity`, `drag` и `angularDrag` по-прежнему работают как псевдонимы), а также более новые члены, такие как `GetEntityId` и `Time.timeAsRational`. Работа со значениями, операторами и конструкторами описана в [каталоге привязок](./bindings), а правила доступа приведены на странице [«Контекст и разрешения»](./context-and-permissions).

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Это самый объёмный модуль, поэтому для каждого типа в таблице приведено краткое описание без полного списка членов. Четыре типа доступны только скриптам миров: `Mesh`, `MeshFilter`, `CharacterController` и `RenderSettings`. Любое обращение к ним из скрипта аватара или предмета вызывает ошибку.

### Основные математические и геометрические структуры [#core-math--geometry-structs]

Это значимые типы: при чтении возвращается копия. Для создания значения вызовите сам тип, например `UnityEngine.Vector3(x, y, z)`, или соответствующую функцию, например `UnityEngine.NewVector3(x, y, z)` или `UnityEngine.NewQuaternion(x, y, z, w)`.

| Тип | Члены типа |
| --- | --- |
| `Vector2` | `x`, `y`, арифметические операции, скалярное произведение, линейная интерполяция и длина. |
| `Vector2Int` | Двумерный вектор с целочисленными координатами. |
| `Vector3` | `x`, `y`, `z`, полный набор математических операций и свойств (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Трёхмерный вектор с целочисленными координатами. |
| `Vector4` | `x`, `y`, `z`, `w`, линейная интерполяция, проекция, скалярное произведение и расстояние. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Основные операции с матрицами 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Цвет с одним байтом на канал. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Прямоугольник с целочисленными координатами и размерами. |
| `RectOffset` | Отступы слева, справа, сверху и снизу. |
| `Bounds` | Ограничивающий параллелепипед, выровненный по осям: `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Ограничивающий параллелепипед, выровненный по осям, с целочисленными координатами и размерами. |
| `BoneWeight` | Набор весов костей для деформации меша. |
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

К ним обращаются через единственный экземпляр модуля, например `UnityEngine.Mathf.Sin(x)`.

| Тип | Члены типа |
| --- | --- |
| `Mathf` | Все статические члены типа Unity `Mathf`: `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately` и другие. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. Метод `IgnoreLayerCollision` работает только в скриптах миров. При проверке попадания лучом из заданной точки в заданном направлении метод `Raycast` принимает `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` и возвращает флаг попадания и объект `RaycastHit`. |
| `Graphics` | Вспомогательные методы для блита и отрисовки. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Оптимизация и отмена оптимизации объектов Transform гуманоидного рига. |
| `AudioRenderer`, `AudioSettings` | Настройки воспроизведения. |
| `RenderSettings` | Только для скриптов миров. Скайбокс (`skybox`), фоновое освещение (`ambientLight`, `ambientMode` и связанные свойства), туман (`fog`, `fogColor`, `fogDensity` и связанные свойства). |
| `Compass` | Компас мобильного устройства. Доступен из Lua, но на компьютере может не работать. |

### Иерархия игровых объектов, компоненты и Transform [#gameobject-tree-components-transforms]

| Тип | Основные члены типа |
| --- | --- |
| `UnityEngine.Object` | Базовый тип всех объектов Unity: `name`, `GetInstanceID`, `GetEntityId`, `ToString`, сравнение на равенство. Метод `Destroy` недоступен, поэтому для скрытия объектов используйте `SetActive(false)`. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Метод `AddComponent` недоступен. При поиске компонента передаётся имя типа, см. [вспомогательные методы для работы с компонентами](./bindings#component-helpers). Вызов `UnityEngine.GameObject(name)` создаёт игровой объект. Методы `Instantiate` и `CreatePrimitive` работают только в скриптах миров. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Дополнительно доступны `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Члены базовых классов, в основном `gameObject`, `transform`, `enabled` и сравнение на равенство. |

### Рендеринг и меши [#rendering--mesh]

| Тип | Описание |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. У `SkinnedMeshRenderer` дополнительно доступны `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` и `bones`. Менять материал можно только у компонентов рендеринга в собственном контенте скрипта. |
| `Mesh` | Только для скриптов миров. `vertices`, `normals`, `tangents`, от `uv` до `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Для создания меша вызовите `UnityEngine.Mesh()`. В примере [«Генерация меша во время выполнения»](../examples/runtime-mesh-gen) таким способом создаётся куб. |
| `MeshFilter` | Только для скриптов миров. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Создание материалов из Lua недоступно. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. У `Texture2D` дополнительно доступны `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` и `Apply`. Из Lua можно создавать только `Cubemap` и `CubemapArray`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` и множество свойств рендеринга, доступных только для чтения. Метод `GetSkyboxMaterial` работает только в скриптах миров. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Структура параметров отсечения объектов в конвейере рендеринга. |

### Анимация [#animation]

| Тип | Описание |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Компонент анимации старого формата (воспроизведение, плавные переходы, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Состояние анимации старого формата. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Ресурсы контроллеров анимации. У контроллера переопределений есть индексатор `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Ресурс гуманоидного аватара и его маска. |
| `Motion` | Базовый тип движения для Blend Tree. |

Для структур `AnimatorClipInfo`, `AnimatorStateInfo` и `AnimatorTransitionInfo` тоже предусмотрены обёртки. Эти значимые типы возвращаются при запросах к Animator.

### Физика [#physics]

| Тип | Описание |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Звено сочленённой системы: настройки привода и сочленения, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` и поля размеров в зависимости от типа (`size`, `radius`, `center`, `height`). `CharacterController` работает только в скриптах миров. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Стандартные члены физических сочленений: `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, настройки привода по каждой оси. |
| `Collision`, `Collision2D` | Данные о столкновении: `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Компонент симуляции ткани. |
| `ConstantForce`, `ConstantForce2D` | Приложение постоянной силы. |
| `PhysicsMaterial2D` | Физический материал для 2D. |
| `PhysicsUpdateBehaviour2D` | Базовый класс 2D-эффекторов. |

### Двумерная физика [#physics-2d]

| Тип | Описание |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Базовые классы 2D-сочленений. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 2D-эффекторы с областями действия. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Двумерные коллайдеры: `size`, `radius`, `edgeRadius`, запросы о контактах. |

### Звук [#audio]

| Тип | Описание |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Сам компонент (`enabled`, `velocityUpdateMode`). Глобальная громкость слушателя недоступна. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Предустановка реверберации для зоны. |
| `AudioBehaviour` | Базовый класс. |

### Системы частиц [#particles]

Вместе с `ParticleSystem` доступны следующие типы модулей: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Каждый соответствует одноимённому модулю Unity и даёт доступ к его переключателям и кривым.

### Сцены, ресурсы и прочие типы [#misc--scene--assets]

| Тип | Описание |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Трёхмерный текст старого формата: `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Плоское изображение, заменяющее дерево или другую 3D-модель. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Тип | Краткое описание |
| --- | --- |
| `NavMesh` | Запросы к навигационному мешу: `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` и вспомогательные методы для работы со связями (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Доступны через `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Компонент навигационного агента: `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Ресурс запечённого навигационного меша. |
| `NavMeshHit` | Структура, которую возвращают `SamplePosition` и `Raycast`: `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Тип | Краткое описание |
| --- | --- |
| `UIBehaviour` | Базовый класс uGUI с методами `IsActive` и `IsDestroyed`. |
| `AnimationTriggers` | Набор имён триггеров для `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Базовый класс эффектов интерфейса, меняющих меш. |
| `BaseRaycaster` | Базовый класс компонентов проверки попадания лучом по интерфейсу. |
| `Button` | `interactable`, переход между состояниями, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Структура стиля текста: `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Базовый класс отрисовываемых элементов интерфейса: `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Проверка попадания лучом по Canvas: `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Флаг `maskable` для дочерних графических элементов. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Базовый класс элементов интерфейса, которые можно выбрать: `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Свойства событий uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) недоступны в Lua. В игре нет Lua-версии этих объектов событий, поэтому при чтении такого свойства возникает ошибка и скрипт не может добавить к нему обработчики. Вместо этого читайте `value`, `isOn` или `text` в `Update`, а для объектов, на которые игрок нажимает, используйте [CVR Interactable](/cck/components/cvr-interactable) с действием Lua Function Call.
