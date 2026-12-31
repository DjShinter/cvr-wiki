---
title: "Подписка на игровые события"
description: "Скрипт записывает в журнал события экземпляра мира, игроков и аватаров с проверкой, ограничивающей вывод сообщений от копий скрипта на аватарах и предметах."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Для подписки на игровое событие объявите глобальную функцию с именем этого события. В примере скрипт записывает в журнал события экземпляра мира, игроков и аватаров. Полный список доступен в разделе [«События»](../api/events).

Скрипт можно разместить в мире, на предмете или аватаре. При включённом переключателе запуска компонента (по умолчанию) скрипт аватара или предмета выполняется только у игрока, использующего аватар или разместившего предмет. Тем не менее каждая функция начинается с проверки `if`, которая сразу завершает обработчик на любом другом клиенте. Благодаря этому каждое событие выводится один раз, даже если выключить переключатель и каждый клиент будет выполнять свою копию скрипта.

Для проверки загрузите контент и воспользуйтесь им в игре и попросите друга войти в экземпляр мира, сменить аватар и выйти или смените собственный аватар. При каждом событии появляется строка в консоли Lua в главном меню. Скрипт мира запускается до входа игрока в экземпляр, поэтому получает событие `OnPlayerJoined` для каждого уже находящегося там игрока (по одному вызову по мере их появления после входа), а затем для каждого вновь прибывшего. Скрипт аватара или предмета, запущенный после загрузки других игроков, например при размещении предмета, получает события только о тех, кто вошёл после его запуска. Сведения об остальных игроках можно получить из `PlayerAPI.RemotePlayers` в `Start`.

Комментарии `--#region` и `--#endregion` необязательны. Некоторые редакторы кода позволяют сворачивать и разворачивать отмеченные ими блоки.

```lua

function Start()
    print("Starting the Listening to Events example script")
end

--#region Instances Events

function OnInstanceConnected()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Connected to an instance.")
end

function OnInstanceDisconnected()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Disconnected to an instance.")
end

function OnInstanceConnectionLost()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Lost Connection to an instance.")
end

function OnInstanceConnectionRecovered()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Recovered Connection to an instance.")
end

--#endregion

--#region Player Events

function OnPlayerJoined(remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("A remote player has joined instance: " .. remotePlayer.Username)
end

function OnPlayerLeft(remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("A remote player has left the Instance: " .. remotePlayer.Username)
end

--#endregion

--#region Avatar Events

function OnLocalPlayerAvatarLoaded(avatar, localPlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The local player " .. localPlayer.Username .. " has Loaded INTO the avatar with the ID: " .. avatar.AvatarID)
end

function OnLocalPlayerAvatarClear(avatar, localPlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The local player " .. localPlayer.Username .. " has Cleared OUT of the avatar with the ID: " .. avatar.AvatarID)
end

function OnRemotePlayerAvatarLoaded(avatar, remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The remote player " .. remotePlayer.Username .. " has Loaded INTO the avatar with the ID: " .. avatar.AvatarID)
end

function OnRemotePlayerAvatarClear(avatar, remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The remote player " .. remotePlayer.Username .. " has Cleared OUT of the avatar with the ID: " .. avatar.AvatarID)
end

--#endregion

```
