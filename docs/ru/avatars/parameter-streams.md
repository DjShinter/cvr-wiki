---
title: "Потоки параметров"
description: "Справочник по источникам CVRParameterStreamEntry.Type, из которых CVRParameterStream в игре передаёт данные в параметр Animator, буфер переменных, пользовательское поле с плавающей точкой или параметр Animator аватара."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Данные игры, например время, состояние VR-гарнитуры, пинг, скорость или здоровье, можно передать в контент через компонент `CVRParameterStream`. Каждая запись потока считывает данные из одного источника и записывает результат в параметр Animator, в буфер `CVRVariableBuffer`, в пользовательское поле с плавающей точкой у предмета или в параметр Animator аватара. В таблицах приведены все элементы перечисления `CVRParameterStreamEntry.Type` с числовыми идентификаторами, которые сериализует Unity. Поэтому идентификаторы идут с пропусками.

## Обработка записи потока [#how-a-stream-entry-works]

Источник, режим обработки и место записи результата задаются полями записи потока.

| Поле | Назначение |
|------|------------|
| `type` | Источник данных из таблиц ниже. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` или `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` и другие режимы. |
| `staticValue` (и следующие поля вплоть до `staticValue4`) | Операнды для сложения, умножения, сравнения, ограничения и преобразования диапазона. |
| `parameterName`, `target` | Куда записать результат. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` выполняется при каждом обновлении Unity, а для цели `VariableBuffer` только при медленных обновлениях. Метод считывает значение источника в локальную переменную `value` (для начальных значений используется `intValue`), обрабатывает его в заданном режиме и записывает результат.

Для цели `AvatarAnimator` значение записывается, только если поток принадлежит аватару локального игрока. Запись выполняет `PlayerSetup.ChangeAnimatorParam`, поэтому основные параметры пропускаются, а значения синхронизируемых параметров получают другие игроки (см. [Запись параметров](/avatars/parameter-setters/)). При выборе `Animator` значение записывается непосредственно в компонент Unity `Animator`, а при выборе `CustomFloat` в `syncValues` предмета.

## Источники данных [#source-catalogue]

### Время [#time]

| ID | Источник | Описание |
|----|----------|----------|
| `0` | `TimeSeconds` | Секунды с начала суток по местному времени. |
| `10` | `TimeSecondsUtc` | Секунды с начала суток по UTC. |
| `11` | `DateTimeSecondsUtc` | Секунды с 1970-01-01 по UTC (время Unix). |

### Гарнитура, фокус окна и кратность приближения [#headset-focus-zoom]

| ID | Источник | Описание |
|----|----------|----------|
| `20` | `DeviceMode` | `1` в режиме VR, `0` в режиме рабочего стола. |
| `30` | `HeadsetOnHead` | `1`, пока срабатывает сенсор приближения. |
| `31` | `GameFocused` | `1`, пока окно игры в фокусе. |
| `40` | `ZoomFactor` | Текущая кратность приближения. |
| `50` | `ZoomFactorCurve` | Значение `ZoomFactor`, преобразованное по кривой. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` в секундах. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` в секундах. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` в режиме AFK, иначе `0`. |

### Движение глаз и виземы [#vision-eye--viseme]

| ID | Источник | Описание |
|----|----------|----------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` для левого глаза. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Те же углы для правого глаза. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Характеристики аватара [#avatar-metrics]

| ID | Источник | Описание |
|----|----------|----------|
| `400` | `AvatarHeight` | Рост аватара по результатам автоматической калибровки. |
| `401` | `AvatarUpright` | Скалярное произведение векторов, направленных вверх относительно аватара и мира. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Состояние локального игрока [#local-player-state]

| ID | Источник | Описание |
|----|----------|----------|
| `150` | `LocalWorldDownloadPercentage` | Доля скачанных данных при загрузке мира (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (включая локального игрока). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Секунды с первого входа в мир за сеанс и с входа в текущий мир соответственно. |
| `210` | `LocalPlayerMuted` | Состояние отключения микрофона с учётом воспроизведения синтезированной речи. |
| `220` | `LocalPlayerHudEnabled` | Настройка `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Значение перечисления `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Курок, кнопка хвата и удерживаемый предмет [#trigger-grip-grabbed-object]

| ID | Источник | Описание |
|----|----------|----------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (левое значение доступно только в VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (левое значение доступно только в VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, если соответствующая рука держит предмет. |

### Transform [#transform]

Положение и поворот считываются из компонента Transform игрового объекта, указанного в `target`.

| ID | Источник | Описание |
|----|----------|----------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Позиция в мировых координатах. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Углы Эйлера в мировых координатах. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Позиция в локальных координатах. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Углы Эйлера в локальных координатах. |

### Объём жидкости [#fluid-volume]

Если запись ссылается на `Avatar`, данные поступают из `BetterBetterCharacterController`, а если на `Spawnable`, то из привязанного `FluidInfluencer`.

| ID | Источник | Описание |
|----|----------|----------|
| `600` | `FluidVolumeSubmerged` | `1`, если аватар погружён по плечи или объект с FluidInfluencer находится в жидкости. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Секунды с события входа в объём. |
| `603` | `FluidVolumeTimeSinceExit` | Секунды с события выхода из объёма. |

### Ввод [#input]

| ID | Источник | Описание |
|----|----------|----------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Ввод для управления транспортом. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Исходные значения `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Исходное значение оси управления обзором. |
| `1120` | `InputJump` | `1`, пока нажата кнопка прыжка. |

### Экземпляр мира [#instance]

| ID | Источник | Описание |
|----|----------|----------|
| `1400` | `CurrentInstanceType` | Значение перечисления `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` для закрытого экземпляра мира. |
| `1402` | `IsPublicInstance` | `1` для любого экземпляра мира, кроме закрытого. |
| `1403` | `IsGroupInstance` | `1` для группового экземпляра мира. |

### Rigidbody [#rigidbody]

Скорость и ускорение считываются из компонента Rigidbody, указанного в `stream.rigidBody`.

| ID | Источник | Описание |
|----|----------|----------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Компоненты скорости в мировых координатах. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Скорость в локальных координатах (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Компоненты ускорения в мировых координатах. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Ускорение в локальных координатах. |

### Контроллеры колёс [#wheel-controllers]

| ID | Источник | Описание |
|----|----------|----------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1`, если хотя бы одно колесо касается поверхности. |
| `1720` | `WheelControllerGrounded` | Касается ли конкретное колесо поверхности. |
| `1721` | `WheelControllerRPM` | Обороты конкретного колеса в минуту. |

### Боевые параметры [#combat]

| ID | Источник | Описание |
|----|----------|----------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` для аватара или `objectHealth.currentHealth` для размещаемого объекта. |
| `1801` | `CurrentArmor` | Текущее значение брони аватара или размещаемого объекта. |
| `1802` | `CurrentShield` | Текущее значение щита аватара или размещаемого объекта. |

### NavMesh Agent [#navmesh-agent]

| ID | Источник | Описание |
|----|----------|----------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1`, если задан путь (`hasPath`). |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1`, если агент находится на Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Тип текущего перехода, если он действителен. |

### Прочие источники [#misc]

| ID | Источник | Описание |
|----|----------|----------|
| `2000` | `LegIsOnGround` | Касается ли конкретная ступня поверхности. Проверяется через `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Воспроизводимые начальные значения и владелец [#stable-seeds--ownership]

| ID | Источник | Описание |
|----|----------|----------|
| `90000` | `SeedOwner` | CRC32 идентификатора пользователя, который владеет объектом. Для удалённого аватара берётся `PlayerDescriptor.ownerId`, для локального аватара используется локальный `ownerId`, а для размещаемого объекта его `ownerId`. Результат хранится в `intValue`, чтобы режим `Mod` работал с целыми числами. |
| `90001` | `SeedInstance` | CRC32 поля `instanceId` размещаемого объекта. Доступно только для размещаемых объектов. |
| `90010` | `IsOwner` | `1`, если игрок, на чьём клиенте работает поток, владеет аватаром или размещаемым объектом. |

:::note[Предстоящие изменения в ветке public-nightly]
Начиная со сборки 27128313 (2026-12-03), доступны ещё девять источников, которые считывают цвета игрока, владеющего аватаром или предметом. Каждый источник возвращает значение одного канала от `0` до `1`. Каналы основного цвета доступны через `OwnerPrimaryColorR`, `G` и `B` (от `90100` до `90102`), дополнительного через `OwnerSecondaryColorR`, `G` и `B` (от `90103` до `90105`), цвета свечения через `OwnerEmissionColorR`, `G` и `B` (от `90106` до `90108`). Для аватара игра определяет владельца по `PlayerDescriptor.ownerId`, а если такой идентификатор не задан, использует локальный `ownerId`. Для предмета используется его `ownerId`. Цвет свечения совпадает с основным, если владелец выбрал основной цвет для свечения. В остальных случаях используется дополнительный цвет. Если запись ссылается на `World`, все девять источников возвращают `0`, а если владельца нет в экземпляре мира, используются цвета ChilloutVR по умолчанию.
:::

## Режимы обработки значения [#application-modes]

| ID | Режим | Результат |
|----|-------|-----------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (для начальных значений учитывается целочисленный тип) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Сначала ограничивает значение, затем преобразует диапазон, используя все четыре операнда `staticValue*`. |
