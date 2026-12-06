---
title: "Привязки CCK и RCC"
description: "Доступ из Lua к компонентам CCK и типам Realistic Car Controller в ChilloutVR через модули CVR.CCK и RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Для работы с компонентами CCK и транспортом из Lua доступны два модуля. Вызов `require("CVR.CCK")` открывает доступ к 83 типам компонентов CCK, их перечислениям и нескольким конструкторам, а `require("RCC")` предоставляет 20 типов Realistic Car Controller. При переносе старого скрипта учтите, что в текущей сборке игры больше недоступны `CVRAvatarPickupMarker`, `SpawnablePickupMarker` и свойство видеопроигрывателя `ControlPermission`.

Устройство обёрток описано в [каталоге привязок](./bindings), а работа отдельных компонентов объясняется в [справочнике компонентов CCK](/cck/).

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Все 83 типа CCK, которые регистрирует модуль, сгруппированы по назначению в таблицах ниже.

### Аватары и захват предметов [#avatar--pickup]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRAvatar` | Корневой компонент аватара. Доступны `voicePitch`, `voiceGain`, настройки визем, `CVRAvatarVisemeMode` и `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Запись расширенных тегов аватара с типом и маской тега. |
| `CVRPickupObject` | Компонент захвата предметов. Доступны `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` и `IsGrabbedByMe`. |
| `CVRAttachment` | Крепит объект к кости или трекеру. Доступны `AttachmentType`, `BoneType` и `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Захват предметов и их крепление в заданных точках. |

### Расширенные настройки аватара [#advanced-avatar-settings]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Экземпляр указателя меню. |
| `CVRAdvancedAvatarSettingsTrigger` | Зона срабатывания триггера и цель указателя для Advanced Avatar Settings. |

### Предметы и общее состояние [#spawnable--networked-state]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRSpawnable` | Корневой компонент предмета. Доступны `props`, `subSyncs`, метаданные размещения, `SpawnableType` и `PropPrivacy`. |
| `CVRSpawnableValue` | Одно синхронизируемое значение размещаемого объекта. |
| `CVRSpawnableMenuValue` | Значение размещаемого объекта, привязанное к меню. Создаётся через `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Синхронизация дочернего Transform размещаемого объекта. Создаётся через `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Зона срабатывания триггера размещаемого объекта. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Общий механизм сетевой синхронизации объекта и задача, которая им управляет (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Параметры сетевого потока (`ReferenceType`). |
| `CVRVariableBuffer` | Общий буфер переменных для скриптов. |

### Драйверы [#drivers]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Управляют параметрами Animator на основе данных CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Зоны, которые включают или отключают IK тела (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Управляют свойствами материала по данным звука (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Управляют материалами и шейдерами во время выполнения (`Type`). |
| `CVRCustomRenderTextureUpdater` | Обновляет Custom Render Texture. |

:::note[Предстоящие изменения в ветке public-nightly]
Со сборки 27128313 (2026-12-03) у обёртки `CVRCustomRenderTextureUpdater` есть свойство `updatePeriod : float`, которое задаёт интервал между обновлениями в секундах. При значении `0` текстура обновляется каждый кадр. Скрипты аватаров, предметов и миров могут читать это свойство независимо от владельца компонента. Скриптам событий чтение недоступно. Запись разрешена только для компонентов того же контента, в котором работает скрипт (область доступа `SELF`). См. страницу компонента [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Взаимодействие [#interaction]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRInteractable` | Помечает объект как интерактивный. Метод `CustomTrigger()` запускает действия пользовательского триггера, а `CustomTriggerAtIndex(int)` запускает одно действие по индексу. |
| `CVRInteractableAction` | Одно действие, которое можно привязать (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Данные операции для действия. Тип операции задаётся через `ActionType`. |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Зоны для работы с состоянием переключателя. |
| `CVRAction` | Компонент-маркер действия. |
| `CVRPointer` | Компонент указателя для меню и взаимодействия. |
| `Interactable` | Базовый тип интерактивного объекта из `ABI_RC.Core.InteractionSystem.Base`. |

### Миры и их экземпляры [#world--instance]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRBuilderSpawnable` | Регистрация размещаемых объектов в мире. |
| `CVRDataStore` | Компонент хранилища данных мира. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Ограничения и выбор уровня детализации (LOD) по расстоянию. |
| `CVRMovementParent` | Использует Transform как родительский объект для перемещения игрока. |
| `CVRNavController` | Управляет перемещением ИИ по навигационному мешу. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Каталоги и библиотеки объектов мира. |
| `CVRMirror` | Компонент зеркала. |
| `CVRPortalMarker` | Метка места назначения портала. |
| `CVRSkyboxManipulator` | Управление скайбоксом во время выполнения. |
| `CVRCameraHelper` | Вспомогательный компонент для работы с пирамидой видимости камеры. |
| `CVRBlitter` | Блиттер для RenderTexture. |
| `CVRSharedPhysicsController` | Контроллер общей физической сцены. |
| `FluidVolume` | Объём, в котором можно плавать. |
| `GravityZone` | Переопределяет гравитацию внутри зоны. |
| `GameInstanceController` | Контроллер экземпляра мира. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Интерфейс табло. |
| `ControlPoint` | Точка захвата в игре. |

### Тактильная отдача и отслеживание мимики [#haptics--face-tracking]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Зоны тактильной отдачи. |
| `CVRFaceTracking` | Доступ к параметрам отслеживания мимики. |
| `CVRParticleSound` | Воспроизводит звук при столкновении частиц. |

:::note[Предстоящие изменения в ветке public-nightly]
В сборке 27075534 (2026-12-02) в обёртку `CVRFaceTracking` добавлены члены из таблицы ниже. Как и в случае с прежними свойствами обёртки, скрипты аватаров, предметов и миров могут читать данные независимо от владельца компонента, а скриптам событий чтение недоступно. Оба свойства `PauseBuiltIn` можно менять только у компонентов того же контента, в котором работает скрипт (область доступа `SELF`). Статический метод вызывается через `CCK.CVRFaceTracking`. Назначение этих свойств и метода описано на странице компонента [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Член типа | Описание |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Чтение и запись. Определяет, может ли компонент приостанавливать встроенное моргание, если у него настроено сопоставление выражения для закрытых глаз. |
| `PauseBuiltInGaze : bool` | Чтение и запись. Определяет, может ли компонент приостанавливать встроенное движение глаз, если у него настроено сопоставление выражения для направления взгляда. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Статический метод. Возвращает истину, если хотя бы один активный компонент из списка с включённым отслеживанием мимики при последнем локальном обновлении обработал данные отслеживания глаз (режим Unified Expressions с заданным `FaceMesh`) или рта (любой режим). Значения `eyes` и `mouth` показывают, какие данные были обработаны. Удалённые копии не учитываются. |

Остальные члены, появившиеся в сборке 27075534, удалены в сборке 27128313 (2026-12-03). Это `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` и статические методы `AnyBlinkingOverride` и `AnyGazeOverride`. Удалите обращения к ним из скриптов, в которых они использовались на предыдущей ночной сборке.
:::

### Бой и урон [#combat--damage]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CombatSystem` | Правила боя (`RespawnBehavior`). |
| `Damage`, `DamageHit` | События нанесения урона. |
| `Health`, `ObjectHealth` | Компоненты здоровья. |
| `GunController` | Контроллер оружия. |
| `ForceApplicator` | Источник толчка или отбрасывания. |
| `PhysicsInfluencer` | Управляет физическим воздействием на отдельный объект. |

### Видео [#video]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRVideoPlayer` | Видеопроигрыватель. Доступны `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` и `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Воспроизведение плейлистов. |

### Шейдеры [#shaders]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `PlayerMaterialParser` | Разбирает значения глобальных свойств шейдера для каждого игрока. |

### Взаимодействие со скриптами [#scripting-bridge]

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `CVRBaseLuaBehaviour` | Базовый класс компонентов Lua Behaviour в ChilloutVR. См. [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Компонент Lua Behaviour, который выполняет скрипт на клиенте для предмета или аватара. |
| `CVRBaseLuaBehaviour.BoundObject` | Структура одной записи `BoundObjects` с именем и ссылкой на объект. |
| `CVRAssetInfo` | `AssetType`, GUID и сведения о загрузкедоступны без экземпляра обёртки)
### Прямой доступ к перечислениям модуля CCK [#cck-module-enums-accessed-without-a-wrapper-instance]

Класс `CVR_CCKLuaModule` регистрирует перечисления через `UserData.CreateStatic`, поэтому к их значениям можно обращаться без экземпляра обёртки, например через `CCK.PropPrivacy.Private`. Модуль включает перечисления `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` и `Type` (`CVRMaterialDriverTask.Type`).

### Конструкторы модуля CCK [#cck-module-constructors]

Как правило, скрипт получает объекты CCK из сцены. Для нескольких типов есть конструкторы, которые можно вызвать из Lua.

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

| Тип с обёрткой | Краткое описание |
| --- | --- |
| `RCC` | Основной интерфейс RCC. |
| `RCC_CarControllerV3` | Контроллер транспорта. Управляет газом, торможением, поворотом и передачей, хранит настройки звука и повреждения колёс. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Структура настроек подшагов физики. |
| `RCC_CarControllerV3.Gear` | Структура передаточного числа отдельной передачи. |
| `RCC_Camera`, `RCC_CinematicCamera` | Риги камер транспорта. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Детали внешнего оформления транспорта. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Глобальное состояние и настройки RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Компоненты мира для взаимодействия с транспортом. |
| `RCC_Inputs` | Структура ввода с газом, тормозом, рулём, ручным тормозом и сцеплением. |

Все четыре перечисления модуля, `AudioType`, `IndicatorsOn`, `WheelDamage` и `WheelType`, объявлены внутри `RCC_CarControllerV3`.
