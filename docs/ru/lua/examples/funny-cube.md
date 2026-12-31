---
title: "Забавный куб"
description: "Скрипт предмета вращает куб вокруг случайной оси и каждые 10 секунд переносит его в случайную точку поблизости."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Этот предмет вращается вокруг случайной оси и каждые 10 секунд переносится в случайную точку вблизи начальной позиции, выбирая новую ось вращения. Это был первый тестовый пример команды разработчиков скриптовой системы. Он показывает типичное устройство большинства скриптов: начальная настройка в `Start` и небольшое изменение собственного Transform в каждом кадре в `Update`.

## Настройка [#setup]

1. Создайте куб и добавьте на него компонент `CVR Spawnable`, чтобы куб стал корневым объектом предмета.
2. Добавьте на тот же куб `CVR Lua ClientBehaviour`. Оставьте включённым параметр "Run only for Prop's Spawner".
3. Создайте CVR Lua Script с именем `funnycube.lua` и кодом ниже, затем перетащите его в поле Script Asset.
4. Загрузите куб как предмет.

## Код [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Принцип работы [#how-it-works]

Компонент находится на корневом объекте предмета, поэтому `transform` относится ко всему предмету. Он входит в собственный контент скрипта, и скрипт может его перемещать. Если поместить компонент на дочерний объект, будет двигаться только этот объект.

`transform.position` возвращает копию значения при чтении, так что `originalPosition` хранит исходную позицию даже при движении куба. Векторы поддерживают операции `+` и `*`, поэтому новая позиция получается прибавлением к исходной позиции случайного смещения внутри сферы радиусом 1 м, а поворот за кадр вычисляется умножением оси на количество градусов за этот кадр.

Все переменные и функции объявлены с помощью `local`, за исключением функций событий, которые должна находить игра, и `UnityEngine`. Так другие скрипты не могут читать или менять состояние куба.

В старых версиях этого примера в каждом кадре вызывался метод `ForceUpdate()` компонента `CVRSpawnable` для принудительной синхронизации. В текущей сборке игры этот вызов не даёт эффекта и сохранён лишь для загрузки старых скриптов, поэтому из примера он удалён.

## Проверка [#test-it]

Разместите предмет. Куб начнёт вращаться и каждые 10 секунд будет менять позицию. В консоли Lua главного меню появится сообщение `print: Funny Cube started` от скрипта `funnycube`.

Скрипт выполняется только на клиенте игрока, разместившего предмет, поскольку включён параметр "Run only for Prop's Spawner". Однако движение куба видно всем: клиент перемещает корневой объект предмета, а синхронизация позиции передаёт все повороты и перемещения другим игрокам. Для проверки попросите друга понаблюдать за предметом. Для таких скриптов оставляйте переключатель включённым. Иначе каждый клиент будет перемещать один и тот же синхронизируемый предмет по своим случайным значениям, и результаты будут постоянно перезаписывать друг друга.
