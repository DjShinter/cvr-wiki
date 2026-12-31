---
title: "Отключение GameObject в домашнем экземпляре"
description: "Скрытие GameObject внутри контента, пока локальный игрок находится в автономном домашнем экземпляре мира, с помощью InstancesAPI.IsHomeInstance и Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Этот скрипт скрывает один GameObject в автономном домашнем экземпляре мира, например табличку «Посетите мой мир», которая дома не нужна. Пример показывает, как получить доступ к другому объекту через Bound Object, проверить привязку и узнать состояние экземпляра мира из `InstancesAPI`.

Скрипт работает на аватаре, предмете или в мире при условии, что скрываемый объект относится к тому же контенту, поскольку `SetActive` работает только с объектами собственного контента скрипта.

## Настройка [#setup]

1. Добавьте `CVR Lua ClientBehaviour` на любой GameObject в контенте.
2. В списке Bound Objects нажмите Add Bound Object, введите имя `TargetGameObject` и перетащите скрываемый объект в поле значения.
3. Создайте CVR Lua Script с приведённым ниже кодом и перетащите его в Script Asset.

## Код [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Принцип работы [#how-it-works]

Если запись пуста или указывает на объект за пределами собственного контента, `BoundObjects.TargetGameObject` возвращает `nil`. Поэтому скрипт сначала проверяет значение и при отсутствии объекта выводит сообщение. Без проверки вызов `SetActive` для `nil` привёл бы к ошибке и остановке скрипта.

`InstancesAPI.IsHomeInstance` имеет значение `true` только в автономном домашнем экземпляре мира, то есть в копии домашнего мира, которую игра загружает без подключения к серверу. Например, это происходит при выборе Offline в настройке Home Instance Privacy (Settings, General) или если игра не может создать сетевой экземпляр для игрока. При других настройках доступа запуск игры или возвращение домой создаёт сетевой экземпляр домашнего мира. В нём свойство имеет значение `false`, как и в любом другом экземпляре. Скрипт читает значение один раз, в `Start`, поэтому результат соответствует экземпляру, в котором был загружен контент.

Изменение происходит только на клиентах, выполняющих скрипт. В мире каждый игрок запускает скрипт и проверяет, находится ли он в своём домашнем экземпляре. На аватаре или предмете с включённым переключателем запуска скрипт выполняется только у владельца, и объект скрывается лишь на его экране.

## Проверка [#test-it]

Назначьте мир с объектом домашним или принесите туда аватар или предмет. Установите для Home Instance Privacy значение Offline и вернитесь домой. Объект скроется, а в консоли Lua появится сообщение "Disabling". В любом сетевом экземпляре, включая тот, который создаётся при возвращении домой с другой настройкой доступа, объект останется видимым и в консоли появится другое сообщение. Если отображается "Target GameObject not bound", проверьте запись в Bound Objects и журнал скрипта, чтобы выяснить причину.
