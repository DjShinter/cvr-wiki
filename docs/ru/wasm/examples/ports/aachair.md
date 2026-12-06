---
title: Порт AAChair
description: Порт AAChair от Kamishiro (VRChat Udon) на CVR WASM с сиденьем CCK и подгонкой по росту аватара вместо станции VRChat и расчёта по костям.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair автоматически подгоняет высоту сиденья в VRChat под аватар, измеряя положение костей стоп, голеней и бёдер. Поскольку в CVR WASM нет API станций и доступа к костям удалённых игроков, в порте используется компонент CCK `CVRSeat`, подключённый через события UnityEvent. Смещение сиденья вычисляется по линейной формуле с учётом роста локального игрока, который возвращает `Player.GetCurrentHeight()`.

## Работа исходного скрипта [#what-the-original-does]

1. При нажатии на кресло метод `Interact()` вызывает `UseAttachedStation()`.
2. При событии `OnStationEntered` скрипт передаёт игроку право владения, рассылает команду «отключить коллайдер» и задаёт логическому параметру `Animator` значение true.
3. Пока игрок сидит, скрипт при каждом вызове `LateUpdate` находит минимум координаты `y` для четырёх костей голеней и минимум координаты `z` для четырёх костей стоп. По этим значениям он вычисляет смещение сиденья и задаёт точку посадки станции.
4. Благодаря атрибуту `[UdonSynced]` смещение передаётся на удалённые клиенты, поэтому все видят сиденье в одном положении.

## Изменения при переносе [#port-strategy]

| Оригинал | Порт |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Компонент CCK `CVRSeat`, события `onEnterSeat` / `onExitSeat` вызывают `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (только одно число) |
| Подгонка по костям | Линейная формула `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` и `Networking.SendMessage(..., Reliable)` |
| Повторная синхронизация при `OnPlayerJoined` | В WASM имя события то же, его обработчик объявляется обычным методом |

## Подключение [#wiring]

1. Разместите компонент `AutoAdjustSeat` на корневом объекте кресла.
2. Добавьте на тот же игровой объект компонент CCK `CVRSeat` и подключите событие UnityEvent **On Enter Seat** к `AutoAdjustSeat.OnSitClicked`, а **On Exit Seat** к `OnStandClicked`. Компонент `CVRSeat` вызывает эти события только на клиенте игрока, который садится или встаёт, поэтому именно его клиент вычисляет и рассылает смещение.
3. Назначьте ссылку на `Animator`, а в поле `enterPoint` укажите Transform дочернего объекта, который служит опорной точкой сиденья.
4. Укажите в `referenceHeight` рост аватара, которому подходит исходная высота сиденья. Коэффициент `verticalGain` определяет величину смещения сиденья вниз для аватаров меньшего роста.

## Исходный код [#source]

В скрипте [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) клиент, который управляет общим состоянием сиденья, повторно рассылает это состояние из `OnPlayerJoined`, чтобы новый игрок увидел сиденье в том же положении, что и остальные. Поскольку в текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока, каждый клиент самостоятельно выбирает игрока с наименьшим сетевым идентификатором из списка `Player.GetAllPlayers()`. Результат выбора совпадает на всех клиентах.
