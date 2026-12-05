---
title: "Отправка пользовательских событий в скрипт"
description: "Вызовите глобальную функцию другого скрипта Lua через CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Чтобы вызвать функцию другого скрипта, привяжите его компонент `CVRLuaClientBehaviour` в `BoundObjects` и вызовите у него `CallGlobalFunction("Name", ...)`. В принимающем скрипте достаточно объявить глобальную функцию с этим именем.

## Скрипт-отправитель

В списке Bound Objects скрипта-отправителя привяжите компонент принимающего скрипта под именем `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Принимающий скрипт

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Примечания

Так можно вызвать только глобальные функции. Пометьте функции, которые должны быть доступны только внутри вашего скрипта, ключевым словом `local`. Вызов обработчиков событий вроде `Update` или `OnTriggerEnter` приводит к ошибке.

Оба скрипта работают на одном клиенте. Вызов остаётся на этом клиенте. Остальные члены типа, доступные по ссылке на компонент, перечислены на странице [«Компонент Lua Behaviour»](../api/lua-behaviour).
