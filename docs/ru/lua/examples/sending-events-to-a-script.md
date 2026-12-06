---
title: "Передача пользовательских событий между скриптами"
description: "Вызов глобальной функции другого скрипта Lua методом CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Чтобы вызвать функцию другого скрипта, привяжите его компонент `CVRLuaClientBehaviour` в `BoundObjects`, затем вызовите у этого компонента `CallGlobalFunction("Name", ...)`. В принимающем скрипте достаточно объявить глобальную функцию с указанным именем.

## Скрипт-отправитель [#sending-script]

Добавьте компонент принимающего скрипта в список Bound Objects скрипта-отправителя под именем `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Принимающий скрипт [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Примечания [#notes]

Таким способом доступны только глобальные функции, поэтому функции, которые должны оставаться внутри скрипта, объявляйте с ключевым словом `local`. Имена обработчиков событий, например `Update` и `OnTriggerEnter`, для такого вызова недоступны.

Оба скрипта выполняются на одном клиенте, поэтому вызов не передаётся другим игрокам. Остальные члены типа, доступные по ссылке на компонент, перечислены в [справочнике по API компонента CVR Lua Client Behaviour](../api/lua-behaviour).
