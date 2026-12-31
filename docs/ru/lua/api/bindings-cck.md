---
title: "Привязки CCK и RCC"
description: "Доступ из Lua к компонентам CCK и типам Realistic Car Controller в ChilloutVR через модули CVR.CCK и RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

В Lua для работы с компонентами CCK и транспортом предусмотрены два модуля. Вызов `require("CVR.CCK")` предоставляет 83 типа компонентов CCK, их перечисления и несколько конструкторов, а `require("RCC")` предоставляет 20 типов Realistic Car Controller. При переносе старых скриптов учтите, что в текущей сборке игры недоступны `CVRAvatarPickupMarker`, `SpawnablePickupMarker` и свойство видеопроигрывателя `ControlPermission`.

В таблицах ниже приведены краткие сведения о каждом типе без полного списка его членов. Работа типов Unity и CCK в Lua описана в [каталоге привязок](./bindings), а назначение каждого компонента приведено в [справочнике компонентов CCK](/cck/). Скрипт может читать данные любого компонента, к которому у него есть доступ. Записывать значения полей и вызывать большинство методов можно только у компонентов внутри собственного контента скрипта. Однако некоторые методы работают и на чужих компонентах, например `CVRSpawnable.SetValue`, большинство методов `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, методы настройки возрождения, `UseDown` и `UseUp`), `CVRAttachment.DeAttach`, методы нанесения урона у `Health`, `ObjectHealth` и `CombatSystem`, `CVRAudioDriver.PlaySound`, а также `CallGlobalFunction`, `Crash` и `Destroy` у `CVRLuaClientBehaviour`. Скрипты другого контента тоже могут вызывать эти методы на компонентах предмета. При создании предмета учитывайте возможность таких внешних вызовов, чтобы они не нарушали его работу.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Все 83 типа CCK в модуле сгруппированы ниже по назначению. Некоторые из них доступны только скриптам миров: `CVRVideoPlayer` и его плейлисты, а также `CVRVariableBuffer`.

### Аватары и захват предметов [#avatar--pickup]

| Тип | Краткое описание |
| --- | --- |
| `CVRAvatar` | Корневой компонент аватара: `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, настройки моргания и движения глаз, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Запись тега отдельного объекта аватара (тип и маска тега). |
| `CVRPickupObject` | Компонент захвата предметов: `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Крепит объект к кости или трекеру: `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Захват и крепление предметов в заданных точках. |

### Расширенные настройки аватара [#advanced-avatar-settings]

| Тип | Краткое описание |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Экземпляр указателя меню. |
| `CVRAdvancedAvatarSettingsTrigger` | Зона срабатывания триггера и цель указателя для AAS. |

### Предметы и сетевое состояние [#spawnable--networked-state]

| Тип | Краткое описание |
| --- | --- |
| `CVRSpawnable` | Корневой компонент предмета: `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. Вызов `Delete()` для собственного предмета удаляет его у всех игроков, если выполняется на клиенте игрока, разместившего предмет. На других клиентах предмет лишь скрывается. Методы `ForceUpdate` и `SetSyncTickRate` сохранены для загрузки старых скриптов, но ничего не делают. |
| `CVRSpawnableValue` | Одно синхронизируемое значение предмета. |
| `CVRSpawnableMenuValue` | Значение предмета, привязанное к меню (создаётся через `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Синхронизация дочернего Transform предмета (создаётся через `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Зона срабатывания триггера предмета. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Синхронизация положения, вращения и состояния активности объекта мира, а также сведений о том, кто держит объект, для всех игроков в экземпляре мира. См. [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Передача игровых значений, например времени, ввода или данных отслеживания, в параметры Animator, буферы переменных или синхронизируемые значения. См. [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Значение типа float, которое могут читать и менять другие компоненты CCK: `value`, `defaultValue`, `SetValue`. Только для скриптов миров. |

### Драйверы [#drivers]

| Тип | Краткое описание |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` представляет собой поведение состояния, которое задаёт параметры Animator при входе в состояние или выходе из него. `CVRAnimatorDriver` переносит значения анимируемых слотов в параметры других компонентов Animator. См. [Animator Driver](/cck/state-behaviours/animator-driver) и [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Поведение состояния, которое включает или отключает IK для части тела локального игрока. См. [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` переключает клипы в компоненте AudioSource (`PlaySound`, `PlayNext`, `PlayPrev`), а `CVRAudioMaterialParser` передаёт данные звука в параметры шейдера. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Задают свойства материалов и шейдеров по значениям анимируемых слотов, скорости объекта или глобальным значениям. |
| `CVRCustomRenderTextureUpdater` | Обновляет Custom Render Texture (CRT). |

У `CVRCustomRenderTextureUpdater` свойство `updatePeriod : float` задаёт интервал между обновлениями в секундах (при `0` текстура обновляется каждый кадр). Читать это свойство может любой скрипт, а изменять его можно только у компонента внутри собственного контента скрипта. См. [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Взаимодействие [#interaction]

| Тип | Краткое описание |
| --- | --- |
| `CVRInteractable` | Делает объект интерактивным. Метод `CustomTrigger()` запускает действия пользовательского триггера, а `CustomTriggerAtIndex(int)` запускает одно действие с указанным индексом. |
| `CVRInteractableAction` | Отдельное действие, которое можно привязать (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Данные операции действия с заданным типом (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Зоны для работы с состоянием переключателя. |
| `CVRAction` | Компонент-маркер действия. |
| `CVRPointer` | Компонент указателя (меню и взаимодействие). |
| `Interactable` | Базовый тип для `CVRInteractable`, поэтому у `CVRInteractable` тоже доступны следующие члены для чтения. Свойства `IsHovering` и `IsInteracting` показывают, наведён ли указатель локального игрока на объект или удерживается ли кнопка взаимодействия с ним. Свойства `HoveringController` и `InteractingController` возвращают соответствующий луч локального игрока ([`ControllerRay`](./bindings#cvr)). Если луча нет, возвращается пустой объект, поэтому сначала проверьте `IsHovering` или `IsInteracting`. Свойства `HoveringControllers` и `InteractingControllers` возвращают списки всех таких лучей. Свойство `IsInteractable` показывает, действует ли на объект кнопка взаимодействия, `CanInteract` показывает, доступен ли объект для взаимодействия в данный момент, `AllowMultipleInteractions` определяет, можно ли взаимодействовать несколькими лучами одновременно (для `CVRInteractable` это невозможно), а `IsInteractableWithinRange(position)` проверяет, находится ли `position` достаточно близко для взаимодействия. |

### Миры и их экземпляры [#world--instance]

| Тип | Краткое описание |
| --- | --- |
| `CVRBuilderSpawnable` | Регистрация размещаемых объектов со стороны мира. |
| `CVRDataStore` | Компонент хранилища данных мира. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Ограничения и выбор уровня детализации (LOD) в зависимости от расстояния. |
| `CVRMovementParent` | Делает объект Transform родительским для перемещения игрока. |
| `CVRNavController` | Управление перемещением ИИ по навигационному мешу. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Каталоги и библиотеки объектов мира. |
| `CVRMirror` | Компонент зеркала. |
| `CVRPortalMarker` | Маркер места назначения портала. |
| `CVRSkyboxManipulator` | Управление скайбоксом во время выполнения. |
| `CVRCameraHelper` | Вспомогательный компонент для работы с пирамидой видимости камеры. |
| `CVRBlitter` | Блиттер для RenderTexture. |
| `CVRSharedPhysicsController` | Контроллер общей физической сцены. |
| `FluidVolume` | Объём, в котором можно плавать. |
| `GravityZone` | Переопределение гравитации внутри зоны. |
| `GameInstanceController` | Контроллер отдельного экземпляра мира. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Интерфейс табло. |
| `ControlPoint` | Игровая точка захвата. |

### Тактильная отдача и отслеживание мимики [#haptics--face-tracking]

| Тип | Краткое описание |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Зоны тактильной отдачи. |
| `CVRFaceTracking` | Доступ к параметрам отслеживания мимики. |
| `CVRParticleSound` | Воспроизводит звук при столкновении частиц. |

Кроме обычных полей компонента, у `CVRFaceTracking` доступны члены из таблицы ниже. Читать их может любой скрипт, а менять два свойства `PauseBuiltIn` можно только у компонента внутри собственного контента скрипта. Их назначение описано на странице [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Член типа | Описание |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Чтение и запись. Может ли компонент приостановить встроенное моргание, при сопоставлении выражения, соответствующего закрытым глазам. |
| `PauseBuiltInGaze : bool` | Чтение и запись. Может ли компонент приостановить встроенное движение глаз, при сопоставлении выражения, отвечающего за направление взгляда. |
| `AnySyncExpressions(components) : bool, bool, bool` | Статический метод, доступный как `CCK.CVRFaceTracking.AnySyncExpressions`. Ему нужен список компонентов отслеживания мимики на стороне C#, который нельзя создать из Lua. Передача таблицы компонентов, полученных через `GetComponent`, приводит к ошибке. В текущей сборке игры этот вспомогательный метод недоступен из Lua. |

Если скрипт написан для ночных сборок до версии 2026.4.0, удалите обращения к `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` и `AnyGazeOverride`. Эти члены снова удалили до стабильного выпуска.

### Боевая система и урон [#combat--damage]

| Тип | Краткое описание |
| --- | --- |
| `CombatSystem` | Правила боевой системы мира: здоровье, броня, щит и возрождение локального игрока. См. [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | События нанесения урона. |
| `Health`, `ObjectHealth` | Компоненты здоровья. |
| `GunController` | Контроллер оружия. |
| `ForceApplicator` | Источник толчков и отбрасывания. |
| `PhysicsInfluencer` | Воздействие на физику отдельного объекта. |

### Видео [#video]

| Тип | Краткое описание |
| --- | --- |
| `CVRVideoPlayer` | Только для скриптов миров. Видеопроигрыватель: `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Только для скриптов миров. Плейлисты и их записи. |

### Шейдеры [#shaders]

| Тип | Краткое описание |
| --- | --- |
| `PlayerMaterialParser` | Обработка глобальных значений параметров шейдера для отдельных игроков. |

### Компоненты для работы со скриптами [#scripting-bridge]

| Тип | Краткое описание |
| --- | --- |
| `CVRBaseLuaBehaviour` | Базовый класс всех компонентов скриптов Lua в CVR. См. [«API компонента CVR Lua Client Behaviour»](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Компонент клиентского скрипта Lua на предметах и аватарах. |
| `CVRBaseLuaBehaviour.BoundObject` | Одна запись в разделе Bound Objects (имя и ссылка). |
| `CVRAssetInfo` | `AssetType`, GUID и сведения о загрузке на корневом объекте ресурса. |

### Перечисления CCK [#cck-enums]

Модуль также содержит перечисления CCK, поэтому можно напрямую использовать `CCK.PropPrivacy.owner` (другое значение этого перечисления доступно как `CCK.PropPrivacy.everyone`). Доступные перечисления: `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Создание объектов CCK [#creating-cck-objects]

Объекты большинства типов CCK получают из сцены, а некоторые можно создать из Lua:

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

| Тип | Краткое описание |
| --- | --- |
| `RCC` | Основной интерфейс доступа к RCC. Создание объекта и обращение к его статическим членам доступны только скриптам миров. |
| `RCC_CarControllerV3` | Контроллер транспорта: газ, тормоз, рулевое управление, передача, настройки звука, повреждения колёс. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Структура настроек подшагов физики. |
| `RCC_CarControllerV3.Gear` | Структура передаточного числа для отдельной передачи. |
| `RCC_Camera`, `RCC_CinematicCamera` | Риги камер транспорта. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Визуальные детали транспорта. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Глобальное состояние и настройки RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Компоненты для обслуживания и управления транспортом, размещаемые в мире. |
| `RCC_Inputs` | Структура ввода (газ, тормоз, рулевое управление, ручной тормоз, сцепление). |

В модуле доступны перечисления `AudioType`, `IndicatorsOn`, `WheelDamage` и `WheelType`, вложенные в `RCC_CarControllerV3`.
