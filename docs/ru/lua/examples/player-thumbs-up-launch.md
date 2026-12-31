---
title: "Подбрасывание игрока жестом «большой палец вверх»"
description: "Скрипт мира подбрасывает локального игрока, когда тот показывает обеими руками жест «большой палец вверх»."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Этот скрипт мира подбрасывает локального игрока, когда тот показывает обеими руками жест «большой палец вверх». В примере показано, как считывать жесты игрока из `Player.Core`, однократно реагировать на жест и перемещать игрока с помощью `LaunchCharacter`.

## Настройка [#setup]

1. Добавьте `CVR Lua ClientBehaviour` на любой игровой объект мира.
2. Создайте CVR Lua Script с приведённым ниже кодом и перетащите скрипт в поле Script Asset.

## Код [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## Работа скрипта [#how-it-works]

В `Player.Core` хранятся значения основных параметров Animator игрока. Параметры `GestureLeftIdx` и `GestureRightIdx` содержат округлённые до целого числа значения жестов каждой руки. Значение `2` соответствует жесту «большой палец вверх», остальные перечислены в разделе [«Значения жестов»](../api/player-api#gesture-values). Скрипт сохраняет состояние предыдущего кадра в `wasThumbsUp`, чтобы при удержании жеста игрока подбрасывало только один раз.

Метод `LaunchCharacter(velocity, overrideVerticalVelocity)` прибавляет заданную скорость к скорости движения игрока. Если передать вторым аргументом `true`, текущая вертикальная скорость заменяется, поэтому высота прыжка одинакова и при падении, и при старте с земли. Когда игрок стоит на поверхности, действует привязка к опоре. Вызов `PauseGroundConstraint()` отключает её на 0,1 секунды непосредственно перед прыжком. Каждый клиент выполняет свою копию скрипта мира и подбрасывает только локального игрока.

## Использование вне мира [#use-it-outside-a-world]

В мире скрипт работает всегда. На аватаре или предмете вызовы `LaunchCharacter`, `PauseGroundConstraint` и `AddForce` действуют, только если в мире разрешён полёт, а настройка перемещения игрока без ввода разрешает управление движением из этого контента. В остальных случаях вызовы не оказывают эффекта. Правила описаны в разделе [«Доступ к функциям»](../api/player-api#who-can-call-what).

## Проверка [#test-it]

Соберите мир, войдите в него в режиме VR и покажите обеими руками жест «большой палец вверх». Игрок один раз взлетит. Опустите руки и повторите жест, чтобы снова взлететь. При каждом срабатывании в консоли Lua в главном меню появится сообщение.
