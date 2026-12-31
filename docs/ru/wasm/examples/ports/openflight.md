---
title: Порт OpenFlight
description: Порт OpenFlight от Mattshark89 (VRChat Udon) на CVR WASM с сохранением логики режимов полёта и исключением модели взмахов на основе скорости рук.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

В OpenFlight подъёмная сила рассчитывается по изменению положения рук: скрипт распознаёт взмах и прикладывает импульс вверх, пропорциональный скорости движения рук. CVR WASM не предоставляет скриптам доступ к компонентам Transform рук, поэтому воспроизвести такую модель взмахов невозможно. В порте сохранена логика, определяющая, кто и когда может летать (машина состояний `FlightMode`, проверка по списку разрешённых аватаров и методы `CanFly` / `CannotFly`), и добавлен заменяющий механику взмахов компонент `SimpleHoverFlight`, который управляется осями `CVRInput`.

## Возможности переноса [#what-ports-and-what-doesnt]

| Часть | Перенос | Примечания |
| --- | --- | --- |
| Перечисление `FlightMode` и машина состояний | Да | Без изменений |
| Список разрешённых аватаров в `AvatarDetection` | Да | Вместо идентификатора аватара VRChat используется `Player.GetWornAvatar().GetContentId()` |
| Переключение дочернего игрового объекта через `SwitchFlight(bool)` | Да | Тот же способ через `SetActive(bool)` |
| Подъёмная сила от взмахов в `WingFlightPlusGlide` | Нет | Нужны недоступные данные о скорости рук |
| Полёт только в VR | Частично | Прямого аналога `IsUserInVR()` нет, но `LocalPlayer.GetPlaySpaceOffset()` в режиме без VR всегда возвращает `Vector3.zero` (в VR возвращается ненулевое смещение игровой зоны). Это можно использовать для приблизительного определения режима. Частный случай: у игрока в VR, находящегося точно в центре пространства отслеживания, смещение тоже будет нулевым, пока он не сдвинется. |
| Загрузка списка разрешённых аватаров в формате JSON во время выполнения | Нет | Среди разрешений мира есть HTTPS Requests, но в текущем модуле CCK нет API для отправки таких запросов из скриптов |

## Способ переноса [#port-strategy]

В оригинал входят три необходимых для работы скрипта (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), а также множество вспомогательных скриптов для интерфейса, интеграции и записи в журнал. В порте также три скрипта. `OpenFlight` содержит машину состояний и связывает компоненты по той же схеме. В `AvatarDetection` сохранён публичный метод `ReevaluateFlight()`, а список разрешённых аватаров задан фиксированным массивом `string[]` в окне Inspector. Компонент `SimpleHoverFlight` заменяет `WingFlightPlusGlide`: он считывает `CVRInput.Movement` и кнопки `Jump` / `Sprint` и задаёт скорость через `LocalPlayer.CharacterController.SetVelocity()`, поворачивая вектор по ориентации из `LocalPlayer.CharacterController.GetRotation()`.

Всё остальное (`PoolController`, `PlayerInfoStore`, набор компонентов интерфейса, интеграция с `CyanPlayerObjectPool`) исключено. Эти скрипты нужны для синхронизации пулов игроков VRChat и не имеют прямых аналогов в CVR.

## Настройка [#wiring]

1. Добавьте `OpenFlight` на пустой корневой объект (масштаб в мировых координатах должен быть равен 1).
2. Добавьте `SimpleHoverFlight` на дочерний игровой объект и укажите этот объект в поле `OpenFlight.wingedFlight`.
3. Добавьте `AvatarDetection` на другой игровой объект, назначьте его в поле `OpenFlight.avatarDetection`, заполните `flightWhitelist` идентификаторами контента аватаров и перетащите объект `OpenFlight` в поле Open Flight компонента `AvatarDetection`, поскольку `ReevaluateFlight` ничего не делает, пока это поле пустое.
4. Вызывайте `avatarDetection.ReevaluateFlight()` при смене аватара игроком. Скрипты не получают события смены аватара, поэтому вызывайте метод кнопкой, по таймеру или из `OnPlayerRespawned`.

## Проверка в игре [#test-it]

OpenFlight предназначен для мира и разрешает полёт только в VR. При запуске скрипт считает нулевое смещение игровой зоны признаком режима без VR и переключается в состояние Off, после чего `ReevaluateFlight` ничего не меняет. Для проверки через Build & Test в режиме без VR сначала включите Ignore VR Check у компонента `OpenFlight`. Выберите аватар, идентификатор контента которого есть в `flightWhitelist`, и вызовите `ReevaluateFlight` (например, кнопкой). Полёт включится: кнопки прыжка и спринта позволяют подниматься и опускаться, а клавиши движения управляют направлением. Смените аватар на отсутствующий в списке и снова вызовите `ReevaluateFlight`: полёт отключится.

## Исходный код [#source]

Порт состоит из скриптов [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) и [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
