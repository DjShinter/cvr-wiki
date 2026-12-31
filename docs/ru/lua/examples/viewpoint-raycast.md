---
title: "Проверка попадания лучом из точки обзора"
description: "Скрипт аватара проверяет попадание лучом из точки обзора игрока в объекты на слоях воды и удалённых игроков."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Этот скрипт аватара направляет луч в направлении взгляда игрока, использующего аватар, и выводит сведения о попадании. В примере показано, как составить маску слоёв из `CVR.CVRLayers`, получить сведения о попадании от `Physics.Raycast` и проверить, где выполняется скрипт, чтобы при запуске в неподходящем месте удалить его.

Луч попадает только в удалённых игроков и объекты на слое воды, а проверка выполняется, пока основной параметр `Toggle` равен `1`. Чтобы задать это значение, откройте Quick Menu, перейдите в Emotes & Toggles и нажмите вторую кнопку, `State 1`, в разделе Toggles (на аватаре ей может быть задано другое имя, см. [слоты переключателей](/avatars/override-slots-and-layers#toggle-slots)). Кнопка `Default` возвращает значение `0`. В режиме без VR значение также можно менять клавишами переключения.

## Настройка [#setup]

1. Добавьте `CVR Lua ClientBehaviour` на любой игровой объект внутри аватара и оставьте включённой настройку "Run only for Avatar's Wearer".
2. Создайте CVR Lua Script с приведённым ниже кодом и перетащите скрипт в поле Script Asset.
3. Загрузите аватар.

## Код [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## Работа скрипта [#how-it-works]

Функция `Start` проверяет `RunningInAvatar` и `IsWornByMe` и вызывает `Script.Destroy` с указанием причины, если хотя бы одно из условий ложно. При включённом переключателе запуска скрипт и так выполняется только на клиенте игрока, использующего аватар. Проверки защищают от случайного запуска, если скрипт скопируют на предмет или выключат переключатель. Метод `Script.Destroy` записывает сообщение об ошибке в `Player.log` и удаляет скрипт, поэтому тот исчезает и из консоли Lua. Причину удаления можно узнать в `Player.log`.

Маски слоёв представляют собой числа, в которых каждому слою соответствует один бит. Вызов `bit32.lshift(1, layer)` создаёт маску одного слоя, а `bit32.bor` объединяет две маски. Удалённые игроки находятся на слое `CVR.CVRLayers.PlayerNetwork`.

Помимо начальной точки и направления, метод `UnityEngine.Physics.Raycast` принимает расстояние, маску слоёв и режим учёта триггеров. Он возвращает два значения: `true` или `false` и сведения о попадании с полями `point`, `normal` и `distance`. Чтобы журнал оставался читаемым, проверка выполняется только раз в 200 кадров. В рабочем скрипте стоит проводить проверку тогда, когда необходим её результат.

## Пример вывода [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Для проверки наденьте аватар, нажмите `State 1` в разделе Toggles на странице Emotes & Toggles меню Quick Menu и посмотрите на другого игрока или воду. В консоли Lua в главном меню под именем скрипта появятся приведённые выше строки. На клиентах других игроков скрипт не запускается, поскольку он выполняется только у игрока, использующего аватар.
