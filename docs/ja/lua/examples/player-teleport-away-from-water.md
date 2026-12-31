---
title: "水中からのテレポート"
description: "ローカルプレイヤーの全身が水に浸かると、指定位置にテレポートさせるワールドスクリプトです。"
tags: [lua, example]
sourceHash: "4aacf3572580"
---

このワールドスクリプトは、ローカルプレイヤーの全身が水に浸かった瞬間に決まった位置へテレポートさせます。水深の深い場所に潜ったプレイヤーを岸に戻すワールドなどに使えます。ローカルプレイヤーの状態を毎フレーム読み取り、`TeleportPlayerTo` で移動させる例です。

## 設定手順 [#setup]

1. CCK の [Fluid Volume](/cck/components/fluid-volume) を使い、ワールド内にプレイヤーが泳げる水域を作成します。このコンポーネントがなければ、水に浸かった状態にはなりません。
2. ワールド内の任意のゲームオブジェクト（たとえば `Scripts` という空のオブジェクト）に `CVR Lua ClientBehaviour` を追加します。
3. 以下のコードで CVR Lua Script を作成し、Script Asset にドラッグ＆ドロップします。`(0, 10, 0)` をワールド内の安全な位置に変更します。

## コード [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## 仕組み [#how-it-works]

`ImmersionDepth` は水に浸かっていない状態の `0` から、全身が水に浸かった状態の `1` までの値を取り、ローカルプレイヤーについてのみ取得できます。各プレイヤーのクライアントがワールドスクリプトのコピーを実行し、そのクライアントのローカルプレイヤーだけを移動させます。

この例の `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` は補間せずにプレイヤーを瞬時に移動させ、移動先での接地状態を更新します。速度を引き継がないため、テレポート後も沈み続けることはありません。

## ワールド以外での利用 [#use-it-outside-a-world]

このサンプルはワールドスクリプトとして使います。ワールドスクリプトは常にプレイヤーを移動できます。アバタースクリプトやプロップスクリプトからも同じ関数を呼び出せますが、ワールド側で飛行が許可され、プレイヤー側の「ユーザー入力なしの移動」に関する設定でも対象のアバターやプロップが許可されている場合に限り、移動が適用されます（既定では本人とフレンドのコンテンツが許可されます）。条件を満たさない場合はエラーを出さずに何も起きません。詳細は [呼び出し条件](../api/player-api#who-can-call-what) を参照します。

## 動作確認 [#test-it]

ワールドをビルドし、水に飛び込んで全身が水に浸かるまで潜ります。指定位置に移動し、メインメニューの Lua コンソールにはテレポートするたびに 1 回「Teleporting」のメッセージが出力されます。
