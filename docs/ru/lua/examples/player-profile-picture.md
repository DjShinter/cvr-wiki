---
title: "Изображения профиля и аватара игрока"
description: "Запрос изображений профиля и текущего аватара локального игрока и их отображение на двух плоскостях."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

Скрипт запрашивает изображение профиля локального игрока и изображение его текущего аватара, после чего выводит каждое из них на отдельную плоскость. В примере показано, как работать с асинхронными запросами: скрипт передаёт функцию, которую игра вызывает после загрузки изображения.

Скрипт работает в мире, на предмете или на аватаре, если обе плоскости относятся к тому же контенту. Каждый игрок, у которого выполняется скрипт, видит собственные изображения. Если на аватаре или предмете включён переключатель запуска только для владельца, остальные игроки видят плоскости с исходным материалом.

## Настройка [#setup]

1. Создайте внутри контента две плоскости, по одной для изображения профиля и аватара. Назначьте им материал с шейдером, у которого есть текстура `_MainTex`, например Standard или Unlit/Texture в Unity.
2. Добавьте `CVR Lua ClientBehaviour` на любой игровой объект того же контента.
3. Добавьте в список Bound Objects записи `playerMeshRenderer` и `avatarMeshRenderer`. Перетащите в них соответствующие плоскости, затем кнопкой C выберите у каждой компонент Mesh Renderer, чтобы привязать именно его (у записи появится значок Mesh Renderer). Если привязаны игровые объекты, вызовите у них в скрипте `GetComponent("UnityEngine.MeshRenderer")`.
4. Создайте CVR Lua Script с приведённым ниже кодом и перетащите скрипт в поле Script Asset.

## Код [#code]

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- The two Mesh Renderers bound in Bound Objects
    local playerMeshRenderer = BoundObjects.playerMeshRenderer
    local avatarMeshRenderer = BoundObjects.avatarMeshRenderer

    -- We're going to use the local player
    local player = PlayerAPI.LocalPlayer

    -- Request the profile picture image for the player
    print("Requesting the player's profile image for player " .. player.UserID)
    player.RequestProfileImage(function(texture)
        -- Wrap the handler so it also receives the player and the renderer
        OnPlayerProfileImage(texture, player, playerMeshRenderer)
    end, true)

    -- If the player has the avatar loaded, request the current avatar image for the player
    if player.Avatar.IsLoaded then
        print("Requesting the avatar's profile image for avatar " .. player.Avatar.AvatarID)
        -- Wrap the handler so it also receives the avatar and the renderer
        player.Avatar.RequestImage(function(texture)
            OnAvatarImage(texture, player.Avatar, avatarMeshRenderer)
        end, true)
    end
end

function OnPlayerProfileImage(texture, player, playerMeshRenderer)
    print("Received the Player Profile Image for user " .. player.UserID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = playerMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end

function OnAvatarImage(texture, avatar, avatarMeshRenderer)
    print("Received the Avatar Profile Image for avatar " .. avatar.AvatarID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = avatarMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end
```

## Работа скрипта [#how-it-works]

Вызовы `RequestProfileImage` и `RequestImage` завершаются сразу. После загрузки изображения они вызывают переданную функцию. Первый аргумент функции содержит текстуру или `nil`, если загрузка не удалась, а второй содержит идентификатор пользователя (для `RequestProfileImage`) или аватара (для `RequestImage`). Анонимные функции в примере служат обёртками над обработчиками, чтобы передать им соответствующего игрока и компонент рендеринга.

Значение второго аргумента `true` позволяет запросить `Texture` вместо `Texture2D`, поскольку метод `Material.SetTexture` принимает `Texture`. При чтении `renderer.material` возвращается собственная копия материала этого компонента рендеринга, поэтому замена текстуры затрагивает только соответствующую плоскость.

Проверка `player.Avatar.IsLoaded` позволяет избежать запроса изображения аватара, пока аватар игрока ещё загружается. В этот момент запрашивать изображение преждевременно.

## Проверка [#test-it]

Загрузите контент. Через некоторое время на первой плоскости появится изображение профиля локального игрока, а на второй изображение его текущего аватара. В консоли Lua в главном меню появятся строки с текстом "Requesting" и "Received". Если на плоскости не появилось изображение, проверьте, есть ли в консоли сообщение "it was nil", которое указывает на сбой загрузки, и использует ли материал плоскости `_MainTex`.
