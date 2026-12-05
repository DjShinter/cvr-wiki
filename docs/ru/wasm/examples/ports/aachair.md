---
title: Порт AAChair
description: Порт AAChair от Kamishiro (VRChat Udon) на CVR WASM. Вместо станций и подгонки по костям используются сиденья CCK и поправка на рост аватара.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair в VRChat автоматически подстраивает высоту сиденья под аватар по положению костей стоп, голеней и бёдер. В CVR WASM нет API станций и доступа к костям удалённых игроков. В порте роль станции выполняет компонент CCK `CVRSeat`, подключённый через его события UnityEvent. Смещение сиденья вычисляется по линейной формуле на основе роста локального игрока из `Player.GetCurrentHeight()`.

## Что делает оригинал

1. Игрок нажимает на кресло, и `Interact()` вызывает `UseAttachedStation()`.
2. В `OnStationEntered` игрок получает права владельца, рассылает команду «отключить коллайдер» и включает логический параметр `Animator`.
3. Пока игрок сидит, на каждом `LateUpdate` скрипт находит минимальное значение `y` среди четырёх костей голеней и минимальное значение `z` среди четырёх костей стоп, вычисляет смещение сиденья и задаёт точку посадки станции.
4. Атрибут `[UdonSynced]` синхронизирует смещение, чтобы удалённые игроки видели сиденье в том же положении.

## Как устроен порт

| Оригинал | Порт |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Компонент CCK `CVRSeat`, события `onEnterSeat` / `onExitSeat` вызывают `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (только одно число) |
| Подгонка по костям | Линейная формула `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` и `Networking.SendMessage(..., Reliable)` |
| Повторная синхронизация при `OnPlayerJoined` | В WASM имя события то же, его обработчик объявляется обычным методом |

## Подключение

1. Добавьте `AutoAdjustSeat` на корневой объект кресла.
2. Добавьте компонент CCK `CVRSeat` на тот же GameObject. Привяжите событие UnityEvent **On Enter Seat** к `AutoAdjustSeat.OnSitClicked`, а **On Exit Seat** к `OnStandClicked`. `CVRSeat` вызывает эти события только на клиенте игрока, который садится или встаёт. Этот клиент вычисляет и рассылает смещение.
3. Назначьте `Animator` и Transform `enterPoint` (дочерний объект, который служит точкой крепления сиденья).
4. В поле `referenceHeight` укажите рост аватара, для которого сиденье уже на нужной высоте. `verticalGain` определяет, насколько ниже опустится сиденье для аватаров меньшего роста.

## Исходный код

Скрипт находится в файле [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). В `OnPlayerJoined` клиент, который управляет общим состоянием сиденья, заново рассылает его, чтобы у новых игроков положение сиденья совпадало с остальными. В текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока, поэтому каждый клиент сам находит игрока с наименьшим сетевым идентификатором через `Player.GetAllPlayers()`. У всех получается один и тот же игрок.
