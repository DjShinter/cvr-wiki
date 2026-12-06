---
title: Порт OpenFlight
description: Порт OpenFlight от Mattshark89 (VRChat Udon) на CVR WASM с сохранённой логикой режимов полёта. Модель, в которой подъём от взмахов зависит от скорости рук, в порт не вошла.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight определяет подъёмную силу по изменению положения рук. Когда скрипт распознаёт взмах, он прикладывает направленный вверх импульс, величина которого пропорциональна скорости рук. Поскольку в CVR WASM скриптам недоступны Transform рук, эту модель взмахов воспроизвести нельзя. Порт сохраняет логику, которая определяет, кто и когда может летать, включая машину состояний `FlightMode`, сверку со списком разрешённых аватаров и обработчики `CanFly` / `CannotFly`. За полёт отвечает упрощённый скрипт `SimpleHoverFlight`, который считывает сигналы управления с осей `CVRInput`.

## Возможности порта [#what-ports-and-what-doesnt]

| Часть | Перенесена? | Примечания |
| --- | --- | --- |
| Перечисление `FlightMode` и машина состояний | Да | Схема та же |
| Список разрешённых аватаров `AvatarDetection` | Да | Вместо идентификатора аватара VRChat используется `Player.GetWornAvatar().GetContentId()` |
| Переключение дочернего GameObject через `SwitchFlight(bool)` | Да | Используется тот же вызов `SetActive(bool)` |
| Подъём за счёт взмахов в `WingFlightPlusGlide` | Нет | Нужна скорость рук, а она недоступна |
| Полёт только в VR | Частично | Прямого аналога `IsUserInVR()` нет. В режиме без VR `LocalPlayer.GetPlaySpaceOffset()` всегда возвращает `Vector3.zero`, а в VR смещение игровой зоны обычно ненулевое. Это можно использовать для приблизительной проверки. У игрока в VR, стоящего точно в центре зоны отслеживания, смещение тоже будет нулевым, пока он не сдвинется. |
| Скачивание списка разрешённых аватаров в JSON во время выполнения | Нет | В разрешениях мира есть флаг HTTP (`HttpApiAllowed`). Реализацию можно добавить самостоятельно |

## Устройство порта [#port-strategy]

В оригинал входят три скрипта, необходимые для полёта в игре (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), и набор вспомогательных скриптов для интерфейса, интеграций и журналирования. В порте также три скрипта. В `OpenFlight` по-прежнему находятся машина состояний и код, который связывает компоненты. У `AvatarDetection` точкой входа остаётся публичный метод `ReevaluateFlight()`, а список разрешённых аватаров задаётся в окне Inspector статическим массивом `string[]`. Скрипт `SimpleHoverFlight` заменяет `WingFlightPlusGlide` и считывает `CVRInput.Movement` и состояние кнопок `Jump` / `Sprint`. Он задаёт скорость через `LocalPlayer.CharacterController.SetVelocity()`, предварительно повернув её вектор в соответствии с ориентацией, которую возвращает `LocalPlayer.CharacterController.GetRotation()`.

Остальные части (`PoolController`, `PlayerInfoStore`, подсистема интерфейса и интеграция с `CyanPlayerObjectPool`) не вошли в порт, поскольку эти скрипты синхронизируют пулы игроков VRChat и не имеют прямого аналога в CVR.

## Подключение [#wiring]

1. Разместите компонент `OpenFlight` на пустом корневом объекте с масштабом 1 в мировых координатах.
2. Добавьте `SimpleHoverFlight` на дочерний игровой объект и укажите этот объект в поле `OpenFlight.wingedFlight`.
3. Добавьте `AvatarDetection` на другой игровой объект, укажите ссылку на компонент в поле `OpenFlight.avatarDetection` и заполните `flightWhitelist` идентификаторами ресурсов аватаров.
4. Вызывайте `avatarDetection.ReevaluateFlight()` при смене аватара. Поскольку скриптам недоступно событие смены аватара, вызывайте метод из обработчика кнопки, по таймеру или из `OnPlayerRespawned`.

## Исходный код [#source]

Исходный код порта находится в файлах [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) и [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
