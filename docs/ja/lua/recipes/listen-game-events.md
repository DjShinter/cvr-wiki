---
title: "ゲームイベントの受信"
description: "インスタンス、プレイヤー、アバターのイベントをログに記録します。アバターやプロップでは、装着またはスポーンしたプレイヤーのクライアントだけで記録します。"
tags: [lua, recipes]
sourceHash: "db39363a1477"
---

ゲームイベントを受け取るには、イベントと同じ名前でグローバル関数を定義します。このサンプルでは、インスタンス、プレイヤー、アバターに関するイベントをログに記録します。すべてのイベントは[イベント](../api/events)ページの一覧で確認できます。

スクリプトはワールド、プロップ、アバターのいずれにも設定できます。アバターやプロップのスクリプトは、それらを読み込んだすべてのクライアントで動作するため、各イベントハンドラーの冒頭で `if` を使って処理を続けるクライアントを絞ります。アバターを使用しているプレイヤー、またはプロップをスポーンしたプレイヤーのクライアント以外では、その場で関数を終了します。

`--#region` と `--#endregion` は任意のコメントで、一部のコードエディターでは、この 2 行に挟まれたコードを折りたたんだり展開したりできます。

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
