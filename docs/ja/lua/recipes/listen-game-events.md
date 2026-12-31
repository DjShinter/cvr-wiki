---
title: "ゲームイベントの受信"
description: "インスタンス、プレイヤー、アバターのゲームイベントをログに記録します。アバターやプロップでは実行元のクライアントを判定して重複した出力を防ぎます。"
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

ゲームイベントを受け取るには、イベント名と同じ名前のグローバル関数を定義します。このスクリプトはインスタンス、プレイヤー、アバターのイベントをログに記録します。すべてのイベントは[イベント](../api/events)で確認できます。

スクリプトはワールド、プロップ、アバターのどれにも設定できます。コンポーネントの実行対象のトグルが既定どおりオンの場合、アバタースクリプトやプロップスクリプトが動作するのは、アバターを使用しているプレイヤーやプロップをスポーンしたプレイヤーのクライアントだけです。各関数には冒頭に `if` による判定も設け、ほかのプレイヤーのクライアントでは処理を終了します。そのため、トグルをオフにして各クライアントでスクリプトが実行されるようにしても、イベントごとのログ出力は 1 回に保たれます。

テストするにはコンテンツをアップロードして読み込み、フレンドにインスタンスへの参加、アバターの変更、退出をしてもらうか、自分のアバターを変更します。イベントが発生するたびにメインメニューの Lua コンソールに 1 行出力されます。ワールドスクリプトはローカルプレイヤーがインスタンスに参加する前に起動します。そのため、すでにインスタンスにいるプレイヤーについても、参加後に読み込まれるたびに `OnPlayerJoined` が 1 人につき 1 回呼ばれ、その後に参加するプレイヤーについても呼ばれます。すでにプレイヤーが読み込まれた状態で起動するアバタースクリプトやプロップスクリプト（その場でスポーンしたプロップなど）では、起動後に参加したプレイヤーのイベントだけを受け取ります。それ以外のプレイヤーについては、`Start` で `PlayerAPI.RemotePlayers` を読み取ります。

`--#region` と `--#endregion` のコメントは任意です。一部のコードエディターでは、この 2 行で囲まれた範囲を折りたたんだり展開したりできます。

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
