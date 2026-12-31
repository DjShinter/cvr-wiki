---
title: "游戏事件监听"
description: "记录实例、玩家和 avatar 的游戏事件，并限制 avatar 和道具脚本副本处理事件的范围。"
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

定义与游戏事件同名的全局函数，即可监听该事件。以下脚本会将实例、玩家和 avatar 相关的事件写入日志，完整事件列表见[事件](../api/events)。

脚本可挂载到世界、道具或 avatar 上。组件的运行开关默认开启，avatar 和道具脚本分别只在佩戴者和生成者的客户端上运行。各事件函数的开头仍有 `if` 判断，若在其他玩家的客户端上运行，就会提前返回。因此，即使关闭运行开关，各客户端均运行各自的脚本副本，每次事件也只会输出一次消息。

测试时，上传并加载内容，让好友加入实例、更换 avatar 后离开，或者由本地玩家更换 avatar。每次事件都会在主菜单的 Lua 控制台中输出一行消息。世界脚本在本地玩家加入实例之前就已启动，因此加入后，每当实例中原有的一位玩家出现在本地客户端时，脚本都会收到一次 `OnPlayerJoined`，之后也会收到后续每位加入实例的玩家对应的事件。如果 avatar 或道具脚本启动时已有玩家完成加载，例如在实例内生成道具，脚本只能收到启动后加入的玩家对应的事件。要获取其他玩家，应在 `Start` 中读取 `PlayerAPI.RemotePlayers`。

`--#region` 和 `--#endregion` 是可选注释。有些代码编辑器能识别这类代码区域，并支持折叠和展开。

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
