---
title: Порт OpenFlight
description: Порт OpenFlight от Mattshark89 (VRChat Udon) на CVR WASM. Логика режимов полёта сохранена, а модель взмахов, зависящая от скорости рук, убрана.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

В OpenFlight подъёмная сила рассчитывается по изменению положения рук. Скрипт распознаёт взмах и прикладывает импульс вверх пропорционально скорости рук. В CVR WASM скриптам недоступны Transform рук, поэтому воспроизвести эту модель взмахов нельзя. В порте осталась логика, которая определяет, кто и когда может летать: машина состояний `FlightMode`, проверка списка разрешённых аватаров и обработчики `CanFly` / `CannotFly`. За сам полёт отвечает `SimpleHoverFlight`, которым управляют оси `CVRInput`.

## Какие возможности удалось перенести

| Часть | Перенесена? | Примечания |
| --- | --- | --- |
| Перечисление `FlightMode` и машина состояний | Да | Схема та же |
| Список разрешённых аватаров `AvatarDetection` | Да | Вместо идентификатора аватара VRChat используется `Player.GetWornAvatar().GetContentId()` |
| Переключение дочернего GameObject через `SwitchFlight(bool)` | Да | Используется тот же вызов `SetActive(bool)` |
| Подъём за счёт взмахов в `WingFlightPlusGlide` | Нет | Нужна скорость рук, а она недоступна |
| Полёт только в VR | Частично | Прямого аналога `IsUserInVR()` нет. В режиме без VR `LocalPlayer.GetPlaySpaceOffset()` всегда возвращает `Vector3.zero`, а в VR смещение игровой зоны обычно ненулевое. Это можно использовать для приблизительной проверки. У игрока в VR, стоящего точно в центре зоны отслеживания, смещение тоже будет нулевым, пока он не сдвинется. |
| Скачивание списка разрешённых аватаров в JSON во время выполнения | Нет | В разрешениях мира есть флаг HTTP (`HttpApiAllowed`). Реализацию можно добавить самостоятельно |

## Как устроен порт

В оригинале нужны три скрипта, работающие во время игры (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), а также вспомогательные скрипты для интерфейса, интеграций и журналирования. В порте тоже три скрипта. `OpenFlight` по-прежнему содержит машину состояний и связывает компоненты. `AvatarDetection` сохраняет открытый метод `ReevaluateFlight()` как точку входа. Список разрешённых аватаров задаётся в Inspector как статический массив `string[]`. `SimpleHoverFlight` заменяет `WingFlightPlusGlide`: читает `CVRInput.Movement` и кнопки `Jump` / `Sprint`, затем задаёт скорость через `LocalPlayer.CharacterController.SetVelocity()`, повернув вектор по ориентации из `LocalPlayer.CharacterController.GetRotation()`.

Остальные части (`PoolController`, `PlayerInfoStore`, набор скриптов интерфейса и интеграция с `CyanPlayerObjectPool`) в порт не вошли. Эти скрипты синхронизируют пулы игроков VRChat, у которых нет прямого аналога в CVR.

## Подключение

1. Добавьте `OpenFlight` на пустой корневой объект. Его масштаб в мировых координатах должен быть равен 1.
2. Добавьте `SimpleHoverFlight` на дочерний GameObject и назначьте этот объект полю `OpenFlight.wingedFlight`.
3. Добавьте `AvatarDetection` на другой GameObject, назначьте его полю `OpenFlight.avatarDetection` и заполните `flightWhitelist` идентификаторами ресурсов аватаров.
4. Вызывайте `avatarDetection.ReevaluateFlight()` после смены аватара. Скриптам не приходит событие смены аватара, поэтому вызывайте этот метод с кнопки, по таймеру или из `OnPlayerRespawned`.

## Исходный код

В порт входят скрипты [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) и [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
