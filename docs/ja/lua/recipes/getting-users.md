---
title: "インスタンス内のプレイヤーの取得"
description: "PlayerAPI でプレイヤーの人数、全プレイヤー、リモートプレイヤー、ローカルプレイヤー、最も近いプレイヤーを取得します。"
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

プレイヤーの検索に必要な機能はグローバル名 `PlayerAPI` にまとまっています。ここではよく使う処理のコード例を紹介します。すべてのメンバーは [PlayerAPI](../api/player-api) のページで確認できます。

## プレイヤーの人数 [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## 全プレイヤー [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## リモートプレイヤー [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## ローカルプレイヤー [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## 指定位置に最も近いプレイヤー [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## プレイヤーの情報の保持と再取得 [#keeping-players-for-later]

プレイヤーが参加したり退出したりすると一覧の内容が変わります。特定のプレイヤーを後から取得するには、変更される可能性があるユーザー名の代わりに `UserID` を保存しておき、`PlayerAPI.FindPlayerByUserId` で検索します。ほかの検索メソッドと同様に、一致するプレイヤーがいない場合は `nil` ではなく空のプレイヤーオブジェクトを返します。また、保持していたプレイヤーが退出した場合は `nil` との比較で等しいと判定されます。そのため、結果の確認には `~= nil` ではなく `IsValid` を使います。

```lua
-- The UserID you saved earlier, for example from player.UserID
local targetId = "the-user-id-you-saved"
local target = nil

function Start()
    target = PlayerAPI.FindPlayerByUserId(targetId)
end

function Update()
    if not IsValid(target) then return end -- not found, or they left
    -- use target here
end
```

退出したプレイヤーが戻ってくると新しいプレイヤーオブジェクトが作られるため、再参加時に検索し直します。参加と退出のイベントについては[ゲームイベントの受信](./listen-game-events)を参照します。
